using Microsoft.Extensions.DependencyInjection;
using ReferenceApp.Api.Auth;
using ReferenceApp.Application.Orders;
using ReferenceApp.Infrastructure.Caching;
using ReferenceApp.Infrastructure.Persistence;
using ReferenceApp.IntegrationTests.Infrastructure;

namespace ReferenceApp.IntegrationTests.Caching;

public sealed class RedisTests(TestEnvironment environment) : IntegrationTest(environment)
{
    // <snippet:test-redis-cache-l2>
    [Fact]
    public async Task GetOrder_FirstRead_WritesVersionedKeyToRedis()
    {
        var app = await StartAsync(TestEnvironment.ProvidersUnderTest[0]);
        using var writer = Writer(app);
        var order = await ReadAsync<OrderDto>(await PostOrderAsync(writer, ValidRequest()));
        using var reader = app.CreateClientFor(Guid.NewGuid(), Permissions.OrdersRead);

        (await reader.GetAsync($"/api/v1/orders/{order.Id}", Ct)).EnsureSuccessStatusCode();

        var scanner = app.Services.GetRequiredService<RedisKeyScanner>();
        var expectedKey = $"referenceapp:orders:v1:{order.Id:N}";
        IReadOnlyList<string> keys = [];
        for (var attempt = 0; attempt < 20 && !keys.Contains(expectedKey); attempt++)
        {
            keys = await scanner.ScanAsync("referenceapp:orders:v1:*");
            await Task.Delay(100, Ct);
        }

        keys.ShouldContain(expectedKey);
    }
    // </snippet:test-redis-cache-l2>

    // <snippet:test-redis-lock>
    [Fact]
    public async Task TryAcquire_WhileHeld_ReturnsNullUntilReleased()
    {
        var app = await StartAsync(TestEnvironment.ProvidersUnderTest[0]);
        var locks = app.Services.GetRequiredService<RedisDistributedLock>();
        var resource = $"order-{Guid.NewGuid():N}";

        await using (var held = await locks.TryAcquireAsync(resource, TimeSpan.FromSeconds(30)))
        {
            held.ShouldNotBeNull();
            (await locks.TryAcquireAsync(resource, TimeSpan.FromSeconds(30))).ShouldBeNull();
        }

        await using var again = await locks.TryAcquireAsync(resource, TimeSpan.FromSeconds(30));
        again.ShouldNotBeNull();
    }
    // </snippet:test-redis-lock>
}
