# High-Level Design (HLD): Real-Time Collaborative Markdown Platform

## 1. Executive Summary & Problem Context
The Real-Time Collaborative Markdown Platform is an enterprise-ready, low-latency collaborative document editing system (akin to Google Docs / Notion). It allows distributed users to concurrently edit Markdown documents, observe live presence and cursors, manage permissions (Owner, Editor, Viewer), access auto-saved revision history, and restore prior states without loss of data integrity or system degradation under high concurrency.

---

## 2. System Requirements

### 2.1 Functional Requirements (FR)
1. **User Identity & Access Management**: Secure registration, login, JWT token issuance, refresh token rotation, and BCrypt/Argon2 password hashing.
2. **Document Management**: Create, view, rename, delete, and list documents with pagination and sorting.
3. **Role-Based Sharing**: Document owners can grant `Owner`, `Editor`, or `Viewer` permissions to other registered users by email/userId.
4. **Real-Time Collaboration**: Multiple concurrent users can simultaneously edit the same document with conflict-free convergence (CRDT/Y.js) via WebSockets (SignalR).
5. **Presence & Awareness**: Real-time tracking of active document viewers/editors, cursor positions, and selection ranges.
6. **Version History & Restore**: Periodic snapshots and debounced version checkpointing allowing users to browse, inspect, diff, and restore past versions.
7. **Markdown Rendering**: Real-time, sanitized client-side Markdown preview with syntax highlighting.

### 2.2 Non-Functional Requirements (NFR)
1. **Low Latency**: End-to-end keystroke propagation latency < 50ms (p95) over WebSocket connections.
2. **Eventual Consistency & Convergence**: All collaborative clients converge to the exact same document state regardless of network reordering or intermittent disconnects.
3. **High Availability & Fault Tolerance**: 99.95% uptime. Graceful reconnection handling and offline edit catch-up.
4. **Horizontal Scalability**: Stateless API pods horizontally scalable behind a load balancer with a Redis backplane for distributed SignalR messaging.
5. **Security & Data Protection**: Zero-trust authorization checks on both REST APIs and SignalR Hub invocations; strict XSS sanitization (DOMPurify); SQL injection prevention via EF Core parameterized queries.
6. **Observability**: Distributed tracing, structured logging (Serilog with CorrelationId), and OpenTelemetry metrics (request rates, p95/p99 latency, active WebSocket connections, cache hit ratios).

---

## 3. Capacity Assumptions & Sizing Estimation

| Metric | Baseline | Peak (Target Scale) |
| :--- | :--- | :--- |
| **Total Registered Users** | 100,000 | 1,000,000 |
| **Daily Active Users (DAU)** | 10,000 | 100,000 |
| **Peak Concurrent Users (PCU)** | 1,000 | 10,000 |
| **Active Concurrent Collaborative Rooms** | 200 rooms | 2,000 rooms |
| **Avg Collaborators per Active Doc** | 5 users | 5 - 10 users |
| **Real-time Edits Frequency** | 2 updates/sec/user | 20 updates/sec/room |
| **Average Document Size** | 20 KB (raw text) | 100 KB |
| **SignalR Message Throughput** | ~2,000 msg/sec | ~40,000 msg/sec |
| **Redis Memory (Presence + Cache)** | ~500 MB | ~4 GB |
| **SQL Server Storage Growth** | ~2 GB / month | ~25 GB / month |

---

## 4. High-Level Architecture Diagram

