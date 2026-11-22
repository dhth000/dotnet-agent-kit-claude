using ReferenceApp.Domain.Common;

namespace ReferenceApp.Domain.Orders;

public sealed record OrderPlacedDomainEvent(Guid OrderId, Guid CustomerId, Money Total, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record OrderCancelledDomainEvent(Guid OrderId, DateTimeOffset OccurredAt) : IDomainEvent;
