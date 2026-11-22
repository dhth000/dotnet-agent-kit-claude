# Wrapper: requires Node.js 18+ (installed with Claude Code).
node (Join-Path $PSScriptRoot "check-snippets.mjs") @args
exit $LASTEXITCODE
