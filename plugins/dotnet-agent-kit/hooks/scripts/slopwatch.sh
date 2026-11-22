#!/usr/bin/env bash
# PostToolUse (Edit|Write|MultiEdit): optional Slopwatch analysis of dirty files.
# Off unless 'slopwatch: true' in .dotnet-agent-kit/dotnet-agent-kit.yaml AND the tool is installed.
# Exit 2 (from slopwatch --hook) feeds findings back to Claude; anything else is fail-open.
. "$(dirname "$0")/lib.sh"
hook_read_input
[ "$(to_lower "$(cfg_get slopwatch false)")" = "true" ] || exit 0
fp="$(json_get tool_input.file_path)"
case "$fp" in *.cs) ;; *) exit 0 ;; esac
dir="$(project_dir)"
cd "$dir" 2>/dev/null || exit 0
if command -v slopwatch >/dev/null 2>&1; then
  slopwatch analyze -d . --hook; rc=$?
elif dotnet tool list 2>/dev/null | grep -qi slopwatch; then
  dotnet slopwatch analyze -d . --hook; rc=$?
else
  exit 0
fi
[ "$rc" -eq 2 ] && exit 2
exit 0
