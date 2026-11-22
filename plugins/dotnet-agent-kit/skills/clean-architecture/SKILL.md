---
name: clean-architecture
description: "Design and organize .NET solutions with Clean Architecture, SOLID and DDD-when-needed, using plain application services as use cases (no CQRS, no mediator). USE FOR: deciding which project/layer a type belongs to, project references and dependency direction, designing application services and transaction boundaries, ports/adapters for EF Core, messaging, HTTP, aggregates/value objects/domain events, whether DDD is worth it, solution and folder layout, architecture tests. DO NOT USE FOR: C# syntax/async details (use csharp), build props and packages (use dotnet-build-setup), endpoint/HTTP details (use aspnetcore-webapi), EF Core mapping and queries (use efcore)."
license: MIT
user-invocable: false
metadata:
  status: stable
  sources: "New content; solution layout informed by SRC_AARON/skills/project-structure/SKILL.md (snapshot 2026-11-23)"
---
# Clean Architecture without CQRS

Layers and dependency rules are in rule `clean-architecture.md`. Clean Architecture has no official specification; rules here are `[Convention]` or `[Team choice]` and cite Microsoft's architecture guides and `dotnet/eShop`.

## When to use
- Starting a service or adding a feature that spans layers.
- A type "could go anywhere" and you need to decide its project.
- Reviewing project references, leaking abstractions, or business logic in endpoints.
- Deciding whether an area needs DDD aggregates or simple CRUD.

## Workflow: placing a new feature
1. **Domain**: does it have invariants? Put them in the aggregate (behaviour methods, value objects). No invariants → no domain type needed.
2. **Application**: add a method to the application service for the use case; declare any port it needs (`I...Gateway`, `I...DbContext`).
3. **Contracts**: add/extend integration messages (additive only).
4. **Infrastructure**: implement ports (EF configuration, HTTP client, MassTransit consumer/publisher).
5. **Api**: thin endpoint → one service call → typed result.
6. **Tests**: unit tests for Domain, integration tests for the use case through the API, architecture tests stay green.

## Decision tree: where does this type go?
- Business rule/invariant, no I/O → `Domain`.
- Orchestrates a use case, owns the transaction → `Application` service.
- Interface the use case needs from the outside world → `Application/Abstractions` (port).
- Talks to DB/broker/HTTP/cache → `Infrastructure` (adapter).
- HTTP binding, auth policy, ProblemDetails mapping → `Api`.
- Message shared between services → `Contracts`.

Ports declared by Application, implemented by Infrastructure:

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Application/Abstractions/Ports.cs#app-ports -->
```csharp
/// <summary>Unit of work over the aggregates this application owns. Implemented by Infrastructure.</summary>
public interface IOrderingDbContext
{
    DbSet<Order> Orders { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>Publishes integration events. The implementation writes to the transactional outbox,
/// so messages are only sent if SaveChangesAsync commits.</summary>
public interface IIntegrationEventPublisher
{
    Task PublishAsync<T>(T message, CancellationToken cancellationToken)
        where T : class;
}

public interface IPaymentGateway
{
    Task<PaymentResult> ChargeAsync(Guid orderId, Money amount, CancellationToken cancellationToken);
}

public sealed record PaymentResult(bool Succeeded, string? Reference, string? FailureReason);
```

A use case is a plain method; the transaction is one `SaveChangesAsync`, and the outbox makes the publish part of it:

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Application/Orders/OrderService.cs#app-order-service -->
```csharp
public async Task<OrderDto> PlaceOrderAsync(PlaceOrderInput input, CancellationToken cancellationToken)
{
    ArgumentNullException.ThrowIfNull(input);
    var now = clock.GetUtcNow();
    var lines = input.Lines
        .Select(l => new OrderLineSpec(l.Sku, l.Quantity, new Money(l.UnitPrice, l.Currency)))
        .ToList();

    var order = Order.Place(input.CustomerId, lines, now);
    db.Orders.Add(order);

    // Bus outbox: the message is stored by the same SaveChangesAsync (one transaction, no dual write).
    await publisher.PublishAsync(
        new OrderPlaced
        {
            OrderId = order.Id,
            CustomerId = order.CustomerId,
            TotalAmount = order.Total.Amount,
            Currency = order.Total.Currency,
            PlacedAt = order.PlacedAt,
        },
        cancellationToken);

    await db.SaveChangesAsync(cancellationToken);
    order.ClearDomainEvents();

    LogOrderPlaced(logger, order.Id);
    return ToDto(order);
}
```

## Recommendations
- [Team choice] Application services are injected directly into endpoints and consumers; no dispatcher in between. Reason: call graphs stay navigable with "Go to definition".
- [Team choice] One public method per use case, named after the business action (`PlaceOrderAsync`, `CancelOrderAsync`). Reason: maps 1:1 to tests and endpoints.
- [Convention] Cross-cutting behaviour (idempotency, validation, logging, transactions) is applied with ASP.NET Core endpoint filters/middleware, MassTransit middleware, or a hand-written DI decorator.
- [Convention] Keep EF Core types out of Domain; Application may use `DbSet<T>`/`IQueryable<T>` through a narrow `I<Name>DbContext` port.
- [Opinion] Organize Application by feature folders (`Orders/`, `Payments/`). Alternative: by technical type (`Services/`, `Dtos/`) for very small services.

## Pitfalls
- [Convention] Generic `IRepository<T>` + `IUnitOfWork` over EF Core duplicates `DbContext`, hides `Include`/projection, and leads to N+1 or over-fetching.
- [Convention] Domain entities returned from endpoints leak persistence shape and enable over-posting.
- [Convention] Business rules in endpoints/consumers get duplicated between HTTP and messaging entry points.
- [Convention] "Anemic" aggregates with public setters plus a service that enforces rules elsewhere defeat the purpose of an aggregate; either make it a real aggregate or treat it as CRUD.
- [Convention] Infrastructure types (`DbContext`, `IPublishEndpoint`, `HttpClient`) injected into Domain.

## References
| Topic | File |
|---|---|
| Layers, allowed references, ports & adapters | [references/layers-and-dependencies.md](references/layers-and-dependencies.md) |
| Application services, transactions, cross-cutting without a mediator | [references/use-case-services.md](references/use-case-services.md) |
| Aggregates, value objects, domain events; when not to use DDD | [references/ddd-tactical.md](references/ddd-tactical.md) |
| Solution/folder layout and naming | [references/solution-layout.md](references/solution-layout.md) |
| Enforcing the dependency rule in tests | [references/architecture-tests.md](references/architecture-tests.md) |

## Evidence
Sources at the end of each reference. A/B results: `docs/eval-results.md#clean-architecture`.

## Project overlay
If `.dotnet-agent-kit/overlays/clean-architecture.md` exists in the target repository, read it and apply it on top of this skill (e.g. different project names or a vertical-slice layout). Overlays never relax rule `security.md`.
