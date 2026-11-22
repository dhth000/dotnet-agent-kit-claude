using MassTransit;
using ReferenceApp.Application.Abstractions;
using ReferenceApp.Application.Orders;
using ReferenceApp.Contracts.Payments;
using ReferenceApp.Domain.Orders;

namespace ReferenceApp.Infrastructure.Messaging;

// <snippet:consumer-idempotent>
/// <summary>
/// Idempotent by design: MarkPaidAsync is a no-op for an already-paid order, and the
/// EF Core inbox on this endpoint drops redelivered copies of the same MessageId.
/// </summary>
public sealed class PaymentCompletedConsumer(OrderService orders) : IConsumer<PaymentCompleted>
{
    public async Task Consume(ConsumeContext<PaymentCompleted> context)
    {
        ArgumentNullException.ThrowIfNull(context);
        await orders.MarkPaidAsync(context.Message.OrderId, context.CancellationToken);
    }
}
// </snippet:consumer-idempotent>

// <snippet:consumer-external-call>
public sealed class PaymentRequestedConsumer(IPaymentGateway gateway) : IConsumer<PaymentRequested>
{
    public async Task Consume(ConsumeContext<PaymentRequested> context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var message = context.Message;

        // The gateway call carries the OrderId as its idempotency key, so a retry cannot double-charge.
        var result = await gateway.ChargeAsync(
            message.OrderId, new Money(message.Amount, message.Currency), context.CancellationToken);

        if (result.Succeeded)
        {
            await context.Publish(new PaymentCompleted
            {
                OrderId = message.OrderId,
                PaymentReference = result.Reference ?? string.Empty,
            });
        }
        else
        {
            await context.Publish(new PaymentFailed
            {
                OrderId = message.OrderId,
                Reason = result.FailureReason ?? "Declined",
            });
        }
    }
}
// </snippet:consumer-external-call>
