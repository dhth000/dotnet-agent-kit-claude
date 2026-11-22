using ReferenceApp.Domain.Orders;

namespace ReferenceApp.Application.Orders;

public sealed record PlaceOrderInput(Guid CustomerId, IReadOnlyList<PlaceOrderLineInput> Lines);

public sealed record PlaceOrderLineInput(string Sku, int Quantity, decimal UnitPrice, string Currency);

public sealed record OrderDto(
    Guid Id,
    Guid CustomerId,
    OrderStatus Status,
    decimal TotalAmount,
    string Currency,
    DateTimeOffset PlacedAt,
    IReadOnlyList<OrderLineDto> Lines);

public sealed record OrderLineDto(string Sku, int Quantity, decimal UnitPrice);

public sealed record OrderSummaryDto(Guid Id, OrderStatus Status, decimal TotalAmount, string Currency, DateTimeOffset PlacedAt);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public sealed record KeysetPage<T>(IReadOnlyList<T> Items, DateTimeOffset? NextPlacedAt, Guid? NextId);

public sealed class OrderNotFoundException : Exception
{
    public OrderNotFoundException(Guid orderId)
        : base($"Order {orderId} was not found.") => OrderId = orderId;

    public OrderNotFoundException()
    {
    }

    public OrderNotFoundException(string message)
        : base(message)
    {
    }

    public OrderNotFoundException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public Guid OrderId { get; }
}
