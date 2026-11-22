# Keys, TTL and invalidation

## Key design
`<app-prefix>:<entity>:<schema-version>:<id>` → `referenceapp:orders:v1:0195f...` (`InstanceName` supplies the app prefix). Bump the version segment when the cached DTO shape changes; old keys simply expire.

## TTL
- Every key gets a TTL. Base TTL from the acceptable staleness; add random jitter (ReferenceApp: 5 min + 0–30 s) so entries created together do not expire together.
- L1 (in-process) TTL shorter than L2 (Redis) TTL.

## Invalidation
| Write pattern | Invalidation |
|---|---|
| Update/delete of one entity | `RemoveAsync(key)` after commit |
| Change affecting many keys (per customer) | tags (`RemoveByTagAsync`) or bump a version segment |
| Change made by another service | consume its integration event and remove keys |

## Enumerating keys
Use `SCAN` (cursor-based) via `IServer.KeysAsync(pattern:, pageSize:)`; skip replicas:

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Infrastructure/Caching/RedisDistributedLock.cs#redis-scan-keys -->
```csharp
/// <summary>Enumerates keys with SCAN (cursor-based, non-blocking). Never use KEYS in production.</summary>
public sealed class RedisKeyScanner(IConnectionMultiplexer redis)
{
    public async Task<IReadOnlyList<string>> ScanAsync(string pattern, int pageSize = 250)
    {
        var keys = new List<string>();
        foreach (var endpoint in redis.GetEndPoints())
        {
            var server = redis.GetServer(endpoint);
            if (server.IsReplica)
            {
                continue;
            }

            await foreach (var key in server.KeysAsync(pattern: pattern, pageSize: pageSize))
            {
                keys.Add(key.ToString());
            }
        }

        return keys;
    }
}
```

## Recommendations
- [Official] Never run `KEYS` against production Redis; use `SCAN` in batches for maintenance.
- [Convention] Versioned keys + TTL for every entry; jitter on TTL.
- [Convention] Invalidate after the database transaction commits, never before.
- [Official] Choose an eviction policy deliberately (`volatile-lru`/`allkeys-lru`) and monitor evictions.

## Pitfalls
- [Convention] Invalidate-then-write ordering bug: a concurrent reader repopulates the old value between invalidation and commit.
- [Convention] Pattern deletes with `SCAN` during peak traffic still cost CPU; prefer version bumps or tags.
- [Official] `noeviction` policy + keys without TTL → write errors once memory is full.

## Sources
- [Redis SCAN](https://redis.io/docs/latest/commands/scan/) — 2026-11-23
- [Redis KEYS (warning for production use)](https://redis.io/docs/latest/commands/keys/) — 2026-11-23
- [Redis key eviction policies](https://redis.io/docs/latest/develop/reference/eviction/) — 2026-11-23
- [Redis EXPIRE](https://redis.io/docs/latest/commands/expire/) — 2026-11-23
- [HybridCache tags and invalidation](https://learn.microsoft.com/aspnet/core/performance/caching/hybrid#remove-cache-entries) — 2026-11-23
