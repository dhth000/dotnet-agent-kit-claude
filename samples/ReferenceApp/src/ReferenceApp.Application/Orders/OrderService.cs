using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;
using ReferenceApp.Application.Abstractions;
using ReferenceApp.Application.Caching;
using ReferenceApp.Contracts.Orders;
using ReferenceApp.Domain.Orders;

namespace ReferenceApp.Application.Orders;

/// <summary>Use cases for orders. A plain application service: no mediator, no command/query bus.</summary>
public sealed partial class OrderService(
    IOrderingDbContext db,
    IIntegrationEventPublisher publisher,
    HybridCache cache,
    TimeProvider clock,
    ILogger<OrderService> logger)
{
    // <snippet:app-order-service>
    public async Task<OrderDto> PlaceOrderAsync(PlaceOrderInput input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        var now = clock.GetUtcNow();
        var lines = input.Lines
            .Select(l => new OrderLineSpec(l.Sku, l.Quantity, new Money(l.UnitPrice, l.Currency)))
            .ToList();

        var order = Order.Place(input.CustomerId, lines, now);
        db.Orders.Add(order);

        // Bus outbox: the message is stored by the same SaveChangesAsync (one transaction, no dual write).
        await publisher.PublishAsync(
            new OrderPlaced
            {
                OrderId = order.Id,
                CustomerId = order.CustomerId,
                TotalAmount = order.Total.Amount,
                Currency = order.Total.Currency,
                PlacedAt = order.PlacedAt,
            },
            cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        order.ClearDomainEvents();

        LogOrderPlaced(logger, order.Id);
        return ToDto(order);
    }
    // </snippet:app-order-service>

    // <snippet:app-cache-aside>
    public async Task<OrderDto?> GetOrderAsync(Guid id, CancellationToken cancellationToken)
    {
        // HybridCache: L1 memory + L2 Redis, with built-in stampede protection.
        return await cache.GetOrCreateAsync(
            CacheKeys.Order(id),
            (db, id),
            static async (state, ct) => await state.db.Orders
                .AsNoTracking()
                .Where(o => o.Id == state.id)
                .Select(o => new OrderDto(
                    o.Id,
                    o.CustomerId,
                    o.Status,
                    o.Total.Amount,
                    o.Total.Currency,
                    o.PlacedAt,
                    o.Lines.Select(l => new OrderLineDto(l.Sku, l.Quantity, l.UnitPrice.Amount)).ToList()))
                .SingleOrDefaultAsync(ct),
            CachePolicies.OrderEntry(),
            cancellationToken: cancellationToken);
    }
    // </snippet:app-cache-aside>

    // <snippet:app-paged-projection>
    public async Task<PagedResult<OrderSummaryDto>> ListOrdersAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Orders.AsNoTracking().TagWith("OrderService.ListOrders"); // findable in SQL logs
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(o => o.PlacedAt)
            .ThenBy(o => o.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new OrderSummaryDto(o.Id, o.Status, o.Total.Amount, o.Total.Currency, o.PlacedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<OrderSummaryDto>(items, page, pageSize, total);
    }
    // </snippet:app-paged-projection>

    // <snippet:app-keyset-pagination>
    /// <summary>Keyset (seek) pagination: stable cost for deep pages, unlike OFFSET.</summary>
    public async Task<KeysetPage<OrderSummaryDto>> ListOrdersAfterAsync(
        DateTimeOffset? afterPlacedAt,
        Guid? afterId,
        int pageSize,
        CancellationToken cancellationToken)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.Orders.AsNoTracking();
        if (afterPlacedAt is { } placedAt && afterId is { } id)
        {
            query = query.Where(o => o.PlacedAt < placedAt || (o.PlacedAt == placedAt && o.Id > id));
        }

        var items = await query
            .OrderByDescending(o => o.PlacedAt)
            .ThenBy(o => o.Id)
            .Take(pageSize)
            .Select(o => new OrderSummaryDto(o.Id, o.Status, o.Total.Amount, o.Total.Currency, o.PlacedAt))
            .ToListAsync(cancellationToken);

        var last = items.Count == pageSize ? items[^1] : null;
        return new KeysetPage<OrderSummaryDto>(items, last?.PlacedAt, last?.Id);
    }
    // </snippet:app-keyset-pagination>

    public async Task<OrderDto> CancelOrderAsync(Guid id, CancellationToken cancellationToken)
    {
        var order = await db.Orders.Include(o => o.Lines).SingleOrDefaultAsync(o => o.Id == id, cancellationToken)
            ?? throw new OrderNotFoundException(id);

        var now = clock.GetUtcNow();
        order.Cancel(now);
        await publisher.PublishAsync(new OrderCancelled { OrderId = order.Id, CancelledAt = now }, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        order.ClearDomainEvents();

        // <snippet:app-cache-invalidate>
        // Invalidate after the write commits; the next read repopulates from the database.
        await cache.RemoveAsync(CacheKeys.Order(id), cancellationToken);
        // </snippet:app-cache-invalidate>
        return ToDto(order);
    }

    // <snippet:app-idempotent-mark-paid>
    /// <summary>Safe to call more than once for the same order (at-least-once delivery).</summary>
    public async Task<bool> MarkPaidAsync(Guid id, CancellationToken cancellationToken)
    {
        var order = await db.Orders.SingleOrDefaultAsync(o => o.Id == id, cancellationToken)
            ?? throw new OrderNotFoundException(id);

        if (!order.MarkPaid())
        {
            LogDuplicatePayment(logger, id);
            return false;
        }

        await db.SaveChangesAsync(cancellationToken);
        await cache.RemoveAsync(CacheKeys.Order(id), cancellationToken);
        return true;
    }
    // </snippet:app-idempotent-mark-paid>

    public async Task<Guid?> GetOrderOwnerAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Orders.AsNoTracking()
            .Where(o => o.Id == id)
            .Select(o => (Guid?)o.CustomerId)
            .SingleOrDefaultAsync(cancellationToken);

    private static OrderDto ToDto(Order order) => new(
        order.Id,
        order.CustomerId,
        order.Status,
        order.Total.Amount,
        order.Total.Currency,
        order.PlacedAt,
        order.Lines.Select(l => new OrderLineDto(l.Sku, l.Quantity, l.UnitPrice.Amount)).ToList());

    [LoggerMessage(Level = LogLevel.Information, Message = "Order {OrderId} placed")]
    private static partial void LogOrderPlaced(ILogger logger, Guid orderId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Order {OrderId} already paid; duplicate message ignored")]
    private static partial void LogDuplicatePayment(ILogger logger, Guid orderId);
}
