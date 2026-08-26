using CollaborativeDocs.Application.Common.Interfaces;
using CollaborativeDocs.Contracts.Documents;
using CollaborativeDocs.Domain.Common;
using CollaborativeDocs.Domain.Exceptions;
using CollaborativeDocs.Domain.Interfaces;
using MediatR;

namespace CollaborativeDocs.Application.Features.Documents.Queries.GetDocumentById;

public record GetDocumentByIdQuery(
    Guid DocumentId,
    Guid UserId
) : IRequest<Result<DocumentDto>>;

public class GetDocumentByIdQueryHandler : IRequestHandler<GetDocumentByIdQuery, Result<DocumentDto>>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly ICacheService _cacheService;

    public GetDocumentByIdQueryHandler(
        IDocumentRepository documentRepository,
        ICacheService cacheService)
    {
        _documentRepository = documentRepository;
        _cacheService = cacheService;
    }

    public async Task<Result<DocumentDto>> Handle(GetDocumentByIdQuery request, CancellationToken cancellationToken)
    {
        var cacheKey = $"doc:{request.DocumentId}";
        var cachedDoc = await _cacheService.GetAsync<DocumentDto>(cacheKey, cancellationToken);
        if (cachedDoc != null)
        {
            // Verify permission on cached document
            var isOwner = cachedDoc.OwnerId == request.UserId;
            var collab = cachedDoc.Collaborators.FirstOrDefault(c => c.UserId == request.UserId);
            if (!isOwner && collab == null)
            {
                throw new UnauthorizedDocumentAccessException(request.DocumentId, request.UserId);
            }

            var perm = isOwner ? 2 : (collab?.Permission ?? 0);
            return Result<DocumentDto>.Success(cachedDoc with { UserPermission = perm });
        }

        var document = await _documentRepository.GetByIdWithDetailsAsync(request.DocumentId, cancellationToken);
        if (document == null)
        {
            throw new DocumentNotFoundException(request.DocumentId);
        }

        if (!document.HasPermission(request.UserId, Domain.Enums.PermissionRole.Viewer))
        {
            throw new UnauthorizedDocumentAccessException(request.DocumentId, request.UserId);
        }

        var userPerm = document.Collaborators.FirstOrDefault(c => c.UserId == request.UserId)?.Permission
            ?? (document.OwnerId == request.UserId ? Domain.Enums.PermissionRole.Owner : Domain.Enums.PermissionRole.Viewer);

        var dto = new DocumentDto(
            document.Id,
            document.Title,
            document.OwnerId,
            document.CurrentVersion,
            document.Content.MarkdownText,
            Convert.ToBase64String(document.RowVersion),
            document.CreatedAt,
            document.UpdatedAt,
            (int)userPerm,
            document.Collaborators.Select(c => new CollaboratorDto(
                c.UserId,
                c.User?.Email ?? string.Empty,
                c.User?.DisplayName ?? string.Empty,
                (int)c.Permission,
                c.JoinedAt
            )).ToList()
        );

        // Cache for 5 minutes
        await _cacheService.SetAsync(cacheKey, dto, TimeSpan.FromMinutes(5), cancellationToken);

        return Result<DocumentDto>.Success(dto);
    }
}