```mermaid
flowchart TB
    subgraph Clients["Frontend Clients (Angular + Monaco / CodeMirror + Y.js)"]
        ClientA["Browser Client A<br/>(Editor)"]
        ClientB["Browser Client B<br/>(Editor)"]
        ClientC["Browser Client C<br/>(Viewer)"]
    end

    LB["Ingress / Load Balancer (HAProxy / NGINX / Cloud LB)"]

    subgraph K8s["Kubernetes Cluster (Stateless API Tier)"]
        Pod1["ASP.NET Core API Pod 1<br/>(SignalR + CQRS + MediatR)"]
        Pod2["ASP.NET Core API Pod 2<br/>(SignalR + CQRS + MediatR)"]
        Pod3["ASP.NET Core API Pod N<br/>(SignalR + CQRS + MediatR)"]
    end

    subgraph DistributedState["Distributed Coordination & Caching (Redis 7.x Cluster)"]
        RedisPubSub["Redis Backplane (Pub/Sub for SignalR)"]
        RedisPresence["Redis Hashes / Sets (Presence Tracking)"]
        RedisCache["Redis Cache-Aside (Doc Metadata, Perms)"]
    end

    subgraph RelationalDB["Relational Persistence Tier (SQL Server 2022)"]
        SQL["SQL Server Primary<br/>(Users, Documents, Collaborators, Versions, AuditLogs)"]
    end

    subgraph ObservabilityStack["Observability & Diagnostics"]
        OTel["OpenTelemetry Collector"]
        PromGraf["Prometheus & Grafana / Jaeger"]
    end

    ClientA -->|WSS / HTTPS| LB
    ClientB -->|WSS / HTTPS| LB
    ClientC -->|WSS / HTTPS| LB

    LB --> Pod1
    LB --> Pod2
    LB --> Pod3

    Pod1 <-->|Pub/Sub Sync| RedisPubSub
    Pod2 <-->|Pub/Sub Sync| RedisPubSub
    Pod3 <-->|Pub/Sub Sync| RedisPubSub

    Pod1 -->|Ephemeral State| RedisPresence
    Pod2 -->|Ephemeral State| RedisPresence
    Pod3 -->|Ephemeral State| RedisPresence

    Pod1 -->|Cache Reads/Writes| RedisCache
    Pod2 -->|Cache Reads/Writes| RedisCache

    Pod1 -->|EF Core (Optimistic Locking)| SQL
    Pod2 -->|EF Core (Optimistic Locking)| SQL
    Pod3 -->|EF Core (Optimistic Locking)| SQL

    Pod1 -.->|Metrics & Traces| OTel
    Pod2 -.->|Metrics & Traces| OTel
    OTel --> PromGraf
```

---

## 5. Modular Monolith Bounded Contexts

To avoid microservice operational overhead while guaranteeing high maintainability, the system is designed as a **Modular Monolith**. Each bounded module has strictly defined interfaces, contracts, and encapsulation boundaries.

```mermaid
graph LR
    subgraph ModularMonolith["CollaborativeDocs Modular Monolith"]
        AuthModule["1. Auth Module<br/>(Identity, Tokens, Passwords)"]
        DocModule["2. Document Module<br/>(CRUD, Aggregates, Optimistic Locks)"]
        SharingModule["3. Sharing Module<br/>(ACL, Roles, Collaborators)"]
        CollabModule["4. Collaboration Module<br/>(SignalR Hub, CRDT Sync, Presence)"]
        VersionModule["5. Versioning Module<br/>(Snapshots, Diffs, Rollbacks)"]
    end

    AuthModule -->|User Ref| DocModule
    SharingModule -->|Access Check| DocModule
    SharingModule -->|Access Check| CollabModule
    CollabModule -->|Periodic Snapshot| DocModule
    DocModule -->|New Version Event| VersionModule
```

### Microservice Extraction Blueprint
If traffic scaling requires independent deployment:
- **Collaboration Module** can be carved out into a standalone WebSocket Gateway microservice communicating with the Document Service via gRPC / Kafka.
- **Auth Module** can be migrated to an OAuth2/OIDC identity provider (e.g. Duende IdentityServer, Keycloak).
- **Document & Versioning Module** can remain core REST APIs with separate read replicas.

---

## 6. End-to-End Data Flows

### 6.1 Authentication Flow
```mermaid
sequenceDiagram
    autonumber
    actor User
    participant Angular as Angular Client
    participant Api as AuthController / MediatR
    participant DB as SQL Server
    participant Redis as Redis Cache

    User->>Angular: Enter Email & Password
    Angular->>Api: POST /api/auth/login
    Api->>DB: Query User by Email
    DB-->>Api: User Entity (PasswordHash, Salt)
    Api->>Api: Verify Password Hash (BCrypt/Argon2)
    Api->>DB: Persist new Refresh Token
    Api-->>Angular: 200 OK (JWT Access Token [15m], Refresh Token [7d])
    Angular->>Angular: Store Tokens in Memory / Secure HttpOnly Cookie
```

