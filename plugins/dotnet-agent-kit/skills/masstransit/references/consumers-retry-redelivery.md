# Consumers, retry and redelivery

## Consumer shape
Thin adapter: validate the message, call one application-service method or external port, publish follow-up events via `context.Publish` (goes through the consumer outbox when the inbox/outbox middleware is on).

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Infrastructure/Messaging/Consumers.cs#consumer-external-call -->
```csharp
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
```

## Failure handling layers
| Layer | Scope | Configure |
|---|---|---|
| Message retry | in-memory, immediate/exponential, same delivery | `UseMessageRetry(r => r.Exponential(...))` |
| Delayed redelivery | message returned to broker for minutes/hours | `UseDelayedRedelivery(...)` (needs broker support) |
| Fault | after retries are exhausted → `_error` queue + `Fault<T>` published | default |

ReferenceApp: 5 exponential retries (200 ms → 10 s), `DomainException` ignored (no retry), delayed redelivery behind a flag because the RabbitMQ image lacks the delayed-exchange plugin.

## Recommendations
- [Official] Configure retry on every endpoint (callback or definition); defaults do not retry.
- [Official] Ignore exceptions that cannot succeed on retry (`r.Ignore<DomainException>()`, validation errors).
- [Official] Order middleware: redelivery outermost, then retry, then inbox/outbox.
- [Official] Pass `context.CancellationToken` to all awaited calls.
- [Convention] Monitor `_error` queues and have a documented move/replay procedure.

## Pitfalls
- [Official] Catching all exceptions inside `Consume` and returning acknowledges the message — the failure is lost.
- [Official] Very long retry intervals in `UseMessageRetry` hold the message and a consumer slot; use redelivery for minutes-long delays.
- [Convention] Retrying non-idempotent external calls without an idempotency key duplicates side effects.

## Sources
- [Consumers](https://masstransit.io/documentation/concepts/consumers) — 8.5 — 2026-11-23
- [Exceptions: retry, redelivery, faults](https://masstransit.io/documentation/concepts/exceptions) — 2026-11-23
- [RabbitMQ delayed message exchange plugin](https://github.com/rabbitmq/rabbitmq-delayed-message-exchange) — 2026-11-23
