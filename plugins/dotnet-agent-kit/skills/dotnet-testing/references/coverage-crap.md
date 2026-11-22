# Coverage and CRAP score

## Collect
```bash
dotnet test --coverage --coverage-output-format cobertura --results-directory TestResults
dotnet tool run reportgenerator -reports:"TestResults/**/*.cobertura.xml" -targetdir:coverage-report -reporttypes:"Html;MarkdownSummaryGithub"
```
(`reportgenerator` as a local tool: `dotnet tool install dotnet-reportgenerator-globaltool`.)

## CRAP
**CRAP(m) = comp(m)² × (1 − cov(m))³ + comp(m)**, with `comp` = cyclomatic complexity and `cov` = coverage ratio (0..1).
| CRAP | Risk | Action |
|---|---|---|
| ≤ 5 | low | fine |
| 5–30 | moderate | add tests or simplify when touched |
| > 30 | high | test or refactor before changing |
A method with complexity ≥ 30 is "crappy" even at 100 % coverage (minimum CRAP = comp).

To bring a method below threshold *T* (only possible when comp < *T*): required coverage = 1 − ((T − comp) / comp²)^(1/3).

## CI gates
- Gate on **new/changed code**: no new method with CRAP > 30; line coverage of changed files ≥ team threshold.
- Global floors (e.g. line ≥ 80 %, branch ≥ 70 %) are a coarse fallback.
- Exclude generated code (migrations, `*.g.cs`) from coverage.

## Recommendations
- [Official] Use `Microsoft.Testing.Extensions.CodeCoverage` on MTP; publish Cobertura to the CI system.
- [Convention] Compute CRAP from tool output (ReportGenerator "Risk Hotspots" requires complexity data in the report); never estimate it mentally.
- [Opinion] Gate on CRAP for changed methods. Alternative: global coverage percentage when the team cannot compute per-diff metrics.
- [Convention] Treat coverage as a signal for untested risk, not as proof of test quality (see skill `code-review`, `test-quality.md`).

## Pitfalls
- [Convention] Chasing 100 % with assertion-free tests raises coverage without detecting bugs.
- [Official] Mixing coverage tools (coverlet + Microsoft CodeCoverage) in one run produces conflicting reports.
- [Convention] Formula errors: CRAP uses (1 − cov)³ and adds comp; SRC_AARON stated `Complexity × (1 − Coverage)²`, which is incorrect (see `docs/verification-notes.md`).

## Sources
- [Code coverage for unit testing (.NET)](https://learn.microsoft.com/dotnet/core/testing/unit-testing-code-coverage) — 2026-11-23
- [Microsoft Testing Platform code coverage extension](https://learn.microsoft.com/dotnet/core/testing/microsoft-testing-platform-extensions-code-coverage) — 2026-11-23
- [Alberto Savoia: CRAP metric (original definition)](https://www.artima.com/weblogs/viewpost.jsp?thread=215899) — 2026-11-23
- [ReportGenerator](https://github.com/danielpalme/ReportGenerator) — 2026-11-23
- Port: SRC_MS/plugins/dotnet-test/skills/coverage-analysis, crap-score; SRC_AARON/skills/crap-analysis/SKILL.md (CI threshold table; formula corrected) (snapshot 2026-11-23)
