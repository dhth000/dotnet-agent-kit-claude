# Respawn: reset data between tests

Respawn deletes rows from all tables in dependency order (no schema changes), much faster than recreating databases.

<!-- snippet: samples/ReferenceApp/tests/ReferenceApp.IntegrationTests/Infrastructure/TestEnvironment.cs#respawn-create -->
```csharp
private static async Task<Respawner> CreateRespawnerAsync(DatabaseProvider provider, string connectionString)
{
    await using var connection = CreateConnection(provider, connectionString);
    await connection.OpenAsync();
    return await Respawner.CreateAsync(connection, new RespawnerOptions
    {
        DbAdapter = provider == DatabaseProvider.PostgreSql ? DbAdapter.Postgres : DbAdapter.SqlServer,
        SchemasToInclude = provider == DatabaseProvider.PostgreSql ? ["public"] : ["dbo"],
        TablesToIgnore = [new Table("__EFMigrationsHistory")],
    });
}
```

<!-- snippet: samples/ReferenceApp/tests/ReferenceApp.IntegrationTests/Infrastructure/TestEnvironment.cs#respawn-reset -->
```csharp
for (var attempt = 1; ; attempt++)
{
    try
    {
        await using var connection = CreateConnection(provider, DatabaseConnectionString(provider));
        await connection.OpenAsync();
        await _respawners[provider].ResetAsync(connection);
        return;
    }
    catch (System.Data.Common.DbException) when (attempt < 5)
    {
        // The outbox delivery service may hold row locks; a deadlock victim just retries.
        await Task.Delay(200 * attempt);
    }
}
```

## Recommendations
- [Official] Create the `Respawner` once after migrations; call `ResetAsync` before each test.
- [Official] Ignore the migrations history table (`__EFMigrationsHistory`) and any seeded reference tables.
- [Official] Respawn 7 takes an open `DbConnection` (`NpgsqlConnection`/`SqlConnection`) and a `DbAdapter` per provider.
- [Convention] Reset at the **start** of each test (state left by a failed test does not leak).
- [Convention] Retry a reset that loses a deadlock to background workers.

## Pitfalls
- [Official] Forgetting `SchemasToInclude` on PostgreSQL may touch system or other schemas.
- [Convention] Tests running in parallel against the same database while one resets it → random failures; disable parallelization for that assembly or use separate databases.

## Sources
- [Respawn README](https://github.com/jbogard/Respawn) — 7.0.0 — 2026-11-23
- [EF Core testing strategy: database cleanup](https://learn.microsoft.com/ef/core/testing/testing-with-the-database#cleaning-up) — 2026-11-23
- Port: SRC_AARON/skills/testcontainers/infrastructure-patterns.md (Respawn section; version pin via CPM) (snapshot 2026-11-23)
