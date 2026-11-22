# PreToolUse (Bash): block destructive or policy-violating commands. See guard-dangerous-commands.sh.
. "$PSScriptRoot/lib.ps1"
$in = Read-HookInput
if ($null -eq $in) { exit 0 }
$cmd = [string](Get-HookValue $in 'tool_input.command')
if (-not $cmd) { exit 0 }
$lc = $cmd.ToLowerInvariant()
$dir = Get-ProjectDir $in

if ($lc -match 'git\s.*--no-verify' -or $lc -match 'git\s+commit(\s+-[a-z]+)*\s+-[a-z]*n[a-z]*(\s|$)') {
    Deny 'guard-dangerous-commands: skipping git hooks (--no-verify / commit -n) is not allowed. Fix what the hook reports instead.'
}
if ($lc -match 'git\s+push' -and $lc -match '(--force|--force-with-lease|\s-f(\s|$)|\s\+[a-z0-9])') {
    $args2 = @($cmd -split '\s+' | Where-Object { $_ -and -not $_.StartsWith('-') })
    $i = [Array]::IndexOf($args2, 'push')
    $target = ''
    if ($i -ge 0 -and $args2.Count -gt $i + 2) { $target = $args2[$i + 2].TrimStart('+'); $target = ($target -split ':')[-1] }
    if (-not $target -and (Get-Command git -ErrorAction SilentlyContinue)) { $target = (& git -C $dir rev-parse --abbrev-ref HEAD 2>$null) }
    foreach ($p in (Get-KitConfigList $dir 'protected_branches' 'main, master, develop, release/*')) {
        if ($target -like $p) { Deny "guard-dangerous-commands: force-push to protected branch '$target' is not allowed." }
    }
}
if ($lc -match 'docker\s+system\s+prune.*(-a|--all)') { Deny "guard-dangerous-commands: 'docker system prune -a' removes all unused images, networks and caches. Prune specific resources instead." }
if ($lc -match '(psql|sqlcmd|pgcli|mssql-cli|invoke-sqlcmd)' -and $lc -match '(drop\s+database|truncate\s)') { Deny 'guard-dangerous-commands: DROP DATABASE / TRUNCATE through a database CLI is blocked.' }
if ($lc -match 'dotnet\s+nuget\s+push') { Deny "guard-dangerous-commands: publishing packages ('dotnet nuget push') is not allowed from an agent session." }
if ($lc -match 'git\s+reset\s.*--hard') { Ask "guard-dangerous-commands: 'git reset --hard' discards uncommitted work. Confirm." }
if ($lc -match 'git\s+clean\s+-[a-z]*f' -and $lc -match 'git\s+clean\s.*-[a-z]*x') { Ask "guard-dangerous-commands: 'git clean -fdx' deletes untracked AND ignored files. Confirm." }
exit 0
