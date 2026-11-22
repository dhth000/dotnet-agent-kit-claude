# DDD tactical patterns (when needed)

## When DDD is worth it
Use aggregates/value objects/domain events when **all** hold:
- There are invariants spanning several fields or child entities (an order total must equal its lines; a paid order cannot be cancelled).
- Several entry points (API, consumers, jobs) change the same data.
- The rules change often enough that centralizing them pays off.

## When it is not
- Reference data / admin CRUD with field validation only.
- Reporting/read models (use projections, skill `efcore`).
- A single entry point with trivial rules: a transaction-script method in the application service is enough.

## Building blocks in the ReferenceApp
- **Aggregate root** `Order`: private setters, factory `Place`, behaviour `MarkPaid`/`Cancel`, child `OrderLine` reachable only through the root.
- **Value object** `Money`: validated in the constructor, immutable, compared by value.
- **Domain event** `OrderPlacedDomainEvent`: raised by the aggregate, translated by the application service into the integration message `OrderPlaced` (published through the outbox).

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Domain/Common/AggregateRoot.cs#domain-aggregate-root -->
```csharp
public abstract class AggregateRoot
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();
}

public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}
```

## Recommendations
- [Official] Reference other aggregates by id, not by navigation property; one transaction modifies one aggregate where possible.
- [Official] Keep aggregates small; load and save them as a unit.
- [Convention] Distinguish domain events (in-process, part of the model) from integration events (`Contracts`, versioned, cross-service).
- [Convention] Value objects validate on construction and never expose setters.
- [Opinion] Translate domain events to integration events explicitly in the application service (ReferenceApp). Alternative: dispatch domain events in a `SaveChanges` interceptor when many aggregates raise many event types.

## Pitfalls
- [Convention] Large aggregates (order + customer + catalog) cause concurrency conflicts and slow loads.
- [Convention] Publishing integration events directly from the domain couples the model to the broker.
- [Convention] Forcing DDD onto CRUD tables adds ceremony with no invariant to protect.

## Sources
- [Design a microservice domain model](https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-domain-model) — 2026-11-23
- [Implement value objects](https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/implement-value-objects) — 2026-11-23
- [Domain events: design and implementation](https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-events-design-implementation) — 2026-11-23
- [Simple CRUD microservice (when DDD is not needed)](https://learn.microsoft.com/dotnet/architecture/microservices/multi-container-microservice-net-applications/data-driven-crud-microservice) — 2026-11-23
- [dotnet/eShop Ordering.Domain](https://github.com/dotnet/eShop/tree/main/src/Ordering.Domain) — 2026-11-23
