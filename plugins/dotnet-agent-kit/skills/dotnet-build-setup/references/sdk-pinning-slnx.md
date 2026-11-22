# SDK pinning and .slnx

## global.json (ReferenceApp)
```json
{
  "sdk": { "version": "10.0.100", "rollForward": "latestFeature" },
  "test": { "runner": "Microsoft.Testing.Platform" }
}
```
`rollForward: latestFeature` accepts any installed 10.0.x SDK at or above the pinned feature band. The `test.runner` entry switches `dotnet test` to Microsoft Testing Platform for the whole solution on SDK 10+.

| rollForward | Accepts |
|---|---|
| `disable` | exactly the version |
| `patch` | same feature band, latest patch |
| `latestFeature` | same major.minor, any higher feature band/patch |
| `latestMinor` / `latestMajor` | newer minor/major (avoid for reproducible CI) |

## .slnx
- XML solution format; default for `dotnet new sln` on SDK 10. Migrate with `dotnet sln <name>.sln migrate`, then delete the `.sln`.
- Folders: `<Folder Name="/src/">` with `<Project Path="..."/>` entries.

## Recommendations
- [Official] Commit `global.json`; CI installs from it (`UseDotNet@2` with `useGlobalJson: true`, `actions/setup-dotnet` with `global-json-file`).
- [Official] Prefer `latestFeature` over `latestMajor` so CI and laptops stay on the same major SDK.
- [Official] Use `.slnx` for new solutions; keep only one solution format per folder.
- [Convention] Upgrade the SDK pin in its own PR together with any `TargetFramework` change.

## Pitfalls
- [Official] With `test.runner = Microsoft.Testing.Platform`, every test project in the solution must be MTP-capable; VSTest-only projects stop running.
- [Official] A `global.json` that pins an SDK which is not installed fails every `dotnet` command in that folder.

## Sources
- [global.json overview](https://learn.microsoft.com/dotnet/core/tools/global-json) — .NET 10 — 2026-11-23
- [Testing with dotnet test (MTP mode via global.json)](https://learn.microsoft.com/dotnet/core/testing/unit-testing-with-dotnet-test) — .NET 10 — 2026-11-23
- [dotnet sln](https://learn.microsoft.com/dotnet/core/tools/dotnet-sln) — .NET 10 — 2026-11-23
- [UseDotNet@2 task](https://learn.microsoft.com/azure/devops/pipelines/tasks/reference/use-dotnet-v2) — 2026-11-23
- Port: SRC_AARON/skills/project-structure/SKILL.md (slnx and global.json sections) (snapshot 2026-11-23)
