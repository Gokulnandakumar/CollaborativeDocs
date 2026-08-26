using CollaborativeDocs.Contracts.Documents;
using CollaborativeDocs.Domain.Common;
using CollaborativeDocs.Domain.Exceptions;
using CollaborativeDocs.Domain.Interfaces;
using MediatR;

namespace CollaborativeDocs.Application.Features.Sharing.Queries.GetCollaborators;

public record GetCollaboratorsQuery(
    Guid DocumentId,
    Guid UserId
) : IRequest<Result<IReadOnlyList<CollaboratorDto>>>;

public class GetCollaboratorsQueryHandler : IRequestHandler<GetCollaboratorsQuery, Result<IReadOnlyList<CollaboratorDto>>>
{
    private readonly IDocumentRepository _documentRepository;

    public GetCollaboratorsQueryHandler(IDocumentRepository documentRepository)
    {
        _documentRepository = documentRepository;
    }

    public async Task<Result<IReadOnlyList<CollaboratorDto>>> Handle(GetCollaboratorsQuery request, CancellationToken cancellationToken)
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

        var dtos = document.Collaborators.Select(c => new CollaboratorDto(
            c.UserId,
            c.User?.Email ?? string.Empty,
            c.User?.DisplayName ?? string.Empty,
            (int)c.Permission,
            c.JoinedAt
        )).ToList();

        return Result<IReadOnlyList<CollaboratorDto>>.Success(dtos);
    }
}
