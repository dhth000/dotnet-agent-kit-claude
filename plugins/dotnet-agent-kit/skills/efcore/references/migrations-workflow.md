# Migrations workflow

## Create
```bash
dotnet tool restore
dotnet ef migrations add AddOrderStatusIndex \
  --project src/ReferenceApp.Migrations.PostgreSql --startup-project src/ReferenceApp.Migrations.PostgreSql
dotnet ef migrations add AddOrderStatusIndex \
  --project src/ReferenceApp.Migrations.SqlServer --startup-project src/ReferenceApp.Migrations.SqlServer
```
Each migrations project has a design-time factory (no secrets; connection passed at apply time):

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Migrations.PostgreSql/DesignTimeDbContextFactory.cs#efcore-design-time-factory -->
```csharp
/// <summary>
/// Used by `dotnet ef` (migrations add / script / bundle). No secrets here: the real connection string is
/// passed at apply time (bundle --connection, or the REFERENCEAPP_MIGRATIONS_CONNECTION variable).
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<OrderingDbContext>
{
    public OrderingDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("REFERENCEAPP_MIGRATIONS_CONNECTION")
            ?? "Host=localhost;Database=referenceapp";
        var builder = new DbContextOptionsBuilder<OrderingDbContext>();
        builder.UseOrderingDatabase(DatabaseProvider.PostgreSql, connectionString);
        return new OrderingDbContext(builder.Options);
    }
}
```

`dotnet ef migrations remove` only for the last migration that has **not** been committed/applied.

## Review every generated migration
- **Rename**: must be `RenameColumn`/`RenameTable`. If you see `DropColumn` + `AddColumn`, rewrite it as a rename before committing.
- **New required column on a populated table**: provide a default (`defaultValue`) or add it nullable → backfill → make it required in a later migration.
- **Type change / column split**: expand/contract (add new → dual-write/backfill → switch reads → drop old in a later release).
- **Indexes on large tables**: online/concurrent creation (below).
- **Data motion**: `migrationBuilder.Sql(...)` batches with predictable runtime; long backfills belong in a separate job.

<!-- anti-pattern -->
```csharp
// DON'T: this is what EF generates for a property rename it cannot detect; data in CustomerRef is lost
migrationBuilder.DropColumn(name: "CustomerRef", table: "Orders");
migrationBuilder.AddColumn<Guid>(name: "CustomerId", table: "Orders", nullable: false, defaultValue: Guid.Empty);
```
Correct: `migrationBuilder.RenameColumn(name: "CustomerRef", table: "Orders", newName: "CustomerId");`

## Online index creation
PostgreSQL (hand-edited before commit; `CONCURRENTLY` cannot run inside a transaction):

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Migrations.PostgreSql/Migrations/20261122180522_AddOrderStatusIndex.cs#efcore-migration-concurrent-index -->
```csharp
// CONCURRENTLY avoids locking writes on a large table, but cannot run inside a transaction.
migrationBuilder.Sql(
    "CREATE INDEX CONCURRENTLY IF NOT EXISTS ix_orders_status ON orders (status);",
    suppressTransaction: true);
```

SQL Server (`IsCreatedOnline()` in the model → `ONLINE = ON`; Enterprise, Developer and Azure SQL editions):

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Migrations.SqlServer/Migrations/20261122180527_AddOrderStatusIndex.cs#efcore-migration-online-index -->
```csharp
migrationBuilder.CreateIndex(
    name: "IX_Orders_Status",
    table: "Orders",
    column: "Status")
    .Annotation("SqlServer:Online", true);
```

## Deploy
```bash
dotnet ef migrations script --idempotent -o artifacts/migrations.sql     # review / DBA path
dotnet ef migrations bundle --self-contained -r linux-x64 -o artifacts/efbundle
./artifacts/efbundle --connection "$CONNECTION_STRING"                  # pipeline step before the app rollout
```

## Recommendations
- [Official] One migrations assembly per provider; generate migrations for every provider in the same PR.
- [Official] Deploy with an idempotent script or a migration bundle from the pipeline; not `Database.Migrate()` at app startup in production.
- [Convention] Migrations are append-only once merged or applied; fix forward with a new migration.
- [Convention] Keep schema changes backward compatible with the currently deployed app version (expand/contract) so rollbacks are possible.
- [Official] Never run `dotnet ef database update` against shared environments from a developer or agent session.

## Pitfalls
- [Official] Editing a committed migration desynchronizes environments that already applied it.
- [Official] `CREATE INDEX CONCURRENTLY` inside a transaction fails; forgetting `suppressTransaction: true`.
- [Official] `ONLINE = ON` fails on Standard/Express editions; make it conditional or plan a maintenance window.
- [Convention] Large data updates inside a migration hold locks for the duration of the deploy.

## Sources
- [Managing migrations](https://learn.microsoft.com/ef/core/managing-schemas/migrations/managing) — EF Core 10 — 2026-11-23
- [Applying migrations (SQL scripts, idempotent scripts, bundles)](https://learn.microsoft.com/ef/core/managing-schemas/migrations/applying) — 2026-11-23
- [Custom migration operations / migrationBuilder.Sql](https://learn.microsoft.com/ef/core/managing-schemas/migrations/operations) — 2026-11-23
- [Using a separate migrations project](https://learn.microsoft.com/ef/core/managing-schemas/migrations/projects) — 2026-11-23
- [Design-time DbContext creation](https://learn.microsoft.com/ef/core/cli/dbcontext-creation) — 2026-11-23
- [PostgreSQL CREATE INDEX CONCURRENTLY](https://www.postgresql.org/docs/current/sql-createindex.html#SQL-CREATEINDEX-CONCURRENTLY) — 2026-11-23
- [SQL Server online index operations](https://learn.microsoft.com/sql/relational-databases/indexes/perform-index-operations-online) — 2026-11-23
- [Npgsql: IsCreatedConcurrently / index options](https://www.npgsql.org/efcore/modeling/indexes.html) — 2026-11-23
