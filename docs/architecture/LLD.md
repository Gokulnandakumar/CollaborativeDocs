# Low-Level Design (LLD): Real-Time Collaborative Markdown Platform

## 1. Domain-Driven Design (DDD) & Aggregate Boundaries

```mermaid
classDiagram
    class User {
        +Guid Id
        +string Email
        +string PasswordHash
        +string DisplayName
        +DateTime CreatedAt
        +DateTime UpdatedAt
        +IReadOnlyCollection~RefreshToken~ RefreshTokens
        +bool VerifyPassword(string password)
        +void AddRefreshToken(string token, DateTime expiry)
    }

    class Document {
        <<Aggregate Root>>
        +Guid Id
        +string Title
        +Guid OwnerId
        +int CurrentVersion
        +DateTime CreatedAt
        +DateTime UpdatedAt
        +byte[] RowVersion
        +DocumentContent Content
        +IReadOnlyCollection~DocumentCollaborator~ Collaborators
        +IReadOnlyCollection~DocumentVersion~ Versions
        +void Rename(string newTitle, Guid modifierId)
        +void UpdateContent(string newContent, Guid modifierId)
        +void AddCollaborator(Guid userId, PermissionRole role, Guid grantedBy)
        +void RemoveCollaborator(Guid userId, Guid removedBy)
        +DocumentVersion CreateVersionSnapshot(Guid createdBy)
        +void RestoreVersion(int versionNumber, Guid restoredBy)
    }

    class DocumentContent {
        <<Entity>>
        +Guid DocumentId
        +string MarkdownText
        +byte[]? YjsStateVector
        +DateTime LastModifiedAt
        +void Update(string markdown, byte[]? yjsVector)
    }

    class DocumentCollaborator {
        <<Entity>>
        +Guid DocumentId
        +Guid UserId
        +PermissionRole Permission
        +DateTime JoinedAt
        +void ChangeRole(PermissionRole newRole)
    }

    class DocumentVersion {
        <<Entity>>
        +Guid Id
        +Guid DocumentId
        +int VersionNumber
        +string Content
        +Guid CreatedBy
        +DateTime CreatedAt
    }

    class RefreshToken {
        <<Entity>>
        +Guid Id
        +Guid UserId
        +string Token
        +DateTime ExpiresAt
        +DateTime CreatedAt
        +DateTime? RevokedAt
        +bool IsActive
    }

    Document "1" *-- "1" DocumentContent : Contains
    Document "1" *-- "0..*" DocumentCollaborator : Manages
    Document "1" *-- "0..*" DocumentVersion : History
    User "1" *-- "0..*" RefreshToken : Has
```

### Why Document is the Aggregate Root
1. **Consistency Boundary**: A document, its content, active permissions, and version numbers must remain strictly consistent. Modifying content increments version and updates `RowVersion`.
2. **Invariants**:
   - Only the document `Owner` or users with `Editor` permission can modify content.
   - Restoring a version generates a new version increment while preserving immutable history.
   - Deleting a document cascades to all associated content, collaborators, and versions.

---

## 2. CQRS & MediatR Pipeline Architecture

All state mutations travel through Commands; all reads travel through Queries.

```mermaid
flowchart TD
    subgraph ClientReq["HTTP Request / SignalR Message"]
        Req["REST Endpoint: POST /api/documents/{id}/save"]
    end

    subgraph Pipeline["MediatR Pipeline Behaviors"]
        direction TB
        B1["1. LoggingBehavior<TRequest, TResponse><br/>(Logs Request, User, CorrelationId, Timer)"]
        B2["2. PerformanceBehavior<TRequest, TResponse><br/>(Warns if handler execution > 500ms)"]
        B3["3. ValidationBehavior<TRequest, TResponse><br/>(Executes FluentValidation rules)"]
        B4["4. TransactionBehavior<TRequest, TResponse><br/>(Manages EF Core DbContext Transaction Scope)"]
    end

    subgraph Handlers["CQRS Handlers"]
        CmdHandler["SaveDocumentCommandHandler"]
        Repo["IDocumentRepository (EF Core)"]
        EventDispatcher["IDomainEventDispatcher"]
    end

    Req --> B1
    B1 --> B2
    B2 --> B3
    B3 --> B4
    B4 --> CmdHandler
    CmdHandler --> Repo
    CmdHandler --> EventDispatcher
```

### CQRS Command & Query Separation Catalog

| Feature Area | Type | Name | Purpose |
| :--- | :--- | :--- | :--- |
| **Auth** | Command | `RegisterUserCommand` | Creates user entity with hashed password |
| **Auth** | Command | `LoginCommand` | Validates credentials, issues JWT + refresh token |
| **Auth** | Command | `RefreshTokenCommand` | Rotates refresh token, issues new JWT |
| **Documents**| Command | `CreateDocumentCommand` | Initializes new document aggregate with default content |
| **Documents**| Command | `RenameDocumentCommand` | Renames document with optimistic lock check |
| **Documents**| Command | `DeleteDocumentCommand` | Soft/hard deletes document if user is Owner |
| **Documents**| Command | `SaveDocumentCommand` | Saves Markdown snapshot and increments version |
| **Sharing** | Command | `ShareDocumentCommand` | Grants collaborator role to a user |
| **Sharing** | Command | `RemoveCollaboratorCommand` | Revokes collaborator access |
| **Versioning**| Command | `CreateDocumentVersionCommand` | Captures explicit named/numbered revision |
| **Versioning**| Command | `RestoreDocumentVersionCommand` | Restores historical version to active state |
| **Documents**| Query | `GetDocumentByIdQuery` | Fetches document with cache-aside fallback |
| **Documents**| Query | `GetUserDocumentsQuery` | Returns paginated list of owned/shared documents |
| **Versioning**| Query | `GetDocumentVersionsQuery` | Returns list of version metadata (ID, timestamp, user) |
| **Versioning**| Query | `GetDocumentVersionByIdQuery` | Returns full content of a historical revision |
| **Sharing** | Query | `GetCollaboratorsQuery` | Returns list of active collaborators & roles |

