# SessionStart: short summary of the .NET repository (<= 15 lines). Never blocks.
try {
    . "$PSScriptRoot/lib.ps1"
    $in = Read-HookInput
    $dir = if ($in) { Get-ProjectDir $in } else { (Get-Location).Path }
    Set-Location $dir
    $sln = Get-ChildItem -File | Where-Object { $_.Extension -in '.slnx', '.sln' } | Select-Object -First 1
    if (-not $sln -and -not (Test-Path global.json) -and -not (Get-ChildItem -File -Filter *.csproj)) { exit 0 }
    $projFiles = @(Get-ChildItem -Recurse -Depth 4 -File -Include *.csproj, Directory.Packages.props, Directory.Build.props -ErrorAction SilentlyContinue | Where-Object { $_.FullName -notmatch '[\\/](bin|obj|node_modules)[\\/]' })
    $pkgs = ($projFiles | ForEach-Object { Get-Content -Raw $_.FullName }) -join "`n"
    function Has([string]$p) { if ($pkgs -match $p) { 'yes' } else { 'no' } }
    $sdk = ''; $runner = ''
    if (Test-Path global.json) { $gj = Get-Content -Raw global.json | ConvertFrom-Json; $sdk = $gj.sdk.version; if ($gj.test) { $runner = $gj.test.runner } }
    $tests = ($projFiles | Where-Object { $_.Name -match 'Tests?\.csproj$' } | Select-Object -First 6 | ForEach-Object { $_.BaseName }) -join ','
    $db = @(); if ($pkgs -match 'Npgsql.EntityFrameworkCore') { $db += 'PostgreSQL' }; if ($pkgs -match 'EntityFrameworkCore.SqlServer') { $db += 'SQL Server' }
    $host2 = Get-KitConfig $dir 'pr_host' 'auto'
    if ($host2 -eq 'auto') {
        $remote = (& git remote get-url origin 2>$null)
        $host2 = if (-not $remote) { 'none' } elseif ($remote -match 'dev\.azure\.com|visualstudio\.com') { 'azure-devops' } elseif ($remote -match 'github') { 'github' } elseif ($remote -match 'gitlab') { 'gitlab' } else { 'unknown' }
    }
    $overlays = (Get-ChildItem .dotnet-agent-kit/overlays/*.md -ErrorAction SilentlyContinue | Where-Object { $_.BaseName -ne '_example' } | ForEach-Object { $_.BaseName }) -join ','
    $lines = @(
        'dotnet-agent-kit context:',
        "- SDK (global.json): $(if ($sdk) { $sdk } else { 'not pinned' })$(if ($runner) { "; test runner: $runner" })",
        "- Solution: $(if ($sln) { $sln.Name } else { 'none at root' })",
        "- Test projects: $(if ($tests) { $tests } else { 'none found' })",
        "- Database providers: $(if ($db.Count) { $db -join ', ' } else { 'none detected' })",
        "- MassTransit: $(Has '"MassTransit')  Redis: $(Has 'StackExchange')  ABP: $(Has 'Volo\.Abp')",
        "- PR host: $host2",
        "- Overlays: $(if ($overlays) { $overlays } else { 'none' })"
    )
    if (-not (Test-Path .dotnet-agent-kit/dotnet-agent-kit.yaml)) { $lines += '- Project config missing: run the kit installer (install.sh / install.ps1) for rules and config.' }
    $lines | ForEach-Object { [Console]::Out.WriteLine($_) }
} catch { }
exit 0
