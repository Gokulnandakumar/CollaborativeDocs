namespace CollaborativeDocs.Contracts.Documents;

public record CreateDocumentRequest(
    string Title,
    string? InitialContent
);

public record RenameDocumentRequest(
    string Title,
    string RowVersionBase64
);

public record SaveDocumentRequest(
    string MarkdownText,
    string RowVersionBase64
);

public record ShareDocumentRequest(
    string UserEmail,
    int Permission // 0 = Viewer, 1 = Editor, 2 = Owner
);

public record DocumentDto(
    Guid Id,
    string Title,
    Guid OwnerId,
    int CurrentVersion,
    string MarkdownText,
    string RowVersionBase64,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    int UserPermission,
    IReadOnlyList<CollaboratorDto> Collaborators
);

public record DocumentSummaryDto(
    Guid Id,
    string Title,
    Guid OwnerId,
    int CurrentVersion,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    int UserPermission
);

public record CollaboratorDto(
    Guid UserId,
    string Email,
    string DisplayName,
    int Permission,
    DateTime JoinedAt
);

public record DocumentVersionDto(
    Guid Id,
    Guid DocumentId,
    int VersionNumber,
    string Content,
    Guid CreatedBy,
    DateTime CreatedAt
);

public record CursorPositionDto(
    Guid UserId,
    string DisplayName,
    int LineNumber,
    int ColumnNumber,
    string Color
);
