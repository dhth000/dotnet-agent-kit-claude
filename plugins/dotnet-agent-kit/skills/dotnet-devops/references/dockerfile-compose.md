# Dockerfile, .dockerignore and compose

## Dockerfile essentials (see SKILL.md for the full ReferenceApp file)
- `FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build` → copy `global.json`, `Directory.*.props`, `*.csproj` → `dotnet restore` → copy `src/` → `dotnet publish -c Release --no-restore`.
- Extra target `migrations` builds a self-contained EF migration bundle from the same sources.
- `FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled AS final`, `USER $APP_UID`, `ASPNETCORE_HTTP_PORTS=8080`.

## .dockerignore (ReferenceApp)
```text
**/bin/
**/obj/
**/TestResults/
**/.git
**/.env*
**/secrets.json
**/*.pfx
**/*.pem
**/*.key
tests/
```

## compose for local development
Dependencies with healthchecks; secrets from a git-ignored `.env` (template `.env.example`); the API waits for the migration job:

<!-- snippet: samples/ReferenceApp/compose.yaml#compose-dev-dependencies -->
```yaml
services:
  postgres:
    image: postgres:17-alpine
    environment:
      POSTGRES_DB: referenceapp
      POSTGRES_USER: referenceapp
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD:?set POSTGRES_PASSWORD in .env}
    ports: ["5432:5432"]
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U referenceapp -d referenceapp"]
      interval: 5s
      retries: 10

  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    profiles: ["sqlserver"]
    environment:
      ACCEPT_EULA: "Y"
      MSSQL_SA_PASSWORD: ${MSSQL_SA_PASSWORD:?set MSSQL_SA_PASSWORD in .env}
    ports: ["1433:1433"]

  redis:
    image: redis:7.4-alpine
    ports: ["6379:6379"]
    healthcheck:
      test: ["CMD", "redis-cli", "ping"]
      interval: 5s
      retries: 10

  rabbitmq:
    image: rabbitmq:4.1-management-alpine
    ports: ["5672:5672", "15672:15672"]
    healthcheck:
      test: ["CMD", "rabbitmq-diagnostics", "-q", "ping"]
      interval: 10s
      retries: 10

  migrate:
    build:
      context: .
      target: migrations
    entrypoint: ["/bundle/efbundle-postgresql", "--connection", "Host=postgres;Database=referenceapp;Username=referenceapp;Password=${POSTGRES_PASSWORD}"]
    depends_on:
      postgres: { condition: service_healthy }

  api:
    build:
      context: .
      target: final
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      Database__Provider: PostgreSql
      Database__ConnectionString: Host=postgres;Database=referenceapp;Username=referenceapp;Password=${POSTGRES_PASSWORD}
      ConnectionStrings__Redis: redis:6379
      Messaging__RabbitMqUri: amqp://guest:guest@rabbitmq:5672/
      Jwt__Authority: ${JWT_AUTHORITY:-https://login.microsoftonline.com/common/v2.0}
    ports: ["8080:8080"]
    depends_on:
      migrate: { condition: service_completed_successfully }
      redis: { condition: service_healthy }
      rabbitmq: { condition: service_healthy }
```

## Recommendations
- [Official] Order layers from least to most frequently changing (props/csproj → restore → source → publish).
- [Official] Use `.dockerignore` to keep build context small and secrets out of the image.
- [Official] Prefer chiseled or distroless runtime images for production; use the full image only when you need a shell for diagnostics.
- [Official] Use `depends_on: condition: service_healthy` / `service_completed_successfully` to order startup in compose.
- [Convention] Compose is for local development only; production orchestration lives elsewhere.

## Pitfalls
- [Official] Secrets passed as build args are stored in image history.
- [Official] `latest` base tags make builds non-reproducible.
- [Convention] Default SA/postgres passwords hardcoded in compose files get copied into other environments; require them from `.env` (`${VAR:?message}`).
- [Convention] SQL Server containers need ≥ 2 GB memory; mark them optional (compose `profiles`).

## Sources
- [Docker: multi-stage builds](https://docs.docker.com/build/building/multi-stage/) — 2026-11-23
- [Docker: build best practices](https://docs.docker.com/build/building/best-practices/) — 2026-11-23
- [Docker: .dockerignore](https://docs.docker.com/build/concepts/context/#dockerignore-files) — 2026-11-23
- [.NET container images (chiseled, non-root)](https://learn.microsoft.com/dotnet/core/docker/container-images) — 2026-11-23
- [Containerize a .NET app (Dockerfile)](https://learn.microsoft.com/dotnet/core/docker/build-container) — 2026-11-23
- [Compose: depends_on conditions](https://docs.docker.com/reference/compose-file/services/#depends_on) — 2026-11-23
- [Compose: interpolation and required variables](https://docs.docker.com/reference/compose-file/interpolation/) — 2026-11-23
