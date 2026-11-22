# Central Package Management (CPM)

## Using CPM
- `Directory.Packages.props` at the repo (or solution) root with `ManagePackageVersionsCentrally=true`.
- `<PackageVersion Include="Id" Version="x.y.z" />` once per package, grouped with `Label`s.
- Projects: `<PackageReference Include="Id" />` (no `Version`). Exception: `VersionOverride="x.y.z"` with a comment.
- Analyzer/tooling packages for every project: `<GlobalPackageReference Include="Id" Version="x.y.z" />`.

## Converting an existing solution (only when asked)
1. **Guard**: any `packages.config` project → stop; migrate to `PackageReference` first.
2. **Baseline** (run from the solution folder so `global.json` applies):
   ```bash
   dotnet clean && dotnet restore && dotnet build --no-restore -bl:artifacts/baseline.binlog
   dotnet package list --format json --include-transitive --no-restore > artifacts/baseline-packages.json   # SDK 10+
   ```
3. **Audit**: package ids, versions per project, conflicts, MSBuild-property versions (`$(XVersion)`), conditional references, `.props`/`.targets` files that add packages.
4. **Convert**: create `Directory.Packages.props` (sorted `PackageVersion`s); remove only the `Version` attribute from `PackageReference`s; keep conditions and metadata (`PrivateAssets`, `IncludeAssets`). Resolve conflicts with the strategy the user chose (default: highest version; flag major jumps as high risk).
5. **Validate**: clean/restore/build again (`after-cpm.binlog`), list packages again, compare resolved versions per project; run tests if any resolved version changed.
6. **Report**: files changed, conflicts and how they were resolved, any `VersionOverride`, before/after package diff.

## Recommendations
- [Official] Enable `CentralPackageTransitivePinningEnabled` so a vulnerable transitive package can be lifted in one place.
- [Official] Use package source mapping when more than one feed is configured.
- [Convention] Keep related packages on one version (EF Core + providers, all MassTransit packages) and update them together.
- [Convention] Record every version change in the PR; major versions get their own PR with release-note links.

## Pitfalls
- [Official] NU1008: `Version` on a `PackageReference` under CPM. NU1010: missing `PackageVersion`. NU1507: multiple sources without mapping.
- [Official] Floating versions (`*`) and open ranges make builds non-reproducible; pin exact versions.
- [Convention] Converting to CPM and upgrading packages in the same change hides which one broke the build.
- [Convention] Reading `.binlog` files as text; open them with the MSBuild Structured Log Viewer instead.

## Sources
- [Central Package Management](https://learn.microsoft.com/nuget/consume-packages/central-package-management) — 2026-11-23
- [Package source mapping](https://learn.microsoft.com/nuget/consume-packages/package-source-mapping) — 2026-11-23
- [NU1008](https://learn.microsoft.com/nuget/reference/errors-and-warnings/nu1008) — 2026-11-23
- [dotnet package list](https://learn.microsoft.com/dotnet/core/tools/dotnet-package-list) — .NET 10 — 2026-11-23
- [dotnet add package](https://learn.microsoft.com/dotnet/core/tools/dotnet-add-package) — .NET 10 — 2026-11-23
- Port: SRC_MS/plugins/dotnet-nuget/skills/convert-to-cpm/** (workflow condensed), SRC_AARON/skills/package-management/SKILL.md (third-party framework examples dropped) (snapshot 2026-11-23)