---

## 3. Database Schema & Fluent API Entity Configuration

```sql
-- Core Relational Schema
CREATE TABLE Users (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    Email NVARCHAR(256) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(512) NOT NULL,
    DisplayName NVARCHAR(100) NOT NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_Users_Email ON Users(Email);

CREATE TABLE Documents (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    Title NVARCHAR(200) NOT NULL,
    OwnerId UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES Users(Id),
    CurrentVersion INT NOT NULL DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    RowVersion ROWVERSION NOT NULL
);
CREATE INDEX IX_Documents_OwnerId_UpdatedAt ON Documents(OwnerId, UpdatedAt DESC);

CREATE TABLE DocumentContents (
    DocumentId UNIQUEIDENTIFIER PRIMARY KEY FOREIGN KEY REFERENCES Documents(Id) ON DELETE CASCADE,
    MarkdownText NVARCHAR(MAX) NOT NULL,
    YjsStateVector VARBINARY(MAX) NULL,
    LastModifiedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE DocumentCollaborators (
    DocumentId UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES Documents(Id) ON DELETE CASCADE,
    UserId UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES Users(Id),
    Permission INT NOT NULL, -- 0=Viewer, 1=Editor, 2=Owner
    JoinedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    PRIMARY KEY (DocumentId, UserId)
);
CREATE INDEX IX_DocumentCollaborators_UserId ON DocumentCollaborators(UserId);

CREATE TABLE DocumentVersions (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    DocumentId UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES Documents(Id) ON DELETE CASCADE,
    VersionNumber INT NOT NULL,
    Content NVARCHAR(MAX) NOT NULL,
    CreatedBy UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES Users(Id),
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_DocumentVersions_DocId_Version ON DocumentVersions(DocumentId, VersionNumber DESC);

CREATE TABLE RefreshTokens (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    UserId UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES Users(Id) ON DELETE CASCADE,
    Token NVARCHAR(256) NOT NULL UNIQUE,
    ExpiresAt DATETIME2 NOT NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    RevokedAt DATETIME2 NULL
);
CREATE INDEX IX_RefreshTokens_Token ON RefreshTokens(Token);
```

---

## 4. Real-Time Collaboration Hub & CRDT Synchronization

### SignalR `CollaborationHub` Protocol
- **Endpoint**: `/hubs/collaboration`
- **Hub Methods (Client -> Server)**:
  - `JoinDocument(Guid documentId)`: Validates JWT token, verifies permission via Redis/DB, adds connection to SignalR group `Document:{documentId}`, publishes presence, and sends current Y.js document state vector.
  - `LeaveDocument(Guid documentId)`: Removes connection from group, clears presence in Redis, and notifies other room members.
  - `SendYjsUpdate(Guid documentId, byte[] updateDelta)`: Receives incremental binary Y.js update delta, validates editor permission, broadcasts to `Clients.OthersInGroup($"Document:{documentId}")`, and enqueues debounced persistence buffer.
  - `UpdateCursor(Guid documentId, CursorPositionDto cursor)`: Ephemeral broadcast of mouse position/selection to group.

```mermaid
sequenceDiagram
    participant C1 as Client 1 (Alice)
    participant Hub as CollaborationHub (Pod 1)
    participant Redis as Redis Backplane
    participant Hub2 as CollaborationHub (Pod 2)
    participant C2 as Client 2 (Bob)

    C1->>Hub: SendYjsUpdate(docId, binaryDelta)
    Hub->>Redis: Publish to Redis Channel "SignalR.Document:docId"
    Redis->>Hub2: Broadcast delta to Pod 2
    Hub2->>C2: ReceiveYjsUpdate(docId, binaryDelta)
    Note over C2: Y.applyUpdate(ydoc, binaryDelta) -> Monaco Editor updates in real-time
```

---

## 5. Global Error Handling & ProblemDetails RFC 7807

```json
{
  "type": "https://collaborativedocs.com/errors/concurrency-conflict",
  "title": "A concurrency conflict occurred.",
  "status": 409,
  "detail": "The document has been modified by another user since you loaded it. Please refresh and reapply changes.",
  "instance": "/api/documents/8c96bb42-5f6e-44c1-9d2a-4560a2ff912a",
  "extensions": {
    "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01",
    "documentId": "8c96bb42-5f6e-44c1-9d2a-4560a2ff912a"
  }
}
```

Custom domain exceptions mapped in global `CustomExceptionHandler`:
- `ValidationException` -> 400 Bad Request
- `UnauthorizedAccessException` / `ForbiddenException` -> 403 Forbidden
- `NotFoundException` (e.g. `DocumentNotFoundException`) -> 404 Not Found
- `DbUpdateConcurrencyException` / `DocumentConcurrencyException` -> 409 Conflict
- Unhandled `Exception` -> 500 Internal Server Error (without leaking stack traces)
