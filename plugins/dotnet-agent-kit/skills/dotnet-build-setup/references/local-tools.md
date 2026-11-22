# Local .NET tools

Tools used by the repo (`dotnet-ef`, report generators) are versioned per repository in `.config/dotnet-tools.json` and restored with `dotnet tool restore`.

```bash
dotnet new tool-manifest                       # once: creates .config/dotnet-tools.json
dotnet tool install dotnet-ef --version 10.0.15
dotnet tool restore                            # CI and fresh clones
dotnet ef migrations list                      # run as: dotnet <command>
```

ReferenceApp manifest:
```json
{ "version": 1, "isRoot": true,
  "tools": { "dotnet-ef": { "version": "10.0.15", "commands": ["dotnet-ef"], "rollForward": false } } }
```

## Recommendations
- [Official] Keep `isRoot: true` so tools from parent folders are not picked up.
- [Official] Pin tool versions to the runtime libraries they work with (`dotnet-ef` = EF Core version).
- [Convention] Every CI job that runs a tool calls `dotnet tool restore` first.
- [Convention] Update tool versions in the same PR as the related package upgrade.

## Pitfalls
- [Official] Globally installed tools (`dotnet tool install -g`) differ between machines and CI.
- [Convention] A `dotnet-ef` version older than the EF Core runtime fails with confusing design-time errors.

## Sources
- [Install and use a .NET local tool](https://learn.microsoft.com/dotnet/core/tools/local-tools-how-to-use) — 2026-11-23
- [dotnet tool restore](https://learn.microsoft.com/dotnet/core/tools/dotnet-tool-restore) — 2026-11-23
- [EF Core tools reference (dotnet-ef)](https://learn.microsoft.com/ef/core/cli/dotnet) — EF Core 10 — 2026-11-23
- Port: SRC_AARON/skills/local-tools/SKILL.md (documentation-tool examples dropped) (snapshot 2026-11-23)
