using CollaborativeDocs.Application.Common.Interfaces;
using CollaborativeDocs.Contracts.Documents;
using CollaborativeDocs.Domain.Common;
using CollaborativeDocs.Domain.Exceptions;
using CollaborativeDocs.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace CollaborativeDocs.Application.Features.VersionHistory.Commands.RestoreVersion;

public record RestoreVersionCommand(
    Guid DocumentId,
    int VersionNumber,
    Guid UserId
) : IRequest<Result<DocumentDto>>;

public class RestoreVersionCommandHandler : IRequestHandler<RestoreVersionCommand, Result<DocumentDto>>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cacheService;

    public RestoreVersionCommandHandler(
        IDocumentRepository documentRepository,
        IUnitOfWork unitOfWork,
        ICacheService cacheService)
    {
        _documentRepository = documentRepository;
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
    }

    public async Task<Result<DocumentDto>> Handle(RestoreVersionCommand request, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetByIdWithDetailsAsync(request.DocumentId, cancellationToken);
        if (document == null)
        {
            throw new DocumentNotFoundException(request.DocumentId);
        }

        document.RestoreVersion(request.VersionNumber, request.UserId);
        _documentRepository.Update(document);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _cacheService.RemoveAsync($"doc:{document.Id}", cancellationToken);

        var dto = new DocumentDto(
            document.Id,
            document.Title,
            document.OwnerId,
            document.CurrentVersion,
            document.Content.MarkdownText,
            Convert.ToBase64String(document.RowVersion),
            document.CreatedAt,
            document.UpdatedAt,
            2, // Owner permission
            document.Collaborators.Select(c => new CollaboratorDto(
                c.UserId,
                c.User?.Email ?? string.Empty,
                c.User?.DisplayName ?? string.Empty,
                (int)c.Permission,
                c.JoinedAt
            )).ToList()
        );

        return Result<DocumentDto>.Success(dto);
    }
}
