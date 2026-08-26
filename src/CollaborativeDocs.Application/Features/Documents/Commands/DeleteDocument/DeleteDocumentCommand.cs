using CollaborativeDocs.Application.Common.Interfaces;
using CollaborativeDocs.Domain.Common;
using CollaborativeDocs.Domain.Exceptions;
using CollaborativeDocs.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace CollaborativeDocs.Application.Features.Documents.Commands.DeleteDocument;

public record DeleteDocumentCommand(
    Guid DocumentId,
    Guid UserId
) : IRequest<Result>;

public class DeleteDocumentCommandValidator : AbstractValidator<DeleteDocumentCommand>
{
    public DeleteDocumentCommandValidator()
    {
        RuleFor(x => x.DocumentId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
    }
}

public class DeleteDocumentCommandHandler : IRequestHandler<DeleteDocumentCommand, Result>
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cacheService;

    public DeleteDocumentCommandHandler(
        IDocumentRepository documentRepository,
        IUnitOfWork unitOfWork,
        ICacheService cacheService)
    {
        _documentRepository = documentRepository;
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
    }

    public async Task<Result> Handle(DeleteDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await _documentRepository.GetByIdAsync(request.DocumentId, cancellationToken);
        if (document == null)
        {
            throw new DocumentNotFoundException(request.DocumentId);
        }

        if (document.OwnerId != request.UserId)
        {
            throw new UnauthorizedDocumentAccessException(request.DocumentId, request.UserId);
        }

        _documentRepository.Delete(document);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Invalidate Redis caches
        await _cacheService.RemoveAsync($"doc:{document.Id}", cancellationToken);
        await _cacheService.RemoveByPrefixAsync($"user_docs:{request.UserId}", cancellationToken);

        return Result.Success();
    }
}
