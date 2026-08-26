# ADR-002: Clean Architecture & Dependency Inversion

## Status
Accepted

## Context
In business applications, domain logic frequently gets polluted with database access code, framework-specific attributes (e.g. EF Core, ASP.NET Core attributes), or external messaging protocols. This leads to untestable domain models and tight coupling to specific infrastructure.

## Decision
We enforce **Clean Architecture (Hexagonal / Onion Architecture)** with the following strict dependency rule:
`Domain` ← `Application` ← `Presentation (API)` / `Infrastructure`.
- **Domain**: Pure C# entities, value objects, domain events, and interfaces. Zero dependencies on EF Core, ASP.NET Core, Redis, or SignalR.
- **Application**: CQRS commands, queries, MediatR handlers, validators, and port interfaces.
- **Infrastructure**: Implementations of repositories, Redis caching, SignalR hubs, and EF Core `DbContext`.
- **Presentation (Api)**: Thin ASP.NET Core Controllers and SignalR endpoints routing requests directly to MediatR.

## Alternatives Considered
- **Standard 3-Tier Layered Architecture (UI -> BLL -> DAL)**: Inverts dependencies such that business logic depends on data access layer, making mock testing difficult.

## Consequences & Trade-offs
- **Positive**: 100% testable domain logic via unit tests without spinning up databases; infrastructure (like switching Redis or SQL Server) can be swapped without touching core domain rules.
- **Negative**: Requires mapping layers (DTOs to Domain Entities) and additional interface definitions.

## Interview Talking Points (SDE-2)
- **Question**: *"How do you enforce dependency inversion in Clean Architecture?"*
- **Answer**: *"High-level policy modules (Domain/Application) do not import low-level infrastructure modules. Instead, Application defines interfaces (e.g., `IDocumentRepository`, `ICacheService`), and Infrastructure implements them. Inversion of Control (IoC) container binds them at runtime."*
