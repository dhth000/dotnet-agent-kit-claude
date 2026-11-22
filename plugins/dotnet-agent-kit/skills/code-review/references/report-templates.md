# Report templates

## Finding schema
| Severity | file:line | Rule | Problem | Fix | Source | Confidence |
|---|---|---|---|---|---|---|
| High | src/Api/Endpoints/OrdersEndpoints.cs:84 | SEC08 | Cancel loads order by id without ownership check | call `IAuthorizationService.AuthorizeAsync(user, resource, op)` before mutating | llm | high |

- **Source**: `analyzer` (compiler/Roslyn/NuGet), `tool` (rg, git, dotnet format), `llm` (model judgement).
- **Confidence**: `high` (verified in code/tool), `medium` (strong signal, context not fully read), `low` (inference).
- Every finding has a `file:line`; repeated instances → one row with additional locations listed underneath.
- Never paste secret values; reference the location only.

## Dedupe and ordering
1. Key = (rule id, file, line ± 3). Keep one finding per key, preferring source `analyzer` > `tool` > `llm`, then higher confidence.
2. Sort by severity (Critical → Low), then file path.

## Diff template (`.review/self-review-<date>[-n].md`)
```markdown
# Self-review <date>
Base: <branch>@<merge-base sha> · Head: <sha> (+ uncommitted) · Files: <n> changed, <m> untracked
Evidence: build <ok|n warnings in changed files>, format <ok|changes needed>, vulnerable packages <none|n>

## Findings
<table per schema>

## Not reviewed
- <path or area> — <reason>

## Not applicable
- <rule group> — <reason>
```

## Repo template (`.review/repo-audit-<date>[-n].md`)
```markdown
# Repository audit <date>
Scope & sampling: <what was read, in which order>
Evidence: <build/format/vulnerability summary>

## Findings
<table per schema>

## Top 10 recommended actions
1. ...

## Not reviewed
## Not applicable
```

## Recommendations
- [Convention] Do not list checks that passed; only findings plus "Not reviewed"/"Not applicable".
- [Convention] Do not conclude PASS/FAIL or "ready to merge"; state counts by severity.
- [Convention] Keep fixes actionable and specific (API/method to use), linked to the topic skill when useful.

## Pitfalls
- [Convention] Findings without line numbers cannot be verified or tracked.
- [Convention] Mixing severities of different scales (e.g. CVSS in one row, words in another).

## Sources
- [Google engineering practices: writing code review comments](https://google.github.io/eng-practices/review/reviewer/comments.html) — 2026-11-23
- [OWASP Risk Rating Methodology](https://owasp.org/www-community/OWASP_Risk_Rating_Methodology) — 2026-11-23
- [SARIF (results format concepts: rule id, location, level)](https://docs.oasis-open.org/sarif/sarif/v2.1.0/sarif-v2.1.0.html) — 2026-11-23
