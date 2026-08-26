using CollaborativeDocs.Application.Common.Interfaces;
using CollaborativeDocs.Contracts.Documents;
using CollaborativeDocs.Domain.Common;
using CollaborativeDocs.Domain.Exceptions;
using CollaborativeDocs.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace CollaborativeDocs.Application.Features.VersionHistory.Commands.CreateVersionSnapshot;

public record CreateVersionSnapshotCommand(
    Guid DocumentId,
    Guid UserId
) : IRequest<Result<DocumentVersionDto>>;

public class CreateVersionSnapshotCommandHandler : IRequestHandler<CreateVersionSnapshotCommand, Result<DocumentVersionDto>>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cacheService;

    public CreateVersionSnapshotCommandHandler(
        IDocumentRepository documentRepository,
        IUnitOfWork unitOfWork,
        ICacheService cacheService)
    {
        _documentRepository = documentRepository;
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
    }

    public async Task<Result<DocumentVersionDto>> Handle(CreateVersionSnapshotCommand request, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetByIdWithDetailsAsync(request.DocumentId, cancellationToken);
        if (document == null)
        {
            throw new DocumentNotFoundException(request.DocumentId);
        }

        var snapshot = document.CreateVersionSnapshot(request.UserId);
        _documentRepository.Update(document);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _cacheService.RemoveAsync($"doc:{document.Id}", cancellationToken);

        var dto = new DocumentVersionDto(
            snapshot.Id,
            snapshot.DocumentId,
            snapshot.VersionNumber,
            snapshot.Content,
            snapshot.CreatedBy,
            snapshot.CreatedAt
        );

        return Result<DocumentVersionDto>.Success(dto);
    }
}
