using CollaborativeDocs.Application.Common.Interfaces;
using CollaborativeDocs.Contracts.Documents;
using CollaborativeDocs.Domain.Common;
using CollaborativeDocs.Domain.Exceptions;
using CollaborativeDocs.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace CollaborativeDocs.Application.Features.Documents.Commands.RenameDocument;

public record RenameDocumentCommand(
    Guid DocumentId,
    string Title,
    string RowVersionBase64,
    Guid UserId
) : IRequest<Result<DocumentDto>>;

public class RenameDocumentCommandValidator : AbstractValidator<RenameDocumentCommand>
{
    public RenameDocumentCommandValidator()
    {
        RuleFor(x => x.DocumentId).NotEmpty();
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Document title cannot be empty.")
            .MaximumLength(200).WithMessage("Document title cannot exceed 200 characters.");
        RuleFor(x => x.RowVersionBase64).NotEmpty().WithMessage("RowVersion concurrency token is required.");
        RuleFor(x => x.UserId).NotEmpty();
    }
}

public class RenameDocumentCommandHandler : IRequestHandler<RenameDocumentCommand, Result<DocumentDto>>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cacheService;

    public RenameDocumentCommandHandler(
        IDocumentRepository documentRepository,
        IUnitOfWork unitOfWork,
        ICacheService cacheService)
    {
        _documentRepository = documentRepository;
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
    }

    public async Task<Result<DocumentDto>> Handle(RenameDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetByIdWithDetailsAsync(request.DocumentId, cancellationToken);
        if (document == null)
        {
            throw new DocumentNotFoundException(request.DocumentId);
        }

        // Check if incoming RowVersion matches the loaded entity
        var clientRowVersion = Convert.FromBase64String(request.RowVersionBase64);
        if (document.RowVersion.Length > 0 && !clientRowVersion.SequenceEqual(document.RowVersion))
        {
            throw new DocumentConcurrencyException(request.DocumentId);
        }

        document.Rename(request.Title, request.UserId);
        _documentRepository.Update(document);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Invalidate cache
        await _cacheService.RemoveAsync($"doc:{document.Id}", cancellationToken);
        await _cacheService.RemoveByPrefixAsync($"user_docs:{request.UserId}", cancellationToken);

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
