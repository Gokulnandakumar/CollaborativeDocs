# ADR-008: SQL Server Indexing & Schema Optimization Strategy

## Status
Accepted

## Context
As document counts grow to millions of rows, naive unindexed foreign keys and sorting queries (e.g. "Get my latest updated documents") will cause costly table scans, lock escalations, and database CPU spikes.

## Decision
We design tailored B-Tree composite indexes based on access patterns:
1. `Users(Email)`: Unique index for $O(\log N)$ login and lookup by email.
2. `Documents(OwnerId, UpdatedAt DESC)`: Composite index covering the most frequent dashboard query (list documents owned by user, sorted by recent activity).
3. `DocumentCollaborators(UserId)`: Non-clustered index enabling rapid retrieval of all documents shared with a specific user.
4. `DocumentVersions(DocumentId, VersionNumber DESC)`: Composite index for instant retrieval of document revision history in reverse chronological order.
5. `RefreshTokens(Token)`: Unique index for instant token rotation validation.

## Alternatives Considered
- **Default Primary Key Clustered Indexes only**: Results in full table scans on queries filtering by `OwnerId`, `UserId`, or `Email`.

## Consequences & Trade-offs
- **Positive**: Sub-5ms database query response times for all primary dashboard and collaboration access checks.
- **Negative**: Minor write IOPS overhead on document insert/update to maintain secondary B-Trees (acceptable trade-off given 90:10 read-to-write ratio on metadata).

## Interview Talking Points (SDE-2)
- **Question**: *"Why create a composite index on `(OwnerId, UpdatedAt DESC)` instead of two single-column indexes?"*
- **Answer**: *"A composite index matches both the equality filter (`WHERE OwnerId = @userId`) and the ordering clause (`ORDER BY UpdatedAt DESC`) in a single B-Tree traversal, avoiding an expensive in-memory sort or index intersection step."*
