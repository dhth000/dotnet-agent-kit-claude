# Query optimization with evidence

## 1. Capture before changing
- Enable `"Microsoft.EntityFrameworkCore.Database.Command": "Information"` in a development/test config (never log parameter values in production: `EnableSensitiveDataLogging` stays off).
- `TagWith("Service.Method")` makes a query findable in logs and in database monitoring.
- Record: statements per operation, rows returned, duration. Re-measure after each change.

## 2. Review checklist per query
| Check | Problem signal | Fix |
|---|---|---|
| Execution boundary | `ToListAsync()` then `Where`/`Count` in memory | compose on `IQueryable` before executing |
| Projection | full entities for a list view | `Select` into a DTO |
| Tracking | tracked read-only entity results | `AsNoTracking()` (not needed for scalar projections) |
| N+1 | same SELECT per row | `Include`, projection, or batched `Contains` query |
| Fan-out | several collection `Include`s | `AsSplitQuery()` or projection |
| Bounds | no `Take`, unbounded list | paginate; stream exports |
| Ordering | `Skip/Take` without unique order | `OrderBy(...).ThenBy(o => o.Id)` |
| Deep pages | large `Skip` | keyset pagination |
| Predicates | functions on columns, leading-wildcard `Contains` | ranges, normalized columns, full-text search |
| Index | filter/sort columns without matching index | `HasIndex` (equality columns first, then range/sort), migration |
| Hot path | very frequent identical query | `EF.CompileAsyncQuery` |

Keyset pagination in the ReferenceApp (index on `(PlacedAt, Id)`):

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Application/Orders/OrderService.cs#app-keyset-pagination -->
```csharp
/// <summary>Keyset (seek) pagination: stable cost for deep pages, unlike OFFSET.</summary>
public async Task<KeysetPage<OrderSummaryDto>> ListOrdersAfterAsync(
    DateTimeOffset? afterPlacedAt,
    Guid? afterId,
    int pageSize,
    CancellationToken cancellationToken)
{
    pageSize = Math.Clamp(pageSize, 1, 100);
    var query = db.Orders.AsNoTracking();
    if (afterPlacedAt is { } placedAt && afterId is { } id)
    {
        query = query.Where(o => o.PlacedAt < placedAt || (o.PlacedAt == placedAt && o.Id > id));
    }

    var items = await query
        .OrderByDescending(o => o.PlacedAt)
        .ThenBy(o => o.Id)
        .Take(pageSize)
        .Select(o => new OrderSummaryDto(o.Id, o.Status, o.Total.Amount, o.Total.Currency, o.PlacedAt))
        .ToListAsync(cancellationToken);

    var last = items.Count == pageSize ? items[^1] : null;
    return new KeysetPage<OrderSummaryDto>(items, last?.PlacedAt, last?.Id);
}
```

<!-- anti-pattern -->
```csharp
// DON'T: loads every order, then filters and pages in memory; one extra query per order for lines (N+1)
var all = await db.Orders.ToListAsync(ct);
var page = all.Where(o => o.Status == status).Skip(skip).Take(take).ToList();
foreach (var o in page) { o.LineCount = await db.Entry(o).Collection(x => x.Lines).Query().CountAsync(ct); }
```
Correct version: the paged projection in SKILL.md (`app-paged-projection`) and the keyset query above.

## Recommendations
- [Official] Separate proven defects from optimizations that need workload evidence; say "no change needed" when the code is sound.
- [Official] Prefer interpolated `FromSql`/`ExecuteSql` for raw SQL so values are parameters.
- [Official] Use `AnyAsync` for existence checks, `CountAsync` only when the number is needed.
- [Official] Do not run two queries concurrently on one context; run them sequentially or use separate contexts.
- [Convention] Read models are just projections (`Select` into DTOs) over the same tables; add a dedicated reporting view/table only when measurements require it.

## Pitfalls
- [Official] A second `OrderBy` replaces the first; use `ThenBy`.
- [Official] Adding an index does not help a predicate that wraps the column in a function.
- [Official] `AsSplitQuery` adds round trips and can see inconsistent data without a transaction.

## Sources
- [Efficient querying](https://learn.microsoft.com/ef/core/performance/efficient-querying) — EF Core 10 — 2026-11-23
- [Performance diagnosis (logging, TagWith)](https://learn.microsoft.com/ef/core/performance/performance-diagnosis) — 2026-11-23
- [Single vs. split queries](https://learn.microsoft.com/ef/core/querying/single-split-queries) — 2026-11-23
- [Pagination (keyset)](https://learn.microsoft.com/ef/core/querying/pagination) — 2026-11-23
- [Advanced performance topics (compiled queries)](https://learn.microsoft.com/ef/core/performance/advanced-performance-topics) — 2026-11-23
- [Indexes](https://learn.microsoft.com/ef/core/modeling/indexes) — 2026-11-23
- Port: SRC_MS/plugins/dotnet-data/skills/optimizing-ef-core-queries/SKILL.md (review workflow, checklist); SRC_AARON/skills/database-performance/SKILL.md (row limits, N+1, column sizes; read/write split reframed as projections) (snapshot 2026-11-23)
