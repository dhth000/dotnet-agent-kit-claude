# Wrapper: requires Node.js 18+ (installed with Claude Code).
node (Join-Path $PSScriptRoot "eval-triggers.mjs") @args
exit $LASTEXITCODE
