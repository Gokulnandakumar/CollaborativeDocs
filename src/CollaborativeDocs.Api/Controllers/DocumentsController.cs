using CollaborativeDocs.Application.Features.Documents.Commands.CreateDocument;
using CollaborativeDocs.Application.Features.Documents.Commands.DeleteDocument;
using CollaborativeDocs.Application.Features.Documents.Commands.RenameDocument;
using CollaborativeDocs.Application.Features.Documents.Commands.SaveDocument;
using CollaborativeDocs.Application.Features.Documents.Queries.GetDocumentById;
using CollaborativeDocs.Application.Features.Documents.Queries.GetUserDocuments;
using CollaborativeDocs.Application.Features.Sharing.Commands.RemoveCollaborator;
using CollaborativeDocs.Application.Features.Sharing.Commands.ShareDocument;
using CollaborativeDocs.Application.Features.Sharing.Queries.GetCollaborators;
using CollaborativeDocs.Contracts.Common;
using CollaborativeDocs.Contracts.Documents;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollaborativeDocs.Api.Controllers;

[Authorize]
public class DocumentsController : ApiControllerBase
{
    private readonly ISender _sender;

    public DocumentsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost]
    [ProducesResponseType(typeof(DocumentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateDocumentRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateDocumentCommand(request.Title, request.InitialContent, CurrentUserId);
        var result = await _sender.Send(command, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<DocumentSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUserDocuments([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var query = new GetUserDocumentsQuery(CurrentUserId, page, pageSize);
        var result = await _sender.Send(query, cancellationToken);

        return Ok(result.Value);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(DocumentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetById([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var query = new GetDocumentByIdQuery(id, CurrentUserId);
        var result = await _sender.Send(query, cancellationToken);

        return Ok(result.Value);
    }

    [HttpPut("{id:guid}/rename")]
    [ProducesResponseType(typeof(DocumentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Rename([FromRoute] Guid id, [FromBody] RenameDocumentRequest request, CancellationToken cancellationToken)
    {
        var command = new RenameDocumentCommand(id, request.Title, request.RowVersionBase64, CurrentUserId);
        var result = await _sender.Send(command, cancellationToken);

        return Ok(result.Value);
    }

    [HttpPut("{id:guid}/save")]
    [ProducesResponseType(typeof(DocumentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Save([FromRoute] Guid id, [FromBody] SaveDocumentRequest request, CancellationToken cancellationToken)
    {
        var command = new SaveDocumentCommand(id, request.MarkdownText, request.RowVersionBase64, CurrentUserId);
        var result = await _sender.Send(command, cancellationToken);

        return Ok(result.Value);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var command = new DeleteDocumentCommand(id, CurrentUserId);
        await _sender.Send(command, cancellationToken);

        return NoContent();
    }

    [HttpPost("{id:guid}/share")]
    [ProducesResponseType(typeof(DocumentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Share([FromRoute] Guid id, [FromBody] ShareDocumentRequest request, CancellationToken cancellationToken)
    {
        var command = new ShareDocumentCommand(id, request.UserEmail, request.Permission, CurrentUserId);
        var result = await _sender.Send(command, cancellationToken);

        return Ok(result.Value);
    }

    [HttpDelete("{id:guid}/collaborators/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveCollaborator([FromRoute] Guid id, [FromRoute] Guid userId, CancellationToken cancellationToken)
    {
        var command = new RemoveCollaboratorCommand(id, userId, CurrentUserId);
        await _sender.Send(command, cancellationToken);

        return NoContent();
    }

    [HttpGet("{id:guid}/collaborators")]
    [ProducesResponseType(typeof(IReadOnlyList<CollaboratorDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCollaborators([FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var query = new GetCollaboratorsQuery(id, CurrentUserId);
        var result = await _sender.Send(query, cancellationToken);

        return Ok(result.Value);
    }
}
