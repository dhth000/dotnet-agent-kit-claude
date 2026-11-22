---
name: csharp
description: "Write and refactor modern, safe C# (C# 14 / .NET 10) for backend services: nullability, records and value objects, async/cancellation, concurrency primitives, type design, behaviour-preserving refactoring. USE FOR: writing or reviewing C# classes, fixing nullable warnings, async/await and CancellationToken flow, deadlocks or race conditions, choosing Channel/Parallel.ForEachAsync/SemaphoreSlim, processing many items with a cap on concurrent calls, sealing/record/struct decisions, rename/extract/move refactors. DO NOT USE FOR: solution/project layout or layering (use clean-architecture), MSBuild/NuGet/analyzer setup (use dotnet-build-setup), EF Core queries (use efcore), writing tests (use dotnet-testing)."
license: MIT
user-invocable: false
metadata:
  status: stable
  sources: "SRC_AARON/skills/csharp-coding-standards/** ; SRC_AARON/skills/csharp-nullable-reference-types/** ; SRC_AARON/skills/csharp-type-design-performance/SKILL.md ; SRC_AARON/skills/csharp-concurrency-patterns/SKILL.md ; SRC_MS/plugins/dotnet/skills/csharp-refactoring/** (snapshot 2026-11-23)"
---
# C# for .NET services

Modern C# conventions for application code (not reusable libraries). The always-on constraints live in rule `csharp-style.md`; this skill explains how to apply them and what to do when they conflict.

## When to use
- Writing new types, services or domain models in C#.
- Fixing nullable (`CS86xx`), async (`VSTHRD*`, `CA2016`, `CA1849`) or type-design warnings.
- Diagnosing deadlocks, thread-pool starvation, races, or choosing a concurrency primitive.
- Refactoring without changing behaviour (rename, extract, move, inline, merge).

## Workflow
1. Read the surrounding code and follow its local conventions (rule `brownfield-change.md`).
2. Decide the type shape with the decision tree below.
3. Make nullability explicit at boundaries; keep the interior non-nullable.
4. Thread `CancellationToken` and `TimeProvider` through every I/O path.
5. Build with analyzers on (`dotnet build -warnaserror` locally if CI does) and run the affected tests.

## Decision tree: what kind of type?
- Identity + lifecycle + invariants (Order) → `sealed class` with private setters and factory/behaviour methods.
- Immutable value compared by content (Money, Email) → `sealed record` (reference) or `readonly record struct` (small, ≤ ~16 bytes, no EF complex-type constraints).
- Data crossing a boundary (DTO, message, options) → `record` with `init`/`required`.
- Pure computation without state → `static` method/class.
- Needs polymorphism → interface + composition; an abstract base only for a real template (e.g. `AggregateRoot`).

Value object from the ReferenceApp (validation in the constructor, decimal for money):

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Domain/Orders/Money.cs#domain-money-value-object -->
```csharp
/// <summary>Immutable value object. Money is always decimal, never double/float.</summary>
public sealed record Money
{
    public Money(decimal amount, string currency)
    {
        if (amount < 0)
        {
            throw new DomainException("Amount cannot be negative.");
        }

        if (string.IsNullOrWhiteSpace(currency) || currency.Length != 3)
        {
            throw new DomainException("Currency must be a 3-letter ISO 4217 code.");
        }

        Amount = amount;
        Currency = currency.ToUpperInvariant();
    }

    public decimal Amount { get; }

    public string Currency { get; }

    public static Money Zero(string currency) => new(0m, currency);

    public Money Add(Money other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (other.Currency != Currency)
        {
            throw new DomainException($"Cannot add {other.Currency} to {Currency}.");
        }

        return new Money(Amount + other.Amount, Currency);
    }

    public Money Multiply(int factor) => new(Amount * factor, Currency);
}
```

