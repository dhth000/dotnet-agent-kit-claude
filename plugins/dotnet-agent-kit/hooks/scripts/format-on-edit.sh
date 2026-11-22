#!/usr/bin/env bash
# PostToolUse (Edit|Write|MultiEdit): whitespace-format the edited .cs file. Never blocks (fail-open).
. "$(dirname "$0")/lib.sh"
hook_read_input
fp="$(json_get tool_input.file_path)"
case "$fp" in *.cs) ;; *) exit 0 ;; esac
command -v dotnet >/dev/null 2>&1 || exit 0
[ -f "$fp" ] || exit 0
dir="$(project_dir)"
# --folder: no project load (fast); honours .editorconfig found from the folder.
( cd "$dir" 2>/dev/null && dotnet format whitespace "$dir" --folder --include "$fp" >/dev/null 2>&1 ) || true
exit 0
