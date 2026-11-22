using Microsoft.Extensions.Caching.Hybrid;

namespace ReferenceApp.Application.Caching;

// <snippet:cache-keys-ttl>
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
// </snippet:cache-keys-ttl>
