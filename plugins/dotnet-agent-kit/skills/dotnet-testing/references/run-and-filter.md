# Running and filtering tests

## 1. Detect the mode (read before choosing syntax)
| Signal | Meaning |
|---|---|
| `global.json` → `"test": {"runner": "Microsoft.Testing.Platform"}` (SDK 10+) | `dotnet test` runs in **native MTP mode** |
| no `test.runner`, project has `xunit.v3.mtp-v*` / `UseMicrosoftTestingPlatformRunner=true` | MTP app driven through the VSTest-mode bridge: MTP options go after `--` |
| `xunit.runner.visualstudio` + `Microsoft.NET.Test.Sdk`, no MTP runner | **VSTest** |
Resolve properties through `Directory.Build.props`/`.targets` and `Directory.Packages.props`, not just the `.csproj`.

## 2. Command shapes
| Mode | Shape |
|---|---|
| Native MTP (SDK 10) | `dotnet test --project <path> [options]` (or `--solution <slnx>`) |
| VSTest mode + MTP bridge | `dotnet test <path> -- [MTP options]` |
| VSTest | `dotnet test <path> --filter "<expr>" [--logger trx]` |

## 3. Filters for xUnit v3 on MTP
| Goal | Option |
|---|---|
| class | `--filter-class "*OrderTests"` |
| method | `--filter-method "*MarkPaid*"` |
| namespace | `--filter-namespace "ReferenceApp.IntegrationTests.Api"` |
| trait | `--filter-trait "Category=Smoke"` (`--filter-not-trait` to exclude) |
| complex | `--filter-query "/*/*/*IntegrationTests*/*[Category=Smoke]"` |
VSTest-style `--filter "FullyQualifiedName~X"` is **not** accepted by xUnit v3 on MTP.

## 4. Outputs
- TRX: `--report-trx` (package `Microsoft.Testing.Extensions.TrxReport`).
- Coverage: `--coverage --coverage-output-format cobertura` (package `Microsoft.Testing.Extensions.CodeCoverage`).
- Hang/crash: `--hangdump --hangdump-timeout 10m`, `--crashdump` (extensions `HangDump`/`CrashDump`).
- `--results-directory <dir>` for CI artifact collection; `--no-build` when already built.

ReferenceApp CI command (verified locally):
```bash
dotnet test --solution ReferenceApp.slnx -c Release --no-build \
  --report-trx --coverage --coverage-output-format cobertura --results-directory "$AGENT_TEMP/tests"
```

## Recommendations
- [Official] Pick the syntax from the detected mode; do not guess.
- [Official] Add the MTP extension package before using its options (unknown options fail the run).
- [Convention] Run the smallest scope while iterating; the full suite before commit and in CI.
- [Convention] Use traits (`[Trait("Category","Integration")]`) or separate projects to split slow tests.

## Pitfalls
- [Official] Positional project paths in native MTP mode (`dotnet test tests/X`) are rejected; use `--project`.
- [Official] `--report-trx` without `Microsoft.Testing.Extensions.TrxReport` → "Unknown option" and zero tests run (hit while building the ReferenceApp pipeline).
- [Convention] Exit code 8 (zero tests ran) usually means a wrong filter.

## Sources
- [dotnet test (SDK 10, MTP mode)](https://learn.microsoft.com/dotnet/core/tools/dotnet-test) — 2026-11-23
- [Microsoft Testing Platform overview and extensions](https://learn.microsoft.com/dotnet/core/testing/microsoft-testing-platform-intro) — 2026-11-23
- [Migrate from VSTest to MTP (filters)](https://learn.microsoft.com/dotnet/core/testing/migrating-vstest-microsoft-testing-platform) — 2026-11-23
- [xUnit.net v3 and Microsoft Testing Platform](https://xunit.net/docs/getting-started/v3/microsoft-testing-platform) — 2026-11-23
- [xUnit.net query filter language](https://xunit.net/docs/query-filter-language) — 2026-11-23
- [MTP exit codes](https://learn.microsoft.com/dotnet/core/testing/microsoft-testing-platform-exit-codes) — 2026-11-23
- Port: SRC_MS/plugins/dotnet-test/skills/run-tests, platform-detection, filter-syntax (xUnit branch only) (snapshot 2026-11-23)
