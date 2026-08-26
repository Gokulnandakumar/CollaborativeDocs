using CollaborativeDocs.Domain.Enums;

namespace CollaborativeDocs.Domain.Entities;

public class DocumentCollaborator
{
    public Guid DocumentId { get; private set; }
    public Guid UserId { get; private set; }
    public PermissionRole Permission { get; private set; }
    public DateTime JoinedAt { get; private set; } = DateTime.UtcNow;

    // Navigation properties
    public Document? Document { get; private set; }
    public User? User { get; private set; }

    private DocumentCollaborator() { }

    public DocumentCollaborator(Guid documentId, Guid userId, PermissionRole permission)
    {
        DocumentId = documentId;
        UserId = userId;
        Permission = permission;
        JoinedAt = DateTime.UtcNow;
    }

    public void UpdatePermission(PermissionRole newPermission)
    {
        Permission = newPermission;
    }
}
