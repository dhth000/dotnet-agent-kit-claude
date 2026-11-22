# Shared helpers for dotnet-agent-kit hooks (Windows PowerShell 5.1 and PowerShell 7).
$ErrorActionPreference = 'Continue'  # native tools write to stderr; PS 5.1 would turn that into terminating errors

function Read-HookInput {
    $raw = [Console]::In.ReadToEnd()
    if ([string]::IsNullOrWhiteSpace($raw)) { return $null }
    try { return $raw | ConvertFrom-Json } catch { return $null }
}

function Get-HookValue($obj, [string]$path) {
    $v = $obj
    foreach ($k in $path.Split('.')) {
        if ($null -eq $v) { return $null }
        $p = $v.PSObject.Properties[$k]
        if ($null -eq $p) { return $null }
        $v = $p.Value
    }
    return $v
}

function Write-PreToolDecision([string]$decision, [string]$reason) {
    $o = @{ hookSpecificOutput = @{ hookEventName = 'PreToolUse'; permissionDecision = $decision; permissionDecisionReason = $reason } }
    [Console]::Out.WriteLine(($o | ConvertTo-Json -Compress -Depth 5))
    exit 0
}
function Deny([string]$reason) { Write-PreToolDecision 'deny' $reason }
function Ask([string]$reason) { Write-PreToolDecision 'ask' $reason }

function Get-ProjectDir($hookInput) {
    if ($env:CLAUDE_PROJECT_DIR) { return $env:CLAUDE_PROJECT_DIR }
    $cwd = Get-HookValue $hookInput 'cwd'
    if ($cwd) { return $cwd }
    return (Get-Location).Path
}

function Get-KitConfig([string]$projectDir, [string]$key, [string]$default) {
    $f = Join-Path $projectDir '.dotnet-agent-kit/dotnet-agent-kit.yaml'
    if (Test-Path -LiteralPath $f) {
        foreach ($line in Get-Content -LiteralPath $f) {
            if ($line -match "^\s*$([regex]::Escape($key)):\s*([^#]*)") {
                $v = $Matches[1].Trim().Trim('"')
                if ($v -ne '') { return $v }
            }
        }
    }
    return $default
}

function Get-KitConfigList([string]$projectDir, [string]$key, [string]$defaultCsv) {
    $raw = Get-KitConfig $projectDir $key "[$defaultCsv]"
    $raw = $raw.Trim().TrimStart('[').TrimEnd(']')
    return @($raw.Split(',') | ForEach-Object { $_.Trim().Trim('"').Trim("'") } | Where-Object { $_ -ne '' })
}
