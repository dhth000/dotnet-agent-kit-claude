# ReferenceApp

Ứng dụng mẫu Orders/Payments — **nguồn duy nhất** của mọi đoạn code ví dụ trong rules/skills của kit. Mỗi đoạn được bao bằng marker `// <snippet:name>` … `// </snippet:name>`; `node scripts/check-snippets.mjs` (ở gốc kit) so khớp khối code trong skill với source và fail khi lệch.

## Thành phần
| Project | Nội dung |
|---|---|
| `ReferenceApp.Domain` | Aggregate `Order`, value object `Money`, domain events — không tham chiếu EF/MassTransit/ASP.NET |
| `ReferenceApp.Contracts` | Message contracts (record bất biến) |
| `ReferenceApp.Application` | `OrderService` (use case = application service, không CQRS), ports, HybridCache |
| `ReferenceApp.Infrastructure` | EF Core (PostgreSQL/SQL Server), outbox/inbox + saga MassTransit 8, Redis (HybridCache L2, lock, SCAN), typed HttpClient + resilience, Idempotency store |
| `ReferenceApp.Migrations.PostgreSql` / `.SqlServer` | Migrations riêng cho từng provider (có index CONCURRENTLY / ONLINE) |
| `ReferenceApp.Api` | Minimal API + Asp.Versioning + OpenAPI + ProblemDetails + validation 400 + rate limit + health checks + JWT/Entra + Idempotency-Key |
| `tests/*` | Unit (xUnit v3, Shouldly, FakeTimeProvider), Integration (Testcontainers PostgreSQL/SQL Server/Redis/RabbitMQ, WebApplicationFactory, Respawn, MassTransit harness), Architecture (ArchUnitNET) |

Phiên bản: .NET 10 (SDK ≥ 10.0.100), EF Core 10.0.15, Npgsql 10.0.4, MassTransit 8.5.12 (Apache-2.0), xUnit v3 4.0.3 trên Microsoft Testing Platform, Testcontainers 4.17.0. Xem `Directory.Packages.props`.

## Chạy
```bash
dotnet tool restore
dotnet build ReferenceApp.slnx
dotnet test --project tests/ReferenceApp.UnitTests
dotnet test --project tests/ReferenceApp.ArchitectureTests
# Integration tests cần Docker; mỗi process chạy MỘT provider (xem lý do bên dưới)
REFERENCEAPP_TEST_PROVIDERS=PostgreSql dotnet test --project tests/ReferenceApp.IntegrationTests
REFERENCEAPP_TEST_PROVIDERS=SqlServer  dotnet test --project tests/ReferenceApp.IntegrationTests
```
PowerShell: `$env:REFERENCEAPP_TEST_PROVIDERS='SqlServer'; dotnet test --project tests/ReferenceApp.IntegrationTests`.

Vì sao một provider mỗi process: outbox EF Core của MassTransit cache metadata bảng theo kiểu entity ở trạng thái tĩnh; PostgreSQL (snake_case) và SQL Server (PascalCase) trong cùng process sẽ dùng nhầm tên bảng của nhau. CI chạy matrix 2 provider.

## Chạy cục bộ với Docker
```bash
cp .env.example .env            # đặt mật khẩu local
docker compose up --build       # postgres, redis, rabbitmq, migrate (bundle), api
docker compose --profile sqlserver up sqlserver
```
`migrate` chạy EF Core migration bundle trước khi `api` khởi động (app không tự `Migrate()`).

## Kết quả kiểm chứng (2026-11-23, máy Windows + Docker Desktop)
- `dotnet build -p:TreatWarningsAsErrors=true`: OK; `dotnet format --verify-no-changes`: OK.
- Unit 12/12, Architecture 11/11, Integration 26/26 (PostgreSQL) và 26/26 (SQL Server).
- `docker build --target final` và `--target migrations`: OK; migration bundle áp dụng thành công lên PostgreSQL 17; `dotnet publish -t:PublishContainer` ra tarball OK.

