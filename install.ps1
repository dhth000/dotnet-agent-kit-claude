<#
.SYNOPSIS
  dotnet-agent-kit project installer (idempotent). Windows PowerShell 5.1+ / PowerShell 7.
.EXAMPLE
  ./install.ps1 -Target C:\src\my-service
  ./install.ps1 -Target C:\src\my-service -Agents all -WithAbp -SuggestBuildConfig
  ./install.ps1 -Target C:\src\my-service -Uninstall -DryRun
#>
param(
    [Parameter(Mandatory = $true)][string]$Target,
    [ValidateSet('claude', 'codex', 'copilot', 'cursor', 'all')][string]$Agents = 'claude',
    [switch]$WithAbp,
    [switch]$SuggestBuildConfig,
    [switch]$Uninstall,
    [switch]$Purge,
    [switch]$DryRun
)
$ErrorActionPreference = 'Stop'
$Kit = $PSScriptRoot
$Core = Join-Path $Kit 'plugins/dotnet-agent-kit'
$Abp = Join-Path $Kit 'plugins/dotnet-agent-kit-abp'
$Repo = (Resolve-Path $Target).Path
$Begin = '<!-- dotnet-agent-kit:begin'
$End = '<!-- dotnet-agent-kit:end -->'
$Ts = Get-Date -Format 'yyyyMMddHHmmss'
$Skills = 'csharp', 'clean-architecture', 'dotnet-build-setup', 'aspnetcore-webapi', 'aspnetcore-auth', 'efcore', 'redis-caching', 'masstransit', 'dotnet-testing', 'integration-testing', 'code-review', 'dotnet-devops'
$Utf8 = New-Object System.Text.UTF8Encoding($false)

function Say($m) { Write-Host "  $m" }
function Want($a) { $Agents -eq 'all' -or $Agents -eq $a }
function Invoke-Step([string]$desc, [scriptblock]$action) { if ($DryRun) { Say "[dry-run] $desc" } else { & $action } }
function Write-Text($path, $text) { [IO.File]::WriteAllText($path, $text, $Utf8) }

function Remove-Block($file) {
    if (-not (Test-Path $file)) { return }
    $text = [IO.File]::ReadAllText($file)
    $i = $text.IndexOf($Begin); if ($i -lt 0) { return }
    $j = $text.IndexOf($End, $i); if ($j -lt 0) { return }
    $after = $text.Substring($j + $End.Length).TrimStart("`r", "`n")
    $new = $text.Substring(0, $i).TrimEnd() + $(if ($after) { "`n`n" + $after } else { "`n" })
    Invoke-Step "remove managed block from $file" { Write-Text $file $new }
}
function Set-Block($file, $contentFile) {
    Remove-Block $file
    $block = [IO.File]::ReadAllText($contentFile)
    Invoke-Step "append managed block to $file" {
        $existing = if (Test-Path $file) { [IO.File]::ReadAllText($file).TrimEnd() } else { '' }
        Write-Text $file ($(if ($existing) { $existing + "`n`n" } else { '' }) + $block)
    }
}
function Get-RuleFiles {
    $r = @(Get-ChildItem (Join-Path $Core 'templates/rules') -Filter *.md)
    if ($WithAbp) { $r += Get-ChildItem (Join-Path $Abp 'templates/rules') -Filter *.md }
    return $r
}
function Backup-Dir($dest) {
    if (Test-Path $dest) {
        $bak = Join-Path (Split-Path $dest) ".backup-$Ts"
        Invoke-Step "backup $dest -> $bak" { New-Item -ItemType Directory -Force $bak | Out-Null; Copy-Item $dest $bak -Recurse -Force; Remove-Item $dest -Recurse -Force }
        Say "backed up $dest"
    }
}
function Copy-Skills($destRoot) {
    foreach ($s in $Skills) {
        Invoke-Step "copy skill $s -> $destRoot" { New-Item -ItemType Directory -Force $destRoot | Out-Null; $d = Join-Path $destRoot $s; if (Test-Path $d) { Remove-Item $d -Recurse -Force }; Copy-Item (Join-Path $Core "skills/$s") $d -Recurse }
    }
    if ($WithAbp) { Invoke-Step "copy skill abp-framework" { $d = Join-Path $destRoot 'abp-framework'; if (Test-Path $d) { Remove-Item $d -Recurse -Force }; Copy-Item (Join-Path $Abp 'skills/abp-framework') $d -Recurse } }
}
function Find-Packages([string]$pattern) {
    $hit = Get-ChildItem $Repo -Recurse -File -Include *.csproj, Directory.Packages.props -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -notmatch '[\\/](bin|obj|node_modules)[\\/]' } |
        Select-String -Pattern $pattern -SimpleMatch -List -ErrorAction SilentlyContinue | Select-Object -First 1
    return [bool]$hit
}

Write-Host "dotnet-agent-kit installer -> $Repo (agents: $Agents$(if ($WithAbp) { ', with ABP' }))"

