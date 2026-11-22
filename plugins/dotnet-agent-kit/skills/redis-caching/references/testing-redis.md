# Testing Redis behaviour

Run a real Redis in a container (`new RedisBuilder("redis:7.4-alpine").Build()`, see skill `integration-testing`) and point the app at it with `ConnectionStrings:Redis`.

## What to test
- Cache population: after a read, the versioned key exists in Redis (L2).
- Invalidation: after a write, the key is gone and the next read returns new data.
- Lock semantics: second acquire fails while held, succeeds after release.

<!-- snippet: samples/ReferenceApp/tests/ReferenceApp.IntegrationTests/Caching/RedisTests.cs#test-redis-cache-l2 -->
```csharp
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
```

<!-- snippet: samples/ReferenceApp/tests/ReferenceApp.IntegrationTests/Caching/RedisTests.cs#test-redis-lock -->
```csharp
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
```

## Recommendations
- [Official] Use a real Redis container; in-memory fakes do not reproduce TTL, Lua or SCAN behaviour.
- [Convention] Use unique keys per test (GUIDs) instead of `FLUSHALL` when tests share one container.
- [Convention] Poll with a short bounded loop when an L2 write may complete asynchronously; never `Thread.Sleep`.
- [Convention] Test that the application still answers (from the database) when Redis is unavailable, if that is a requirement.

## Pitfalls
- [Convention] Asserting on L1 (in-process) state proves nothing about Redis; inspect Redis directly.
- [Convention] `FLUSHALL` between tests races with background writes from the previous test.

## Sources
- [Testcontainers Redis module](https://dotnet.testcontainers.org/modules/redis/) — 4.17 — 2026-11-23
- [Integration tests in ASP.NET Core](https://learn.microsoft.com/aspnet/core/test/integration-tests) — 2026-11-23
- [Redis SCAN](https://redis.io/docs/latest/commands/scan/) — 2026-11-23
