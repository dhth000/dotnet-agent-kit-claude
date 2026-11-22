---
paths:
  - "**/*.cs"
---
# C# style and runtime safety

Applies to every C# file. Labels: [Official] vendor docs/standard · [Convention] common practice with a source · [Team choice] decided for this kit · [Opinion] debatable, alternative given.

## Language
- [Official] Keep `<Nullable>enable</Nullable>`; fix warnings instead of adding `!` or `#nullable disable`. Null-forgiving hides real NREs.
- [Official] Use file-scoped namespaces (`namespace X;`).
- [Convention] Mark classes `sealed` unless designed for inheritance; enables devirtualization and makes intent explicit.
- [Official] Use `record` (or `readonly record struct`) for value objects, DTOs and messages; keep them immutable (`init`).
- [Official] Store money as `decimal`, never `double`/`float`. Binary floating point cannot represent most decimal fractions.
- [Team choice] Name async methods `...Async`, except xUnit test methods. Reason: VSTHRD200 stays on for production code only.

## Async
- [Official] Async end to end: never `.Result`, `.Wait()` or `.GetAwaiter().GetResult()` outside `Main`/top-level statements. Sync-over-async deadlocks and starves the thread pool.
- [Official] Accept a `CancellationToken` in every async public method that does I/O and pass it to every callee (CA2016).
- [Official] No `async void` except event handlers (VSTHRD100).
- [Official] Do not share a `DbContext` across concurrent operations; it is not thread-safe.
- [Convention] Bound parallelism with `Parallel.ForEachAsync`, `Channel<T>` or `SemaphoreSlim`; never unbounded `Task.WhenAll` over user-sized input.

## Time and state
- [Official] Inject `TimeProvider`; never call `DateTime.Now`/`DateTime.UtcNow`/`DateTimeOffset.UtcNow` in business code. Makes time testable (`FakeTimeProvider`).
- [Convention] Prefer `DateTimeOffset` for instants; store UTC.
- [Convention] No static mutable state (static fields assigned after startup, static caches without thread-safety). It leaks between requests and tests.

## Dependency injection
- [Team choice] Each layer exposes one `Add<Layer>()` / `Add<Feature>()` extension on `IServiceCollection`; `Program.cs` only composes them. Reason: registrations live next to implementations.
- [Official] No captive dependencies: a singleton must not depend on a scoped/transient service (enable `ValidateScopes`/`ValidateOnBuild`, on by default in Development).
- [Official] Bind settings with the Options pattern: `AddOptions<T>().Bind(...).ValidateDataAnnotations().ValidateOnStart()`. Fails at startup, not on first use.
- [Convention] Never resolve services from `IServiceProvider` inside business code (service locator); inject what you need.

## Exceptions and logging
- [Convention] Throw specific exceptions; never `catch (Exception)` without rethrow or a documented boundary (middleware, message consumer).
- [Official] Use structured logging with message templates (`"Order {OrderId} placed"`), never string interpolation in log calls.

Details: skill `csharp` (also `dotnet-build-setup` for analyzers).

## Sources
- [C# coding conventions](https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/coding-conventions) — .NET 10 docs — 2026-11-23
- [Nullable reference types](https://learn.microsoft.com/dotnet/csharp/nullable-references) — C# 14 — 2026-11-23
- [Async best practices (ASP.NET Core)](https://learn.microsoft.com/aspnet/core/fundamentals/best-practices) — ASP.NET Core 10 — 2026-11-23
- [CA2016: Forward the CancellationToken](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca2016) — .NET 10 — 2026-11-23
- [vs-threading analyzers (VSTHRD002/100/200)](https://github.com/microsoft/vs-threading/blob/main/doc/analyzers/index.md) — 18.12 — 2026-11-23
- [TimeProvider](https://learn.microsoft.com/dotnet/standard/datetime/timeprovider-overview) — .NET 10 — 2026-11-23
- [Dependency injection guidelines](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection-guidelines) — .NET 10 — 2026-11-23
- [Options pattern](https://learn.microsoft.com/dotnet/core/extensions/options) — .NET 10 — 2026-11-23
- [DbContext lifetime and threading](https://learn.microsoft.com/ef/core/dbcontext-configuration/) — EF Core 10 — 2026-11-23
- [High-performance logging / message templates](https://learn.microsoft.com/dotnet/core/extensions/logging) — .NET 10 — 2026-11-23
- [Floating-point numeric types](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/floating-point-numeric-types) — C# 14 — 2026-11-23
