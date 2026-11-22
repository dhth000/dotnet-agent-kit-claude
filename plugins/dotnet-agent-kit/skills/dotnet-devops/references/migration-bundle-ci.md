# Migration bundles in CI/CD

A migration bundle (`efbundle`) is a self-contained executable that applies pending migrations to a target database. It needs no SDK and no source code at deploy time.

## Build (CI, package stage)
```bash
dotnet tool restore
dotnet restore src/ReferenceApp.Migrations.PostgreSql -r linux-x64   # bundle needs RID-specific assets
dotnet ef migrations bundle --project src/ReferenceApp.Migrations.PostgreSql \
  --startup-project src/ReferenceApp.Migrations.PostgreSql \
  --self-contained -r linux-x64 -o $(Build.ArtifactStagingDirectory)/efbundle-postgresql
dotnet ef migrations script --idempotent --project src/ReferenceApp.Migrations.PostgreSql \
  --startup-project src/ReferenceApp.Migrations.PostgreSql -o $(Build.ArtifactStagingDirectory)/migrations-postgresql.sql
```
The Dockerfile `migrations` target produces the same bundle for compose/Kubernetes jobs.

## Apply (deploy stage, before the app rollout)
```bash
./efbundle-postgresql --connection "$(DbConnectionString)"   # secret variable, managed identity where possible
```

## Recommendations
- [Official] Build the bundle once per commit and promote the same artifact through environments.
- [Official] Keep the idempotent SQL script as a review artifact (DBA review, audit).
- [Official] Run the bundle before deploying the new app version; schema must be backward compatible with the old version during rollout (expand/contract).
- [Team choice] Applications never run `Database.Migrate()` at startup in shared environments. Reason: concurrent replicas race, and failures surface as app crashes instead of deploy failures.
- [Convention] Use a dedicated database identity with DDL rights for the migration step; the app identity gets DML only.

## Pitfalls
- [Official] Building the bundle for the wrong runtime identifier (Windows agent → Linux target) produces an unusable executable.
- [Official] Passing the connection string as a pipeline log-visible argument; use secret variables (masked).
- [Convention] Destructive migrations (drops) deployed in the same release as the code that stops using the column break rollback.

## Sources
- [Applying migrations: bundles](https://learn.microsoft.com/ef/core/managing-schemas/migrations/applying#bundles) — EF Core 10 — 2026-11-23
- [Applying migrations: SQL scripts (idempotent)](https://learn.microsoft.com/ef/core/managing-schemas/migrations/applying#sql-scripts) — 2026-11-23
- [Introducing DevOps-friendly EF Core migration bundles (.NET blog)](https://devblogs.microsoft.com/dotnet/introducing-devops-friendly-ef-core-migration-bundles/) — 2026-11-23
- [Azure Pipelines secret variables](https://learn.microsoft.com/azure/devops/pipelines/process/set-secret-variables) — 2026-11-23
