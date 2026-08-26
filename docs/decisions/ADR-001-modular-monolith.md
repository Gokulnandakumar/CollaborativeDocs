# ADR-001: Modular Monolith Architecture

## Status
Accepted

## Context
We are designing an enterprise-grade Real-Time Collaborative Markdown platform. A common architectural decision is choosing between Microservices and a Monolith. While microservices offer independent deployments, they introduce significant network latency, distributed transaction complexity (Saga / 2PC), eventual consistency headaches across databases, operational overhead (service meshes, distributed tracing across 10+ repos), and high operational cost for early-to-mid-stage platforms.

## Decision
We adopt a **Modular Monolith** architecture. The codebase is organized as a single deployable unit divided into strict, loosely coupled modules (`Auth`, `Documents`, `Collaboration`, `Sharing`, `VersionHistory`). Each module encapsulates its internal domain logic, data models, and communicates via clear contracts or in-memory MediatR messages.

## Alternatives Considered
1. **Microservices Architecture**:
   - *Pros*: Independent deployment, isolated databases.
   - *Cons*: High latency for intra-service communication, complex distributed sagas for document permissions, distributed tracing and deployment overhead.
2. **Traditional Layered Monolith (Spaghetti Monolith)**:
   - *Pros*: Simple initial setup.
   - *Cons*: High coupling between entities, circular dependencies, impossible to extract later.

## Consequences & Trade-offs
- **Positive**: Single CI/CD pipeline, zero network latency between internal modules, in-memory transactions when needed, simplified debugging and local Docker workflow.
- **Negative**: Monolithic deployments require redeploying the whole binary if one module changes.
- **Mitigation / Evolution**: Strict Clean Architecture and boundary separation allow extracting the high-throughput `Collaboration` WebSocket module into a standalone microservice in the future if required.

## Interview Talking Points (SDE-2)
- **Question**: *"Why choose a Modular Monolith instead of Microservices for a real-time collaborative system?"*
- **Answer**: *"Microservices introduce network serialization costs, distributed transaction complexity, and operational overhead. For our scale (~10,000 concurrent users), a Modular Monolith provides in-process speed, strict boundary isolation, and simplified deployment while preserving a clean migration path to microservices if specific modules (like WebSocket gateways) demand independent scaling."*
