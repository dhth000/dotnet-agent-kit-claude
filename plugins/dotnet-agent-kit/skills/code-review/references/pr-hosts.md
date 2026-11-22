# Pull/merge requests on Azure DevOps, GitHub and GitLab

## 1. Detect the host
`pr_host` in `.dotnet-agent-kit/dotnet-agent-kit.yaml` wins when not `auto`; otherwise:
```bash
url=$(git remote get-url origin)
case "$url" in
  *dev.azure.com*|*visualstudio.com*) host=azure-devops ;;
  *github.com*|*github.*)             host=github ;;
  *gitlab*)                           host=gitlab ;;   # self-hosted GitLab: set pr_host: gitlab when the URL is ambiguous
  *)                                  host=unknown ;;
esac
```

## 2. Prepare (no side effects)
- Branch is not protected (`main`, `master`, `develop`, `release/*`, or `protected_branches` from config).
- Commits follow rule `git-commit.md`; work item reference in the footer in the host's syntax.
- PR description (template below) written from the actual diff.

## 3. Confirm, then push and create
Ask the user to confirm **both** the push and the PR creation (show branch, target, title). Then:

| Host | Command | Work item syntax |
|---|---|---|
| Azure DevOps | `az repos pr create --source-branch <branch> --target-branch <base> --title "<title>" --description "<body>"` (needs `az extension add --name azure-devops` and `az login`) | `AB#123` |
| GitHub | `gh pr create --base <base> --head <branch> --title "<title>" --body-file <file>` (needs `gh auth login`) | `Fixes #123` / `Refs #123` |
| GitLab | `glab mr create --source-branch <branch> --target-branch <base> --title "<title>" --description "<body>"` (needs `glab auth login`) | `Closes #123` |

If the CLI is missing or not authenticated: **do not install it or log in on the user's behalf**. Print the install/login command and the ready-to-paste title and description.

## PR description template
```markdown
## What
<one paragraph: the change>
## Why
<problem / ticket context>
## How tested
<tests added/run, commands, results>
## Risk & rollback
<migrations, config, feature flags; how to roll back>
## Work item
<AB#123 | Fixes #123 | Closes #123>
```

## Recommendations
- [Team choice] Never push or create a PR/MR without explicit confirmation in the current conversation. Reason: externally visible and hard to undo.
- [Official] Use each host's own CLI and work-item linking syntax.
- [Convention] One purpose per PR; link the self-review report summary (not the file) in "How tested" if useful.
- [Convention] Never push to a protected branch; never force-push shared branches.

## Pitfalls
- [Convention] Guessing the host from the repo name instead of the remote URL.
- [Official] `az repos pr create` without the `azure-devops` extension fails; the error is not about permissions.
- [Convention] Putting the work item id in the commit scope (`feat(AB#123): ...`) breaks scope semantics (rule `git-commit.md`).

## Sources
- [az repos pr create](https://learn.microsoft.com/cli/azure/repos/pr) — 2026-11-23
- [Azure Boards: link commits and PRs with AB#](https://learn.microsoft.com/azure/devops/boards/github/link-to-from-github) — 2026-11-23
- [gh pr create](https://cli.github.com/manual/gh_pr_create) — 2026-11-23
- [GitHub: linking a pull request to an issue](https://docs.github.com/issues/tracking-your-work-with-issues/using-issues/linking-a-pull-request-to-an-issue) — 2026-11-23
- [glab mr create](https://gitlab.com/gitlab-org/cli/-/blob/main/docs/source/mr/create.md) — 2026-11-23
- [GitLab: closing issues automatically](https://docs.gitlab.com/user/project/issues/managing_issues/#closing-issues-automatically) — 2026-11-23
