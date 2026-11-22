using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReferenceApp.Contracts.Orders;
using ReferenceApp.Contracts.Payments;
using ReferenceApp.Infrastructure.Persistence;

namespace ReferenceApp.Infrastructure.Messaging;

// <snippet:saga-state>
public sealed class OrderState : SagaStateMachineInstance
{
    public Guid CorrelationId { get; set; }

    public string CurrentState { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string Currency { get; set; } = string.Empty;

    public string? PaymentReference { get; set; }

    public DateTimeOffset PlacedAt { get; set; }
}
// </snippet:saga-state>

// <snippet:saga-state-machine>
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
// </snippet:saga-state-machine>

// <snippet:saga-class-map>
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
// </snippet:saga-class-map>
