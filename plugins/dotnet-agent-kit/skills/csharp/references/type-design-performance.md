# Type design for performance

Optimize where a profiler or benchmark shows a hot path; otherwise prefer clarity. These choices are cheap and safe by default.

| Use | When |
|---|---|
| `sealed class` | Default for classes not designed for inheritance |
| `readonly record struct` | Small (≤ ~16 bytes), immutable, short-lived values |
| `record` / `sealed record` | DTOs, messages, value objects mapped by EF as complex types |
| `static` pure method | Calculation without state |
| `IReadOnlyList<T>` return | API boundary collections |
| `FrozenDictionary`/`FrozenSet` | Lookup tables built once at startup |
| `ValueTask<T>` | Hot paths that usually complete synchronously (cache hits) |
| `Span<T>`/`ArrayPool<T>` | Parsing/buffers in measured hot paths |

## Recommendations
- [Convention] Seal classes by default; it communicates intent and lets the JIT devirtualize calls.
- [Official] Make structs `readonly` to avoid defensive copies.
- [Official] Materialize a LINQ query once at the end (`.ToList()` last); for EF Core, project before materializing.
- [Official] Use `ValueTask` only when measurements show `Task` allocations matter; never await a `ValueTask` twice.
- [Official] Use `FrozenDictionary` for read-mostly lookup data created at startup.
- [Convention] Return `IEnumerable<T>` only when lazy evaluation is intended and the caller owns enumeration; otherwise return a materialized read-only collection.

## Pitfalls
- [Official] Multiple `.ToList()` calls in a chain enumerate and allocate repeatedly.
- [Official] `items.Select(async x => ...)` creates one task per item with unbounded concurrency; use `Parallel.ForEachAsync` with a limit.
- [Official] Mutable structs stored in readonly fields or collections are silently copied; changes are lost.
- [Convention] `Span<T>` cannot cross `await`; use `Memory<T>` in async code.

## Sources
- [Choosing between class and struct](https://learn.microsoft.com/dotnet/standard/design-guidelines/choosing-between-class-and-struct) — 2026-11-23
- [Write safe and efficient C# code (readonly struct)](https://learn.microsoft.com/dotnet/csharp/write-safe-efficient-code) — 2026-11-23
- [Memory and spans usage guidelines](https://learn.microsoft.com/dotnet/standard/memory-and-spans/memory-t-usage-guidelines) — 2026-11-23
- [System.Collections.Frozen](https://learn.microsoft.com/dotnet/api/system.collections.frozen) — .NET 10 — 2026-11-23
- [ValueTask guidance (ValueTask<TResult> remarks)](https://learn.microsoft.com/dotnet/api/system.threading.tasks.valuetask-1) — 2026-11-23
- [CA1852: Seal internal types](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1852) — 2026-11-23
- Port: SRC_AARON/skills/csharp-type-design-performance/SKILL.md, SRC_AARON/skills/csharp-coding-standards/performance-and-api-design.md, snapshot 2026-11-23
