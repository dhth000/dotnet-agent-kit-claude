#!/usr/bin/env bash
# PreToolUse (Bash): block destructive or policy-violating commands; ask for risky-but-legit ones.
. "$(dirname "$0")/lib.sh"
hook_read_input
cmd="$(json_get tool_input.command)"
[ -z "$cmd" ] && exit 0
lc="$(to_lower "$cmd")"
dir="$(project_dir)"

has() { printf '%s' "$lc" | grep -Eq "$1"; }

# --no-verify anywhere in a git command
if has 'git[[:space:]].*--no-verify' || has 'git[[:space:]]+commit([[:space:]]+-[a-z]+)*[[:space:]]+-[a-z]*n[a-z]*([[:space:]]|$)'; then
  deny "guard-dangerous-commands: skipping git hooks (--no-verify / commit -n) is not allowed. Fix what the hook reports instead."
fi

# force push to a protected branch
if has 'git[[:space:]]+push' && has '(--force|--force-with-lease|[[:space:]]-f([[:space:]]|$)|[[:space:]]\+[a-z0-9])'; then
  target="$(printf '%s' "$cmd" | awk '{for(i=1;i<=NF;i++){if($i ~ /^-/)continue; a[++n]=$i}} END{ for(i=1;i<=n;i++) if(a[i]=="push"){ if(n>=i+2) print a[i+2]; } }')"
  target="${target#+}"; target="${target##*:}"
  if [ -z "$target" ] && command -v git >/dev/null 2>&1; then
    target="$(git -C "$dir" rev-parse --abbrev-ref HEAD 2>/dev/null)"
  fi
  while IFS= read -r pat; do
    [ -z "$pat" ] && continue
    # shellcheck disable=SC2254
    case "$target" in $pat) deny "guard-dangerous-commands: force-push to protected branch '$target' is not allowed." ;; esac
  done <<EOF
$(cfg_list protected_branches 'main, master, develop, release/*')
EOF
fi

has 'docker[[:space:]]+system[[:space:]]+prune.*(-a|--all)' && deny "guard-dangerous-commands: 'docker system prune -a' removes all unused images, networks and caches on this machine. Prune specific resources instead."
if has '(psql|sqlcmd|pgcli|mssql-cli|invoke-sqlcmd)' && has '(drop[[:space:]]+database|truncate[[:space:]]+table|truncate[[:space:]])'; then
  deny "guard-dangerous-commands: DROP DATABASE / TRUNCATE through a database CLI is blocked. Use migrations or ask the user to run it."
fi
has 'dotnet[[:space:]]+nuget[[:space:]]+push' && deny "guard-dangerous-commands: publishing packages ('dotnet nuget push') is not allowed from an agent session."
has 'git[[:space:]]+reset[[:space:]].*--hard' && ask "guard-dangerous-commands: 'git reset --hard' discards uncommitted work. Confirm."
if has 'git[[:space:]]+clean[[:space:]]+-[a-z]*f' && has 'git[[:space:]]+clean[[:space:]].*-[a-z]*x'; then
  ask "guard-dangerous-commands: 'git clean -fdx' deletes untracked AND ignored files (including local settings). Confirm."
fi
exit 0
