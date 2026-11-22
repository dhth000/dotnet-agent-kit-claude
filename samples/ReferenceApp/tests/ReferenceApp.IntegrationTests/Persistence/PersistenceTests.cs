using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReferenceApp.Application.Orders;
using ReferenceApp.Domain.Orders;
using ReferenceApp.Infrastructure.Idempotency;
using ReferenceApp.Infrastructure.Persistence;
using ReferenceApp.IntegrationTests.Infrastructure;

namespace ReferenceApp.IntegrationTests.Persistence;

/// <summary>Runs against real PostgreSQL and SQL Server: an in-memory provider would hide these behaviours.</summary>
public sealed class PersistenceTests(TestEnvironment environment) : IntegrationTest(environment)
{
    // <snippet:test-concurrency-conflict>
    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task SaveChanges_StaleOrder_ThrowsDbUpdateConcurrencyException(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        var orderId = await SeedOrderAsync(app);
        await using var scope1 = app.Services.CreateAsyncScope();
        await using var scope2 = app.Services.CreateAsyncScope();
        var db1 = scope1.ServiceProvider.GetRequiredService<OrderingDbContext>();
        var db2 = scope2.ServiceProvider.GetRequiredService<OrderingDbContext>();
        var first = await db1.Orders.SingleAsync(o => o.Id == orderId, Ct);
        var second = await db2.Orders.SingleAsync(o => o.Id == orderId, Ct);

        first.MarkPaid();
        await db1.SaveChangesAsync(Ct);
        second.Cancel(app.Clock.GetUtcNow());

        await Should.ThrowAsync<DbUpdateConcurrencyException>(() => db2.SaveChangesAsync(Ct));
    }
    // </snippet:test-concurrency-conflict>

    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task MarkPaid_CalledTwice_SecondCallReturnsFalse(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        var orderId = await SeedOrderAsync(app);
        await using var scope = app.Services.CreateAsyncScope();
        var orders = scope.ServiceProvider.GetRequiredService<OrderService>();

        (await orders.MarkPaidAsync(orderId, Ct)).ShouldBeTrue();
        (await orders.MarkPaidAsync(orderId, Ct)).ShouldBeFalse();
    }

    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task ExecuteInTransaction_WithRetryStrategy_Commits(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderingDbContext>();

        await db.ExecuteInTransactionAsync(
            _ =>
            {
                db.Orders.Add(NewOrder(app));
                return Task.CompletedTask;
            },
            Ct);

        (await WithDbAsync(app, d => d.Orders.CountAsync(Ct))).ShouldBe(1);
    }

    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task ListOrdersAfter_Keyset_ReturnsNextPageWithoutOverlap(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        for (var i = 0; i < 5; i++)
        {
            await SeedOrderAsync(app);
            app.Clock.Advance(TimeSpan.FromSeconds(1));
        }

        await using var scope = app.Services.CreateAsyncScope();
        var orders = scope.ServiceProvider.GetRequiredService<OrderService>();
        var page1 = await orders.ListOrdersAfterAsync(null, null, 3, Ct);
        var page2 = await orders.ListOrdersAfterAsync(page1.NextPlacedAt, page1.NextId, 3, Ct);

        page1.Items.Count.ShouldBe(3);
        page2.Items.Count.ShouldBe(2);
        page1.Items.Select(o => o.Id).Intersect(page2.Items.Select(o => o.Id)).ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(TestEnvironment.Providers), MemberType = typeof(TestEnvironment))]
    public async Task PurgeExpired_RemovesOnlyExpiredIdempotencyKeys(DatabaseProvider provider)
    {
        var app = await StartAsync(provider);
        using var client = Writer(app);
        await PostOrderAsync(client, ValidRequest(), "old-key");
        app.Clock.Advance(TimeSpan.FromHours(25));
        await PostOrderAsync(client, ValidRequest(), "new-key");

        // Advancing a FakeTimeProvider also fires the hosted service's PeriodicTimer, so the purge may already
        // have run; calling it again must be harmless.
        await app.Services.GetRequiredService<IdempotencyCleanupService>().PurgeExpiredAsync(Ct);

        (await WithDbAsync(app, db => db.IdempotencyRecords.CountAsync(Ct))).ShouldBe(1);
    }

    private static Order NewOrder(ReferenceAppFactory app) =>
        Order.Place(Guid.NewGuid(), [new OrderLineSpec("SKU-1", 1, new Money(10m, "EUR"))], app.Clock.GetUtcNow());

    private static Task<Guid> SeedOrderAsync(ReferenceAppFactory app) => WithDbAsync(app, async db =>
    {
        var order = NewOrder(app);
        db.Orders.Add(order);
        await db.SaveChangesAsync(Ct);
        return order.Id;
    });
}
