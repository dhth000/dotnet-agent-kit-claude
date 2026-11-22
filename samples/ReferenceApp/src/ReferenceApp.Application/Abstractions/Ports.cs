using Microsoft.EntityFrameworkCore;
using ReferenceApp.Domain.Orders;

namespace ReferenceApp.Application.Abstractions;

// <snippet:app-ports>
/// <summary>Unit of work over the aggregates this application owns. Implemented by Infrastructure.</summary>
public interface IOrderingDbContext
{
    DbSet<Order> Orders { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>Publishes integration events. The implementation writes to the transactional outbox,
/// so messages are only sent if SaveChangesAsync commits.</summary>
public interface IIntegrationEventPublisher
{
    Task PublishAsync<T>(T message, CancellationToken cancellationToken)
        where T : class;
}

public interface IPaymentGateway
{
    Task<PaymentResult> ChargeAsync(Guid orderId, Money amount, CancellationToken cancellationToken);
}

public sealed record PaymentResult(bool Succeeded, string? Reference, string? FailureReason);
// </snippet:app-ports>
