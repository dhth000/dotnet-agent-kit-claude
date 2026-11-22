# Analyzer pack

The kit baseline (`templates/Directory.Build.props.analyzers`, `templates/.editorconfig.dotnet`) mirrors the ReferenceApp `.editorconfig` (shown with `yaml` highlighting for readability):

<!-- snippet: samples/ReferenceApp/.editorconfig#build-editorconfig-core -->
```yaml
csharp_style_namespace_declarations = file_scoped:error
dotnet_style_require_accessibility_modifiers = for_non_interface_members:warning
csharp_prefer_braces = true:warning
dotnet_sort_system_directives_first = true

# Async + threading: these are bugs, not style
dotnet_diagnostic.VSTHRD002.severity = error   # sync wait on Task (.Result/.Wait())
dotnet_diagnostic.VSTHRD100.severity = error   # async void
dotnet_diagnostic.VSTHRD103.severity = warning # sync call when async exists
dotnet_diagnostic.VSTHRD111.severity = none    # ConfigureAwait not needed in ASP.NET Core apps
dotnet_diagnostic.CA2007.severity = none       # same as above
dotnet_diagnostic.CA1849.severity = warning    # call async methods when in an async method
dotnet_diagnostic.CA2016.severity = warning    # forward the CancellationToken
# Security
dotnet_diagnostic.CA2100.severity = warning    # review SQL for injection
dotnet_diagnostic.CA5359.severity = error      # do not disable certificate validation
dotnet_diagnostic.EF1002.severity = error      # interpolated string in FromSqlRaw/ExecuteSqlRaw
```

| Rule | Catches | Severity |
|---|---|---|
| VSTHRD002 | `.Result`/`.Wait()` on tasks | error |
| VSTHRD100 | `async void` | error |
| VSTHRD103 | sync call when an async overload exists | warning |
| CA1849 | blocking call inside an async method | warning |
| CA2016 | `CancellationToken` not forwarded | warning |
| CA2100 | SQL built from strings | warning |
| CA5359 | certificate validation disabled | error |
| EF1002 | interpolated string passed to `FromSqlRaw`/`ExecuteSqlRaw` | error |

## Recommendations
- [Official] Set `<AnalysisLevel>latest-recommended</AnalysisLevel>` and `<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>` in `Directory.Build.props`.
- [Official] Add `Microsoft.VisualStudio.Threading.Analyzers` as a `GlobalPackageReference` for the VSTHRD rules.
- [Team choice] Warnings fail the build in CI only (`TreatWarningsAsErrors` conditioned on `CI`/`TF_BUILD`). Reason: developers see warnings locally, CI enforces them.
- [Convention] Tune noisy library-oriented rules (CA1848, CA1515) down for applications with a comment, not with a blanket `NoWarn`.
- [Convention] Turn off `CA1707`/`VSTHRD200` for `tests/**` only (test names use underscores; async tests have no `Async` suffix).
- [Official] Mark EF Core migrations as generated code (`[**/Migrations/*.cs] generated_code = true`) so analyzers skip them.

## Pitfalls
- [Official] `#pragma warning disable` without a justification comment hides real defects; scope suppressions to the smallest region.
- [Convention] Enabling `AnalysisLevel` `latest-all` on an existing codebase produces thousands of warnings; ratchet up rule by rule.

## Sources
- [Code analysis overview](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/overview) — .NET 10 — 2026-11-23
- [AnalysisLevel MSBuild property](https://learn.microsoft.com/dotnet/core/project-sdk/msbuild-props#analysislevel) — 2026-11-23
- [Configuration files for code analysis rules](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/configuration-files) — 2026-11-23
- [vs-threading analyzers](https://github.com/microsoft/vs-threading/blob/main/doc/analyzers/index.md) — 18.12 — 2026-11-23
- [CA1849](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1849), [CA2016](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca2016), [CA2100](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca2100), [CA5359](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca5359) — 2026-11-23
- [EF Core SQL queries and EF1002](https://learn.microsoft.com/ef/core/querying/sql-queries) — EF Core 10 — 2026-11-23
