namespace ReferenceApp.Contracts.Orders;

// <snippet:contracts-order-placed>
/// <summary>
/// Published after an order is committed. Wire contract: only add optional members,
/// never rename/remove/retype existing ones (consumers may run older versions).
/// </summary>
public sealed record OrderPlaced
{
    public required Guid OrderId { get; init; }

    public required Guid CustomerId { get; init; }

    public required decimal TotalAmount { get; init; }

    public required string Currency { get; init; }

    public required DateTimeOffset PlacedAt { get; init; }

    /// <summary>Added in v1.1: optional so older publishers stay compatible.</summary>
    public string? SalesChannel { get; init; }
}
// </snippet:contracts-order-placed>

public sealed record OrderCancelled
{
    public required Guid OrderId { get; init; }

    public required DateTimeOffset CancelledAt { get; init; }
}
