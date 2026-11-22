#!/usr/bin/env bash
# Wrapper: requires Node.js 18+ (installed with Claude Code).
set -euo pipefail
exec node "$(dirname "$0")/check-snippets.mjs" "$@"
