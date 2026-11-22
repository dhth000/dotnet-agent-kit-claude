# Wrapper: requires Node.js 18+ (installed with Claude Code).
node (Join-Path $PSScriptRoot "check-upstream.mjs") @args
exit $LASTEXITCODE
