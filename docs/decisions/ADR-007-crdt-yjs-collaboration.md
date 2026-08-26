# ADR-007: Conflict-Free Replicated Data Types (CRDT) with Y.js

## Status
Accepted

## Context
Building a real-time collaborative text editor requires reconciling simultaneous, asynchronous keystrokes from multiple distributed clients without overwriting characters or creating corrupt document states.

## Decision
We select **CRDT (Conflict-Free Replicated Data Types)** utilizing the **Y.js** framework instead of writing a manual Operational Transformation (OT) engine or naive diff algorithm.
- Y.js models text as an indexed, unique item linked structure where every insertion/deletion has a deterministic Lamport timestamp and client ID.
- Updates are commutative, associative, and idempotent. Edits can arrive in any order and will deterministically converge across all peers.
- The server acts as a relay and state cache for binary CRDT updates, minimizing server CPU consumption.

## Alternatives Considered
- **Operational Transformation (OT) (e.g. Google Docs algorithm)**:
  - *Cons*: Requires a single authoritative central server to linearly order every operation, perform complex matrix transformations on inflight operations, and handle rigid operational logs. Extremely error-prone to implement correctly from scratch.
- **Naive String Locking / Last-Write-Wins (LWW)**:
  - *Cons*: Completely destroys concurrent edits by clobbering text from slower network connections.

## Consequences & Trade-offs
- **Positive**: Proven math-backed convergence guarantees, offline editing support, automatic reconnection sync, compact binary diff protocol.
- **Negative**: Memory overhead for CRDT metadata (tombstones for deleted characters). Mitigated by periodic document snapshot compaction.

## Interview Talking Points (SDE-2)
- **Question**: *"Why choose CRDTs over Operational Transformation (OT) for collaborative editing?"*
- **Answer**: *"OT requires an authoritative central server to transform operations against an active history buffer, creating a single point of serialization and severe complexity during network partitions. CRDTs are mathematically designed to be commutative and associative; clients can apply updates in arbitrary order or offline and always converge deterministically without complex server transformation matrices."*
