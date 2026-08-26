using System.Security.Claims;
using CollaborativeDocs.Contracts.Documents;
using CollaborativeDocs.Domain.Enums;
using CollaborativeDocs.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace CollaborativeDocs.Infrastructure.Collaboration;

[Authorize]
public class CollaborationHub : Hub
{
    private readonly IDocumentRepository _documentRepository;
    private readonly ILogger<CollaborationHub> _logger;

    public CollaborationHub(
        IDocumentRepository documentRepository,
        ILogger<CollaborationHub> logger)
    {
        _documentRepository = documentRepository;
        _logger = logger;
    }

    private Guid CurrentUserId
    {
        get
        {
            var claim = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(claim, out var id) ? id : Guid.Empty;
        }
    }

    private string CurrentUserDisplayName =>
        Context.User?.FindFirstValue(ClaimTypes.Name) ?? "Anonymous Collaborator";

    public async Task JoinDocument(Guid documentId)
    {
        var document = await _documentRepository.GetByIdAsync(documentId);
        if (document == null)
        {
            await Clients.Caller.SendAsync("Error", "Document not found.");
            return;
        }

        if (!document.HasPermission(CurrentUserId, PermissionRole.Viewer))
        {
            await Clients.Caller.SendAsync("Error", "Unauthorized to access this document.");
            return;
        }

        var groupName = $"Document:{documentId}";
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation("User {UserId} ({DisplayName}) joined collaboration group {GroupName}",
            CurrentUserId, CurrentUserDisplayName, groupName);

        await Clients.OthersInGroup(groupName).SendAsync("UserJoined", new
        {
            UserId = CurrentUserId,
            DisplayName = CurrentUserDisplayName,
            ConnectionId = Context.ConnectionId
        });
    }

    public async Task LeaveDocument(Guid documentId)
    {
        var groupName = $"Document:{documentId}";
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

        _logger.LogInformation("User {UserId} left collaboration group {GroupName}", CurrentUserId, groupName);

        await Clients.OthersInGroup(groupName).SendAsync("UserLeft", new
        {
            UserId = CurrentUserId,
            DisplayName = CurrentUserDisplayName
        });
    }

    public async Task SendYjsUpdate(Guid documentId, string updateBase64)
    {
        var groupName = $"Document:{documentId}";
        // Broadcast raw Y.js CRDT delta directly to other peers in the room
        await Clients.OthersInGroup(groupName).SendAsync("ReceiveYjsUpdate", documentId, updateBase64);
    }

    public async Task UpdateCursor(Guid documentId, CursorPositionDto cursor)
    {
        var groupName = $"Document:{documentId}";
        await Clients.OthersInGroup(groupName).SendAsync("ReceiveCursor", documentId, cursor);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("Client disconnected: {ConnectionId}", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}
