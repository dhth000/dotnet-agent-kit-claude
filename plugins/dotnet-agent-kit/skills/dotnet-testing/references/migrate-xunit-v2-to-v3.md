# Migrating xUnit v2 → v3

## Preflight
- Target frameworks: xUnit v3 needs .NET 8+ (or .NET Framework 4.7.2+); libraries of shared test helpers may stay .NET Standard 2.0.
- Detect the current runner: plain v2 = VSTest; v2 + `YTest.MTP.XUnit2` = MTP. **Preserve the runner** in the package migration; switching to MTP is a separate step.
- Inventory packages in `.csproj`, `Directory.Build.props/targets`, `Directory.Packages.props`.

## Steps
1. Packages: `xunit` → `xunit.v3` (or `xunit.v3.mtp-v2` when moving to MTP); `xunit.assert` → `xunit.v3.assert`; `xunit.core` → `xunit.v3.core`; `xunit.extensibility.*` → `xunit.v3.extensibility.core`; remove `xunit.abstractions`. Pin versions that exist on your feed (verify with restore).
2. `OutputType Exe` for test projects (shared `tests/Directory.Build.props`).
3. Runner: VSTest projects keep `xunit.runner.visualstudio` and set `IsTestingPlatformApplication=false`; MTP projects use `UseMicrosoftTestingPlatformRunner=true` (or `global.json` runner on SDK 10) and no VSTest adapter.
4. Source: remove `using Xunit.Abstractions;`; `async void` tests → `async Task`; `IAsyncLifetime` now returns `ValueTask`; `ITestOutputHelper` moved namespace; custom `BeforeAfterTestAttribute` overrides gain an `IXunitTest` parameter; skippable facts → `Assert.Skip`.
5. Build, run, and compare discovered/passed/failed/skipped counts with the v2 baseline.

## Recommendations
- [Official] Migrate packages and source together; a package-only change that leaves v2 APIs is incomplete.
- [Official] Keep the test platform unchanged during the framework migration.
- [Convention] Record before/after test counts in the PR.
- [Convention] Resolve companion packages (e.g. combinatorial data) as one compatible set.

## Pitfalls
- [Official] `async void` tests fail to compile in v3.
- [Official] Forgetting `OutputType Exe` → test project is not runnable.
- [Official] Mixing `xunit.runner.visualstudio` into an MTP project weakens runner selection and confuses tooling.

## Sources
- [Migrating from xUnit.net v2 to v3](https://xunit.net/docs/getting-started/v3/migration) — 2026-11-23
- [xUnit.net v3 and Microsoft Testing Platform](https://xunit.net/docs/getting-started/v3/microsoft-testing-platform) — 2026-11-23
- [Migrate from VSTest to Microsoft.Testing.Platform](https://learn.microsoft.com/dotnet/core/testing/migrating-vstest-microsoft-testing-platform) — 2026-11-23
- Port: SRC_MS/plugins/dotnet-test-migration/skills/migrate-xunit-to-xunit-v3/SKILL.md (steps 1–6 condensed) (snapshot 2026-11-23)
