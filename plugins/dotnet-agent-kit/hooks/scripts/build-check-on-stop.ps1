# Stop: build when C#/project files changed; block with the first 20 errors. Honors stop_hook_active. Fail-open.
try {
    . "$PSScriptRoot/lib.ps1"
    $in = Read-HookInput
    if ($null -eq $in) { exit 0 }
    if ((Get-HookValue $in 'stop_hook_active') -eq $true) { exit 0 }
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue) -or -not (Get-Command git -ErrorAction SilentlyContinue)) { exit 0 }
    $dir = Get-ProjectDir $in
    $status = & git -C $dir status --porcelain -uall 2>$null
    if ($LASTEXITCODE -ne 0) { exit 0 }
    if (-not ($status | Where-Object { $_ -match '\.(cs|csproj|props|targets)"?$' })) { exit 0 }
    $secs = 180
    [int]::TryParse((Get-KitConfig $dir 'build_check_timeout_seconds' '180'), [ref]$secs) | Out-Null
    $target = Get-ChildItem -LiteralPath $dir -File | Where-Object { $_.Extension -in '.slnx', '.sln' } | Select-Object -First 1
    $argList = @('build')
    if ($target) { $argList += $target.FullName }
    $argList += @('--no-restore', '-v', 'q', '-nologo')
    $out = Join-Path ([IO.Path]::GetTempPath()) ("dak-build-" + [Guid]::NewGuid().ToString('N') + '.log')
    $p = Start-Process dotnet -ArgumentList $argList -WorkingDirectory $dir -NoNewWindow -PassThru -RedirectStandardOutput $out
    if (-not $p.WaitForExit($secs * 1000)) { try { $p.Kill() } catch { }; exit 0 }
    if ($p.ExitCode -eq 0) { Remove-Item $out -ErrorAction SilentlyContinue; exit 0 }
    $lines = Get-Content $out
    Remove-Item $out -ErrorAction SilentlyContinue
    $errors = @($lines | Where-Object { $_ -match 'error [A-Z]+[0-9]+' } | ForEach-Object { $_ -replace ' \[[^\]]*\]$', '' } | Sort-Object -Unique | Select-Object -First 20)
    if ($errors.Count -eq 0) { $errors = @($lines | Select-Object -Last 20) }
    $reason = "dotnet build failed after your changes. Fix these errors before finishing:`n" + ($errors -join "`n")
    [Console]::Out.WriteLine((@{ decision = 'block'; reason = $reason } | ConvertTo-Json -Compress))
} catch { }
exit 0
