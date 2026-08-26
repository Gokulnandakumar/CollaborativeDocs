using CollaborativeDocs.Application.Features.VersionHistory.Commands.CreateVersionSnapshot;
using CollaborativeDocs.Application.Features.VersionHistory.Commands.RestoreVersion;
using CollaborativeDocs.Application.Features.VersionHistory.Queries.GetDocumentVersions;
using CollaborativeDocs.Contracts.Documents;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollaborativeDocs.Api.Controllers;

[Authorize]
[Route("api/documents/{documentId:guid}/versions")]
public class VersionHistoryController : ApiControllerBase
{
    private readonly ISender _sender;

    public VersionHistoryController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<DocumentVersionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetVersions([FromRoute] Guid documentId, CancellationToken cancellationToken)
    {
        var query = new GetDocumentVersionsQuery(documentId, CurrentUserId);
        var result = await _sender.Send(query, cancellationToken);

        return Ok(result.Value);
    }

    [HttpPost("snapshot")]
    [ProducesResponseType(typeof(DocumentVersionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateSnapshot([FromRoute] Guid documentId, CancellationToken cancellationToken)
    {
        var command = new CreateVersionSnapshotCommand(documentId, CurrentUserId);
        var result = await _sender.Send(command, cancellationToken);

        return Ok(result.Value);
    }

    [HttpPost("{versionNumber:int}/restore")]
    [ProducesResponseType(typeof(DocumentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RestoreVersion([FromRoute] Guid documentId, [FromRoute] int versionNumber, CancellationToken cancellationToken)
    {
        var command = new RestoreVersionCommand(documentId, versionNumber, CurrentUserId);
        var result = await _sender.Send(command, cancellationToken);

        return Ok(result.Value);
    }
}
