using ReferenceApp.Domain.Common;

namespace ReferenceApp.Domain.Orders;

// <snippet:domain-order-aggregate>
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
// </snippet:domain-order-aggregate>
