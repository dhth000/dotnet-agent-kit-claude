# Concurrency in .NET services

Start with `async`/`await`; escalate only for a concrete need. Prefer designs without shared mutable state (immutable data, one owner per state, database concurrency tokens).

## Escalation ladder
1. `async`/`await` for I/O. `Task.WhenAll` for a small, fixed set of independent calls.
2. `Parallel.ForEachAsync(items, new ParallelOptions { MaxDegreeOfParallelism = n, CancellationToken = ct }, ...)` for batches.
3. `Channel.CreateBounded<T>(new BoundedChannelOptions(capacity) { FullMode = BoundedChannelFullMode.Wait })` for producer/consumer and background queues; a `BackgroundService` reads with `ReadAllAsync(ct)`.
4. `SemaphoreSlim` (`await WaitAsync(ct)`; `Release()` in `finally`) to cap concurrent access to a resource.
5. `lock` only for tiny in-memory critical sections with no `await` inside (the compiler forbids `await` in `lock`).
6. Across processes: optimistic concurrency in the database, or a distributed lock with a fencing token (skill `redis-caching`).

Periodic background work resolves scoped services per iteration (example in SKILL.md: `IdempotencyCleanupService`).

## Diagnosing deadlocks and starvation
- Symptoms: requests hang under load, thread count climbs, `dotnet-counters` shows ThreadPool queue length growing.
- Search: `rg -n "\.Result\b|\.Wait\(\)|GetAwaiter\(\)\.GetResult\(\)" --type cs` and analyzer warnings VSTHRD002/VSTHRD103/CA1849.
- Fix by making the call chain async to the top; never by `Task.Run(...).Result`.

## Recommendations
- [Official] Use `PeriodicTimer` (with `TimeProvider`) instead of `Timer` callbacks for async periodic work.
- [Official] Use `System.Collections.Concurrent` types only for simple shared caches; prefer ownership over sharing.
- [Official] Link cancellation for timeouts: `CancellationTokenSource.CreateLinkedTokenSource(ct)` + `CancelAfter`.
- [Official] Catch exceptions inside a `BackgroundService` loop; an unhandled exception stops the host by default (.NET 6+).
- [Convention] Bound every queue and every degree of parallelism; unbounded fan-out moves the bottleneck to the database or downstream API.

## Pitfalls
- [Official] `ConcurrentBag`/`List<T>` mutated from `Parallel.ForEachAsync` without synchronization → lost items (use a thread-safe collection or return results).
- [Official] `SemaphoreSlim.Wait()` (sync) inside async code blocks a thread; use `WaitAsync`.
- [Official] `async` lambdas passed to APIs expecting `Action` become `async void`.
- [Convention] `ContinueWith` for sequencing ignores the synchronization context and complicates error handling; use `await`.

## Sources
- [Task-based asynchronous pattern](https://learn.microsoft.com/dotnet/standard/asynchronous-programming-patterns/task-based-asynchronous-pattern-tap) — 2026-11-23
- [System.Threading.Channels](https://learn.microsoft.com/dotnet/core/extensions/channels) — .NET 10 — 2026-11-23
- [Parallel.ForEachAsync](https://learn.microsoft.com/dotnet/api/system.threading.tasks.parallel.foreachasync) — .NET 10 — 2026-11-23
- [Background tasks with hosted services](https://learn.microsoft.com/aspnet/core/fundamentals/host/hosted-services) — ASP.NET Core 10 — 2026-11-23
- [Unhandled BackgroundService exceptions stop the host](https://learn.microsoft.com/dotnet/core/compatibility/core-libraries/6.0/hosting-exception-handling) — 2026-11-23
- [Debug ThreadPool starvation](https://learn.microsoft.com/dotnet/core/diagnostics/debug-threadpool-starvation) — 2026-11-23
- [PeriodicTimer](https://learn.microsoft.com/dotnet/api/system.threading.periodictimer) — .NET 10 — 2026-11-23
- Port: SRC_AARON/skills/csharp-concurrency-patterns/SKILL.md (levels 1–3 and anti-patterns kept; actor/stream/Rx levels removed), snapshot 2026-11-23
