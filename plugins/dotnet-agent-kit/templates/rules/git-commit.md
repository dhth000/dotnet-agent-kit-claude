---
paths:
  - "**/*"
---
# Commits and pull requests

Labels as in `csharp-style.md`.

## Commit messages
- [Official] Use Conventional Commits: `type(scope): subject`, types `feat`, `fix`, `refactor`, `perf`, `test`, `docs`, `build`, `ci`, `chore`; `!` or a `BREAKING CHANGE:` footer for breaking changes.
- [Team choice] `scope` is the code area (`orders`, `efcore`, `api`, `ci`), never a ticket id. Reason: scopes stay meaningful in `git log` across trackers.
- [Team choice] Work items go in the footer, in the host's syntax: Azure Boards `AB#123`; GitHub `Refs #123` / `Fixes #123`; GitLab `Closes #123`; Jira `Refs: PROJ-123`. Reason: each host links only its own syntax.
- [Convention] Generate the message from the actual staged diff (`git diff --staged`), not from the conversation; the body explains *why*, the diff shows *what*.
- [Convention] Subject in imperative mood, ≤ 72 characters, no trailing period.

## Scope of changes
- [Convention] One purpose per commit and per PR; split unrelated changes.
- [Convention] Never commit secrets, generated `bin/`/`obj/`, local settings or `.review/` reports.

## Safety
- [Team choice] Do not commit, push or create a PR/MR until the user confirms. Reason: these actions are visible to others and hard to undo.
- [Official] Never use `--no-verify`; fix the failing hook instead.
- [Convention] Never force-push a shared or protected branch (`main`, `master`, `develop`, `release/*`); `--force-with-lease` only on your own feature branch.

## Pull requests
- [Team choice] Detect the host from `git remote get-url origin` (Azure DevOps, GitHub, GitLab) and use its CLI (`az repos pr create`, `gh pr create`, `glab mr create`); if the CLI is missing or not signed in, print the command and the PR text instead of installing anything. Reason: no surprise installs or credential prompts.
- [Convention] PR description sections: What / Why / How tested / Risk & rollback / Work item.

Details: skill `code-review` (`references/pr-hosts.md`).

## Sources
- [Conventional Commits 1.0.0](https://www.conventionalcommits.org/en/v1.0.0/) — 2026-11-23
- [Link GitHub commits to Azure Boards (AB#)](https://learn.microsoft.com/azure/devops/boards/github/link-to-from-github) — 2026-11-23
- [Linking a pull request to an issue (GitHub keywords)](https://docs.github.com/issues/tracking-your-work-with-issues/using-issues/linking-a-pull-request-to-an-issue) — 2026-11-23
- [GitLab: closing issues automatically](https://docs.gitlab.com/user/project/issues/managing_issues/#closing-issues-automatically) — 2026-11-23
- [git push --force-with-lease](https://git-scm.com/docs/git-push) — 2026-11-23
- [az repos pr create](https://learn.microsoft.com/cli/azure/repos/pr) — 2026-11-23
- [gh pr create](https://cli.github.com/manual/gh_pr_create) — 2026-11-23
- [glab mr create](https://gitlab.com/gitlab-org/cli/-/blob/main/docs/source/mr/create.md) — 2026-11-23
