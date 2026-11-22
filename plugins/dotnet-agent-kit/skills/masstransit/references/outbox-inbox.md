# EF Core transactional outbox and inbox

## Why
Saving data and publishing a message are two systems. Without an outbox, a crash between them loses the message (or sends one for data that was rolled back). The outbox writes the message into the same database transaction; a delivery service sends it afterwards.

## Pieces
1. Model: `modelBuilder.AddInboxStateEntity(); AddOutboxMessageEntity(); AddOutboxStateEntity();` (see `efcore-dbcontext` in skill `efcore`) + a migration per provider.
2. Registration: `AddEntityFrameworkOutbox<TDbContext>(o => { o.UsePostgres() / o.UseSqlServer(); o.UseBusOutbox(); })`.
3. Publisher: scoped `IPublishEndpoint` in the request scope → rows in `OutboxMessage`, sent after `SaveChangesAsync` commits:

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Infrastructure/Messaging/MessagingExtensions.cs#masstransit-publisher -->
```csharp
internal sealed class MassTransitIntegrationEventPublisher(IPublishEndpoint publishEndpoint) : IIntegrationEventPublisher
{
    // With UseBusOutbox(), the scoped IPublishEndpoint writes to the OutboxMessage table of the
    // request's DbContext; the delivery service sends it only after SaveChangesAsync commits.
    public Task PublishAsync<T>(T message, CancellationToken cancellationToken)
        where T : class => publishEndpoint.Publish(message, cancellationToken);
}
```

4. Consumers: `endpoint.UseEntityFrameworkOutbox<TDbContext>(context)` gives an **inbox** (dedup by `MessageId` within `DuplicateDetectionWindow`) and an outbox for messages the consumer publishes.

End-to-end proof (API → outbox → RabbitMQ → saga → consumers), run against both providers:

<!-- snippet: samples/ReferenceApp/tests/ReferenceApp.IntegrationTests/Messaging/MessagingTests.cs#test-outbox-end-to-end -->
```csharp
/// <summary>API -> outbox -> RabbitMQ -> saga -> payment consumer -> PaymentCompleted -> order consumer.</summary>
[Theory]
[MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
public async Task PlaceOrder_PaymentApproved_OrderEventuallyPaid(DatabaseProvider provider)
{
    var app = await StartAsync(provider);
    app.PaymentGateway.Approve = true;
    using var client = Writer(app);

    var order = await ReadAsync<OrderDto>(await PostOrderAsync(client, ValidRequest()));

    var status = await EventuallyAsync(
        () => WithDbAsync(app, db => db.Orders.AsNoTracking()
            .Where(o => o.Id == order.Id).Select(o => o.Status).SingleAsync(Ct)),
        s => s == OrderStatus.Paid);
    status.ShouldBe(OrderStatus.Paid);
    app.PaymentGateway.Charges.ShouldBe(1);
}
```

## Recommendations
- [Official] Use the bus outbox for every publish/send from HTTP request handling that also writes data.
- [Official] Choose the lock provider matching the database (`UsePostgres`/`UseSqlServer`).
- [Official] Size `DuplicateDetectionWindow` to cover the longest redelivery delay.
- [Convention] Keep message payloads small; large documents go to storage, the message carries a reference.

## Pitfalls
- [Official] The outbox does not make consumers idempotent beyond the detection window; domain idempotency is still needed.
- [Official] Forgetting the migration for the outbox tables → delivery service errors at runtime.
- [Official] Running two applications with different EF naming conventions on the same `DbContext` type in one process confuses MassTransit's cached table metadata (observed in ReferenceApp tests; tests run one provider per process).

## Sources
- [Transactional outbox](https://masstransit.io/documentation/patterns/transactional-outbox) — 8.5 — 2026-11-23
- [Entity Framework Core outbox configuration](https://masstransit.io/documentation/configuration/middleware/outbox) — 2026-11-23
- [Transactional outbox pattern (Azure Architecture Center)](https://learn.microsoft.com/azure/architecture/databases/guide/transactional-outbox-cosmos) — 2026-11-23
