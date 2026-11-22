# Idempotent consumers

At-least-once delivery means every consumer may see a message more than once (retries, redelivery, publisher retries, broker failover). Idempotency must hold even outside the inbox window.

## Techniques (combine)
| Technique | Protects against | ReferenceApp |
|---|---|---|
| Inbox (MessageId dedup) | same message redelivered | `UseEntityFrameworkOutbox` on endpoints |
| State check in the domain | same fact arriving twice in different messages | `Order.MarkPaid()` returns false if already paid |
| Unique constraint | concurrent duplicates | idempotency records PK, saga `CorrelationId` |
| Idempotency key to external systems | duplicate side effects outside your DB | gateway gets `Idempotency-Key: <orderId>` |
| Optimistic concurrency | concurrent updates of one aggregate | `xmin`/`rowversion` + message retry |

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Infrastructure/Messaging/Consumers.cs#consumer-idempotent -->
```csharp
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
```

## Recommendations
- [Official] Design every consumer to be safe on redelivery; the inbox is a de-duplication aid, not a correctness guarantee.
- [Convention] Express idempotency in the domain (state transitions that are no-ops when already applied).
- [Convention] Derive external idempotency keys from business identifiers, not from `MessageId` (a republished fact gets a new id).
- [Convention] Log duplicates at information level with the business id.

## Pitfalls
- [Convention] "Insert if not exists" implemented as read-then-insert without a unique constraint races under concurrency.
- [Convention] Incrementing counters/balances on each delivery (non-idempotent arithmetic); store the applied message/business id instead.

## Sources
- [MassTransit inbox/outbox (idempotent consumer)](https://masstransit.io/documentation/patterns/transactional-outbox#inbox) — 2026-11-23
- [Idempotent message processing (.NET microservices guide)](https://learn.microsoft.com/dotnet/architecture/microservices/multi-container-microservice-net-applications/subscribe-events#idempotency-in-update-message-events) — 2026-11-23
- [Idempotent Consumer pattern (Enterprise Integration Patterns)](https://www.enterpriseintegrationpatterns.com/patterns/messaging/IdempotentReceiver.html) — 2026-11-23
