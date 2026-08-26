using CollaborativeDocs.Domain.Common;
using CollaborativeDocs.Domain.Enums;
using CollaborativeDocs.Domain.Exceptions;

namespace CollaborativeDocs.Domain.Entities;

public class Document : BaseEntity, IAggregateRoot
{
    public string Title { get; private set; } = "Untitled Document";
    public Guid OwnerId { get; private set; }
    public int CurrentVersion { get; private set; } = 1;
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    public DocumentContent Content { get; private set; } = null!;

    private readonly List<DocumentCollaborator> _collaborators = new();
    public IReadOnlyCollection<DocumentCollaborator> Collaborators => _collaborators.AsReadOnly();

    private readonly List<DocumentVersion> _versions = new();
    public IReadOnlyCollection<DocumentVersion> Versions => _versions.AsReadOnly();

    // EF Core constructor
    private Document() { }

    public Document(string title, Guid ownerId, string initialMarkdown = "")
    {
        if (string.IsNullOrWhiteSpace(title))
            title = "Untitled Document";

        Title = title.Trim();
        OwnerId = ownerId;
        CurrentVersion = 1;
        Content = new DocumentContent(Id, initialMarkdown);

        // Add owner as default collaborator with Owner role
        _collaborators.Add(new DocumentCollaborator(Id, ownerId, PermissionRole.Owner));

        // Create initial version 1 snapshot
        _versions.Add(new DocumentVersion(Id, 1, initialMarkdown, ownerId));
    }

    public void Rename(string newTitle, Guid modifierId)
    {
        EnsurePermission(modifierId, PermissionRole.Editor);

        if (string.IsNullOrWhiteSpace(newTitle))
            throw new ArgumentException("Document title cannot be empty.", nameof(newTitle));

        Title = newTitle.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateContent(string markdownText, byte[]? yjsVector, Guid modifierId)
    {
        EnsurePermission(modifierId, PermissionRole.Editor);

        Content.Update(markdownText, yjsVector);
        UpdatedAt = DateTime.UtcNow;
    }

    public DocumentVersion CreateVersionSnapshot(Guid createdBy)
    {
        EnsurePermission(createdBy, PermissionRole.Editor);

        CurrentVersion++;
        var version = new DocumentVersion(Id, CurrentVersion, Content.MarkdownText, createdBy);
        _versions.Add(version);
        UpdatedAt = DateTime.UtcNow;

        return version;
    }

    public void RestoreVersion(int versionNumber, Guid restoredBy)
    {
        EnsurePermission(restoredBy, PermissionRole.Owner);

        var targetVersion = _versions.FirstOrDefault(v => v.VersionNumber == versionNumber);
        if (targetVersion == null)
            throw new DomainException($"Version {versionNumber} does not exist for this document.", 404);

        Content.Update(targetVersion.Content);
        CurrentVersion++;

        // Record the restore as a new version checkpoint to preserve immutable audit trail
        _versions.Add(new DocumentVersion(Id, CurrentVersion, targetVersion.Content, restoredBy));
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddOrUpdateCollaborator(Guid userId, PermissionRole role, Guid modifierId)
    {
        EnsurePermission(modifierId, PermissionRole.Owner);

        if (userId == OwnerId && role != PermissionRole.Owner)
            throw new DomainException("Cannot demote document owner.", 400);

        var existing = _collaborators.FirstOrDefault(c => c.UserId == userId);
        if (existing != null)
        {
            existing.UpdatePermission(role);
        }
        else
        {
            _collaborators.Add(new DocumentCollaborator(Id, userId, role));
        }

        UpdatedAt = DateTime.UtcNow;
    }

    public void RemoveCollaborator(Guid userId, Guid modifierId)
    {
        EnsurePermission(modifierId, PermissionRole.Owner);

        if (userId == OwnerId)
            throw new DomainException("Cannot remove document owner from collaborators.", 400);

        var collaborator = _collaborators.FirstOrDefault(c => c.UserId == userId);
        if (collaborator != null)
        {
            _collaborators.Remove(collaborator);
            UpdatedAt = DateTime.UtcNow;
        }
    }

    public bool HasPermission(Guid userId, PermissionRole minimumRole)
    {
        if (userId == OwnerId) return true;

        var collab = _collaborators.FirstOrDefault(c => c.UserId == userId);
        if (collab == null) return false;

        return collab.Permission >= minimumRole;
    }

    private void EnsurePermission(Guid userId, PermissionRole minimumRole)
    {
        if (!HasPermission(userId, minimumRole))
        {
            throw new UnauthorizedDocumentAccessException(Id, userId);
        }
    }
}