if ($Uninstall) {
    foreach ($p in @('.claude/rules/dotnet-kit', '.cursor/rules/dotnet-kit')) { $full = Join-Path $Repo $p; if (Test-Path $full) { Invoke-Step "remove $p" { Remove-Item $full -Recurse -Force } } }
    foreach ($s in $Skills + 'abp-framework') { foreach ($root in '.github/skills', '.agents/skills') { $full = Join-Path $Repo "$root/$s"; if (Test-Path $full) { Invoke-Step "remove $root/$s" { Remove-Item $full -Recurse -Force } } } }
    Remove-Block (Join-Path $Repo 'CLAUDE.md'); Remove-Block (Join-Path $Repo 'AGENTS.md')
    if ($Purge) { $c = Join-Path $Repo '.dotnet-agent-kit'; if (Test-Path $c) { Invoke-Step 'remove .dotnet-agent-kit' { Remove-Item $c -Recurse -Force } } }
    Say 'uninstalled (project config kept unless -Purge). Remove the plugin with: /plugin uninstall dotnet-agent-kit'
    exit 0
}

if (Want 'claude') {
    $dest = Join-Path $Repo '.claude/rules/dotnet-kit'
    Backup-Dir $dest
    Invoke-Step "copy rules -> $dest" { New-Item -ItemType Directory -Force $dest | Out-Null; Get-RuleFiles | ForEach-Object { Copy-Item $_.FullName $dest } }
    Set-Block (Join-Path $Repo 'CLAUDE.md') (Join-Path $Core 'templates/CLAUDE.md.snippet')
    Say 'rules -> .claude/rules/dotnet-kit/, CLAUDE.md block updated'
}
if (Want 'cursor') {
    $dest = Join-Path $Repo '.cursor/rules/dotnet-kit'
    Backup-Dir $dest
    Invoke-Step "convert rules -> $dest" {
        New-Item -ItemType Directory -Force $dest | Out-Null
        foreach ($r in Get-RuleFiles) {
            $lines = Get-Content $r.FullName
            $fm = 0; $globs = @(); $body = New-Object System.Collections.Generic.List[string]
            foreach ($l in $lines) {
                if ($l -eq '---') { $fm++; continue }
                if ($fm -eq 1 -and $l -match '^\s*-\s*"?([^"]+)"?\s*$') { $globs += $Matches[1] } elseif ($fm -ge 2) { $body.Add($l) }
            }
            $title = ($body | Where-Object { $_ -like '# *' } | Select-Object -First 1) -replace '^# ', ''
            $always = if (($globs -join ',') -eq '**/*') { 'true' } else { 'false' }
            $text = "---`ndescription: $title (dotnet-agent-kit)`nglobs: $($globs -join ',')`nalwaysApply: $always`n---`n" + ($body -join "`n") + "`n"
            Write-Text (Join-Path $dest ($r.BaseName + '.mdc')) $text
        }
    }
    Say 'rules -> .cursor/rules/dotnet-kit/*.mdc'
}
if (Want 'copilot') { Copy-Skills (Join-Path $Repo '.github/skills'); Say 'skills -> .github/skills/' }
if (Want 'codex') { Copy-Skills (Join-Path $Repo '.agents/skills'); Say 'skills -> .agents/skills/' }
Set-Block (Join-Path $Repo 'AGENTS.md') (Join-Path $Core 'templates/AGENTS.md.tmpl')
Say 'AGENTS.md block updated'

$cfg = Join-Path $Repo '.dotnet-agent-kit/dotnet-agent-kit.yaml'
if (-not (Test-Path $cfg)) {
    $prov = @(); if (Find-Packages 'Npgsql.EntityFrameworkCore') { $prov += 'postgresql' }; if (Find-Packages 'EntityFrameworkCore.SqlServer') { $prov += 'sqlserver' }
    $abp = if (Find-Packages 'Volo.Abp') { 'true' } else { 'false' }
    Invoke-Step "create $cfg" {
        New-Item -ItemType Directory -Force (Split-Path $cfg) | Out-Null
        $t = [IO.File]::ReadAllText((Join-Path $Core 'templates/dotnet-agent-kit.yaml')).Replace('__DB_PROVIDERS__', ($prov -join ', ')).Replace('__USES_ABP__', $abp)
        Write-Text $cfg $t
    }
    Say "created .dotnet-agent-kit/dotnet-agent-kit.yaml (providers: $(if ($prov) { $prov -join ', ' } else { 'none' }), abp: $abp)"
} else { Say 'kept existing .dotnet-agent-kit/dotnet-agent-kit.yaml' }
Invoke-Step 'copy overlays/_example.md' { $o = Join-Path $Repo '.dotnet-agent-kit/overlays'; New-Item -ItemType Directory -Force $o | Out-Null; Copy-Item (Join-Path $Core 'templates/overlays/_example.md') $o -Force }
if ($SuggestBuildConfig) {
    Invoke-Step 'write *.suggested build files' {
        Copy-Item (Join-Path $Core 'templates/Directory.Build.props.analyzers') (Join-Path $Repo 'Directory.Build.props.suggested') -Force
        Copy-Item (Join-Path $Core 'templates/.editorconfig.dotnet') (Join-Path $Repo '.editorconfig.suggested') -Force
    }
    Say 'wrote Directory.Build.props.suggested and .editorconfig.suggested (merge by hand)'
} else { Say 'build files untouched (use -SuggestBuildConfig for *.suggested copies)' }
Write-Host 'done. Plugin (skills, agents, hooks): /plugin marketplace add <kit path or URL> then /plugin install dotnet-agent-kit@dotnet-agent-kit-claude'
