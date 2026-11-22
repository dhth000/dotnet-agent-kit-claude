using Microsoft.Extensions.Time.Testing;
using ReferenceApp.Domain.Common;
using ReferenceApp.Domain.Orders;

namespace ReferenceApp.UnitTests.Domain;

public sealed class OrderTests
{
    // Deterministic clock: never DateTime.UtcNow in tests or business code.
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero));

    // <snippet:test-unit-aaa>
    [Fact]
    public void Place_WithTwoLines_SumsTotalAndRaisesOrderPlaced()
    {
        // Arrange
        var lines = new[]
        {
            new OrderLineSpec("SKU-1", 2, new Money(10m, "EUR")),
            new OrderLineSpec("SKU-2", 1, new Money(5.5m, "EUR")),
        };

        // Act
        var order = Order.Place(Guid.NewGuid(), lines, _clock.GetUtcNow());

        // Assert
        order.Total.ShouldBe(new Money(25.5m, "EUR"));
        order.Status.ShouldBe(OrderStatus.AwaitingPayment);
        order.PlacedAt.ShouldBe(_clock.GetUtcNow());
        order.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<OrderPlacedDomainEvent>();
    }
    // </snippet:test-unit-aaa>

    [Fact]
    public void Place_WithoutLines_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => Order.Place(Guid.NewGuid(), [], _clock.GetUtcNow()));
    }

    [Fact]
    public void Place_WithMixedCurrencies_ThrowsDomainException()
    {
        var lines = new[]
        {
            new OrderLineSpec("SKU-1", 1, new Money(10m, "EUR")),
            new OrderLineSpec("SKU-2", 1, new Money(10m, "USD")),
        };

        Should.Throw<DomainException>(() => Order.Place(Guid.NewGuid(), lines, _clock.GetUtcNow()));
    }

    // <snippet:test-idempotent-domain>
    [Fact]
    public void MarkPaid_CalledTwice_SecondCallIsNoOp()
    {
        var order = NewOrder();

        var first = order.MarkPaid();
        var second = order.MarkPaid();

        first.ShouldBeTrue();
        second.ShouldBeFalse();
        order.Status.ShouldBe(OrderStatus.Paid);
    }
    // </snippet:test-idempotent-domain>

    [Fact]
    public void Cancel_PaidOrder_ThrowsDomainException()
    {
        var order = NewOrder();
        order.MarkPaid();

        Should.Throw<DomainException>(() => order.Cancel(_clock.GetUtcNow()));
    }

    [Fact]
    public void Cancel_Twice_RaisesCancelledEventOnce()
    {
        var order = NewOrder();
        order.ClearDomainEvents();

        order.Cancel(_clock.GetUtcNow());
        _clock.Advance(TimeSpan.FromMinutes(1));
        order.Cancel(_clock.GetUtcNow());

        order.Status.ShouldBe(OrderStatus.Cancelled);
        order.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<OrderCancelledDomainEvent>();
    }

    private Order NewOrder() =>
        Order.Place(Guid.NewGuid(), [new OrderLineSpec("SKU-1", 1, new Money(10m, "EUR"))], _clock.GetUtcNow());
}
