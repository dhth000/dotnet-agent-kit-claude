using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using ReferenceApp.Infrastructure.Persistence;
using ReferenceApp.IntegrationTests.Infrastructure;
using Respawn;
using Respawn.Graph;
using Testcontainers.MsSql;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Testcontainers.Redis;

[assembly: AssemblyFixture(typeof(TestEnvironment))]
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)] // tests share containers and reset the database

namespace ReferenceApp.IntegrationTests.Infrastructure;

/// <summary>Starts every container once per test run and builds one app instance per database provider.</summary>
public sealed class TestEnvironment : IAsyncLifetime
{
    // <snippet:testcontainers-containers>
    // Images are pinned explicitly; the builder no longer picks a default tag for you.
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly MsSqlContainer _sqlServer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
    private readonly RedisContainer _redis = new RedisBuilder("redis:7.4-alpine").Build();
    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4.1-alpine").Build();
    // </snippet:testcontainers-containers>

    private readonly Dictionary<DatabaseProvider, ReferenceAppFactory> _apps = [];
    private readonly Dictionary<DatabaseProvider, Respawner> _respawners = [];

    /// <summary>
    /// Provider under test for this process: REFERENCEAPP_TEST_PROVIDERS=PostgreSql (default) or SqlServer.
    /// Run once per provider (CI matrix): MassTransit's EF Core outbox caches table metadata per entity type
    /// in static state, so two providers with different naming conventions cannot share one process.
    /// </summary>
    public static IReadOnlyList<DatabaseProvider> ProvidersUnderTest { get; } =
        (System.Environment.GetEnvironmentVariable("REFERENCEAPP_TEST_PROVIDERS") ?? "PostgreSql")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Enum.Parse<DatabaseProvider>)
            .ToList();

    public static TheoryData<DatabaseProvider> Providers => new(ProvidersUnderTest);

    public string RedisConnectionString => _redis.GetConnectionString();

    public ReferenceAppFactory App(DatabaseProvider provider) => _apps[provider];

    public async ValueTask InitializeAsync()
    {
        var ct = TestContext.Current.CancellationToken;

        // <snippet:testcontainers-start-parallel>
        await Task.WhenAll(
            _postgres.StartAsync(ct),
            _sqlServer.StartAsync(ct),
            _redis.StartAsync(ct),
            _rabbitMq.StartAsync(ct));
        // </snippet:testcontainers-start-parallel>

        foreach (var provider in ProvidersUnderTest)
        {
            var vhost = await CreateVirtualHostAsync(provider.ToString().ToLowerInvariant(), ct);
            var connectionString = DatabaseConnectionString(provider);
            await MigrateAsync(provider, connectionString, ct);
            _respawners[provider] = await CreateRespawnerAsync(provider, connectionString);
            _apps[provider] = new ReferenceAppFactory(provider, connectionString, RedisConnectionString, vhost);
        }
    }

    /// <summary>Deletes all rows (except migration history) so each test starts from a known state.</summary>
    public async Task ResetDatabaseAsync(DatabaseProvider provider)
    {
        // <snippet:respawn-reset>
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
        // </snippet:respawn-reset>
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var app in _apps.Values)
        {
            await app.DisposeAsync();
        }

        await _rabbitMq.DisposeAsync();
        await _redis.DisposeAsync();
        await _sqlServer.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    private string DatabaseConnectionString(DatabaseProvider provider) => provider == DatabaseProvider.PostgreSql
        ? _postgres.GetConnectionString()
        : new SqlConnectionStringBuilder(_sqlServer.GetConnectionString()) { InitialCatalog = "referenceapp" }.ConnectionString;

    private static async Task MigrateAsync(DatabaseProvider provider, string connectionString, CancellationToken ct)
    {
        // Tests apply migrations explicitly; the app itself never migrates on startup.
        var options = new DbContextOptionsBuilder<OrderingDbContext>();
        options.UseOrderingDatabase(provider, connectionString);
        await using var db = new OrderingDbContext(options.Options);
        await db.Database.MigrateAsync(ct);
    }

    // <snippet:respawn-create>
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
    // </snippet:respawn-create>

    private static System.Data.Common.DbConnection CreateConnection(DatabaseProvider provider, string connectionString) =>
        provider == DatabaseProvider.PostgreSql
            ? new NpgsqlConnection(connectionString)
            : new SqlConnection(connectionString);

    /// <summary>One RabbitMQ virtual host per app instance so the two providers never consume each other's messages.</summary>
    private async Task<string> CreateVirtualHostAsync(string vhost, CancellationToken ct)
    {
        await _rabbitMq.ExecAsync(["rabbitmqctl", "add_vhost", vhost], ct);
        await _rabbitMq.ExecAsync(["rabbitmqctl", "set_permissions", "-p", vhost, "rabbitmq", ".*", ".*", ".*"], ct);
        return new Uri(new Uri(_rabbitMq.GetConnectionString()), vhost).ToString();
    }
}
