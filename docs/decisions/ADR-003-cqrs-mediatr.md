# ADR-003: CQRS Pattern with MediatR & Pipeline Behaviors

## Status
Accepted

## Context
Standard CRUD controllers often mix write-side business invariant validation with read-side query formatting. Over time, service classes swell into God Objects (e.g. `DocumentService` with 40+ methods). Read queries also suffer performance penalties when forced to load entire entity object graphs with change tracking enabled.

## Decision
We implement **Command Query Responsibility Segregation (CQRS)** using **MediatR**:
- **Commands**: Encapsulate intent to change state (`IRequest<Result<T>>`), dispatched to dedicated CommandHandlers that execute domain logic inside transaction boundaries.
- **Queries**: Read-only queries (`IRequest<TResponse>`) using `AsNoTracking()` and optimized DTO projections.
- **Cross-Cutting Concerns via Pipeline Behaviors**: Request logging, performance metrics, FluentValidation, and unit of work transactions are implemented as MediatR pipeline behaviors (`IPipelineBehavior<TRequest, TResponse>`).

## Alternatives Considered
- **Direct Service Layer (`IDocumentService`)**: Results in bloated classes and makes adding cross-cutting concerns (logging, validation) redundant across every method.
- **Full Event Sourcing CQRS with Separate Read/Write Databases**: Unnecessary operational overhead for this stage; a single SQL Server database with logical CQRS handler separation satisfies requirements.

## Consequences & Trade-offs
- **Positive**: Single Responsibility Principle per handler, easy unit testing, standardized pipeline for validation and telemetry.
- **Negative**: Increases number of small classes (Request, Handler, Validator per use case).

## Interview Talking Points (SDE-2)
- **Question**: *"Why use MediatR pipeline behaviors instead of ASP.NET Core Action Filters?"*
- **Answer**: *"Action Filters only intercept HTTP controller requests. MediatR Pipeline Behaviors intercept all requests regardless of entry point (HTTP REST API, SignalR Hub, background job, or message queue consumer), ensuring consistent logging, validation, and transaction handling across all invocation protocols."*
