---
name: efcore
description: "Entity Framework Core 10 with PostgreSQL (Npgsql) and SQL Server: model configuration, query performance review with evidence (SQL capture, query counts, N+1, pagination, indexes), migrations workflow (dotnet ef, rename vs drop+add, expand/contract, idempotent scripts, migration bundles, online indexes), concurrency tokens (xmin/rowversion), transactions with retry strategies, provider pitfalls (timestamptz/UTC, snake_case, Encrypt, Managed Identity). USE FOR: writing or reviewing DbContext/entity configurations, slow or chatty queries, adding/reviewing migrations, deploying schema changes, DbUpdateConcurrencyException, EnableRetryOnFailure errors. DO NOT USE FOR: domain modelling decisions (use clean-architecture), caching query results (use redis-caching), outbox/inbox messaging tables setup (use masstransit), Testcontainers setup (use integration-testing)."
license: MIT
metadata:
  status: stable
  sources: "SRC_AARON/skills/efcore-patterns/SKILL.md ; SRC_AARON/skills/database-performance/SKILL.md ; SRC_MS/plugins/dotnet-data/skills/optimizing-ef-core-queries/SKILL.md (snapshot 2026-11-23)"
---
# EF Core (PostgreSQL and SQL Server)

Always-on constraints: rule `efcore.md`. Examples: `src/ReferenceApp.Infrastructure/Persistence` and the two migrations projects. Invoke directly with `/efcore` for a migration or query review.

## When to use
- Adding entities/configuration, or reviewing a `DbContext`.
- A query is slow, runs many statements, or returns too much data.
- Creating, reviewing or deploying a migration.
- Concurrency conflicts, transaction or retry-strategy errors, provider-specific type issues.

## Workflow: query performance review (evidence first)
1. Find the EF boundary (DbContext, service method) and trace each query to the point it executes (`ToListAsync`, `foreach`, `Count`).
2. Capture SQL: `Microsoft.EntityFrameworkCore.Database.Command` = `Information` in a dev/test run, or `TagWith("...")` to find it; count statements per operation.
3. Check each query for: projection vs full entities, tracking, `Include` fan-out, filter/sort pushdown to SQL, pagination and stable order, index-compatible predicates.
4. Fix one issue at a time; re-measure (statement count, rows, latency). Report "not validated" for anything you could not run.

## Workflow: schema change
1. Change the model (configuration class), then `dotnet ef migrations add <Name> --project <Migrations.Provider> --startup-project <Migrations.Provider>` for **each** provider.
2. Read the generated migration: renames must be `RenameColumn`/`RenameTable`; adding a required column to a populated table needs a default or a backfill step; check index creation strategy.
3. Breaking change? Split into expand → migrate data → contract across releases.
4. Generate `dotnet ef migrations script --idempotent` for review; deploy with the script or a migration bundle in the pipeline.
5. Never apply to shared/remote databases from an agent session (`guard-migrations` hook blocks non-local `database update`).

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Infrastructure/Persistence/Configurations/OrderConfiguration.cs#efcore-entity-configuration -->
```csharp
internal sealed class OrderConfiguration(DatabaseProvider provider) : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(32);

        // Money is a value object mapped as a complex type: columns live on the Orders table.
        builder.ComplexProperty(o => o.Total, money =>
        {
            money.Property(m => m.Amount).HasPrecision(18, 2);
            money.Property(m => m.Currency).HasMaxLength(3);
        });

        builder.HasMany(o => o.Lines).WithOne().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(o => o.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Ignore(o => o.DomainEvents);

        builder.HasIndex(o => o.CustomerId);
        builder.HasIndex(o => new { o.PlacedAt, o.Id }); // supports keyset pagination

        // SQL Server: ONLINE = ON (Enterprise/Developer/Azure SQL). PostgreSQL: see the hand-edited
        // AddOrderStatusIndex migration (CREATE INDEX CONCURRENTLY outside a transaction).
        builder.HasIndex(o => o.Status).IsCreatedOnline();

        ConfigureConcurrencyToken(builder);
    }
```