### 6.2 Real-Time Collaboration & CRDT (Y.js) Lifecycle
```mermaid
sequenceDiagram
    autonumber
    actor UserA as Alice (Pod 1)
    actor UserB as Bob (Pod 2)
    participant SignalR as SignalR CollaborationHub
    participant Redis as Redis Backplane & Presence
    participant SQL as SQL Server

    UserA->>SignalR: Connect (WSS + JWT)
    SignalR->>SignalR: Authenticate & Authorize Access
    SignalR->>Redis: SADD document:{id}:presence Alice
    SignalR->>SignalR: JoinGroup("Document:{id}")
    SignalR-->>UserA: Emit DocumentSyncState (Full Y.js State Vector)

    Note over UserA: Alice types "Hello World"
    UserA->>SignalR: SendUpdate(docId, YjsUpdateDelta)
    SignalR->>Redis: PUBLISH SignalR_Channel (UpdateDelta)
    Redis-->>SignalR: Propagate to Pod 2
    SignalR-->>UserB: Broadcast "ReceiveUpdate(docId, YjsUpdateDelta)"
    Note over UserB: Bob's Y.Doc applies delta automatically converging text

    Note over SignalR,SQL: Debounced background save (e.g., 3s idle)
    SignalR->>SQL: SaveDocumentContent(docId, content, RowVersion)
```

---

## 7. Two-Tier Concurrency Model

### Tier 1: Real-Time In-Memory CRDT (Y.js)
- **Problem**: Concurrent keystrokes in real time cannot block on database locks without inducing unusable latency (>500ms) and race conditions.
- **Solution**: Y.js utilizes State-based Conflict-Free Replicated Data Types. Operations are commutative, associative, and idempotent. Edits can arrive in any order or during offline disconnections and will deterministically converge across all peers without a centralized lock.

### Tier 2: Relational Database Optimistic Concurrency (`RowVersion`)
- **Problem**: Document metadata (Title, Ownership, Version number, Shared permissions) modified via REST API must prevent **Lost Updates**.
- **Solution**: SQL Server `RowVersion` (8-byte binary timestamp). EF Core includes `WHERE RowVersion = @originalRowVersion` on `UPDATE` statements. If a collision occurs, EF Core throws `DbUpdateConcurrencyException`, triggering a 409 Conflict with an RFC 7807 ProblemDetails payload, prompting client-side reload/resolution.

---

## 8. Caching Strategy & Redis Topology

| Cache Tier | Key Pattern | TTL | Invalidation Strategy |
| :--- | :--- | :--- | :--- |
| **Presence** | `doc:{id}:presence` (Hash) | 60s (heartbeat sliding) | `OnDisconnectedAsync` / TTL expiration |
| **Doc Metadata** | `doc:{id}:meta` (JSON) | 10 minutes | Invalidate on `Rename`, `Delete`, `Save` |
| **Doc Permissions** | `doc:{id}:perms:{userId}` | 5 minutes | Invalidate on `ShareDocumentCommand`, `RemoveCollaborator` |
| **User Profile** | `user:{id}:profile` | 30 minutes | Invalidate on profile update |

### Cache-Aside Flow with Stampede Protection
```mermaid
flowchart TD
    Req["Read Request: GetDocumentByIdQuery"] --> CheckCache{"Redis Cache Hit?"}
    CheckCache -- Yes --> ReturnCache["Return Cached DTO (< 2ms)"]
    CheckCache -- No --> AcquireLock{"Distributed Lock Acquired?"}
    AcquireLock -- Yes --> QuerySQL["Query SQL Server with AsNoTracking()"]
    QuerySQL --> PopulateRedis["Populate Redis with TTL"]
    PopulateRedis --> ReturnDB["Return Fresh DTO"]
    AcquireLock -- No --> WaitRetry["Wait 50ms & Retry Cache"]
```

---

## 9. Failure Scenarios & Resilience

1. **Redis Node Outage**:
   - Sentinel/Cluster failover promotes replica in <3 seconds.
   - SignalR temporarily falls back to local hub routing until Redis reconnects; clients continue editing locally via Y.js and resync upon reconnection.
2. **Database Transient Failure**:
   - EF Core execution strategy (`EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: 5s)`).
   - MediatR commands retry idempotent writes.
3. **Client Network Disconnection**:
   - Angular client detects socket drop, switches to offline buffer mode in Y.js.
   - Upon reconnection, Y.js computes state vector diff (`Y.encodeStateVector`) and transmits only missing binary deltas to the server.

---

## 10. Observability & Telemetry

- **Structured Logging**: Serilog with JSON formatting, logging `TraceId`, `SpanId`, `UserId`, `DocumentId`, and `ExecutionDurationMs`.
- **Metrics (OpenTelemetry + Prometheus)**:
  - `collaborative_docs_active_connections` (Gauge)
  - `collaborative_docs_document_updates_total` (Counter)
  - `collaborative_docs_command_duration_seconds` (Histogram with p50, p95, p99 buckets)
  - `collaborative_docs_cache_hits_total` & `collaborative_docs_cache_misses_total`
- **Health Checks**: `/health/live` (liveness probe) and `/health/ready` (readiness probe validating SQL Server and Redis connectivity).
