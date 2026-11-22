# MassTransit test harness

## In-memory harness (fast, no broker)
`AddMassTransitTestHarness(x => ...)` registers consumers/sagas on an in-memory transport and records consumed/published/sent messages.

<!-- snippet: samples/ReferenceApp/tests/ReferenceApp.IntegrationTests/Messaging/MessagingTests.cs#masstransit-test-harness -->
```csharp
[Fact]
public async Task Saga_OrderPlacedThenPaymentCompleted_TransitionsToPaidAndIgnoresDuplicates()
{
    await using var provider = new ServiceCollection()
        .AddMassTransitTestHarness(x => x.AddSagaStateMachine<OrderStateMachine, OrderState>())
        .BuildServiceProvider(true);
    var harness = provider.GetRequiredService<ITestHarness>();
    await harness.Start();
    var saga = harness.GetSagaStateMachineHarness<OrderStateMachine, OrderState>();
    var orderId = NewId.NextGuid();

    await harness.Bus.Publish(new OrderPlaced
    {
        OrderId = orderId,
        CustomerId = Guid.NewGuid(),
        TotalAmount = 25.5m,
        Currency = "EUR",
        PlacedAt = DateTimeOffset.UnixEpoch,
    }, Ct);

    (await saga.Exists(orderId, m => m.AwaitingPayment)).ShouldNotBeNull();
    (await harness.Published.Any<PaymentRequested>(p => p.Context.Message.OrderId == orderId, Ct)).ShouldBeTrue();

    var completed = new PaymentCompleted { OrderId = orderId, PaymentReference = "PAY-1" };
    await harness.Bus.Publish(completed, Ct);
    await harness.Bus.Publish(completed, Ct); // at-least-once: a duplicate must not fault

    (await saga.Exists(orderId, m => m.Paid)).ShouldNotBeNull();
    (await harness.Published.Any<Fault<PaymentCompleted>>(Ct)).ShouldBeFalse();
}
```

Useful assertions: `harness.Consumed.Any<T>()`, `harness.Published.Any<T>(filter)`, `harness.GetConsumerHarness<TConsumer>()`, `GetSagaStateMachineHarness<TMachine, TState>().Exists(id, m => m.State)`; check `Fault<T>` to prove nothing faulted.

## End-to-end through the real broker
One test per critical flow with the real RabbitMQ container and the real outbox: see `test-outbox-end-to-end` in skill `masstransit` (`outbox-inbox.md`). Poll the database with a timeout until the expected state appears.

## Recommendations
- [Official] Use the harness for consumer and saga logic; it is deterministic and fast.
- [Official] `await harness.Start()` before publishing; dispose the provider at the end.
- [Convention] Keep a small number of real-broker tests for wiring (topology, outbox, serialization).
- [Convention] Assert on absence of faults (`Fault<T>`) when testing duplicate handling.

## Pitfalls
- [Official] The harness has an inactivity timeout; long-running consumers need `TestTimeout`/`TestInactivityTimeout` adjusted.
- [Convention] In-memory transport hides serialization problems and broker topology mistakes; that is what the end-to-end test is for.
- [Convention] Polling without a deadline hangs CI when a message is lost.

## Sources
- [MassTransit testing](https://masstransit.io/documentation/concepts/testing) — 8.5 — 2026-11-23
- [Test harness configuration](https://masstransit.io/documentation/configuration/test-harness) — 2026-11-23
