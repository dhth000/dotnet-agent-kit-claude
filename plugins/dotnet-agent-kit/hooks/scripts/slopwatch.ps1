# PostToolUse: optional Slopwatch analysis (off unless slopwatch: true and the tool is installed).
try {
    . "$PSScriptRoot/lib.ps1"
    $in = Read-HookInput
    if ($null -eq $in) { exit 0 }
    $dir = Get-ProjectDir $in
    if ((Get-KitConfig $dir 'slopwatch' 'false').ToLowerInvariant() -ne 'true') { exit 0 }
    $fp = [string](Get-HookValue $in 'tool_input.file_path')
    if (-not $fp.EndsWith('.cs')) { exit 0 }
    Set-Location $dir
    if (Get-Command slopwatch -ErrorAction SilentlyContinue) { & slopwatch analyze -d . --hook; $rc = $LASTEXITCODE }
    elseif ((& dotnet tool list 2>$null) -match 'slopwatch') { & dotnet slopwatch analyze -d . --hook; $rc = $LASTEXITCODE }
    else { exit 0 }
    if ($rc -eq 2) { exit 2 }
} catch { }
exit 0