## Snippet được skill nào dùng
<!-- snippets:begin -->
| Snippet | Used by |
|---|---|
| `.editorconfig#build-editorconfig-core` | skills/dotnet-build-setup/references/analyzers-pack.md |
| `Directory.Build.props#build-directory-build-props` | skills/dotnet-build-setup/SKILL.md |
| `Directory.Packages.props#build-cpm-header` | skills/dotnet-build-setup/SKILL.md |
| `Dockerfile#docker-multistage` | skills/dotnet-devops/SKILL.md |
| `azure-pipelines.yml#azure-pipelines-app` | skills/dotnet-devops/references/azure-pipelines.md |
| `compose.yaml#compose-dev-dependencies` | skills/dotnet-devops/references/dockerfile-compose.md |
| `src/ReferenceApp.Api/Auth/AuthenticationSetup.cs#auth-entra-id` | skills/aspnetcore-auth/references/entra-id.md |
| `src/ReferenceApp.Api/Auth/AuthenticationSetup.cs#auth-jwt-bearer` | skills/aspnetcore-auth/references/jwt-bearer.md |
| `src/ReferenceApp.Api/Auth/AuthenticationSetup.cs#auth-policies` | skills/aspnetcore-auth/SKILL.md |
| `src/ReferenceApp.Api/Auth/AuthenticationSetup.cs#auth-resource-based` | skills/aspnetcore-auth/references/authorization-policies.md |
| `src/ReferenceApp.Api/Auth/AuthenticationSetup.cs#auth-scope-or-role` | skills/aspnetcore-auth/references/entra-id.md |
| `src/ReferenceApp.Api/Endpoints/OrdersEndpoints.cs#api-endpoint-group` | skills/aspnetcore-webapi/SKILL.md |
| `src/ReferenceApp.Api/Endpoints/OrdersEndpoints.cs#api-request-validation` | skills/aspnetcore-webapi/references/validation.md<br>skills/csharp/references/nullable.md |
| `src/ReferenceApp.Api/Endpoints/OrdersEndpoints.cs#api-resource-authz-endpoint` | skills/aspnetcore-auth/SKILL.md |
| `src/ReferenceApp.Api/Endpoints/OrdersEndpoints.cs#api-thin-endpoint` | skills/aspnetcore-webapi/SKILL.md |
| `src/ReferenceApp.Api/ErrorHandling/ApiExceptionHandler.cs#api-exception-handler` | skills/aspnetcore-webapi/references/problem-details.md |
| `src/ReferenceApp.Api/Idempotency/IdempotencyFilter.cs#api-idempotency-filter` | skills/clean-architecture/references/use-case-services.md |
| `src/ReferenceApp.Api/Program.cs#api-health-checks-setup` | skills/aspnetcore-webapi/references/rate-limiting-health-checks.md |
| `src/ReferenceApp.Api/Program.cs#api-pipeline` | skills/aspnetcore-webapi/references/endpoints-openapi.md |
| `src/ReferenceApp.Api/Program.cs#api-problem-details-setup` | skills/aspnetcore-webapi/references/problem-details.md |
| `src/ReferenceApp.Api/Program.cs#api-versioning-openapi-setup` | skills/aspnetcore-webapi/references/endpoints-openapi.md |
| `src/ReferenceApp.Api/RateLimiting/RateLimitingSetup.cs#api-rate-limiting` | skills/aspnetcore-webapi/references/rate-limiting-health-checks.md |
| `src/ReferenceApp.Api/ReferenceApp.Api.csproj#sdk-container-properties` | skills/dotnet-devops/references/sdk-container-publishing.md |
| `src/ReferenceApp.Application/Abstractions/Ports.cs#app-ports` | skills/clean-architecture/SKILL.md |
| `src/ReferenceApp.Application/Caching/CacheKeys.cs#cache-keys-ttl` | skills/redis-caching/SKILL.md |
| `src/ReferenceApp.Application/DependencyInjection.cs#di-add-layer` | skills/clean-architecture/references/layers-and-dependencies.md |
| `src/ReferenceApp.Application/Orders/OrderService.cs#app-cache-aside` | skills/redis-caching/SKILL.md |
| `src/ReferenceApp.Application/Orders/OrderService.cs#app-cache-invalidate` | skills/redis-caching/references/hybridcache.md |
| `src/ReferenceApp.Application/Orders/OrderService.cs#app-idempotent-mark-paid` | skills/clean-architecture/references/use-case-services.md |
| `src/ReferenceApp.Application/Orders/OrderService.cs#app-keyset-pagination` | skills/efcore/references/query-optimization.md |
| `src/ReferenceApp.Application/Orders/OrderService.cs#app-order-service` | skills/clean-architecture/SKILL.md |
| `src/ReferenceApp.Application/Orders/OrderService.cs#app-paged-projection` | skills/efcore/SKILL.md |
| `src/ReferenceApp.Contracts/Orders/OrderMessages.cs#contracts-order-placed` | skills/csharp/references/coding-standards.md<br>skills/masstransit/references/message-contracts.md |
| `src/ReferenceApp.Domain/Common/AggregateRoot.cs#domain-aggregate-root` | skills/clean-architecture/references/ddd-tactical.md |
| `src/ReferenceApp.Domain/Orders/Money.cs#domain-money-value-object` | skills/csharp/SKILL.md |
| `src/ReferenceApp.Domain/Orders/Order.cs#domain-order-aggregate` | skills/csharp/references/coding-standards.md |
| `src/ReferenceApp.Infrastructure/Caching/CachingExtensions.cs#hybridcache-redis-setup` | skills/redis-caching/references/hybridcache.md |
| `src/ReferenceApp.Infrastructure/Caching/RedisDistributedLock.cs#redis-distributed-lock` | skills/redis-caching/references/distributed-lock.md |
| `src/ReferenceApp.Infrastructure/Caching/RedisDistributedLock.cs#redis-scan-keys` | skills/redis-caching/references/keys-ttl-invalidation.md |
| `src/ReferenceApp.Infrastructure/Http/PaymentGatewayClient.cs#http-client-registration` | skills/aspnetcore-webapi/references/resilient-httpclient.md |
| `src/ReferenceApp.Infrastructure/Http/PaymentGatewayClient.cs#http-typed-client` | skills/aspnetcore-webapi/references/resilient-httpclient.md |
| `src/ReferenceApp.Infrastructure/Idempotency/IdempotencyCleanupService.cs#background-periodic-cleanup` | skills/csharp/SKILL.md |
| `src/ReferenceApp.Infrastructure/Idempotency/IdempotencyStore.cs#api-idempotency-store` | skills/aspnetcore-webapi/references/idempotency-key.md |
| `src/ReferenceApp.Infrastructure/Messaging/Consumers.cs#consumer-external-call` | skills/masstransit/references/consumers-retry-redelivery.md |
| `src/ReferenceApp.Infrastructure/Messaging/Consumers.cs#consumer-idempotent` | skills/masstransit/references/idempotent-consumers.md |
| `src/ReferenceApp.Infrastructure/Messaging/MessagingExtensions.cs#masstransit-publisher` | skills/masstransit/references/outbox-inbox.md |
| `src/ReferenceApp.Infrastructure/Messaging/MessagingExtensions.cs#masstransit-setup` | skills/masstransit/SKILL.md |
| `src/ReferenceApp.Infrastructure/Messaging/OrderStateMachine.cs#saga-class-map` | skills/masstransit/references/saga-state-machine.md |
| `src/ReferenceApp.Infrastructure/Messaging/OrderStateMachine.cs#saga-state` | _(not cited yet)_ |
| `src/ReferenceApp.Infrastructure/Messaging/OrderStateMachine.cs#saga-state-machine` | skills/masstransit/references/saga-state-machine.md |
| `src/ReferenceApp.Infrastructure/Persistence/Configurations/OrderConfiguration.cs#efcore-concurrency-token` | skills/efcore/references/postgresql.md |
| `src/ReferenceApp.Infrastructure/Persistence/Configurations/OrderConfiguration.cs#efcore-entity-configuration` | skills/efcore/SKILL.md |
| `src/ReferenceApp.Infrastructure/Persistence/OrderingDbContext.cs#efcore-dbcontext` | skills/efcore/references/patterns.md |
| `src/ReferenceApp.Infrastructure/Persistence/PersistenceExtensions.cs#efcore-provider-selection` | skills/efcore/references/patterns.md |
| `src/ReferenceApp.Infrastructure/Persistence/PersistenceExtensions.cs#options-registration` | skills/aspnetcore-webapi/references/options-and-di.md |
| `src/ReferenceApp.Infrastructure/Persistence/PersistenceExtensions.cs#options-validate-on-start` | skills/aspnetcore-webapi/references/options-and-di.md |
| `src/ReferenceApp.Infrastructure/Persistence/ResilientTransaction.cs#efcore-execution-strategy-transaction` | skills/efcore/references/sqlserver.md |
| `src/ReferenceApp.Migrations.PostgreSql/DesignTimeDbContextFactory.cs#efcore-design-time-factory` | skills/efcore/references/migrations-workflow.md |
| `src/ReferenceApp.Migrations.PostgreSql/Migrations/20261122180522_AddOrderStatusIndex.cs#efcore-migration-concurrent-index` | skills/efcore/references/migrations-workflow.md |
| `src/ReferenceApp.Migrations.SqlServer/Migrations/20261122180527_AddOrderStatusIndex.cs#efcore-migration-online-index` | skills/efcore/references/migrations-workflow.md |
| `tests/Directory.Build.props#testing-project-defaults` | skills/dotnet-build-setup/references/directory-build-props.md<br>skills/dotnet-testing/references/scaffold-test-project.md |
| `tests/ReferenceApp.ArchitectureTests/LayerDependencyTests.cs#architecture-tests` | skills/clean-architecture/references/architecture-tests.md |
| `tests/ReferenceApp.IntegrationTests/Api/OrdersApiTests.cs#test-api-theory-per-provider` | skills/integration-testing/references/webapplicationfactory.md |
| `tests/ReferenceApp.IntegrationTests/Api/OrdersApiTests.cs#test-api-validation-400` | skills/aspnetcore-webapi/references/validation.md |
| `tests/ReferenceApp.IntegrationTests/Api/OrdersApiTests.cs#test-idempotency-replay` | skills/aspnetcore-webapi/references/idempotency-key.md |
| `tests/ReferenceApp.IntegrationTests/Api/OrdersApiTests.cs#test-resource-authz-403` | skills/aspnetcore-auth/references/testing-auth.md |
| `tests/ReferenceApp.IntegrationTests/Caching/RedisTests.cs#test-redis-cache-l2` | skills/redis-caching/references/testing-redis.md |
| `tests/ReferenceApp.IntegrationTests/Caching/RedisTests.cs#test-redis-lock` | skills/redis-caching/references/testing-redis.md |
| `tests/ReferenceApp.IntegrationTests/Infrastructure/ReferenceAppFactory.cs#webapplicationfactory` | skills/integration-testing/SKILL.md |
| `tests/ReferenceApp.IntegrationTests/Infrastructure/TestDoubles.cs#test-auth-handler` | skills/aspnetcore-auth/references/testing-auth.md |
| `tests/ReferenceApp.IntegrationTests/Infrastructure/TestEnvironment.cs#respawn-create` | skills/integration-testing/references/respawn-db-reset.md |
| `tests/ReferenceApp.IntegrationTests/Infrastructure/TestEnvironment.cs#respawn-reset` | skills/integration-testing/references/respawn-db-reset.md |
| `tests/ReferenceApp.IntegrationTests/Infrastructure/TestEnvironment.cs#testcontainers-containers` | skills/integration-testing/SKILL.md |
| `tests/ReferenceApp.IntegrationTests/Infrastructure/TestEnvironment.cs#testcontainers-start-parallel` | skills/integration-testing/references/testcontainers.md |
| `tests/ReferenceApp.IntegrationTests/Messaging/MessagingTests.cs#masstransit-test-harness` | skills/integration-testing/references/masstransit-test-harness.md |
| `tests/ReferenceApp.IntegrationTests/Messaging/MessagingTests.cs#test-outbox-end-to-end` | skills/masstransit/references/outbox-inbox.md |
| `tests/ReferenceApp.IntegrationTests/Persistence/PersistenceTests.cs#test-concurrency-conflict` | skills/efcore/references/concurrency-and-transactions.md |
| `tests/ReferenceApp.UnitTests/Domain/MoneyTests.cs#test-theory` | skills/dotnet-testing/references/xunit-v3-authoring.md |
| `tests/ReferenceApp.UnitTests/Domain/OrderTests.cs#test-idempotent-domain` | skills/dotnet-testing/references/xunit-v3-authoring.md |
| `tests/ReferenceApp.UnitTests/Domain/OrderTests.cs#test-unit-aaa` | skills/dotnet-testing/SKILL.md |
<!-- snippets:end -->
