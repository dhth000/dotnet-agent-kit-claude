# Behaviour-preserving refactoring

A refactor changes structure, never observable behaviour. Effort scales with blast radius.

## Classify first
| Requested as "refactor" | Actually is | Action |
|---|---|---|
| Rename/extract/move/inline/merge | Refactor | Do it here |
| Package or framework upgrade | Upgrade | Separate PR (rule `package-management.md`) |
| New flag, endpoint, behaviour | Feature | Separate change with tests first |
| Changed threshold/output/bug result | Behaviour change | Separate change, test reproduces the old/new behaviour |

For a mixed request, do the separable structural part, state what was deferred and why.

## Rename and move by bindings, not text
Find real references (C# LSP `findReferences`/`rename` from this plugin's `.lsp.json`, IDE refactoring, or compiler-guided edits). Plain find/replace only when every hit is verified. Include every `partial` declaration; edit generator inputs, never `*.g.cs`.

Check contracts the compiler cannot see before renaming: JSON property names, configuration keys bound by Options, message contract names (MassTransit uses type names for routing), EF Core column names (a property rename generates a migration).

## Verify proportionally
- Local/private change: edit, build, run the relevant tests once.
- Public/cross-project/serialized/multi-target change: green baseline first, then build + tests after; check serialization round-trips and migrations.

```bash
dotnet build --no-restore
dotnet test --no-build
```

## Recommendations
- [Official] Use binding-aware rename (Roslyn/LSP) instead of text replace.
- [Convention] One refactoring operation per commit; never mix with behaviour changes (rule `brownfield-change.md`).
- [Convention] When de-duplicating, keep the existing source of truth and make the copy delegate to it.
- [Convention] Renaming an entity property: check the generated migration is `RenameColumn`, not drop + add.
- [Convention] Renaming a message contract type changes its wire identity; add a new type instead (skill `masstransit`).
- [Convention] Report the commands you ran and their results; never claim success after a red build.

## Pitfalls
- [Convention] A green build does not prove reflection, DI-by-name, configuration binding or serialized names still match.
- [Convention] Editing tests to keep them green during a "refactor" hides a behaviour change.

## Sources
- [Refactoring in Visual Studio](https://learn.microsoft.com/visualstudio/ide/refactoring-in-visual-studio) — 2026-11-23
- [Managing migrations: column renames](https://learn.microsoft.com/ef/core/managing-schemas/migrations/managing#column-renames) — EF Core 10 — 2026-11-23
- [System.Text.Json property naming](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/customize-properties) — 2026-11-23
- [Breaking change rules for .NET libraries](https://learn.microsoft.com/dotnet/standard/library-guidance/breaking-changes) — 2026-11-23
- Port: SRC_MS/plugins/dotnet/skills/csharp-refactoring/SKILL.md + references/operation-catalog.md, snapshot 2026-11-23
