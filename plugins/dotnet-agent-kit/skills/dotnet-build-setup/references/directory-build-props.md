# Directory.Build.props and Directory.Build.targets

| File | Imported | Use for |
|---|---|---|
| `Directory.Build.props` | early (before the project body) | properties shared by all projects: `TargetFramework`, `Nullable`, `AnalysisLevel`, `TreatWarningsAsErrors` |
| `Directory.Build.targets` | late (after the project body) | logic that depends on project properties (`$(TargetFramework)`, `$(IsTestProject)`), custom targets |
| `Directory.Packages.props` | by NuGet/CPM | `PackageVersion`, `GlobalPackageReference` |

MSBuild imports only the **nearest** `Directory.Build.props` walking up from the project. A nested file (e.g. `tests/Directory.Build.props`) must import its parent explicitly with `<Import Project="$([MSBuild]::GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)../'))" />`, then add its own defaults:

<!-- snippet: samples/ReferenceApp/tests/Directory.Build.props#testing-project-defaults -->
```xml
<PropertyGroup>
  <OutputType>Exe</OutputType>
  <IsPackable>false</IsPackable>
  <IsTestProject>true</IsTestProject>
</PropertyGroup>
<ItemGroup>
  <PackageReference Include="xunit.v3.mtp-v2" />
  <PackageReference Include="Shouldly" />
  <PackageReference Include="Microsoft.Testing.Extensions.CodeCoverage" />
  <PackageReference Include="Microsoft.Testing.Extensions.TrxReport" />
</ItemGroup>
<ItemGroup>
  <Using Include="Xunit" />
  <Using Include="Shouldly" />
</ItemGroup>
```

## Recommendations
- [Official] Put the import of the parent file first in nested `Directory.Build.props` files.
- [Official] Keep per-project `.csproj` files minimal: references and project-specific properties only.
- [Official] Use `Directory.Build.targets` for anything conditioned on `$(TargetFramework)` or properties set in project files.
- [Official] Consider `<UseArtifactsOutput>true</UseArtifactsOutput>` (.NET 8+) to move `bin/obj` under `artifacts/` when tools need a single output root.
- [Convention] Test-only defaults (`OutputType Exe` for xUnit v3, test packages, global usings) go in `tests/Directory.Build.props`.

## Pitfalls
- [Official] A nested `Directory.Build.props` without the parent import silently drops all root settings for that subtree.
- [Official] Conditions on `$(TargetFramework)` in `.props` evaluate to empty in single-target projects at that point.
- [Convention] Package metadata (`Authors`, `PackageLicenseExpression`, SourceLink) in a service that is never packed adds noise; keep it for libraries.

## Sources
- [Customize your build by folder](https://learn.microsoft.com/visualstudio/msbuild/customize-by-directory) — 2026-11-23
- [MSBuild property functions (GetPathOfFileAbove)](https://learn.microsoft.com/visualstudio/msbuild/property-functions) — 2026-11-23
- [Artifacts output layout](https://learn.microsoft.com/dotnet/core/sdk/artifacts-output) — .NET 10 — 2026-11-23
- Port: SRC_MS/plugins/dotnet-msbuild/skills/directory-build-organization/SKILL.md (props vs targets, multi-level import), SRC_AARON/skills/project-structure/SKILL.md (snapshot 2026-11-23)
