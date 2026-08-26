# ADR-005: Redis for Distributed Cache-Aside and Real-Time Presence

## Status
Accepted

## Context
High-traffic document operations (fetching document metadata, validating user permissions on every WebSocket connection, and tracking live collaborators) would overwhelm SQL Server if queried on every event. Furthermore, live presence (who is currently viewing document X) is ephemeral state that does not need persistent relational disk storage.

## Decision
We utilize **Redis** for two core capabilities:
1. **Cache-Aside Pattern**:
   - Cache document metadata and user permission sets with sensible TTLs (e.g. 5-10 minutes).
   - Invalidate cache proactively upon write operations (`RenameDocumentCommand`, `ShareDocumentCommand`, `DeleteDocumentCommand`).
2. **Ephemeral Presence Storage**:
   - Track active users inside a document room using Redis Sets (`document:{id}:presence`).
   - Use sliding expiration / heartbeats so dropped connections automatically expire if an ungraceful disconnect occurs.

## Alternatives Considered
- **In-Memory Caching (`IMemoryCache`)**: Non-distributed; invalidation across multi-pod Kubernetes clusters requires complex distributed cache bus.
- **SQL Server for Presence Tracking**: High write IOPS for ephemeral connection/disconnection heartbeats causes table lock contention on primary database.

## Consequences & Trade-offs
- **Positive**: Sub-millisecond reads (< 2ms), offloads 80%+ of read traffic from SQL Server, handles thousands of presence updates effortlessly.
- **Negative**: Adds Redis infrastructure dependency; requires proactive cache invalidation logic.

## Interview Talking Points (SDE-2)
- **Question**: *"How do you prevent cache stampede (thundering herd) when a popular document's cache expires?"*
- **Answer**: *"We employ Cache-Aside with distributed locking (or probabilistic early expiration) so only the first request queries the SQL database to re-populate Redis while concurrent requests wait briefly and read from the freshly updated cache."*
