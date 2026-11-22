---
name: code-review
description: "Criteria-based, reproducible review of .NET code: self-review of your own diff before a PR (including uncommitted changes), whole-repo audit, or a focused review (efcore, security, messaging, tests, architecture). Analyzer evidence first, then a rule catalog (COR, SEC, ARC, TST, PRF, CMP, OBS, DEP, MNT, ASY, EFC, MSG) and a production-risk checklist; findings with file:line in a fixed report format; PR/MR creation for Azure DevOps, GitHub and GitLab after confirmation. USE FOR: 'review my changes', 'audit this repository / top risks', 'security review of this branch or diff', 'check test quality', preparing a PR description, creating a PR/MR. DO NOT USE FOR: fixing the findings (use efcore, aspnetcore-auth, masstransit or csharp), writing new tests (use dotnet-testing), designing features (use clean-architecture)."
license: MIT
metadata:
  status: stable
  sources: "New content; test-quality reference adapted from SRC_MS/plugins/dotnet-test/skills/test-anti-patterns, detect-static-dependencies, generate-testability-wrappers (snapshot 2026-11-23)"
---
# Code review

Shared by all review agents. Read-only: a review produces findings, it does not edit code. Invoke with `/code-review [diff|repo|focus:<area>]`.

## Modes
| Mode | Scope | Workflow |
|---|---|---|
| `diff` (default) | your branch vs base, **including uncommitted and untracked files** | [references/self-review-workflow.md](references/self-review-workflow.md) |
| `repo` | whole repository, risk-based sampling | [references/repo-audit-workflow.md](references/repo-audit-workflow.md) |
| `focus:<area>` | `efcore`, `security`, `messaging`, `tests`, `architecture` | same as `diff`/`repo`, but only the rule groups below |

| Focus | Rule groups | Extra reading |
|---|---|---|
| `efcore` | EFC, CMP, PRF | skill `efcore` |
| `security` | SEC, OBS (PII) | skill `aspnetcore-auth`, rule `security.md` |
| `messaging` | MSG, COR (idempotency), ASY | skills `masstransit`, `redis-caching` |
| `tests` | TST | [references/test-quality.md](references/test-quality.md) |
| `architecture` | ARC, MNT | skill `clean-architecture` |

## Workflow (all modes)
1. **Scope**: compute the file list (diff incl. working tree, or repo sample). Exclude secret files; config files by name only.
2. **Evidence first**: `dotnet build --no-restore` (analyzer warnings) and `dotnet format --verify-no-changes`; record findings with source `analyzer`/`tool` ([references/analyzers-first.md](references/analyzers-first.md)).
3. **Rules**: walk the changed code against [references/review-rules.md](references/review-rules.md) and [references/production-risk-checklist.md](references/production-risk-checklist.md); verify each suspicion by reading the code or running the listed command.
4. **Report**: dedupe, rank, write with [references/report-templates.md](references/report-templates.md). Every finding has `file:line`, rule id, fix, source, confidence.
5. **Hand-off**: one-line summary + report path in chat. Do not declare PASS/FAIL; the user decides.
6. **PR/MR** (only when asked and confirmed): [references/pr-hosts.md](references/pr-hosts.md).

## Recommendations
- [Convention] Report only what you verified in code or tool output; mark inferences with low confidence.
- [Convention] Prefer analyzer/tool evidence over model judgement when both cover the same issue.
- [Convention] Respect project overlays and local patterns (rule `brownfield-change.md`); do not report deviations from this kit that the repo has deliberately chosen, unless they violate `security.md`.
- [Convention] Quantitative thresholds (method length, parameter count, class size) are heuristics; overlays may change them.
- [Team choice] Review output is a file under `.review/`; chat gets one line. Reason: long reports in chat are lost and hard to diff.

## Pitfalls
- [Convention] Reviewing only `git diff` of committed changes misses the uncommitted work the user is about to commit.
- [Convention] Copying secret values (connection strings, keys) into a finding; quote the file and line only.
- [Convention] Listing everything that passed; the report contains findings, plus "Not reviewed"/"Not applicable".
- [Convention] Style nitpicks the formatter would fix (report `dotnet format` once instead).
- [Convention] Recommending framework-wide rewrites in a diff review.

## References
| Topic | File |
|---|---|
| Rule catalog with severities and "do not report when" | [references/review-rules.md](references/review-rules.md) |
| Production risks analyzers miss (checklist + verification commands) | [references/production-risk-checklist.md](references/production-risk-checklist.md) |
| Self-review of a diff before a PR | [references/self-review-workflow.md](references/self-review-workflow.md) |
| Whole-repository audit | [references/repo-audit-workflow.md](references/repo-audit-workflow.md) |
| Test suite quality and testability | [references/test-quality.md](references/test-quality.md) |
| Analyzer/tool evidence before LLM judgement | [references/analyzers-first.md](references/analyzers-first.md) |
| Report format, finding schema, dedupe | [references/report-templates.md](references/report-templates.md) |
| Creating PRs/MRs on Azure DevOps, GitHub, GitLab | [references/pr-hosts.md](references/pr-hosts.md) |

## Evidence
Sources at the end of each reference. A/B results (recall of seeded defects, false positives): `docs/eval-results.md#code-review`.

## Project overlay
If `.dotnet-agent-kit/overlays/code-review.md` exists in the target repository, read it and apply it on top of this skill (e.g. thresholds, disabled rules, extra rules, PR template). Overlays never relax rule `security.md` or SEC rules.
