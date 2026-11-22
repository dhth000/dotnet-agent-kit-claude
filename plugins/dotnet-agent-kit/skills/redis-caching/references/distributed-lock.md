# Distributed locks with Redis

## Single-instance lock (what the ReferenceApp implements)
1. `SET locks:<resource> <random-token> NX PX <ttl>` — acquire only if absent, with expiry.
2. Do the work within the TTL.
3. Release with a Lua compare-and-delete so you never delete someone else's lock.

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Infrastructure/Caching/RedisDistributedLock.cs#redis-distributed-lock -->
```csharp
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
```

## Limits (read before relying on it)
- The lock **expires**: a holder paused longer than the TTL (GC, VM pause, slow I/O) keeps working while another instance acquires the lock.
- Failover: with async replication, a lock written to a primary that fails before replicating is lost.
- **Redlock** (N independent masters) reduces failover risk but still depends on timing assumptions; it is debated and not a safety guarantee.
- If correctness depends on mutual exclusion, the protected resource must check a **fencing token** (monotonic number issued with the lock, or a DB row version) and reject stale writers.

## Decision
| Need | Use |
|---|---|
| Avoid duplicate work (efficiency) | Redis lock as above |
| Prevent double-processing of a message | inbox/idempotent consumer (skill `masstransit`) |
| Prevent conflicting updates to a row | DB optimistic concurrency token (skill `efcore`) |
| One job runner across instances | DB-based lease/row lock, or a scheduler with singleton semantics |

## Recommendations
- [Official] Acquire with `SET NX PX` and a unique token; release with compare-and-delete (Lua).
- [Official] Keep TTL longer than the worst-case critical section; do not extend blindly.
- [Convention] Use Redis locks for efficiency only; for correctness add fencing or use the database.
- [Opinion] Hand-written lock (ReferenceApp, ~30 lines). Alternative: a maintained library (e.g. a Redlock implementation) when you need multi-master locking, accepting its timing assumptions.

## Pitfalls
- [Official] `DEL` without checking the token releases another holder's lock.
- [Official] `SETNX` followed by a separate `EXPIRE` is not atomic; a crash in between leaves a lock forever.
- [Convention] Treating "acquired the lock" as proof nobody else is writing.

## Sources
- [Redis: distributed locks pattern](https://redis.io/docs/latest/develop/use/patterns/distributed-locks/) — 2026-11-23
- [Redis SET (NX, PX options)](https://redis.io/docs/latest/commands/set/) — 2026-11-23
- [Martin Kleppmann: How to do distributed locking (fencing tokens)](https://martin.kleppmann.com/2016/02/08/how-to-do-distributed-locking.html) — 2026-11-23
- [StackExchange.Redis scripting](https://github.com/StackExchange/StackExchange.Redis/blob/main/docs/Scripting.md) — 2026-11-23
