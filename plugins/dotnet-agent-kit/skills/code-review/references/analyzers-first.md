# Analyzers first

Collect deterministic evidence before applying judgement.

```bash
dotnet build --no-restore -v q -clp:NoSummary 2>&1 | grep -E "warning|error" | sort -u > .review/build-warnings.txt
dotnet format --verify-no-changes --no-restore -v q 2>&1 | tail -20
dotnet list package --vulnerable --include-transitive 2>&1 | tail -30      # DEP02
```
(Restore first if `--no-restore` fails; do not modify files.)

## Mapping analyzer IDs to rules
| Analyzer | Rule |
|---|---|
| VSTHRD002, CA1849, VSTHRD103 | ASY01 |
| CA2016 | ASY02 |
| VSTHRD100 | ASY03 |
| EF1002, CA2100 | SEC02 |
| CA5359 | SEC03 |
| CS86xx (nullable) | COR (case by case) |
| NU1008/NU1010/NU1603 | DEP01 |
| NU1901–NU1904 (audit) | DEP02 |

## Recommendations
- [Convention] Analyzer findings get `Source = analyzer` and high confidence; do not re-derive them by reading code.
- [Convention] Only report warnings in changed files for `diff` mode (pre-existing warnings go to a single "baseline" note).
- [Official] Build with the repo's configuration (analyzers enabled by `Directory.Build.props`); do not pass extra severity flags that change the result.
- [Convention] If the build fails, report the first errors and stop the evidence phase; review continues on source only with lower confidence.

## Pitfalls
- [Convention] Running `dotnet format` without `--verify-no-changes` modifies files — a review must not.
- [Official] `--no-restore` on a fresh clone fails; restore is not a code change and may be run first.

## Sources
- [dotnet build](https://learn.microsoft.com/dotnet/core/tools/dotnet-build) — 2026-11-23
- [dotnet format](https://learn.microsoft.com/dotnet/core/tools/dotnet-format) — 2026-11-23
- [dotnet list package --vulnerable](https://learn.microsoft.com/dotnet/core/tools/dotnet-list-package) — 2026-11-23
- [NuGet audit warnings NU1901–NU1904](https://learn.microsoft.com/nuget/reference/errors-and-warnings/nu1901-nu1904) — 2026-11-23
