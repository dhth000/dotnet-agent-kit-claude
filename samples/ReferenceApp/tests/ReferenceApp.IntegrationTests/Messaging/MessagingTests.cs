using MassTransit;
using MassTransit.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReferenceApp.Application.Orders;
using ReferenceApp.Contracts.Orders;
using ReferenceApp.Contracts.Payments;
using ReferenceApp.Domain.Orders;
using ReferenceApp.Infrastructure.Messaging;
using ReferenceApp.Infrastructure.Persistence;
using ReferenceApp.IntegrationTests.Infrastructure;

namespace ReferenceApp.IntegrationTests.Messaging;

public sealed class MessagingTests(TestEnvironment environment) : IntegrationTest(environment)
{
    // <snippet:test-outbox-end-to-end>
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
    // </snippet:test-outbox-end-to-end>

    // <snippet:masstransit-test-harness>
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
    // </snippet:masstransit-test-harness>

    private static async Task<T> EventuallyAsync<T>(Func<Task<T>> probe, Func<T, bool> done)
    {
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            var value = await probe();
            if (done(value) || elapsed.Elapsed > TimeSpan.FromSeconds(60))
            {
                return value;
            }

            await Task.Delay(250, Ct);
        }
    }
}
