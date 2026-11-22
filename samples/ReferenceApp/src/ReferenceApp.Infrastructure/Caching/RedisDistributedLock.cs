using StackExchange.Redis;

namespace ReferenceApp.Infrastructure.Caching;

// <snippet:redis-distributed-lock>
/// <summary>
/// Single-instance Redis lock: SET key token NX PX ttl, release only if the token still matches.
/// Advisory only: a paused holder can outlive its TTL. When correctness depends on mutual
/// exclusion, also pass a fencing token (e.g. a DB row version) to the protected resource.
/// </summary>
public sealed class RedisDistributedLock(IConnectionMultiplexer redis)
{
    private const string ReleaseScript =
        "if redis.call('get', KEYS[1]) == ARGV[1] then return redis.call('del', KEYS[1]) else return 0 end";

    public async Task<RedisLockHandle?> TryAcquireAsync(string resource, TimeSpan ttl)
    {
        var db = redis.GetDatabase();
        var key = new RedisKey($"locks:{resource}");
        var token = Guid.NewGuid().ToString("N");
        var acquired = await db.StringSetAsync(key, token, ttl, When.NotExists);
        return acquired ? new RedisLockHandle(db, key, token) : null;
    }

    public sealed class RedisLockHandle(IDatabase db, RedisKey key, string token) : IAsyncDisposable
    {
        public string Token => token;

        public async ValueTask DisposeAsync() =>
            await db.ScriptEvaluateAsync(ReleaseScript, [key], [token]);
    }
}
// </snippet:redis-distributed-lock>

// <snippet:redis-scan-keys>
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
// </snippet:redis-scan-keys>
