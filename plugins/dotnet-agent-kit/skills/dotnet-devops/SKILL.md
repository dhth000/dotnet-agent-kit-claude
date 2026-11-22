---
name: dotnet-devops
description: "Containerize and ship .NET services: multi-stage Dockerfiles (chiseled, non-root, .dockerignore, health), SDK container publishing (dotnet publish -t:PublishContainer), docker compose for local PostgreSQL/SQL Server/Redis/RabbitMQ, Azure Pipelines multi-stage YAML (NuGet cache, dotnet format gate, analyzers as errors, tests with coverage, Testcontainers on Microsoft-hosted Linux agents), EF Core migration bundles as pipeline artifacts. USE FOR: writing or fixing a Dockerfile or compose file, image size/security, building images without Docker, creating or debugging azure-pipelines.yml, publishing test results/coverage, deploying migrations from CI. DO NOT USE FOR: MSBuild/CPM/analyzer configuration (use dotnet-build-setup), writing migrations (use efcore), writing tests (use dotnet-testing / integration-testing)."
license: MIT
user-invocable: false
metadata:
  status: stable
  sources: "SRC_AARON/skills/sdk-container-publishing/** ; rest new content (snapshot 2026-11-23)"
---
# .NET DevOps: containers and Azure Pipelines

Examples: `samples/ReferenceApp/Dockerfile`, `compose.yaml`, `azure-pipelines.yml`.

## When to use
- Creating or reviewing a Dockerfile / compose file for a .NET service.
- Building images in CI (with or without a Docker daemon).
- Creating or fixing an Azure Pipelines YAML for build, test, coverage, packaging.
- Shipping EF Core schema changes from the pipeline.

## Workflow: container image
1. Choose: Dockerfile (need custom steps, multiple targets like a migration bundle) or SDK container publishing (plain ASP.NET app, no daemon on the build agent).
2. Restore in a cached layer (copy `*.csproj` + `Directory.*.props` first), publish in Release.
3. Runtime image: `aspnet:10.0-noble-chiseled` (or `ContainerFamily=noble-chiseled`); use the `-extra` variant when the app needs ICU/time zones (e.g. Microsoft.Data.SqlClient, culture formatting). Non-root `$APP_UID`, port 8080.
4. `.dockerignore` excludes `bin/`, `obj/`, tests, secrets, `.git`.
5. Health: expose `/health/live` and `/health/ready`; orchestrator probes them (chiseled images have no shell for `HEALTHCHECK CMD curl`).

<!-- snippet: samples/ReferenceApp/Dockerfile#docker-multistage -->
```dockerfile
# Build stage: full SDK, restore cached on project files only.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY .config/dotnet-tools.json .config/
COPY src/ReferenceApp.Domain/*.csproj src/ReferenceApp.Domain/
COPY src/ReferenceApp.Contracts/*.csproj src/ReferenceApp.Contracts/
COPY src/ReferenceApp.Application/*.csproj src/ReferenceApp.Application/
COPY src/ReferenceApp.Infrastructure/*.csproj src/ReferenceApp.Infrastructure/
COPY src/ReferenceApp.Migrations.PostgreSql/*.csproj src/ReferenceApp.Migrations.PostgreSql/
COPY src/ReferenceApp.Migrations.SqlServer/*.csproj src/ReferenceApp.Migrations.SqlServer/
COPY src/ReferenceApp.Api/*.csproj src/ReferenceApp.Api/
RUN dotnet restore src/ReferenceApp.Api/ReferenceApp.Api.csproj
COPY src/ src/
RUN dotnet publish src/ReferenceApp.Api/ReferenceApp.Api.csproj -c Release --no-restore -o /app/publish

# Migration bundle stage: a self-contained executable that applies migrations (run as a pipeline/job step, not at app start).
FROM build AS migrations
RUN dotnet tool restore \
 && dotnet restore src/ReferenceApp.Migrations.PostgreSql -r linux-x64 \
 && dotnet ef migrations bundle --project src/ReferenceApp.Migrations.PostgreSql \
      --startup-project src/ReferenceApp.Migrations.PostgreSql --self-contained -r linux-x64 -o /bundle/efbundle-postgresql

# Runtime stage: chiseled image (no shell, no package manager), runs as non-root by default.
# "-extra" adds ICU/tzdata: Microsoft.Data.SqlClient does not support invariant globalization.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "ReferenceApp.Api.dll"]
```

## Workflow: pipeline
1. Stage **Build**: `UseDotNet@2` from `global.json` → NuGet cache → `dotnet tool restore` + `restore` → `dotnet format --verify-no-changes` → `dotnet build` (TF_BUILD turns warnings into errors) → `dotnet test` with TRX + coverage per DB provider (matrix) → publish results.
2. Stage **Package** (main only): migration bundle + idempotent script as artifacts; container image.
3. Stage **Deploy** (per environment, with approvals): run the migration bundle, then roll out the image.

## Recommendations
- [Official] Multi-stage builds; final image without the SDK.
- [Official] Run as non-root (chiseled images default to the `app` user; `USER $APP_UID`).
- [Official] Pin base image tags (`10.0-noble-chiseled`), rebuild regularly for patches.
- [Official] Microsoft-hosted `ubuntu-latest` agents for Testcontainers (Linux containers + Docker).
- [Official] Cache NuGet packages keyed on `Directory.Packages.props`.
- [Team choice] Schema changes ship as a migration bundle run by the pipeline before the app rollout. Reason: reviewed, repeatable, no startup races.

## Pitfalls
- [Official] Copying the whole repo before `restore` invalidates the restore layer on every change.
- [Official] Secrets in `ENV`/`ARG` end up in image layers; use runtime configuration or BuildKit secrets.
- [Official] SDK container publishing tags `latest` unless `ContainerImageTag(s)` is set (tag drift in CI).
- [Official] Windows agents cannot run Linux Testcontainers; integration tests must run on Linux agents.
- [Convention] `HEALTHCHECK CMD curl ...` in a chiseled image fails (no curl/shell); rely on orchestrator HTTP probes.

## References
| Topic | File |
|---|---|
| Dockerfile, .dockerignore, compose for dev | [references/dockerfile-compose.md](references/dockerfile-compose.md) |
| SDK container publishing | [references/sdk-container-publishing.md](references/sdk-container-publishing.md) |
| Azure Pipelines YAML | [references/azure-pipelines.md](references/azure-pipelines.md) |
| Migration bundles in CI/CD | [references/migration-bundle-ci.md](references/migration-bundle-ci.md) |

## Evidence
Sources at the end of each reference. A/B results: `docs/eval-results.md#dotnet-devops`.

## Project overlay
If `.dotnet-agent-kit/overlays/dotnet-devops.md` exists in the target repository, read it and apply it on top of this skill (e.g. registry, agent pools, environments, approvals). Overlays never relax rule `security.md`.
