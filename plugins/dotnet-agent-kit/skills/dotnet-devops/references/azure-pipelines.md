# Azure Pipelines for .NET services

<!-- snippet: samples/ReferenceApp/azure-pipelines.yml#azure-pipelines-app -->
```yaml
trigger:
  branches:
    include: [main]
pr:
  branches:
    include: [main]

variables:
  buildConfiguration: Release
  NUGET_PACKAGES: $(Pipeline.Workspace)/.nuget/packages
  appRoot: samples/ReferenceApp

stages:
  - stage: Build
    jobs:
      - job: build_test
        pool:
          vmImage: ubuntu-latest
        strategy:
          matrix:
            postgresql:
              testProvider: PostgreSql
            sqlserver:
              testProvider: SqlServer
        steps:
          - task: UseDotNet@2
            inputs:
              useGlobalJson: true
              workingDirectory: $(appRoot)

          - task: Cache@2
            displayName: Cache NuGet packages
            inputs:
              key: 'nuget | "$(Agent.OS)" | $(appRoot)/Directory.Packages.props'
              restoreKeys: 'nuget | "$(Agent.OS)"'
              path: $(NUGET_PACKAGES)

          - script: dotnet tool restore && dotnet restore ReferenceApp.slnx
            workingDirectory: $(appRoot)
            displayName: Restore

          - script: dotnet format ReferenceApp.slnx --verify-no-changes --no-restore
            workingDirectory: $(appRoot)
            displayName: Verify formatting

          # TF_BUILD=True turns on TreatWarningsAsErrors via Directory.Build.props.
          - script: dotnet build ReferenceApp.slnx -c $(buildConfiguration) --no-restore
            workingDirectory: $(appRoot)
            displayName: Build (analyzers as errors)

          - script: >
              dotnet test --solution ReferenceApp.slnx -c $(buildConfiguration) --no-build
              --report-trx --coverage --coverage-output-format cobertura --results-directory $(Agent.TempDirectory)/tests
            workingDirectory: $(appRoot)
            displayName: Test ($(testProvider))
            env:
              REFERENCEAPP_TEST_PROVIDERS: $(testProvider)

          - task: PublishTestResults@2
            condition: succeededOrFailed()
            inputs:
              testResultsFormat: VSTest
              testResultsFiles: $(Agent.TempDirectory)/tests/**/*.trx

          - task: PublishCodeCoverageResults@2
            condition: succeededOrFailed()
            inputs:
              summaryFileLocation: $(Agent.TempDirectory)/tests/**/*.cobertura.xml

  - stage: Package
    dependsOn: Build
    condition: and(succeeded(), eq(variables['Build.SourceBranch'], 'refs/heads/main'))
    jobs:
      - job: bundle_and_image
        pool:
          vmImage: ubuntu-latest
        steps:
          - task: UseDotNet@2
            inputs:
              useGlobalJson: true
              workingDirectory: $(appRoot)

          - script: |
              dotnet tool restore
              dotnet restore src/ReferenceApp.Migrations.PostgreSql -r linux-x64
              dotnet ef migrations bundle --project src/ReferenceApp.Migrations.PostgreSql \
                --startup-project src/ReferenceApp.Migrations.PostgreSql \
                --self-contained -r linux-x64 -o $(Build.ArtifactStagingDirectory)/efbundle-postgresql
              dotnet ef migrations script --idempotent --project src/ReferenceApp.Migrations.PostgreSql \
                --startup-project src/ReferenceApp.Migrations.PostgreSql -o $(Build.ArtifactStagingDirectory)/migrations-postgresql.sql
            workingDirectory: $(appRoot)
            displayName: Build migration bundle + idempotent script (reviewed before deploy)

          - publish: $(Build.ArtifactStagingDirectory)
            artifact: migrations

          - script: docker build --target final -t referenceapp-api:$(Build.BuildId) .
            workingDirectory: $(appRoot)
            displayName: Build container image
```

## Building blocks
| Need | Task / command |
|---|---|
| SDK from `global.json` | `UseDotNet@2` with `useGlobalJson: true` |
| NuGet cache | `Cache@2` keyed on `Directory.Packages.props`, `NUGET_PACKAGES` variable |
| Format gate | `dotnet format --verify-no-changes` |
| Analyzers as errors | `TF_BUILD=True` → `TreatWarningsAsErrors` in `Directory.Build.props` |
| Tests + coverage | `dotnet test --report-trx --coverage --coverage-output-format cobertura` (MTP extensions) |
| Publish results | `PublishTestResults@2` (VSTest/TRX), `PublishCodeCoverageResults@2` (Cobertura) |
| Per-provider tests | `strategy.matrix` + env var `REFERENCEAPP_TEST_PROVIDERS` |
| Artifacts | `publish:` step (pipeline artifacts) |
| Environments/approvals | `deployment` jobs targeting `environment:` with checks |

## Recommendations
- [Official] Use `ubuntu-latest` Microsoft-hosted agents for jobs that run Testcontainers (Docker available).
- [Official] Keep secrets in variable groups linked to Key Vault or secret variables; never in YAML.
- [Official] Use `PublishCodeCoverageResults@2` (v1 is deprecated).
- [Convention] Fail fast: format → build → unit tests → integration tests.
- [Convention] Package stage runs only on the main branch; deployments use environments with approvals.

## Pitfalls
- [Official] `PublishTestResults@2` with the wrong `testResultsFormat` silently publishes nothing.
- [Official] Cache keys without the lock/props file make the cache stale forever.
- [Official] Windows-hosted agents cannot run Linux containers (Testcontainers fail).
- [Convention] In Git Bash, `/t:PublishContainer` and container paths like `/bundle/...` are rewritten as Windows paths; use `-t:PublishContainer` and `MSYS_NO_PATHCONV=1` (hit while verifying the ReferenceApp).
- [Convention] Running integration tests for two providers in one process (shared static state) instead of a matrix.

## Sources
- [Build, test, and deploy .NET Core apps (Azure Pipelines)](https://learn.microsoft.com/azure/devops/pipelines/ecosystems/dotnet-core) — 2026-11-23
- [Pipeline caching (Cache@2)](https://learn.microsoft.com/azure/devops/pipelines/release/caching) — 2026-11-23
- [PublishTestResults@2](https://learn.microsoft.com/azure/devops/pipelines/tasks/reference/publish-test-results-v2) — 2026-11-23
- [PublishCodeCoverageResults@2](https://learn.microsoft.com/azure/devops/pipelines/tasks/reference/publish-code-coverage-results-v2) — 2026-11-23
- [Microsoft-hosted agents (software, Docker)](https://learn.microsoft.com/azure/devops/pipelines/agents/hosted) — 2026-11-23
- [Jobs: strategy matrix](https://learn.microsoft.com/azure/devops/pipelines/process/phases#multi-job-configuration) — 2026-11-23
- [Environments and approvals](https://learn.microsoft.com/azure/devops/pipelines/process/environments) — 2026-11-23
