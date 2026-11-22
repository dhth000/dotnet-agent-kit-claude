# Testcontainers for .NET (4.x)

## Modules used by the kit
| Package | Builder | Connection |
|---|---|---|
| `Testcontainers.PostgreSql` | `new PostgreSqlBuilder("postgres:17-alpine")` | `GetConnectionString()` |
| `Testcontainers.MsSql` | `new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")` | `GetConnectionString()` (set `InitialCatalog` for a dedicated DB) |
| `Testcontainers.Redis` | `new RedisBuilder("redis:7.4-alpine")` | `GetConnectionString()` → `host:port` |
| `Testcontainers.RabbitMq` | `new RabbitMqBuilder("rabbitmq:4.1-alpine")` | `GetConnectionString()` → `amqp://user:pass@host:port/` |

Versions come from `Directory.Packages.props` (4.17.0 at the time of writing).

## Lifecycle (ReferenceApp)
Assembly fixture (`[assembly: AssemblyFixture(typeof(TestEnvironment))]`) implementing `IAsyncLifetime`: start all containers in parallel, migrate, build app instances; dispose at the end.

<!-- snippet: samples/ReferenceApp/tests/ReferenceApp.IntegrationTests/Infrastructure/TestEnvironment.cs#testcontainers-start-parallel -->
```csharp
await Task.WhenAll(
    _postgres.StartAsync(ct),
    _sqlServer.StartAsync(ct),
    _redis.StartAsync(ct),
    _rabbitMq.StartAsync(ct));
```

Extra setup inside a container: `await container.ExecAsync(["rabbitmqctl", "add_vhost", "postgresql"], ct)`.

## CI
- Microsoft-hosted Linux agents (Azure Pipelines `ubuntu-latest`, GitHub `ubuntu-latest`) have Docker; Windows agents cannot run Linux containers.
- Cache or mirror images if Docker Hub rate limits bite; set registry auth via Docker config, not in code.
- Testcontainers' Ryuk sidecar removes containers when the test process dies; keep it enabled.

## Recommendations
- [Official] Pass the image to the builder constructor and pin a tag (avoid `latest`).
- [Official] Rely on module wait strategies; add `WithWaitStrategy` only for custom containers.
- [Official] Never bind fixed host ports; modules map random ports.
- [Convention] One container set per test run; isolate data per test instead.
- [Convention] SQL Server containers need ~2 GB RAM and 10–30 s to start; start them in parallel with the others.

## Pitfalls
- [Official] `Microsoft.Data.SqlClient` fails with `InvariantGlobalization=true` (hit in the ReferenceApp).
- [Convention] Tests passing locally but failing in CI often mean Docker is unavailable on the agent (Windows agent) or images are rate-limited.
- [Convention] Disabling Ryuk leaks containers after crashed runs.

## Sources
- [Testcontainers for .NET](https://dotnet.testcontainers.org/) — 4.17 — 2026-11-23
- [PostgreSQL module](https://dotnet.testcontainers.org/modules/postgres/) — 2026-11-23
- [MSSQL module](https://dotnet.testcontainers.org/modules/mssql/) — 2026-11-23
- [Redis module](https://dotnet.testcontainers.org/modules/redis/) — 2026-11-23
- [RabbitMQ module](https://dotnet.testcontainers.org/modules/rabbitmq/) — 2026-11-23
- [Resource reaper (Ryuk)](https://dotnet.testcontainers.org/api/resource_reaper/) — 2026-11-23
- [xUnit v3 assembly fixtures](https://xunit.net/docs/shared-context#assembly-fixture) — 2026-11-23
- Port: SRC_AARON/skills/testcontainers/** (4.x API table, best practices; floating versions removed) (snapshot 2026-11-23)