## Decision tree: which concurrency tool?
- Waiting on I/O → `async`/`await` (default).
- Independent I/O calls → start tasks, then `await Task.WhenAll(...)` (bounded input only).
- CPU-bound or rate-limited batch → `Parallel.ForEachAsync` with `MaxDegreeOfParallelism`.
- Producer/consumer or background queue → `Channel<T>` (bounded, `FullMode = Wait`).
- Limit concurrent access to a resource → `SemaphoreSlim.WaitAsync(ct)` with `try/finally Release`.
- Periodic work in a host → `BackgroundService` + `PeriodicTimer` (resolve scoped services per tick).
- Cross-process mutual exclusion → database concurrency token or a distributed lock (skill `redis-caching`).

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Infrastructure/Idempotency/IdempotencyCleanupService.cs#background-periodic-cleanup -->
```csharp
/// <summary>
/// Hosted services are singletons: resolve the scoped DbContext through a new scope per run
/// (injecting it directly would be a captive dependency).
/// </summary>
public sealed partial class IdempotencyCleanupService(
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<IdempotencyCleanupService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await PurgeExpiredAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // A failed run must not kill the host; the next tick retries.
                LogPurgeFailed(logger, ex);
            }
        }
    }

    public async Task<int> PurgeExpiredAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderingDbContext>();
        var now = clock.GetUtcNow();
        return await db.IdempotencyRecords.Where(r => r.ExpiresAt <= now).ExecuteDeleteAsync(cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Idempotency key cleanup failed")]
    private static partial void LogPurgeFailed(ILogger logger, Exception exception);
}
```

## Recommendations
- [Official] Accept `CancellationToken` last in async signatures and pass it to every awaited call; do not default it in application code paths that always have one.
- [Official] Use `ArgumentNullException.ThrowIfNull` / `ArgumentException.ThrowIfNullOrWhiteSpace` for guard clauses.
- [Official] Use the `LoggerMessage` source generator or message templates for logs; never interpolate.
- [Convention] Return `IReadOnlyList<T>`/`IReadOnlyCollection<T>` from APIs; build with `List<T>` internally.
- [Opinion] Model expected business failures with exceptions mapped centrally (ReferenceApp: `DomainException` → 409). Alternative: a domain-specific result type (`PlaceOrderResult`) when failures are frequent and part of normal flow, or when callers must branch on many outcomes.
- [Opinion] Prefer explicit mapping methods over reflection mappers. Alternative: a source-generated mapper (Mapperly) for large DTO surfaces; avoid runtime-reflection mappers whose license or behaviour you have not vetted.

## Pitfalls
- [Official] `.Result`, `.Wait()`, `.GetAwaiter().GetResult()` on a request path → deadlocks/thread-pool starvation (VSTHRD002).
- [Official] `async void` methods crash the process on exceptions (VSTHRD100).
- [Official] Injecting a scoped service (e.g. `DbContext`) into a singleton or `BackgroundService` → captive dependency; use `IServiceScopeFactory`.
- [Official] Sharing one `DbContext` across parallel tasks → `InvalidOperationException` or corrupted state.
- [Official] `null!` / `!` to silence warnings hides real null paths; restructure or annotate instead.
- [Convention] `Task.Run` in ASP.NET Core request code only moves work to another pool thread; it adds overhead without freeing a thread.
- [Convention] Mutable `static` fields shared across requests cause cross-request data leaks and flaky tests.

## References
| Topic | File |
|---|---|
| Records, value objects, pattern matching, errors, mapping | [references/coding-standards.md](references/coding-standards.md) |
| Nullable reference types and attributes, incremental adoption | [references/nullable.md](references/nullable.md) |
| Sealing, structs, collections, `ValueTask`, `Span<T>` | [references/type-design-performance.md](references/type-design-performance.md) |
| async/await, Channels, `Parallel.ForEachAsync`, locks, background work | [references/concurrency.md](references/concurrency.md) |
| Behaviour-preserving refactoring workflow | [references/refactoring.md](references/refactoring.md) |

## Evidence
Each reference ends with `## Sources` (Microsoft Learn first). A/B results for this skill: `docs/eval-results.md#csharp`.

## Project overlay
If `.dotnet-agent-kit/overlays/csharp.md` exists in the target repository, read it and apply it on top of this skill. Overlays may add or tighten conventions; they never relax rule `security.md`.
