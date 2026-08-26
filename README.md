# CollaborativeDocs - Real-Time Collaborative Markdown Platform

> Production-Grade Modular Monolith with ASP.NET Core 8+, Angular 18+, SignalR, Redis, SQL Server, CRDT (Y.js), MediatR CQRS, Clean Architecture, Docker, and Kubernetes.

---

## Architecture Overview

CollaborativeDocs is structured as a **Modular Monolith** adhering to strict **Clean Architecture** principles.

```
┌────────────────────────────────────────────────────────┐
│               Angular 18+ Client UI                    │
│   (Monaco/CodeMirror + Y.js CRDT + Signals + RxJS)     │
└──────────────────────────┬─────────────────────────────┘
                           │ HTTPS (REST) / WSS (SignalR)
┌──────────────────────────▼─────────────────────────────┐
│             ASP.NET Core 8 Web API Tier                │
│  (Modular Monolith: Auth, Docs, Collab, Versions, ACL) │
├────────────────────────────────────────────────────────┤
│                 MediatR CQRS Pipeline                  │
│  (Logging -> Performance -> Validation -> Transaction) │
├──────────────────────────┬─────────────────────────────┤
│   Redis 7 (Distributed)  │  SQL Server 2022 (Primary)  │
│  • SignalR Backplane     │  • Users & RefreshTokens    │
│  • Cache-Aside Layer     │  • Documents & Contents     │
│  • Live Room Presence    │  • Permissions & Versions   │
└──────────────────────────┴─────────────────────────────┘
```

---

## Project Structure

```
CollaborativeDocs/
├── docs/
│   ├── architecture/
│   │   ├── HLD.md                  # Comprehensive High-Level Design
│   │   └── LLD.md                  # Comprehensive Low-Level Design & Schemas
│   └── decisions/
│       ├── ADR-001-modular-monolith.md
│       ├── ADR-002-clean-architecture.md
│       ├── ADR-003-cqrs-mediatr.md
│       ├── ADR-004-ef-core-sql-server.md
│       ├── ADR-005-redis-caching-presence.md
│       ├── ADR-006-signalr-redis-backplane.md
│       ├── ADR-007-crdt-yjs-collaboration.md
│       ├── ADR-008-sql-server-indexing-strategy.md
│       ├── ADR-009-kubernetes-stateless-pods.md
│       └── ADR-010-two-tier-concurrency.md
├── src/
│   ├── CollaborativeDocs.Api/            # REST Controllers, SignalR Hubs, Program.cs
│   ├── CollaborativeDocs.Application/    # CQRS Features, Behaviors, Interfaces
│   ├── CollaborativeDocs.Domain/         # Entities, Value Objects, Aggregates, Events
│   ├── CollaborativeDocs.Infrastructure/ # EF Core, Redis, Repositories, Auth
│   └── CollaborativeDocs.Contracts/      # Shared Request/Response DTOs
├── tests/
│   ├── CollaborativeDocs.UnitTests/         # Domain & CQRS Handler Unit Tests
│   ├── CollaborativeDocs.IntegrationTests/  # WebApplicationFactory + DB Tests
│   └── CollaborativeDocs.ArchitectureTests/ # NetArchTest Clean Architecture Enforcers
├── frontend/
│   └── collaborative-docs-ui/            # Angular 18+ SPA
└── infrastructure/
    ├── docker/                           # Dockerfiles & docker-compose.yml
    └── kubernetes/                       # Deployments, Services, ConfigMaps, HPA
```

---

## Key Highlights & Architectural Strengths

1. **Two-Tier Concurrency**:
   - **Tier 1 (Metadata)**: Optimistic locking with SQL Server `RowVersion` via EF Core prevents lost updates during renames/shares.
   - **Tier 2 (Real-Time Text)**: Conflict-Free Replicated Data Types (CRDT via Y.js) over SignalR allows simultaneous, low-latency, conflict-free typing.
2. **Stateless API Scaling**:
   - WebSocket sessions communicate across multiple API pods seamlessly using a **Redis Pub/Sub Backplane**.
3. **Enterprise CQRS Pipeline**:
   - MediatR pipeline behaviors execute structured logging, performance timing, FluentValidation, and transactional scopes automatically.
4. **Resilient Caching & Presence**:
   - Redis cache-aside with sliding expiration for metadata and permission checks; ephemeral Redis sets for real-time room presence.
5. **Production Observability**:
   - Structured JSON logging with Serilog, OpenTelemetry distributed tracing, Prometheus metrics, and Kubernetes health probes (`/health/live`, `/health/ready`).

---

## Documentation Links
- [High-Level Design (HLD)](./docs/architecture/HLD.md)
- [Low-Level Design (LLD)](./docs/architecture/LLD.md)
- [Architecture Decision Records (ADRs)](./docs/decisions/)
