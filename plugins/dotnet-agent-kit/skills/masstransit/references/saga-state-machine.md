# Saga state machines

A saga coordinates a long-running process across messages (order → payment → paid/rejected/cancelled). State lives in the database; each event transitions it.

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Infrastructure/Messaging/OrderStateMachine.cs#saga-state-machine -->
```csharp
public sealed class OrderStateMachine : MassTransitStateMachine<OrderState>
{
    public OrderStateMachine()
    {
        InstanceState(x => x.CurrentState);

        Event(() => OrderPlaced, e => e.CorrelateById(m => m.Message.OrderId));
        Event(() => PaymentCompleted, e =>
        {
            e.CorrelateById(m => m.Message.OrderId);
            e.OnMissingInstance(m => m.Discard());
        });
        Event(() => PaymentFailed, e =>
        {
            e.CorrelateById(m => m.Message.OrderId);
            e.OnMissingInstance(m => m.Discard());
        });
        Event(() => OrderCancelled, e =>
        {
            e.CorrelateById(m => m.Message.OrderId);
            e.OnMissingInstance(m => m.Discard());
        });

        Initially(
            When(OrderPlaced)
                .Then(ctx =>
                {
                    ctx.Saga.Amount = ctx.Message.TotalAmount;
                    ctx.Saga.Currency = ctx.Message.Currency;
                    ctx.Saga.PlacedAt = ctx.Message.PlacedAt;
                })
                .Publish(ctx => new PaymentRequested
                {
                    OrderId = ctx.Saga.CorrelationId,
                    Amount = ctx.Saga.Amount,
                    Currency = ctx.Saga.Currency,
                })
                .TransitionTo(AwaitingPayment));

        During(AwaitingPayment,
            When(PaymentCompleted)
                .Then(ctx => ctx.Saga.PaymentReference = ctx.Message.PaymentReference)
                .TransitionTo(Paid),
            When(PaymentFailed).TransitionTo(PaymentRejected),
            When(OrderCancelled).TransitionTo(Cancelled));

        // Duplicates after the fact are expected with at-least-once delivery.
        During(Paid, Ignore(PaymentCompleted), Ignore(OrderPlaced));
        During(PaymentRejected, Ignore(PaymentFailed), When(OrderCancelled).TransitionTo(Cancelled));
        During(Cancelled, Ignore(PaymentCompleted), Ignore(PaymentFailed), Ignore(OrderCancelled));
    }

    public State AwaitingPayment { get; private set; } = null!;

    public State Paid { get; private set; } = null!;

    public State PaymentRejected { get; private set; } = null!;

    public State Cancelled { get; private set; } = null!;

    public Event<OrderPlaced> OrderPlaced { get; private set; } = null!;

    public Event<PaymentCompleted> PaymentCompleted { get; private set; } = null!;

    public Event<PaymentFailed> PaymentFailed { get; private set; } = null!;

    public Event<OrderCancelled> OrderCancelled { get; private set; } = null!;
}
```

## Persistence (EF Core, shared DbContext)
- `AddSagaStateMachine<TMachine, TState>().EntityFrameworkRepository(r => { r.ConcurrencyMode = ConcurrencyMode.Optimistic; r.ExistingDbContext<TDbContext>(); r.UsePostgres()/UseSqlServer(); })`.
- Map the state with a `SagaClassMap<T>` including a row version per provider:

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Infrastructure/Messaging/OrderStateMachine.cs#saga-class-map -->
```csharp
public sealed class OrderStateMap(DatabaseProvider provider) : SagaClassMap<OrderState>
{
    protected override void Configure(EntityTypeBuilder<OrderState> entity, ModelBuilder model)
    {
        entity.Property(x => x.CurrentState).HasMaxLength(64);
        entity.Property(x => x.Currency).HasMaxLength(3);
        entity.Property(x => x.Amount).HasPrecision(18, 2);
        entity.Property(x => x.PaymentReference).HasMaxLength(100);

        // Optimistic concurrency: concurrent events for one saga fail fast and are retried.
        if (provider == DatabaseProvider.PostgreSql)
        {
            entity.Property<uint>("RowVersion").IsRowVersion().HasColumnName("xmin");
        }
        else
        {
            entity.Property<byte[]>("RowVersion").IsRowVersion();
        }
    }
}
```

- Redis saga persistence is an option for short-lived, high-throughput sagas when losing state on Redis failure is acceptable; it uses optimistic concurrency via a version field.

## Recommendations
- [Official] Correlate every event by a business id (`CorrelateById(m => m.Message.OrderId)`).
- [Official] Handle late/duplicate events explicitly: `OnMissingInstance(m => m.Discard())` and `Ignore(...)` per state.
- [Official] Optimistic concurrency + message retry for sagas receiving concurrent events.
- [Convention] Keep business rules in the domain/application service; the saga orchestrates (publishes requests, records state).
- [Convention] Add timeouts (scheduled messages) for steps that may never complete, where the transport supports scheduling.

## Pitfalls
- [Official] Event not declared for a state → `UnhandledEventException` and a faulted message (seen in ReferenceApp until `Ignore(PaymentFailed)` was added).
- [Official] Pessimistic locking on PostgreSQL/SQL Server without a lock statement provider configured → deadlocks or missing locks.
- [Convention] Storing large payloads in saga state bloats the table; store ids.

## Sources
- [Saga state machines](https://masstransit.io/documentation/patterns/saga/state-machine) — 8.5 — 2026-11-23
- [Entity Framework saga persistence](https://masstransit.io/documentation/configuration/persistence/entity-framework) — 2026-11-23
- [Redis saga persistence](https://masstransit.io/documentation/configuration/persistence/redis) — 2026-11-23
- [Saga pattern (Azure Architecture Center)](https://learn.microsoft.com/azure/architecture/reference-architectures/saga/saga) — 2026-11-23
