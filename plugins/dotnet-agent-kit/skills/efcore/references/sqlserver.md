# SQL Server (Microsoft.EntityFrameworkCore.SqlServer 10.x, Microsoft.Data.SqlClient)

## Retry strategy and explicit transactions
`EnableRetryOnFailure()` retries transient errors, but it **cannot** retry a transaction you opened yourself: `BeginTransaction` outside the strategy throws `InvalidOperationException` ("The configured execution strategy ... does not support user-initiated transactions"). Wrap the whole unit:

<!-- snippet: samples/ReferenceApp/src/ReferenceApp.Infrastructure/Persistence/ResilientTransaction.cs#efcore-execution-strategy-transaction -->
```csharp
/// <summary>
/// EnableRetryOnFailure cannot retry a user-opened transaction on its own: wrap the whole unit
/// (begin, work, commit) in the execution strategy so a transient failure replays all of it.
/// </summary>
public static async Task ExecuteInTransactionAsync(
    this DbContext db,
    Func<CancellationToken, Task> operation,
    CancellationToken cancellationToken)
{
    ArgumentNullException.ThrowIfNull(db);
    ArgumentNullException.ThrowIfNull(operation);
    var strategy = db.Database.CreateExecutionStrategy();
    await strategy.ExecuteAsync(async () =>
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await operation(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    });
}
```

## Connection security and identity
- Microsoft.Data.SqlClient 4.0+ defaults to `Encrypt=true` (Mandatory); keep it and use a trusted certificate. `TrustServerCertificate=true` is for local containers only.
- Prefer Entra/Managed Identity over SQL logins: `Authentication=Active Directory Managed Identity` (or `Active Directory Default` for developers), no password in the connection string.

## Types
- Money: `decimal(18,2)` via `HasPrecision`; never `float`/`real`.
- Instants: `datetimeoffset` (`DateTimeOffset`) or `datetime2` with UTC values; avoid legacy `datetime`.
- Strings: set `HasMaxLength` (otherwise `nvarchar(max)`, which cannot be an index key).

## Concurrency and isolation
- `rowversion` via `byte[]` + `IsRowVersion()` (ReferenceApp: shadow property `Version`, see `concurrency-and-transactions.md`).
- Enable Read Committed Snapshot Isolation (RCSI) on OLTP databases to stop readers blocking writers (`ALTER DATABASE ... SET READ_COMMITTED_SNAPSHOT ON`; default on Azure SQL).

## Indexing
- Covering indexes with `IncludeProperties(...)` for hot read queries; online creation with `IsCreatedOnline()` where supported.
- Filtered indexes (`HasFilter`) for sparse predicates (e.g. `[Status] = 'AwaitingPayment'`).

## Recommendations
- [Official] Keep `Encrypt=true`; never ship `TrustServerCertificate=true` beyond local development.
- [Official] Use Managed Identity / Entra authentication in Azure.
- [Official] Wrap user-initiated transactions in `CreateExecutionStrategy().ExecuteAsync`.
- [Official] Use `datetime2`/`datetimeoffset` and `decimal` with explicit precision.
- [Official] Turn on RCSI for OLTP workloads after checking code that relies on blocking reads.

## Pitfalls
- [Official] `InvariantGlobalization=true` makes `Microsoft.Data.SqlClient` throw "Globalization Invariant Mode is not supported" (hit while building the ReferenceApp).
- [Official] `nvarchar(max)` columns cannot be index keys; unbounded strings sneak in when `HasMaxLength` is missing.
- [Official] Deadlock victim (error 1205) is transient; retry the whole unit of work, not a single statement.
- [Official] Online index operations require Enterprise/Developer/Azure SQL editions.

## Sources
- [Connection resiliency and execution strategies](https://learn.microsoft.com/ef/core/miscellaneous/connection-resiliency) — EF Core 10 — 2026-11-23
- [Introduction to Microsoft.Data.SqlClient (Encrypt default change)](https://learn.microsoft.com/sql/connect/ado-net/introduction-microsoft-data-sqlclient-namespace) — 2026-11-23
- [Connect to Azure SQL with Microsoft Entra authentication and SqlClient](https://learn.microsoft.com/sql/connect/ado-net/sql/azure-active-directory-authentication) — 2026-11-23
- [SQL Server EF Core provider: indexes (online, include, filter)](https://learn.microsoft.com/ef/core/providers/sql-server/indexes) — 2026-11-23
- [Row versioning-based isolation levels (RCSI)](https://learn.microsoft.com/sql/relational-databases/sql-server-transaction-locking-and-row-versioning-guide) — 2026-11-23
- [datetimeoffset / datetime2](https://learn.microsoft.com/sql/t-sql/data-types/datetimeoffset-transact-sql) — 2026-11-23
- [SqlClient globalization invariant mode limitation](https://learn.microsoft.com/dotnet/core/runtime-config/globalization) — 2026-11-23
