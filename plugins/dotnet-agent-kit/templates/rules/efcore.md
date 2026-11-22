---
paths:
  - "**/Infrastructure/**/*.cs"
  - "**/*DbContext*.cs"
  - "**/Migrations/**"
---
# EF Core

Labels as in `csharp-style.md`.

## Model
- [Convention] Configure the model with one `IEntityTypeConfiguration<T>` per entity; keep Domain types free of EF attributes.
- [Official] Do not enable lazy loading proxies. Lazy loading causes hidden N+1 queries and fails after the context is disposed.
- [Official] Every aggregate that can be edited concurrently has a concurrency token (SQL Server `rowversion`; PostgreSQL `xmin` via a `uint` `IsRowVersion()` property).
- [Official] Use `decimal` with explicit precision for money (`HasPrecision(18, 2)`).

## Queries
- [Official] Read paths use `AsNoTracking()` and project to DTOs with `Select`; load only needed columns.
- [Official] Every list endpoint is paginated with a deterministic `OrderBy` (offset with a max page size, or keyset for deep paging).
- [Official] Never build SQL by string interpolation into `FromSqlRaw`/`ExecuteSqlRaw` (EF1002); use `FromSql($"...")` / parameters.
- [Official] Avoid N+1: no queries inside loops over results; use `Include`, projection or a batch query.
- [Official] Pass the `CancellationToken` to every async EF call.

## Transactions and side effects
- [Official] With `EnableRetryOnFailure`, wrap user-opened transactions in `Database.CreateExecutionStrategy().ExecuteAsync(...)`.
- [Convention] Never call HTTP or publish messages while a DB transaction is open; publish through the transactional outbox (written by the same `SaveChangesAsync`).
- [Convention] Prefer one `SaveChangesAsync` per use case over explicit transactions.

## Migrations
- [Official] Create migrations with `dotnet ef migrations add <Name>`; never hand-write the model snapshot.
- [Convention] Never edit or delete a migration that is committed to a shared branch or applied anywhere; add a new migration instead.
- [Official] Review every generated migration: a rename must be `RenameColumn`/`RenameTable`, not `DropColumn` + `AddColumn` (data loss).
- [Convention] Breaking schema changes use expand/contract across releases (add nullable → backfill → switch code → drop later).
- [Official] Production schema changes run from an idempotent script or a migration bundle in the pipeline, not `Database.Migrate()` at app startup.
- [Official] Large-table indexes: PostgreSQL `CREATE INDEX CONCURRENTLY` (`suppressTransaction: true`); SQL Server `IsCreatedOnline()` where the edition supports it.

Details: skill `efcore`.

## Sources
- [Efficient querying](https://learn.microsoft.com/ef/core/performance/efficient-querying) — EF Core 10 — 2026-11-23
- [Tracking vs. no-tracking queries](https://learn.microsoft.com/ef/core/querying/tracking) — EF Core 10 — 2026-11-23
- [Pagination](https://learn.microsoft.com/ef/core/querying/pagination) — EF Core 10 — 2026-11-23
- [Lazy loading](https://learn.microsoft.com/ef/core/querying/related-data/lazy) — EF Core 10 — 2026-11-23
- [SQL queries / EF1002](https://learn.microsoft.com/ef/core/querying/sql-queries) — EF Core 10 — 2026-11-23
- [Connection resiliency](https://learn.microsoft.com/ef/core/miscellaneous/connection-resiliency) — EF Core 10 — 2026-11-23
- [Handling concurrency conflicts](https://learn.microsoft.com/ef/core/saving/concurrency) — EF Core 10 — 2026-11-23
- [Managing migrations](https://learn.microsoft.com/ef/core/managing-schemas/migrations/managing) — EF Core 10 — 2026-11-23
- [Applying migrations (bundles, scripts)](https://learn.microsoft.com/ef/core/managing-schemas/migrations/applying) — EF Core 10 — 2026-11-23
- [Npgsql concurrency tokens (xmin)](https://www.npgsql.org/efcore/modeling/concurrency.html) — 10.0 — 2026-11-23
- [Transactional outbox (MassTransit)](https://masstransit.io/documentation/patterns/transactional-outbox) — 8.5 — 2026-11-23
