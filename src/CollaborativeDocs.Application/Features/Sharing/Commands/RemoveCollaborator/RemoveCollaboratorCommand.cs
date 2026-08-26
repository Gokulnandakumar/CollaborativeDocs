using CollaborativeDocs.Application.Common.Interfaces;
using CollaborativeDocs.Contracts.Documents;
using CollaborativeDocs.Domain.Common;
using CollaborativeDocs.Domain.Exceptions;
using CollaborativeDocs.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace CollaborativeDocs.Application.Features.Sharing.Commands.RemoveCollaborator;

public record RemoveCollaboratorCommand(
    Guid DocumentId,
    Guid TargetUserId,
    Guid CurrentUserId
) : IRequest<Result>;

public class RemoveCollaboratorCommandValidator : AbstractValidator<RemoveCollaboratorCommand>
{
    public RemoveCollaboratorCommandValidator()
    {
        RuleFor(x => x.DocumentId).NotEmpty();
        RuleFor(x => x.TargetUserId).NotEmpty();
        RuleFor(x => x.CurrentUserId).NotEmpty();
    }
}

public class RemoveCollaboratorCommandHandler : IRequestHandler<RemoveCollaboratorCommand, Result>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cacheService;

    public RemoveCollaboratorCommandHandler(
        IDocumentRepository documentRepository,
        IUnitOfWork unitOfWork,
        ICacheService cacheService)
    {
        _documentRepository = documentRepository;
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
    }

    public async Task<Result> Handle(RemoveCollaboratorCommand request, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetByIdWithDetailsAsync(request.DocumentId, cancellationToken);
        if (document == null)
        {
            throw new DocumentNotFoundException(request.DocumentId);
        }

        document.RemoveCollaborator(request.TargetUserId, request.CurrentUserId);
        _documentRepository.Update(document);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Invalidate Redis caches
        await _cacheService.RemoveAsync($"doc:{document.Id}", cancellationToken);
        await _cacheService.RemoveByPrefixAsync($"user_docs:{request.TargetUserId}", cancellationToken);

        return Result.Success();
    }
}
