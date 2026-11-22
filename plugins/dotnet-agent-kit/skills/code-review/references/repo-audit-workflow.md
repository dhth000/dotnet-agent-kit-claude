# Repository audit

Goal: a prioritized, honest picture of risk — not a line-by-line review of everything.

## 1. Map the repository
- Solution(s), projects and references; entrypoints (`Program.cs`, consumers, hosted services); data access; configuration; CI files.
- Stack detection: EF provider packages, MassTransit, Redis, auth packages, ABP.

## 2. Find hotspots
```bash
# churn (files changed most in the last 6 months)
git log --since=6.months --name-only --pretty=format: | grep -v '^$' | sort | uniq -c | sort -rn | head -30
# largest C# files
git ls-files -z '*.cs' | xargs -0 wc -l | sort -rn | head -20
```

## 3. Sample by risk (in this order)
1. Entrypoints and middleware pipeline (`Program.cs`, filters, exception handling).
2. Authentication/authorization configuration and sensitive endpoints.
3. Money/quantity calculations and state transitions.
4. Data access and migrations (recent and pending).
5. Configuration, secrets handling, CI/CD files.
6. Top churn files.
7. Largest files.
8. Tests: do critical paths have meaningful tests (`test-quality.md`)?

Run `analyzers-first.md` once for the whole solution.

## 4. Report
Template in `report-templates.md` (repo template), saved as `.review/repo-audit-<YYYY-MM-DD>[-n].md`, with:
- Findings (ranked), each with `file:line`.
- **Not reviewed**: areas skipped and why (time, size, no access).
- **Not applicable**: rule groups that do not apply (e.g. no messaging).
- **Top 10 recommended actions** in order.

## 5. Stop
Present the one-line summary and path, then **wait for the user** before creating any PR or issue with the report.

## Recommendations
- [Convention] State the sampling explicitly; an audit that claims full coverage of a large repo is not credible.
- [Convention] Prefer fewer, verified findings over many speculative ones.
- [Convention] Group repeated instances of one rule into one finding with a list of locations.

## Pitfalls
- [Convention] Reviewing generated code (migrations designer files, `*.g.cs`) as if hand-written.
- [Convention] Treating churn as a defect; it only prioritizes where to look.

## Sources
- [git log](https://git-scm.com/docs/git-log) — 2026-11-23
- [git ls-files](https://git-scm.com/docs/git-ls-files) — 2026-11-23
- [OWASP Code Review Guide](https://owasp.org/www-project-code-review-guide/) — 2026-11-23
- [Google engineering practices: what to look for in a code review](https://google.github.io/eng-practices/review/reviewer/looking-for.html) — 2026-11-23
