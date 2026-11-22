---
name: dotnet-build-setup
description: "Set up and maintain .NET solution build infrastructure: Directory.Build.props/targets, Central Package Management (and converting to it), global.json SDK pinning, .slnx, analyzers and warnings-as-errors, local tools, dotnet format. USE FOR: adding or upgrading NuGet packages with CPM, converting a solution to Directory.Packages.props, NU1008/NU1010 errors, enabling analyzers (CA*, VSTHRD*, EF1002), TreatWarningsAsErrors in CI, .editorconfig, dotnet-tools.json, dotnet format failures. DO NOT USE FOR: Dockerfiles or pipelines (use dotnet-devops), C# code fixes for analyzer findings (use csharp), test project setup (use dotnet-testing)."
license: MIT
user-invocable: false
metadata:
  status: stable
  sources: "SRC_AARON/skills/project-structure/SKILL.md ; SRC_AARON/skills/package-management/SKILL.md ; SRC_AARON/skills/local-tools/SKILL.md ; SRC_MS/plugins/dotnet-nuget/skills/convert-to-cpm/** ; SRC_MS/plugins/dotnet-msbuild/skills/directory-build-organization/SKILL.md (snapshot 2026-11-23)"
---
# .NET build setup

Always-on constraints: rule `package-management.md`. This skill covers how to set things up and fix them.

## When to use
- New solution, or a solution without CPM/`global.json`/shared props.
- Adding/updating/removing packages; resolving restore errors (NU1008, NU1010, NU1507, NU1605).
- Turning on analyzers, `TreatWarningsAsErrors`, `.editorconfig` severities.
- `dotnet format --verify-no-changes` fails in CI.

## Workflow: baseline for a service repo
1. `global.json` pins the SDK (`rollForward: latestFeature`); add `"test": { "runner": "Microsoft.Testing.Platform" }` when all test projects use MTP.
2. `Directory.Build.props`: target framework, nullable, implicit usings, `AnalysisLevel`, CI-only warnings-as-errors.
3. `Directory.Packages.props`: CPM on, transitive pinning on, analyzers as `GlobalPackageReference`.
4. `.editorconfig`: style + analyzer severities (template `templates/.editorconfig.dotnet`).
5. `.config/dotnet-tools.json`: pin `dotnet-ef` etc.; CI runs `dotnet tool restore`.
6. CI: `dotnet format --verify-no-changes`, `dotnet build` (warnings fail), tests.

<!-- snippet: samples/ReferenceApp/Directory.Build.props#build-directory-build-props -->
```xml
<PropertyGroup>
  <TargetFramework>net10.0</TargetFramework>
  <Nullable>enable</Nullable>
  <ImplicitUsings>enable</ImplicitUsings>
  <AnalysisLevel>latest-recommended</AnalysisLevel>
  <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
  <!-- Local builds stay fast and forgiving; CI (GitHub Actions sets CI, Azure Pipelines sets TF_BUILD) fails on any warning. -->
  <TreatWarningsAsErrors Condition="'$(CI)' == 'true' Or '$(TF_BUILD)' == 'True'">true</TreatWarningsAsErrors>
</PropertyGroup>
```

<!-- snippet: samples/ReferenceApp/Directory.Packages.props#build-cpm-header -->
```xml
<PropertyGroup>
  <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  <CentralPackageTransitivePinningEnabled>true</CentralPackageTransitivePinningEnabled>
</PropertyGroup>
<ItemGroup>
  <!-- Analyzer applied to every project without a PackageReference in each .csproj -->
  <GlobalPackageReference Include="Microsoft.VisualStudio.Threading.Analyzers" Version="18.12.1" />
</ItemGroup>
```

## Decision tree: package change
- New package → `dotnet add <project> package <Id> --version <x.y.z>`; with CPM the version lands in `Directory.Packages.props`.
- Upgrade → edit the single `<PackageVersion>` (or `dotnet add package --version`), restore, build, test; major version = own PR with release notes.
- One project needs a different version → `VersionOverride` on that `PackageReference`, with a comment explaining why.
- Not using CPM yet and the user asked to convert → follow `references/central-package-management.md` (baseline → convert → compare).
- Only asked to bump/align versions → do that; recommend CPM, do not convert unasked.

## Recommendations
- [Official] `ManagePackageVersionsCentrally` + `CentralPackageTransitivePinningEnabled` so transitive versions are governed too.
- [Official] `GlobalPackageReference` for analyzer packages instead of repeating `PackageReference` in each project.
- [Official] `AnalysisLevel` `latest-recommended` as the starting point; raise individual rule severities in `.editorconfig`.
- [Team choice] `TreatWarningsAsErrors` only when `CI`/`TF_BUILD` is set. Reason: fast local iteration, strict gate in CI.
- [Team choice] Formatter is `dotnet format` (no other formatter). Reason: ships with the SDK and honours `.editorconfig`.
- [Official] Pin local tools in `.config/dotnet-tools.json`; never rely on globally installed tools in CI.

## Pitfalls
- [Official] `Version` left on a `PackageReference` under CPM → NU1008.
- [Official] `PackageReference` without a matching `PackageVersion` → NU1010.
- [Official] Multiple feeds without package source mapping → NU1507 and dependency-confusion risk.
- [Official] Conditions on `$(TargetFramework)` in `Directory.Build.props` see an empty value; put such logic in `Directory.Build.targets`.
- [Convention] Suppressing analyzer warnings with a global `NoWarn` instead of fixing them or scoping them in `.editorconfig`.
- [Official] `InvariantGlobalization=true` breaks `Microsoft.Data.SqlClient` ("Globalization Invariant Mode is not supported"); found while building the ReferenceApp.

## References
| Topic | File |
|---|---|
| Directory.Build.props/targets, multi-level files | [references/directory-build-props.md](references/directory-build-props.md) |
| CPM, converting to CPM, version conflicts | [references/central-package-management.md](references/central-package-management.md) |
| global.json, rollForward, .slnx | [references/sdk-pinning-slnx.md](references/sdk-pinning-slnx.md) |
| Analyzer pack: CA, VSTHRD, EF1002, warnings as errors | [references/analyzers-pack.md](references/analyzers-pack.md) |
| Local tools manifest | [references/local-tools.md](references/local-tools.md) |
| dotnet format in CI and per file | [references/dotnet-format.md](references/dotnet-format.md) |

Templates shipped with the kit: `templates/Directory.Build.props.analyzers`, `templates/.editorconfig.dotnet` (the installer writes `*.suggested` copies only with `--suggest-build-config`).

## Evidence
Sources at the end of each reference. A/B results: `docs/eval-results.md#dotnet-build-setup`.

## Project overlay
If `.dotnet-agent-kit/overlays/dotnet-build-setup.md` exists in the target repository, read it and apply it on top of this skill (e.g. private feeds, a different analysis level). Overlays never relax rule `security.md`.
