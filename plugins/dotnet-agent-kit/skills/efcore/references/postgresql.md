# PostgreSQL with Npgsql (Npgsql.EntityFrameworkCore.PostgreSQL 10.x)

## Dates and times
- `DateTimeOffset` and `DateTime` with `Kind=Utc` map to `timestamp with time zone` (`timestamptz`); Npgsql **rejects** writing a non-UTC `DateTime`/offset to `timestamptz`.
- Store instants as UTC (`TimeProvider.GetUtcNow()`); `timestamp without time zone` only for genuinely local wall-clock values.

## Naming
`UseSnakeCaseNamingConvention()` (package `EFCore.NamingConventions`) maps `PlacedAt` → `placed_at`, `Orders` → `orders` (see `efcore-provider-selection` in `patterns.md`). Raw SQL in migrations must use the snake_case names (`ix_orders_status ON orders (status)`).

## Concurrency: xmin
<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Infrastructure/Persistence/Configurations/OrderConfiguration.cs#efcore-concurrency-token -->
```csharp
private void ConfigureConcurrencyToken(EntityTypeBuilder<Order> builder)
{
    if (provider == DatabaseProvider.PostgreSql)
    {
        // PostgreSQL: map a uint row version to the xmin system column (no real column is created).
        builder.Property<uint>("Version").IsRowVersion().HasColumnName("xmin");
    }
    else
    {
        // SQL Server: rowversion column, updated by the server on every write.
        builder.Property<byte[]>("Version").IsRowVersion();
    }
}
```
`xmin` is a system column: the migration lists it, but no real column is created; the value changes on every row update.

## Other features
- **jsonb**: map owned types/collections with `ToJson()` or a `JsonDocument` property; index with GIN (`HasMethod("gin")`) for containment queries.
- **Keyset pagination**: composite index matching the sort `(placed_at, id)`; row-value comparisons are efficient in PostgreSQL.
- **statement_timeout**: set per connection/role (`Options=-c statement_timeout=30000` in the connection string, or `ALTER ROLE`) so runaway queries are cancelled server-side.
- **Pooling**: Npgsql pools by default (`Maximum Pool Size`). Behind PgBouncer in transaction mode, disable prepared-statement persistence (`No Reset On Close=true`, avoid `Max Auto Prepare`) and session state.

## Recommendations
- [Official] Use `timestamptz` + UTC for instants; never send local times.
- [Official] Use `uint` + `IsRowVersion()` mapped to `xmin` for optimistic concurrency.
- [Official] Index `jsonb` with GIN only for the operators you query (`@>`, `?`).
- [Official] Create large indexes `CONCURRENTLY` (`migrations-workflow.md`).
- [Convention] Use snake_case naming for databases shared with SQL tooling and other languages.
- [Official] Configure `EnableRetryOnFailure()` and handle `40001`/`40P01` (serialization failure/deadlock) as transient.

## Pitfalls
- [Official] `DateTime.Now` (Kind=Local) written to `timestamptz` throws at `SaveChanges`.
- [Official] Case-sensitive identifiers: quoted mixed-case names without a naming convention force quotes in every raw SQL statement.
- [Convention] `LIKE '%term%'` cannot use a B-tree index; use `pg_trgm` GIN indexes or full-text search.
- [Official] PgBouncer transaction pooling breaks session-level features (prepared statements, `SET`, advisory locks across statements).

## Sources
- [Npgsql EF Core: date and time mapping (6.0 release notes)](https://www.npgsql.org/efcore/release-notes/6.0.html#timestamp-rationalization-and-improved-utc-support) — 10.x — 2026-11-23
- [Npgsql: concurrency tokens (xmin)](https://www.npgsql.org/efcore/modeling/concurrency.html) — 2026-11-23
- [Npgsql: JSON mapping](https://www.npgsql.org/efcore/mapping/json.html) — 2026-11-23
- [Npgsql: connection string parameters (pooling, Options)](https://www.npgsql.org/doc/connection-string-parameters.html) — 2026-11-23
- [Npgsql: PgBouncer compatibility](https://www.npgsql.org/doc/compatibility.html#pgbouncer) — 2026-11-23
- [EFCore.NamingConventions](https://github.com/efcore/EFCore.NamingConventions) — 10.0.1 — 2026-11-23
- [PostgreSQL statement_timeout](https://www.postgresql.org/docs/current/runtime-config-client.html#GUC-STATEMENT-TIMEOUT) — 2026-11-23
