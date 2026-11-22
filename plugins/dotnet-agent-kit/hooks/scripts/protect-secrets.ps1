# PreToolUse (Read|Edit|Write|Bash): block access to secret-bearing files. Security hook: fail-closed.
. "$PSScriptRoot/lib.ps1"
$in = Read-HookInput
if ($null -eq $in) { Deny 'protect-secrets: could not read hook input; blocking to be safe.' }
$dir = Get-ProjectDir $in
$allowDev = (Get-KitConfig $dir 'allow_read_appsettings_development' 'true').ToLowerInvariant() -eq 'true'
$extra = Get-KitConfigList $dir 'secret_file_globs_extra' ''
$hint = "Secrets must not be read or edited by the agent. Use 'dotnet user-secrets' locally, or environment variables / Azure Key Vault; ask the user for the non-secret value you need."

function Test-SecretName([string]$name) {
    $b = $name.ToLowerInvariant()
    if ($b -in @('.env.example', '.env.sample', '.env.template')) { return $false }
    if ($b -like 'appsettings.development*.json') { return -not $allowDev }
    foreach ($p in @('appsettings.production*.json', 'appsettings.staging*.json', 'secrets.json', '*.pfx', '*.pem', '*.key', '*.p12', '*.publishsettings', '.env', '.env.*')) {
        if ($b -like $p) { return $true }
    }
    foreach ($g in $extra) { if ($b -like $g.ToLowerInvariant()) { return $true } }
    return $false
}

$tool = Get-HookValue $in 'tool_name'
if ($tool -in @('Read', 'Edit', 'Write', 'MultiEdit', 'NotebookEdit')) {
    $fp = Get-HookValue $in 'tool_input.file_path'
    if (-not $fp) { $fp = Get-HookValue $in 'tool_input.notebook_path' }
    if (-not $fp) { Deny 'protect-secrets: no file path found in tool input; blocking to be safe.' }
    $base = ($fp -split '[\\/]')[-1]
    if (Test-SecretName $base) { Deny "protect-secrets: '$base' is a secret-bearing file. $hint" }
    exit 0
}
if ($tool -eq 'Bash') {
    $cmd = [string](Get-HookValue $in 'tool_input.command')
    $lc = $cmd.ToLowerInvariant()
    if ($lc -match '(^|[^a-z-])(cat|grep|egrep|rg|sed|awk|type|get-content|gc|head|tail|less|more|bat|nl|strings|xxd|od|cp|copy|base64)([^a-z-]|$)') {
        foreach ($tok in ($lc -split '\s+')) {
            $t = $tok.Trim('"', "'")
            $b = ($t -split '[\\/]')[-1]
            if ($b -and (Test-SecretName $b)) { Deny "protect-secrets: command reads secret-bearing file '$b'. $hint" }
        }
    }
}
exit 0
