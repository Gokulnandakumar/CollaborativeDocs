# ADR-010: Two-Tier Concurrency Model (Optimistic RowVersion + CRDT Y.js)

## Status
Accepted

## Context
A collaborative document platform encounters two fundamentally distinct concurrency patterns:
1. **Low-frequency structural mutations** (renaming a document, updating ownership, deleting a document).
2. **High-frequency character-level edits** (multiple users typing simultaneously in the same paragraph).
Treating both with the same concurrency mechanism causes massive inefficiencies (e.g. database locks during keystrokes or silent overwrites during renames).

## Decision
We implement a **Two-Tier Concurrency Architecture**:
1. **Tier 1: Document Metadata & REST Mutation Concurrency (Optimistic Locking)**:
   - Handled via SQL Server `RowVersion` (8-byte binary token) mapped in EF Core.
   - On REST updates (e.g. `RenameDocumentCommand`), EF Core includes `WHERE RowVersion = @originalRowVersion`. If a conflict occurs, a 409 Conflict ProblemDetails response is returned.
2. **Tier 2: Real-Time Keystroke Concurrency (In-Memory CRDT with Y.js)**:
   - Handled via Y.js state vectors over SignalR.
   - Keystrokes are completely non-blocking, commutative, and conflict-free in memory.
   - Snapshots of converged Markdown text are periodically flushed to the database asynchronously without impeding live typing.

## Alternatives Considered
- **Pessimistic Database Row Locking (`SELECT ... WITH (UPDLOCK)`)**: Serializes all operations at the database level, creating severe bottlenecks and deadlocks when multiple users edit.
- **Last-Write-Wins (LWW) Everywhere**: Causes silent data loss whenever two users save or rename concurrently.

## Consequences & Trade-offs
- **Positive**: Blazing fast, non-blocking real-time typing experience while maintaining strict ACID guarantees for metadata and permissions.
- **Negative**: Requires separate handling for REST-level metadata conflicts and WebSocket-level editor synchronization.

## Interview Talking Points (SDE-2)
- **Question**: *"How do you handle concurrent edits without deadlocking the database or losing updates?"*
- **Answer**: *"We decouple metadata concurrency from keystroke concurrency. Metadata mutations use Optimistic Concurrency with SQL Server RowVersion to detect and reject lost updates. Real-time text edits bypass database locking entirely by using client-side CRDTs (Y.js) over SignalR, which converge deterministically in memory and are persisted to the database via debounced snapshots."*
