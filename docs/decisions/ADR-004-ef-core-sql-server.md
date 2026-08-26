# ADR-004: Entity Framework Core with SQL Server & Fluent API

## Status
Accepted

## Context
Data access requires high developer productivity, type safety, automated migrations, and support for complex relational queries and concurrency tokens, without polluting Domain Entities with EF attributes like `[Table]`, `[Key]`, or `[ForeignKey]`.

## Decision
We use **Entity Framework Core 8.0+** with **SQL Server**.
- All entity mappings are configured strictly using EF Core's **Fluent API** (`IEntityTypeConfiguration<T>`) residing in the `Infrastructure` layer.
- Domain entities remain pure POCOs without data annotations.
- Database access uses DbContext with explicit indexing, foreign key constraints, cascade deletes for aggregate children, and `RowVersion` concurrency tokens.
- For queries, EF Core `AsNoTracking()` and custom `.Select()` projections are used to bypass change-tracker overhead.

## Alternatives Considered
- **Dapper**: High raw query speed, but manual SQL string maintenance, lack of change tracking for complex aggregates, and no built-in migration management.
- **MongoDB / NoSQL Document DB**: Would make relational sharing permissions and user identity joins less consistent and require distributed transaction handling.

## Consequences & Trade-offs
- **Positive**: Clean separation of domain from persistence, database migrations via code, strong ACID transactional guarantees for document ownership.
- **Negative**: Slight ORM performance overhead if queries are poorly constructed (mitigated via explicit projections and compiled queries where needed).

## Interview Talking Points (SDE-2)
- **Question**: *"Why configure EF Core with Fluent API instead of Data Annotations on domain classes?"*
- **Answer**: *"Data annotations leak database persistence concerns into the pure Domain layer, violating Clean Architecture and Single Responsibility. Fluent API encapsulates schema details inside Infrastructure, keeping the Domain layer completely decoupled and framework-agnostic."*
