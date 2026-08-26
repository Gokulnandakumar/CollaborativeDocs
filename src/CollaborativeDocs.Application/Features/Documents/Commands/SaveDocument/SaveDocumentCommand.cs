using CollaborativeDocs.Application.Common.Interfaces;
using CollaborativeDocs.Contracts.Documents;
using CollaborativeDocs.Domain.Common;
using CollaborativeDocs.Domain.Exceptions;
using CollaborativeDocs.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace CollaborativeDocs.Application.Features.Documents.Commands.SaveDocument;

public record SaveDocumentCommand(
    Guid DocumentId,
    string MarkdownText,
    string RowVersionBase64,
    Guid UserId,
    bool CreateSnapshot = false
) : IRequest<Result<DocumentDto>>;

public class SaveDocumentCommandValidator : AbstractValidator<SaveDocumentCommand>
{
    public SaveDocumentCommandValidator()
    {
        RuleFor(x => x.DocumentId).NotEmpty();
        RuleFor(x => x.MarkdownText).NotNull();
        RuleFor(x => x.UserId).NotEmpty();
    }
}

public class SaveDocumentCommandHandler : IRequestHandler<SaveDocumentCommand, Result<DocumentDto>>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cacheService;

    public SaveDocumentCommandHandler(
        IDocumentRepository documentRepository,
        IUnitOfWork unitOfWork,
        ICacheService cacheService)
    {
        _documentRepository = documentRepository;
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
    }

    public async Task<Result<DocumentDto>> Handle(SaveDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetByIdWithDetailsAsync(request.DocumentId, cancellationToken);
        if (document == null)
        {
            throw new DocumentNotFoundException(request.DocumentId);
        }

        if (!string.IsNullOrEmpty(request.RowVersionBase64))
        {
            var clientRowVersion = Convert.FromBase64String(request.RowVersionBase64);
            if (document.RowVersion.Length > 0 && !clientRowVersion.SequenceEqual(document.RowVersion))
            {
                throw new DocumentConcurrencyException(request.DocumentId);
            }
        }

        document.UpdateContent(request.MarkdownText, null, request.UserId);

        if (request.CreateSnapshot)
        {
            document.CreateVersionSnapshot(request.UserId);
        }

        _documentRepository.Update(document);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Invalidate cache
        await _cacheService.RemoveAsync($"doc:{document.Id}", cancellationToken);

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

        return Result<DocumentDto>.Success(dto);
    }
}
