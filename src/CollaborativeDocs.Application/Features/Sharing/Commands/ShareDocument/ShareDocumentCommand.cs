using CollaborativeDocs.Application.Common.Interfaces;
using CollaborativeDocs.Contracts.Documents;
using CollaborativeDocs.Domain.Common;
using CollaborativeDocs.Domain.Enums;
using CollaborativeDocs.Domain.Exceptions;
using CollaborativeDocs.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace CollaborativeDocs.Application.Features.Sharing.Commands.ShareDocument;

public record ShareDocumentCommand(
    Guid DocumentId,
    string UserEmail,
    int Permission, // 0=Viewer, 1=Editor, 2=Owner
    Guid CurrentUserId
) : IRequest<Result<DocumentDto>>;

public class ShareDocumentCommandValidator : AbstractValidator<ShareDocumentCommand>
{
    public ShareDocumentCommandValidator()
    {
        RuleFor(x => x.DocumentId).NotEmpty();
        RuleFor(x => x.UserEmail).NotEmpty().EmailAddress();
        RuleFor(x => x.Permission).InclusiveBetween(0, 2);
        RuleFor(x => x.CurrentUserId).NotEmpty();
    }
}

public class ShareDocumentCommandHandler : IRequestHandler<ShareDocumentCommand, Result<DocumentDto>>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cacheService;

    public ShareDocumentCommandHandler(
        IDocumentRepository documentRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        ICacheService cacheService)
    {
        _documentRepository = documentRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
    }

    public async Task<Result<DocumentDto>> Handle(ShareDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetByIdWithDetailsAsync(request.DocumentId, cancellationToken);
        if (document == null)
        {
            throw new DocumentNotFoundException(request.DocumentId);
        }

        var targetUser = await _userRepository.GetByEmailAsync(request.UserEmail, cancellationToken);
        if (targetUser == null)
        {
            throw new DomainException($"User with email '{request.UserEmail}' is not registered.", 404);
        }

        var role = (PermissionRole)request.Permission;
        document.AddOrUpdateCollaborator(targetUser.Id, role, request.CurrentUserId);

        _documentRepository.Update(document);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Invalidate Redis caches
        await _cacheService.RemoveAsync($"doc:{document.Id}", cancellationToken);
        await _cacheService.RemoveByPrefixAsync($"user_docs:{targetUser.Id}", cancellationToken);

        var dto = new DocumentDto(
            document.Id,
            document.Title,
            document.OwnerId,
            document.CurrentVersion,
            document.Content.MarkdownText,
            Convert.ToBase64String(document.RowVersion),
            document.CreatedAt,
            document.UpdatedAt,
            2, // Current user is owner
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
