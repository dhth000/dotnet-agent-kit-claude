# dotnet format

`dotnet format` applies `.editorconfig` style, whitespace and analyzer code fixes. It is the only formatter used by this kit.

```bash
dotnet format <solution> --verify-no-changes --no-restore          # CI gate (non-zero exit when changes are needed)
dotnet format <solution> --no-restore                              # fix everything locally
dotnet format whitespace --folder --include src/Foo/Bar.cs         # one file, no build needed (format-on-edit hook)
dotnet format <solution> --diagnostics IDE0005 --no-restore        # one diagnostic only
```

## Recommendations
- [Official] Run `--verify-no-changes` in CI after restore, before build.
- [Official] Use `whitespace --folder --include <file>` for fast per-file formatting without loading the solution.
- [Team choice] The `format-on-edit` hook formats only edited `.cs` files and never blocks. Reason: keeps diffs clean without slowing the agent.
- [Convention] Commit formatting-only changes separately from behaviour changes.

## Pitfalls
- [Official] Full `dotnet format` loads the solution and needs a successful restore; on a broken build use the `whitespace` subcommand.
- [Convention] Mixed line endings (CRLF from tools on Windows vs `end_of_line = lf`) cause endless diffs; add `.gitattributes` (`* text=auto eol=lf`).

## Sources
- [dotnet format](https://learn.microsoft.com/dotnet/core/tools/dotnet-format) — .NET 10 — 2026-11-23
- [Code-style rule options](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/code-style-rule-options) — 2026-11-23
- [gitattributes end-of-line conversion](https://git-scm.com/docs/gitattributes#_end_of_line_conversion) — 2026-11-23
