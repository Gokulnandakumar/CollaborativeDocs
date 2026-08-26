using CollaborativeDocs.Contracts.Common;
using CollaborativeDocs.Contracts.Documents;
using CollaborativeDocs.Domain.Common;
using CollaborativeDocs.Domain.Interfaces;
using MediatR;

namespace CollaborativeDocs.Application.Features.Documents.Queries.GetUserDocuments;

public record GetUserDocumentsQuery(
    Guid UserId,
    int PageNumber = 1,
    int PageSize = 20
) : IRequest<Result<PagedResult<DocumentSummaryDto>>>;

public class GetUserDocumentsQueryHandler : IRequestHandler<GetUserDocumentsQuery, Result<PagedResult<DocumentSummaryDto>>>
{
    private readonly IDocumentRepository _documentRepository;

    public GetUserDocumentsQueryHandler(IDocumentRepository documentRepository)
    {
        _documentRepository = documentRepository;
    }

    public async Task<Result<PagedResult<DocumentSummaryDto>>> Handle(GetUserDocumentsQuery request, CancellationToken cancellationToken)
    {
        var page = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var size = request.PageSize <= 0 ? 20 : (request.PageSize > 100 ? 100 : request.PageSize);

        var totalCount = await _documentRepository.GetUserDocumentsCountAsync(request.UserId, cancellationToken);
        var docs = await _documentRepository.GetUserDocumentsAsync(request.UserId, page, size, cancellationToken);

        var summaries = docs.Select(d =>
        {
            var isOwner = d.OwnerId == request.UserId;
            var perm = isOwner
                ? 2
                : (int)(d.Collaborators.FirstOrDefault(c => c.UserId == request.UserId)?.Permission ?? Domain.Enums.PermissionRole.Viewer);

            return new DocumentSummaryDto(
                d.Id,
                d.Title,
                d.OwnerId,
                d.CurrentVersion,
                d.CreatedAt,
                d.UpdatedAt,
                perm
            );
        }).ToList();

        var pagedResult = new PagedResult<DocumentSummaryDto>(
            summaries,
            totalCount,
            page,
            size
        );

        return Result<PagedResult<DocumentSummaryDto>>.Success(pagedResult);
    }
}
