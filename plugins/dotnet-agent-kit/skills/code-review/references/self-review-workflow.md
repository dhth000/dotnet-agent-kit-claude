# Self-review of a diff (before opening a PR)

## 1. Determine scope — include uncommitted work
```bash
BASE=${BASE:-$(git symbolic-ref --quiet --short refs/remotes/origin/HEAD 2>/dev/null | sed 's#^origin/##')}; BASE=${BASE:-main}
MB=$(git merge-base "origin/$BASE" HEAD 2>/dev/null || git merge-base "$BASE" HEAD)

# Exclude secret-bearing files from content diffs (pathspec magic)
EXCL=(':(exclude,glob)**/appsettings.*.json' ':(exclude,glob)**/secrets.json' ':(exclude,glob)**/*.pfx'
      ':(exclude,glob)**/*.pem' ':(exclude,glob)**/*.key' ':(exclude,glob)**/.env*')

git diff "$MB" --stat -- . "${EXCL[@]}"                     # committed + staged + unstaged vs merge base
git diff "$MB" -- . "${EXCL[@]}"                            # content (working tree)
git diff "$MB" --name-only -- '**/appsettings.*.json'       # config files: names only, never contents
git ls-files --others --exclude-standard                    # untracked files: read them individually
```
`appsettings.Development.json` may be read when `allow_read_appsettings_development: true` in `.dotnet-agent-kit/dotnet-agent-kit.yaml`; never Production/Staging (the `protect-secrets` hook blocks them).

## 2. Evidence
`dotnet build --no-restore -v q` and `dotnet format --verify-no-changes --no-restore` (see `analyzers-first.md`). Note warnings introduced in changed files.

## 3. Review
- Walk each changed file against `review-rules.md` (all groups, or the focus groups).
- Run the relevant items of `production-risk-checklist.md`.
- Check tests accompany behaviour changes (TST01) and migrations are safe (CMP01–03).

## 4. Write the report
- Path: `.review/self-review-<YYYY-MM-DD>.md`; if it exists use `-2`, `-3`, ... — never overwrite.
- If `.review/` is not ignored (`git check-ignore -q .review/x` fails), tell the user to add `.review/` to `.git/info/exclude` (local, not committed). Do not edit it yourself.
- Format: `report-templates.md` (diff template).
- Chat output: one line, e.g. `Self-review: 2 High, 3 Medium, 1 Low → .review/self-review-2026-11-23.md`.

## Recommendations
- [Convention] Diff against the merge base, not the moving tip of the base branch.
- [Convention] Include untracked files; new files are where most unreviewed code is.
- [Official] Use git pathspec exclusions to keep secret files out of the review context.
- [Convention] Never quote secret values in findings, even if seen.

## Pitfalls
- [Convention] `git diff main...HEAD` ignores staged/unstaged changes.
- [Convention] Overwriting an earlier review file loses the history of what was fixed.

## Sources
- [git diff](https://git-scm.com/docs/git-diff) — 2026-11-23
- [git merge-base](https://git-scm.com/docs/git-merge-base) — 2026-11-23
- [gitglossary: pathspec magic (exclude, glob)](https://git-scm.com/docs/gitglossary#Documentation/gitglossary.txt-aiddefpathspecapathspec) — 2026-11-23
- [gitignore / .git/info/exclude](https://git-scm.com/docs/gitignore) — 2026-11-23
