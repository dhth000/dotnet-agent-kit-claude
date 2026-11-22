# Wrapper: requires Node.js 18+ (installed with Claude Code).
node (Join-Path $PSScriptRoot "validate-kit.mjs") @args
exit $LASTEXITCODE