Read path: no tracking, projection, deterministic order, bounded page:

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Application/Orders/OrderService.cs#app-paged-projection -->
```csharp
public async Task<PagedResult<OrderSummaryDto>> ListOrdersAsync(int page, int pageSize, CancellationToken cancellationToken)
{
    page = Math.Max(page, 1);
    pageSize = Math.Clamp(pageSize, 1, 100);

    var query = db.Orders.AsNoTracking().TagWith("OrderService.ListOrders"); // findable in SQL logs
    var total = await query.CountAsync(cancellationToken);
    var items = await query
        .OrderByDescending(o => o.PlacedAt)
        .ThenBy(o => o.Id)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .Select(o => new OrderSummaryDto(o.Id, o.Status, o.Total.Amount, o.Total.Currency, o.PlacedAt))
        .ToListAsync(cancellationToken);

    return new PagedResult<OrderSummaryDto>(items, page, pageSize, total);
}
```

## Decision tree: loading related data
- Need a few columns/aggregates → `Select` projection (no `Include`, no tracking needed).
- Need the aggregate to modify it → tracked query with `Include` of its owned children only.
- Several sibling collections → `AsSplitQuery()` (or project) to avoid cartesian explosion.
- Inside a loop → stop: batch with one query (`Where(x => ids.Contains(x.Id))`) or project.
- Bulk update/delete with no per-entity logic → `ExecuteUpdateAsync`/`ExecuteDeleteAsync` (bypasses tracking, concurrency tokens and interceptors).

## Recommendations
- [Official] `AsNoTracking()` + projection for reads; tracking only for entities you will modify.
- [Official] Keyset pagination for deep or infinite lists; offset with a capped page size for UIs that need page numbers.
- [Official] Use `ExecuteDeleteAsync`/`ExecuteUpdateAsync` for set-based maintenance (ReferenceApp idempotency cleanup).
- [Official] `EF.CompileAsyncQuery` only for measured hot queries.
- [Team choice] Migration bundles (or idempotent scripts) applied by the pipeline; the app never calls `Database.Migrate()` at startup in production. Reason: no race between replicas, schema change is a reviewed deploy step.
- [Opinion] Raw SQL via Dapper only for measured read-heavy reports where EF projection is insufficient. Alternative: EF Core `SqlQuery<T>`/`FromSql` with interpolation (parameterized), which keeps one data-access stack.

## Pitfalls
- [Official] N+1: navigation access or queries inside loops; lazy loading proxies make it invisible.
- [Official] Filtering after `ToListAsync()` (or on an `IEnumerable`) loads the whole table.
- [Official] Function-wrapped predicates (`o.CreatedAt.Year == y`, `ToLower()`) defeat ordinary indexes; use ranges or computed/normalized columns.
- [Official] Overlapping async operations on one `DbContext` (e.g. `Task.WhenAll` over two queries) throw.
- [Official] `ExecuteUpdate` does not check concurrency tokens and does not update tracked entities.
- [Official] A generated `DropColumn` + `AddColumn` for a rename loses data.

## References
| Topic | File |
|---|---|
| Model configuration, tracking, DbContext lifetime | [references/patterns.md](references/patterns.md) |
| Query review with evidence, N+1, pagination, indexes | [references/query-optimization.md](references/query-optimization.md) |
| Migrations: create, review, deploy, bundles, online indexes | [references/migrations-workflow.md](references/migrations-workflow.md) |
| PostgreSQL (Npgsql) specifics | [references/postgresql.md](references/postgresql.md) |
| SQL Server specifics | [references/sqlserver.md](references/sqlserver.md) |
| Concurrency tokens, transactions, retry strategies | [references/concurrency-and-transactions.md](references/concurrency-and-transactions.md) |

## Evidence
Sources at the end of each reference. A/B results: `docs/eval-results.md#efcore`.

## Project overlay
If `.dotnet-agent-kit/overlays/efcore.md` exists in the target repository, read it and apply it on top of this skill (e.g. naming conventions, schemas, migration approval steps). Overlays never relax rule `security.md`.
