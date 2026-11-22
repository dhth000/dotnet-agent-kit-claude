# Coding standards: records, value objects, errors, mapping

## Records and immutability
Use `record` for DTOs, messages and value objects; mutate through methods that return new instances or through aggregate behaviour methods. Collections exposed from records are `IReadOnlyList<T>`.

Messages are records with `required` members so missing data is a compile error at the publisher:

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Contracts/Orders/OrderMessages.cs#contracts-order-placed -->
```csharp
/// <summary>
/// Published after an order is committed. Wire contract: only add optional members,
/// never rename/remove/retype existing ones (consumers may run older versions).
/// </summary>
public sealed record OrderPlaced
{
    public required Guid OrderId { get; init; }

    public required Guid CustomerId { get; init; }

    public required decimal TotalAmount { get; init; }

    public required string Currency { get; init; }

    public required DateTimeOffset PlacedAt { get; init; }

    /// <summary>Added in v1.1: optional so older publishers stay compatible.</summary>
    public string? SalesChannel { get; init; }
}
```

## Value objects
Validate in the constructor so an invalid value cannot exist (see `Money` in SKILL.md). Keep conversions explicit: no `implicit operator` from primitives, which silently bypasses validation.

## Aggregates
State changes go through methods that enforce invariants and raise domain events; setters stay private.

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Domain/Orders/Order.cs#domain-order-aggregate -->
```csharp
public sealed class Order : AggregateRoot
{
    private readonly List<OrderLine> _lines = [];

    private Order()
    {
        Total = Money.Zero("XXX");
    }

    public Guid Id { get; private set; }

    public Guid CustomerId { get; private set; }

    public OrderStatus Status { get; private set; }

    public Money Total { get; private set; }

    public DateTimeOffset PlacedAt { get; private set; }

    public IReadOnlyCollection<OrderLine> Lines => _lines.AsReadOnly();

    /// <summary>Factory keeps invariants in one place; the clock is passed in, never read from DateTime.UtcNow.</summary>
    public static Order Place(Guid customerId, IReadOnlyCollection<OrderLineSpec> lines, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (lines.Count == 0)
        {
            throw new DomainException("An order needs at least one line.");
        }

        var currency = lines.First().UnitPrice.Currency;
        var order = new Order
        {
            Id = Guid.CreateVersion7(now),
            CustomerId = customerId,
            Status = OrderStatus.AwaitingPayment,
            PlacedAt = now,
            Total = Money.Zero(currency),
        };

        foreach (var spec in lines)
        {
            var line = new OrderLine(spec.Sku, spec.Quantity, spec.UnitPrice);
            order._lines.Add(line);
            order.Total = order.Total.Add(line.LineTotal);
        }

        order.Raise(new OrderPlacedDomainEvent(order.Id, customerId, order.Total, now));
        return order;
    }

    /// <summary>Idempotent: returns false when the order is already paid.</summary>
    public bool MarkPaid()
    {
        if (Status == OrderStatus.Paid)
        {
            return false;
        }

        if (Status == OrderStatus.Cancelled)
        {
            throw new DomainException("A cancelled order cannot be paid.");
        }

        Status = OrderStatus.Paid;
        return true;
    }

    public void Cancel(DateTimeOffset now)
    {
        if (Status == OrderStatus.Cancelled)
        {
            return;
        }

        if (Status == OrderStatus.Paid)
        {
            throw new DomainException("A paid order cannot be cancelled.");
        }

        Status = OrderStatus.Cancelled;
        Raise(new OrderCancelledDomainEvent(Id, now));
    }
}
```

## Recommendations
- [Official] Use `required` + `init` for objects that must be fully initialized by callers.
- [Official] Use switch expressions and property/relational/list patterns instead of `if` chains over type or state.
- [Convention] Make domain methods idempotent where messages can repeat (`MarkPaid` returns `false` when already paid).
- [Convention] Pass the current time in (`DateTimeOffset now`) or inject `TimeProvider`; domain code never reads the clock.
- [Opinion] `sealed record` (class) for value objects mapped as EF Core complex types. Alternative: `readonly record struct` for small values used in hot paths, when the ORM mapping supports it.
- [Opinion] Exceptions for rule violations, translated once at the edge. Alternative: a domain-specific result type (`sealed record` with `Success`/`Failed` factories and an enum error code); do not build a generic `Result<T>` library.

## Pitfalls
- [Official] `record` equality is value-based for all fields; a mutable list field makes two "equal" records diverge later.
- [Convention] Throwing `Exception`/`ApplicationException` instead of a specific type makes central mapping impossible.
- [Convention] Reflection-based mappers hide renamed/removed properties until runtime. AutoMapper 15+ also requires a commercial license.

## Sources
- [Records (C# reference)](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/record) — C# 14 — 2026-11-23
- [required modifier](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/required) — C# 14 — 2026-11-23
- [Pattern matching overview](https://learn.microsoft.com/dotnet/csharp/fundamentals/functional/pattern-matching) — C# 14 — 2026-11-23
- [Implement value objects (.NET microservices guide)](https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/implement-value-objects) — 2026-11-23
- [Best practices for exceptions](https://learn.microsoft.com/dotnet/standard/exceptions/best-practices-for-exceptions) — .NET 10 — 2026-11-23
- [AutoMapper license change (ABP docs summary)](https://abp.io/docs/latest/release-info/migration-guides/AutoMapper-To-Mapperly) — 2026-11-23
- Port: SRC_AARON/skills/csharp-coding-standards (SKILL.md, value-objects-and-patterns.md, composition-and-error-handling.md, anti-patterns-and-reflection.md), snapshot 2026-11-23
