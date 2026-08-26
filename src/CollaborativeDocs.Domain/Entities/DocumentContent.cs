namespace CollaborativeDocs.Domain.Entities;

public class DocumentContent
{
    public Guid DocumentId { get; private set; }
    public string MarkdownText { get; private set; } = string.Empty;
    public byte[]? YjsStateVector { get; private set; }
    public DateTime LastModifiedAt { get; private set; } = DateTime.UtcNow;

    // EF Core navigation
    public Document? Document { get; private set; }

    private DocumentContent() { }

    public DocumentContent(Guid documentId, string markdownText = "", byte[]? yjsStateVector = null)
    {
        DocumentId = documentId;
        MarkdownText = markdownText;
        YjsStateVector = yjsStateVector;
        LastModifiedAt = DateTime.UtcNow;
    }

    public void Update(string markdownText, byte[]? yjsStateVector = null)
    {
        MarkdownText = markdownText ?? string.Empty;
        if (yjsStateVector != null)
        {
            YjsStateVector = yjsStateVector;
        }
        LastModifiedAt = DateTime.UtcNow;
    }
}
