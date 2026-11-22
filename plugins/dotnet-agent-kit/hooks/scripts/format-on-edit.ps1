# PostToolUse: whitespace-format the edited .cs file. Never blocks.
try {
    . "$PSScriptRoot/lib.ps1"
    $in = Read-HookInput
    if ($null -eq $in) { exit 0 }
    $fp = [string](Get-HookValue $in 'tool_input.file_path')
    if (-not $fp.EndsWith('.cs') -or -not (Test-Path -LiteralPath $fp)) { exit 0 }
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { exit 0 }
    $dir = Get-ProjectDir $in
    Push-Location $dir
    & dotnet format whitespace $dir --folder --include $fp *> $null
    Pop-Location
} catch { }
exit 0
