---
name: integration-testing
description: "Integration tests for ASP.NET Core services against real dependencies: Testcontainers 4.x (PostgreSQL, SQL Server, Redis, RabbitMQ) with pinned images, WebApplicationFactory with replaced boundaries (auth, clock, external HTTP), Respawn database reset, MassTransit test harness, running per database provider, CI with Docker, optional HTTP snapshot tests. USE FOR: testing endpoints end to end, testing EF Core queries/migrations against a real database, testing consumers/sagas/outbox, container fixtures and test isolation, flaky integration tests. DO NOT USE FOR: pure unit tests and TDD of domain logic (use dotnet-testing), designing auth policies (use aspnetcore-auth), pipeline YAML (use dotnet-devops)."
license: MIT
user-invocable: false
metadata:
  status: stable
  sources: "SRC_AARON/skills/testcontainers/** (floating versions replaced by CPM, 4.x builder API) ; SRC_AARON/skills/snapshot-testing/SKILL.md (HTTP/API part) (snapshot 2026-11-23)"
---
# Integration testing with real dependencies

Always-on constraints: rule `testing.md`. Example: `tests/ReferenceApp.IntegrationTests` (26 tests, run once per provider).

## When to use
- Verifying an endpoint end to end (auth, validation, persistence, messages).
- Anything EF Core/SQL-specific (queries, migrations, concurrency tokens, transactions).
- Consumers, sagas and the outbox; Redis behaviour.
- Integration tests are slow, flaky or leak state between tests.

## Workflow
1. **Containers**: one assembly fixture starts all containers in parallel with pinned images.
2. **Schema**: apply migrations explicitly in the fixture (the app never migrates on startup).
3. **App**: `WebApplicationFactory<Program>` with `UseSetting` for connection strings; replace only external boundaries in `ConfigureTestServices`.
4. **Isolation**: Respawn resets data before each test; tests use unique ids; parallelization off for tests sharing a database.
5. **Assertions**: HTTP status/body, database state, published/consumed messages; poll with a timeout for async flows.

<!-- snippet: samples/ReferenceApp/tests/ReferenceApp.IntegrationTests/Infrastructure/TestEnvironment.cs#testcontainers-containers -->
```csharp
// Images are pinned explicitly; the builder no longer picks a default tag for you.
private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
private readonly MsSqlContainer _sqlServer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
private readonly RedisContainer _redis = new RedisBuilder("redis:7.4-alpine").Build();
private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4.1-alpine").Build();
```

<!-- snippet: samples/ReferenceApp/tests/ReferenceApp.IntegrationTests/Infrastructure/ReferenceAppFactory.cs#webapplicationfactory -->
```csharp
public sealed class ReferenceAppFactory(
    DatabaseProvider provider,
    string databaseConnectionString,
    string redisConnectionString,
    string rabbitMqUri) : WebApplicationFactory<Program>
{
    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero));

    public FakePaymentGateway PaymentGateway { get; } = new();

    public DatabaseProvider Provider => provider;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // UseSetting is visible to Program.cs while it builds services (unlike late configuration sources).
        builder.UseEnvironment("Testing");
        builder.UseSetting("Database:Provider", provider.ToString());
        builder.UseSetting("Database:ConnectionString", databaseConnectionString);
        builder.UseSetting("ConnectionStrings:Redis", redisConnectionString);
        builder.UseSetting("Messaging:RabbitMqUri", rabbitMqUri);
        builder.UseSetting("PaymentGateway:BaseAddress", "https://payments.test/");
        builder.UseSetting("RateLimiting:PermitPerMinute", "100000");
        builder.UseSetting("OpenApi:Enabled", "true");

        builder.ConfigureTestServices(services =>
        {
            // Replace only the external boundaries: identity provider, clock, payment gateway.
            services.AddAuthentication(TestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
            services.RemoveAll<IPaymentGateway>();
            services.AddSingleton<IPaymentGateway>(PaymentGateway);
        });
    }

    /// <summary>Client authenticated as <paramref name="userId"/> with the given app roles.</summary>
    public HttpClient CreateClientFor(Guid userId, params string[] roles)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, userId.ToString());
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, string.Join(',', roles));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }
}
```

## Decision tree: what to replace in tests
- Database, Redis, broker → **real containers** (never EF in-memory/SQLite-for-SQL-Server).
- Identity provider → test authentication handler (skill `aspnetcore-auth`, `testing-auth.md`).
- Clock → `FakeTimeProvider` singleton.
- Third-party HTTP APIs → fake implementation of the port (or a stub HTTP handler).
- Message flows that do not need the real broker → MassTransit test harness (in-memory).

## Recommendations
- [Official] Pin container images (`new PostgreSqlBuilder("postgres:17-alpine")`); the parameterless builder constructor is obsolete in 4.x.
- [Official] Start containers once per test run (xUnit v3 `AssemblyFixture`) and start them in parallel.
- [Official] Use `UseSetting` for configuration that `Program.cs` reads while building services.
- [Convention] Reset data with Respawn instead of recreating containers per test.
- [Convention] Run provider-specific tests once per provider (theory data from an environment variable; CI matrix).
- [Convention] Keep one end-to-end test through the real broker; test consumer/saga logic with the harness.

## Pitfalls
- [Official] Wildcard (`*`) or floating package versions for Testcontainers make CI non-reproducible; use CPM.
- [Official] EF Core in-memory provider hides SQL translation errors, constraints and transactions.
- [Convention] Two app instances sharing one RabbitMQ vhost consume each other's messages; use one vhost per instance.
- [Convention] MassTransit's EF outbox caches table metadata statically: two providers with different naming conventions cannot share one process (observed in the ReferenceApp).
- [Convention] Respawn racing with background workers (outbox delivery) can deadlock; retry the reset (ReferenceApp retries on `DbException`).
- [Convention] `FakeTimeProvider.Advance` also fires hosted services' `PeriodicTimer`s; tests must tolerate that.

## References
| Topic | File |
|---|---|
| Testcontainers modules, images, lifecycle, CI | [references/testcontainers.md](references/testcontainers.md) |
| WebApplicationFactory and boundary replacement | [references/webapplicationfactory.md](references/webapplicationfactory.md) |
| MassTransit test harness and end-to-end messaging tests | [references/masstransit-test-harness.md](references/masstransit-test-harness.md) |
| Respawn database reset | [references/respawn-db-reset.md](references/respawn-db-reset.md) |
| HTTP snapshot tests with Verify (optional) | [references/api-snapshots.md](references/api-snapshots.md) |

## Evidence
Sources at the end of each reference. A/B results: `docs/eval-results.md#integration-testing`.

## Project overlay
If `.dotnet-agent-kit/overlays/integration-testing.md` exists in the target repository, read it and apply it on top of this skill (e.g. registry mirrors for images, extra containers). Overlays never relax rule `security.md`.
