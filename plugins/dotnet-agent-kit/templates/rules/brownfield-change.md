---
paths:
  - "**/*"
---
# Changing existing code

How to modify a codebase you did not write. Labels as in `csharp-style.md`.

- [Convention] Read the real code around the change point (callers, callees, tests, configuration) before editing; do not infer structure from names.
- [Team choice] Follow the patterns already used in the repository (naming, layering, error handling, test style). A local pattern beats this kit's general guidance unless it violates `security.md`. Reason: consistency lowers review cost.
- [Convention] Make the smallest diff that satisfies the request; do not reformat or reorder untouched code.
- [Convention] Never mix refactoring with feature or bug-fix changes in the same commit; propose refactors separately (list them in the PR or a follow-up note).
- [Convention] Do not change a file's local conventions (naming, brace style, `var` usage) as part of an unrelated edit.
- [Official] New parameters, options and configuration keys default to the safe behaviour (feature off, strict validation, least privilege, timeouts set).
- [Convention] Preserve public contracts (API routes, message contracts, DB schema, public types) unless the request explicitly includes the breaking change and its migration.
- [Convention] Add or update tests for the behaviour you change; run the affected tests before reporting completion.
- [Convention] When the request is ambiguous or the code contradicts it, state the assumption you made in the summary instead of guessing silently.
- [Convention] Report what you did not do (skipped steps, failing tests, unverified paths) explicitly.

Details: skills `csharp` (refactoring), `dotnet-testing` (characterization tests), `code-review` (self-review before PR).

## Sources
- [Unit testing best practices (characterizing existing behaviour before changes)](https://learn.microsoft.com/dotnet/core/testing/unit-testing-best-practices) — 2026-11-23
- [Refactoring guidance in Visual Studio (behaviour-preserving changes)](https://learn.microsoft.com/visualstudio/ide/refactoring-in-visual-studio) — 2026-11-23
- [Secure by default principles (Microsoft SDL)](https://learn.microsoft.com/compliance/assurance/assurance-microsoft-security-development-lifecycle) — 2026-11-23
- [Google engineering practices: small CLs](https://google.github.io/eng-practices/review/developer/small-cls.html) — 2026-11-23
