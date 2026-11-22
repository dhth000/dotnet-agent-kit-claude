namespace ReferenceApp.Contracts.Payments;

public sealed record PaymentRequested
{
    public required Guid OrderId { get; init; }

    public required decimal Amount { get; init; }

    public required string Currency { get; init; }
}

public sealed record PaymentCompleted
{
    public required Guid OrderId { get; init; }

    public required string PaymentReference { get; init; }
}

public sealed record PaymentFailed
{
    public required Guid OrderId { get; init; }

    public required string Reason { get; init; }
}
