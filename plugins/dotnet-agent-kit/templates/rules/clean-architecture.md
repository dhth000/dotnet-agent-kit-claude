---
paths:
  - "src/**/*.cs"
---
# Clean Architecture boundaries

Clean Architecture has no official standard; these are the boundaries this kit enforces. Labels as in `csharp-style.md`.

## Dependency direction
- [Convention] Dependencies point inward: `Domain` ← `Application` ← `Infrastructure` / `Api`. Composition happens only in the host (`Program.cs`).
- [Convention] `Domain` references no EF Core, MassTransit, ASP.NET Core or other infrastructure package. Keeps business rules testable without I/O.
- [Convention] `Application` never references `Infrastructure` or `Api`; it declares ports (interfaces) that Infrastructure implements.
- [Team choice] Message contracts live in a separate `*.Contracts` project with no dependencies. Reason: publishers and consumers can version it independently.
- [Convention] Guard these boundaries with architecture tests that run in CI.

## Use cases
- [Team choice] A use case is a method on a plain application service (e.g. `OrderService.PlaceOrderAsync`). CQRS is not used: no mediator library, no command/query bus, no request/handler dispatch. Reason: fewer indirections for the service sizes this kit targets.
- [Team choice] Cross-cutting concerns go in ASP.NET Core endpoint filters/middleware, MassTransit middleware, or an explicit DI decorator; not in a generic dispatch pipeline. Reason: each entry point already has a filter mechanism.
- [Convention] One application-service call = one transaction boundary, closed by a single `SaveChangesAsync`.

## Persistence abstraction
- [Team choice] Do not wrap `DbContext` in a generic `IRepository<T>`; `DbContext` already is a unit of work. Application may use a narrow `I<Name>DbContext` port exposing `DbSet<TAggregate>`. Reason: avoids leaky lowest-common-denominator APIs.
- [Opinion] A repository per aggregate is acceptable when the Domain must stay free of EF Core types. Alternative: the `I<Name>DbContext` port above; choose repositories when you swap stores or need strict persistence ignorance.

## API surface
- [Convention] Endpoints/controllers are thin: bind, authorize, call one application-service method, map the result. No business rules, no `DbContext` in endpoints.
- [Convention] Never return EF Core entities from the API; return DTOs/records. Entities leak schema, navigation cycles and over-posting risk.
- [Opinion] Use DDD tactical patterns (aggregates, value objects, domain events) only where invariants justify them; plain CRUD tables need none. Alternative: transaction-script services for simple CRUD.
- [Opinion] Organize by layer projects as above. Alternative: vertical slices (feature folders spanning layers) when teams own features end to end; keep the dependency rules either way.

Details: skill `clean-architecture`.

## Sources
- [Common web application architectures (Clean Architecture)](https://learn.microsoft.com/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) — 2026-11-23
- [Designing a DDD-oriented microservice](https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/ddd-oriented-microservice) — 2026-11-23
- [Design a microservice domain model](https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-domain-model) — 2026-11-23
- [dotnet/eShop reference application](https://github.com/dotnet/eShop) — main — 2026-11-23
- [Testing without your production database system (repository discussion)](https://learn.microsoft.com/ef/core/testing/testing-without-the-database) — EF Core 10 — 2026-11-23
- [ArchUnitNET](https://github.com/TNG/ArchUnitNET) — 0.13.5 — 2026-11-23
