# HybridCache

`Microsoft.Extensions.Caching.Hybrid` (GA since 9.3; 10.x for .NET 10): L1 in-process memory + optional L2 `IDistributedCache` (Redis), with request coalescing so only one caller runs the factory per key.

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Infrastructure/Caching/CachingExtensions.cs#hybridcache-redis-setup -->
```csharp
public static IServiceCollection AddCaching(this IServiceCollection services, IConfiguration configuration)
{
    var redis = configuration.GetConnectionString("Redis");
    if (!string.IsNullOrWhiteSpace(redis))
    {
        // One multiplexer per process: it is thread-safe and expensive to create.
        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var options = ConfigurationOptions.Parse(redis);
            options.AbortOnConnectFail = false;
            options.ConnectTimeout = 5_000;
            options.SyncTimeout = 2_000;
            return ConnectionMultiplexer.Connect(options);
        });

        // IDistributedCache over the same multiplexer becomes HybridCache's L2.
        services.AddStackExchangeRedisCache(o => o.InstanceName = "referenceapp:");
        services.AddOptions<RedisCacheOptions>()
            .Configure<IConnectionMultiplexer>((o, mux) => o.ConnectionMultiplexerFactory = () => Task.FromResult(mux));

        services.AddSingleton<RedisDistributedLock>();
        services.AddSingleton<RedisKeyScanner>();
    }

    services.AddHybridCache(o =>
    {
        o.MaximumPayloadBytes = 1024 * 1024;
        o.DefaultEntryOptions = new HybridCacheEntryOptions
        {
            Expiration = TimeSpan.FromMinutes(5),
            LocalCacheExpiration = TimeSpan.FromMinutes(1),
        };
    });
    return services;
}
```

Usage: `GetOrCreateAsync(key, state, factory, options, tags, ct)` (see SKILL.md); invalidate with `RemoveAsync(key)` or `RemoveByTagAsync(tag)`:

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Application/Orders/OrderService.cs#app-cache-invalidate -->
```csharp
// Invalidate after the write commits; the next read repopulates from the database.
await cache.RemoveAsync(CacheKeys.Order(id), cancellationToken);
```

## Recommendations
- [Official] Use the stateful overload `GetOrCreateAsync(key, state, static (s, ct) => ...)` to avoid closure allocations.
- [Official] Set `Expiration` (L2) and `LocalCacheExpiration` (L1) explicitly; L1 shorter than L2 limits cross-instance staleness.
- [Official] Cap entry size with `MaximumPayloadBytes`; large values belong in storage, not cache.
- [Official] Use tags to invalidate groups (e.g. per customer) when keys are not enumerable.
- [Convention] Cache immutable DTO records; never EF entities (tracked state, lazy navigations).

## Pitfalls
- [Official] L1 is per instance: after `RemoveAsync` on instance A, instance B may serve its L1 copy until `LocalCacheExpiration`.
- [Official] Values must be serializable by the configured serializer (System.Text.Json by default for non-string/byte[] types).
- [Convention] Passing `CancellationToken.None` to the factory hides request aborts; flow the token.

## Sources
- [HybridCache library in ASP.NET Core](https://learn.microsoft.com/aspnet/core/performance/caching/hybrid) — 10.x — 2026-11-23
- [HybridCache API reference](https://learn.microsoft.com/dotnet/api/microsoft.extensions.caching.hybrid.hybridcache) — 2026-11-23
- [Caching guidance (cache-aside)](https://learn.microsoft.com/azure/architecture/patterns/cache-aside) — 2026-11-23
