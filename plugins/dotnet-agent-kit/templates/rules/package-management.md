---
paths:
  - "**/*.csproj"
  - "**/Directory.*.props"
  - "**/Directory.*.targets"
  - "**/global.json"
---
# Package and SDK management

Labels as in `csharp-style.md`.

- [Official] Use Central Package Management: versions live only in `Directory.Packages.props` (`<PackageVersion>`); `.csproj` files have `<PackageReference Include="..." />` without `Version`.
- [Official] Never use floating versions (`*`, `1.*`) or open ranges; pin exact versions for reproducible restores.
- [Official] Add, update and remove packages with `dotnet add package` / `dotnet remove package` (CPM-aware), then review the `Directory.Packages.props` diff.
- [Official] Apply repo-wide analyzers with `<GlobalPackageReference>` in `Directory.Packages.props`.
- [Official] Pin the SDK with `global.json` (`sdk.version` + `rollForward`), and use it in CI (`UseDotNet@2 useGlobalJson`, `actions/setup-dotnet global-json-file`).
- [Official] Shared build properties (`TargetFramework`, `Nullable`, analyzers) live in `Directory.Build.props`, not repeated per project.
- [Convention] Major version upgrades are their own PR and the description lists breaking changes and migration steps from the release notes.
- [Convention] Check licenses before adding a package; packages that moved to commercial licenses (FluentAssertions 8+, AutoMapper 15+, MassTransit 9+) need an explicit decision.
- [Official] Keep packages free of known vulnerabilities (`dotnet list package --vulnerable --include-transitive`, NuGet audit warnings on restore).
- [Convention] Repository tools (`dotnet-ef`, etc.) are pinned in `.config/dotnet-tools.json` and restored with `dotnet tool restore`.
- [Convention] Do not commit `bin/`, `obj/` or local NuGet caches.

Details: skill `dotnet-build-setup`.

## Sources
- [Central Package Management](https://learn.microsoft.com/nuget/consume-packages/central-package-management) — 2026-11-23
- [Package versioning / version ranges](https://learn.microsoft.com/nuget/concepts/package-versioning) — 2026-11-23
- [dotnet add package](https://learn.microsoft.com/dotnet/core/tools/dotnet-add-package) — .NET 10 — 2026-11-23
- [global.json overview](https://learn.microsoft.com/dotnet/core/tools/global-json) — .NET 10 — 2026-11-23
- [Customize your build (Directory.Build.props)](https://learn.microsoft.com/visualstudio/msbuild/customize-by-directory) — 2026-11-23
- [Auditing package dependencies for security vulnerabilities](https://learn.microsoft.com/nuget/concepts/auditing-packages) — 2026-11-23
- [.NET local tools](https://learn.microsoft.com/dotnet/core/tools/local-tools-how-to-use) — 2026-11-23
