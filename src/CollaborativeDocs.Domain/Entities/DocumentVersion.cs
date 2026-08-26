using CollaborativeDocs.Domain.Common;

namespace CollaborativeDocs.Domain.Entities;

public class DocumentVersion : BaseEntity
{
    public Guid DocumentId { get; private set; }
    public int VersionNumber { get; private set; }
    public string Content { get; private set; } = string.Empty;
    public Guid CreatedBy { get; private set; }

    // Navigation properties
    public Document? Document { get; private set; }
    public User? Creator { get; private set; }

    private DocumentVersion() { }

    public DocumentVersion(Guid documentId, int versionNumber, string content, Guid createdBy)
    {
        if (versionNumber <= 0)
            throw new ArgumentOutOfRangeException(nameof(versionNumber), "Version number must be positive.");

        DocumentId = documentId;
        VersionNumber = versionNumber;
        Content = content ?? string.Empty;
        CreatedBy = createdBy;
        CreatedAt = DateTime.UtcNow;
    }
}
