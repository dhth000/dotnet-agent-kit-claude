# PreToolUse: protect committed migrations and non-local databases. See guard-migrations.sh.
. "$PSScriptRoot/lib.ps1"
$in = Read-HookInput
if ($null -eq $in) { exit 0 }
$dir = Get-ProjectDir $in
$tool = Get-HookValue $in 'tool_name'

if ($tool -in @('Edit', 'Write', 'MultiEdit')) {
    $fp = [string](Get-HookValue $in 'tool_input.file_path')
    $norm = $fp -replace '\\', '/'
    if ($norm -notmatch '/Migrations/[^/]+\.cs$') { exit 0 }
    if (Get-Command git -ErrorAction SilentlyContinue) {
        & git -C $dir ls-files --error-unmatch -- $fp 2>$null | Out-Null
        if ($LASTEXITCODE -eq 0) {
            Deny "guard-migrations: '$(Split-Path $norm -Leaf)' is tracked by git (committed or staged). Never edit an existing migration; change the model and create a new one with 'dotnet ef migrations add <Name>'."
        }
    }
    exit 0
}
if ($tool -eq 'Bash') {
    $cmd = [string](Get-HookValue $in 'tool_input.command')
    $lc = $cmd.ToLowerInvariant()
    if ($lc -match 'dotnet\s+ef\s+migrations\s+remove') {
        Ask "guard-migrations: 'dotnet ef migrations remove' deletes the last migration. Confirm it has not been committed or applied to any database."
    }
    if ($lc -match '(dotnet\s+ef\s+database\s+(update|drop))|efbundle') {
        if ($cmd -match '--connection[\s=]*["'']?([^"'']*)') {
            $conn = $Matches[1]
            $hostPart = ($conn.Split(';') | Where-Object { $_ -match '^\s*(host|server|data source|address|addr)\s*=' } | Select-Object -First 1)
            $h = ''
            if ($hostPart) { $h = (($hostPart -split '=', 2)[1].Trim() -replace '^tcp:', '' -split '[,:]')[0].ToLowerInvariant() }
            if ($h -in @('', 'localhost', '127.0.0.1', '::1', '.', 'host.docker.internal') -or $h -like '(localdb)*') { exit 0 }
            Deny "guard-migrations: refusing to change database schema on non-local host '$h'. Apply migrations to shared environments through the pipeline (migration bundle / idempotent script)."
        }
        $envName = ''
        if ($cmd -match '(?i)(aspnetcore_environment|dotnet_environment)=([A-Za-z]+)') { $envName = $Matches[2] }
        if (-not $envName) { $envName = $env:ASPNETCORE_ENVIRONMENT }
        if (-not $envName) { $envName = $env:DOTNET_ENVIRONMENT }
        if ($envName -and ($envName.ToLowerInvariant() -notin @('development', 'local', 'testing', 'test'))) {
            Deny "guard-migrations: environment '$envName' is not local. Apply migrations to shared environments through the pipeline."
        }
    }
}
exit 0
