using CollaborativeDocs.Contracts.Documents;
using CollaborativeDocs.Domain.Common;
using CollaborativeDocs.Domain.Exceptions;
using CollaborativeDocs.Domain.Interfaces;
using MediatR;

namespace CollaborativeDocs.Application.Features.VersionHistory.Queries.GetDocumentVersions;

public record GetDocumentVersionsQuery(
    Guid DocumentId,
    Guid UserId
) : IRequest<Result<IReadOnlyList<DocumentVersionDto>>>;

public class GetDocumentVersionsQueryHandler : IRequestHandler<GetDocumentVersionsQuery, Result<IReadOnlyList<DocumentVersionDto>>>
{
    private readonly IDocumentRepository _documentRepository;

    public GetDocumentVersionsQueryHandler(IDocumentRepository documentRepository)
    {
        _documentRepository = documentRepository;
    }

    public async Task<Result<IReadOnlyList<DocumentVersionDto>>> Handle(GetDocumentVersionsQuery request, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetByIdWithDetailsAsync(request.DocumentId, cancellationToken);
        if (document == null)
        {
            throw new DocumentNotFoundException(request.DocumentId);
        }

        if (!document.HasPermission(request.UserId, Domain.Enums.PermissionRole.Viewer))
        {
            throw new UnauthorizedDocumentAccessException(request.DocumentId, request.UserId);
        }

        var dtos = document.Versions
            .OrderByDescending(v => v.VersionNumber)
            .Select(v => new DocumentVersionDto(
                v.Id,
                v.DocumentId,
                v.VersionNumber,
                v.Content,
                v.CreatedBy,
                v.CreatedAt
            )).ToList();

        return Result<IReadOnlyList<DocumentVersionDto>>.Success(dtos);
    }
}
