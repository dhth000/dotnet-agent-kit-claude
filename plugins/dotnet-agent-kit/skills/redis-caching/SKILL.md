---
name: redis-caching
description: "Caching and coordination with Redis in .NET services: HybridCache (L1 memory + L2 Redis, stampede protection) for cache-aside, IDistributedCache and StackExchange.Redis IConnectionMultiplexer, key naming with versions, TTL with jitter, invalidation on write, SCAN instead of KEYS, distributed locks (SET NX PX with token release) and their limits (Redlock, fencing tokens), testing with a Redis container. USE FOR: adding a cache to a read path, stale data after updates, cache stampede, Redis timeouts/connection setup, keys without TTL, deleting keys by pattern, mutual exclusion across instances, making a scheduled job run on only one instance. DO NOT USE FOR: EF Core query tuning (use efcore), HTTP response idempotency (use aspnetcore-webapi), message de-duplication (use masstransit)."
license: MIT
user-invocable: false
metadata:
  status: stable
  sources: "New content (no port)."
---
# Redis caching and coordination

Examples: `src/ReferenceApp.Infrastructure/Caching` and `OrderService.GetOrderAsync`.

## When to use
- A read path is hot and tolerates bounded staleness.
- Data served from cache is stale after writes, or many requests miss at once (stampede).
- Redis connection/timeout problems, unbounded key growth, `KEYS` usage.
- Several instances must not run the same job/operation concurrently.

## Workflow: add a cache to a read path
1. Confirm the read is hot and staleness is acceptable (how stale, for whom).
2. Use `HybridCache.GetOrCreateAsync` with a versioned key and explicit TTL (+ jitter).
3. Invalidate on every write that changes the cached data (after commit).
4. Cache DTOs (serializable records), never tracked entities.
5. Test: first read populates L2 (Redis), a write invalidates it.

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Application/Orders/OrderService.cs#app-cache-aside -->
```csharp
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
```

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Application/Caching/CacheKeys.cs#cache-keys-ttl -->
```csharp
public static class CacheKeys
{
    // Version segment ("v1") lets a DTO shape change invalidate old entries without flushing Redis.
    public static string Order(Guid id) => $"orders:v1:{id:N}";
}

public static class CachePolicies
{
    private static readonly TimeSpan OrderTtl = TimeSpan.FromMinutes(5);

    /// <summary>Every entry gets a TTL; jitter spreads expirations to avoid synchronized misses.</summary>
    public static HybridCacheEntryOptions OrderEntry() => new()
    {
        Expiration = OrderTtl + TimeSpan.FromSeconds(Random.Shared.Next(0, 30)),
        LocalCacheExpiration = TimeSpan.FromMinutes(1),
    };
}
```

## Decision tree
- Cache-aside for app data → `HybridCache` (default; GA in Microsoft.Extensions.Caching.Hybrid).
- Need raw Redis structures (sets, counters, streams, Lua) → `IConnectionMultiplexer` (singleton).
- Only need a shared byte cache without L1 → `IDistributedCache` (rare; HybridCache wraps it).
- Must prevent duplicate work across instances → database constraint/concurrency token first; Redis lock only for efficiency, with fencing if correctness depends on it.
- Delete many keys → versioned keys/tags or `SCAN` in batches; never `KEYS`.

## Recommendations
- [Official] Use `HybridCache` for cache-aside: it coalesces concurrent misses for the same key (stampede protection).
- [Official] Register one `IConnectionMultiplexer` per process (singleton) and reuse it for `IDistributedCache`.
- [Convention] Every key has a TTL; add jitter to spread expirations.
- [Convention] Put a schema version in keys (`orders:v1:{id}`) so DTO changes do not deserialize old shapes.
- [Convention] Invalidate (remove) on write after the database commit; do not update cache and DB "in parallel".
- [Opinion] Remove-on-write (ReferenceApp). Alternative: write-through (set the new value after commit) when reads immediately follow writes and the value is cheap to compute.

## Pitfalls
- [Official] `KEYS pattern` blocks Redis (O(N) on the whole keyspace); use `SCAN` (`IServer.KeysAsync` pages with SCAN).
- [Official] Creating a `ConnectionMultiplexer` per request exhausts connections and adds latency.
- [Convention] Keys without TTL grow memory until eviction kicks in and evicts the wrong keys.
- [Convention] Caching nulls for "not found" for minutes hides newly created rows; keep negative caching short or skip it.
- [Convention] A Redis lock without fencing is not a correctness guarantee (GC pauses, failover).

## References
| Topic | File |
|---|---|
| HybridCache setup and usage | [references/hybridcache.md](references/hybridcache.md) |
| IDistributedCache, StackExchange.Redis, timeouts | [references/distributed-cache-and-multiplexer.md](references/distributed-cache-and-multiplexer.md) |
| Keys, TTL, jitter, invalidation, SCAN | [references/keys-ttl-invalidation.md](references/keys-ttl-invalidation.md) |
| Distributed locks and their limits | [references/distributed-lock.md](references/distributed-lock.md) |
| Testing with a Redis container | [references/testing-redis.md](references/testing-redis.md) |

## Evidence
Sources at the end of each reference. A/B results: `docs/eval-results.md#redis-caching`.

## Project overlay
If `.dotnet-agent-kit/overlays/redis-caching.md` exists in the target repository, read it and apply it on top of this skill (e.g. key prefixes, TTL policy). Overlays never relax rule `security.md`.
