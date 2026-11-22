# Solution layout

```text
<Service>/
├── <Service>.slnx                     # XML solution format (default from .NET 10 SDK)
├── global.json  Directory.Build.props  Directory.Packages.props  .editorconfig
├── .config/dotnet-tools.json          # dotnet-ef and other local tools
├── src/
│   ├── <Service>.Domain/              # Orders/, Common/
│   ├── <Service>.Contracts/           # Orders/, Payments/ (messages)
│   ├── <Service>.Application/         # Abstractions/ (ports), Orders/ (service, DTOs), Caching/
│   ├── <Service>.Infrastructure/      # Persistence/, Messaging/, Caching/, Http/, Idempotency/
│   ├── <Service>.Migrations.PostgreSql/
│   ├── <Service>.Migrations.SqlServer/
│   └── <Service>.Api/                 # Program.cs, Endpoints/, Auth/, ErrorHandling/
├── tests/
│   ├── <Service>.UnitTests/
│   ├── <Service>.IntegrationTests/
│   └── <Service>.ArchitectureTests/
├── Dockerfile  .dockerignore  compose.yaml  azure-pipelines.yml
```

## Recommendations
- [Official] Use `.slnx`; migrate with `dotnet sln <file>.sln migrate` and delete the old `.sln` (keeping both confuses tooling).
- [Convention] `src/` and `tests/` at the root; test project name = production project + `.UnitTests`/`.IntegrationTests`.
- [Convention] Namespaces follow folders (`<Service>.Application.Orders`).
- [Team choice] One migrations project per database provider when a service supports more than one. Reason: each provider gets its own model snapshot and SQL.
- [Opinion] Feature folders inside each layer. Alternative: vertical-slice projects (`<Service>.Orders`) when features are deployed or owned independently — keep the same dependency rules inside each slice.

## Pitfalls
- [Convention] Putting tests next to sources (`src/X/Tests/`) packs test code into production builds unless excluded.
- [Official] Mixing `.sln` and `.slnx` in one folder: `dotnet build` without arguments fails to choose.

## Sources
- [dotnet sln (slnx, migrate)](https://learn.microsoft.com/dotnet/core/tools/dotnet-sln) — .NET 10 — 2026-11-23
- [Organizing and testing projects with the .NET CLI](https://learn.microsoft.com/dotnet/core/tutorials/testing-with-cli) — 2026-11-23
- [dotnet/eShop repository layout](https://github.com/dotnet/eShop) — 2026-11-23
- Port: SRC_AARON/skills/project-structure/SKILL.md (slnx and layout sections; release-notes/versioning scripts dropped), snapshot 2026-11-23
