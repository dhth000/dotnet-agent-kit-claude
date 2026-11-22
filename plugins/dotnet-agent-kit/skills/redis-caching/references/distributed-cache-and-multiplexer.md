# IDistributedCache and StackExchange.Redis

## Connection
- One `IConnectionMultiplexer` per process (thread-safe, multiplexes commands). The ReferenceApp registers it as a singleton and hands it to `AddStackExchangeRedisCache` through `ConnectionMultiplexerFactory` (see `hybridcache-redis-setup` in `hybridcache.md`).
- Options worth setting: `AbortOnConnectFail = false` (keep retrying in the background), `ConnectTimeout`, `SyncTimeout`/`AsyncTimeout`, TLS (`ssl=true`) and credentials from configuration (never hardcoded).
- Azure Cache for Redis / managed Redis: prefer Entra ID authentication where available; otherwise access keys from Key Vault.

## Timeouts (`RedisTimeoutException`)
Typical causes, in order: thread-pool starvation in the app (sync-over-async), large values, slow commands (`KEYS`, big `SMEMBERS`), network/bandwidth limits, server CPU. Read the exception text (`qs`, `in`, `mgr`, `IOCP`, `WORKER` counters) before raising timeouts.

## Recommendations
- [Official] Reuse a single multiplexer; never `Connect` per operation.
- [Official] Use async APIs (`StringGetAsync`, `ScriptEvaluateAsync`); sync calls block thread-pool threads.
- [Official] Keep values small (KB, not MB); compress or store elsewhere when large.
- [Convention] Use `InstanceName`/key prefixes per application to share a Redis safely.
- [Convention] Treat the cache as optional: on Redis failure, fall back to the source (HybridCache does) and alert.

## Pitfalls
- [Official] `ConnectionMultiplexer.Connect` inside a request path adds seconds of latency on first call and leaks connections.
- [Official] Raising `SyncTimeout` hides thread-pool starvation instead of fixing it.
- [Convention] Using Redis as the system of record for data you cannot lose without persistence/replication configured.

## Sources
- [StackExchange.Redis basics (multiplexer reuse)](https://github.com/StackExchange/StackExchange.Redis/blob/main/docs/Basics.md) — 2026-11-23
- [StackExchange.Redis configuration options](https://github.com/StackExchange/StackExchange.Redis/blob/main/docs/Configuration.md) — 2026-11-23
- [Investigating timeout exceptions](https://github.com/StackExchange/StackExchange.Redis/blob/main/docs/Timeouts.md) — 2026-11-23
- [Distributed caching in ASP.NET Core (Redis)](https://learn.microsoft.com/aspnet/core/performance/caching/distributed) — 2026-11-23
- [Azure Cache for Redis best practices: connection resilience](https://learn.microsoft.com/azure/azure-cache-for-redis/cache-best-practices-connection) — 2026-11-23
