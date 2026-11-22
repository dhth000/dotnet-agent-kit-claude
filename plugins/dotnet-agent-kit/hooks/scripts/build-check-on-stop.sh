#!/usr/bin/env bash
# Stop: if C#/project files changed, build; on failure block the stop with the first 20 error lines.
# Respects stop_hook_active (never loops). Fail-open on internal problems.
. "$(dirname "$0")/lib.sh"
hook_read_input
[ "$(json_get stop_hook_active)" = "true" ] && exit 0
command -v dotnet >/dev/null 2>&1 || exit 0
command -v git >/dev/null 2>&1 || exit 0
dir="$(project_dir)"
git -C "$dir" rev-parse --is-inside-work-tree >/dev/null 2>&1 || exit 0

changed="$(git -C "$dir" status --porcelain -uall 2>/dev/null | awk '{print $NF}' | grep -E '\.(cs|csproj|props|targets)$' | head -n1)"
[ -z "$changed" ] && exit 0

# target: first solution at the repo root, else let dotnet pick
target="$(cd "$dir" && ls *.slnx *.sln 2>/dev/null | head -n1)"
secs="$(cfg_get build_check_timeout_seconds 180)"
case "$secs" in ''|*[!0-9]*) secs=180 ;; esac

out="$(cd "$dir" && { if command -v timeout >/dev/null 2>&1; then timeout "$secs" dotnet build $target --no-restore -v q -nologo 2>&1; else dotnet build $target --no-restore -v q -nologo 2>&1; fi; })"
rc=$?
[ $rc -eq 0 ] && exit 0
if [ $rc -eq 124 ]; then exit 0; fi   # timed out: do not block
errors="$(printf '%s\n' "$out" | grep -E 'error [A-Z]+[0-9]+' | sed 's/ \[[^]]*\]$//' | sort -u | head -n 20)"
[ -z "$errors" ] && errors="$(printf '%s\n' "$out" | tail -n 20)"
reason="dotnet build failed after your changes. Fix these errors before finishing:
$errors"
printf '{"decision":"block","reason":"%s"}\n' "$(json_escape "$reason")"
exit 0
