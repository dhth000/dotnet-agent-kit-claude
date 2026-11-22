#!/usr/bin/env bash
# SessionStart: print a short (<= 15 lines) summary of the .NET repository. Never blocks.
. "$(dirname "$0")/lib.sh"
hook_read_input
dir="$(project_dir)"
cd "$dir" 2>/dev/null || exit 0
ls *.slnx *.sln *.csproj >/dev/null 2>&1 || [ -f global.json ] || exit 0

files="$(git ls-files 2>/dev/null)"; [ -z "$files" ] && files="$(find . -maxdepth 4 -type f \( -name '*.csproj' -o -name 'Directory.Packages.props' \) 2>/dev/null)"
grep_pkgs() { printf '%s\n' "$files" | grep -E '\.csproj$|Directory\.Packages\.props$|Directory\.Build\.props$' | while read -r f; do [ -f "$f" ] && cat "$f"; done; }
pkgs="$(grep_pkgs 2>/dev/null)"
hasp() { printf '%s' "$pkgs" | grep -q "$1" && printf 'yes' || printf 'no'; }

sdk="$(sed -n 's/.*"version"[[:space:]]*:[[:space:]]*"\([^"]*\)".*/\1/p' global.json 2>/dev/null | head -n1)"
runner="$(sed -n 's/.*"runner"[[:space:]]*:[[:space:]]*"\([^"]*\)".*/\1/p' global.json 2>/dev/null | head -n1)"
sln="$(ls *.slnx *.sln 2>/dev/null | head -n1)"
tests="$(printf '%s\n' "$files" | grep -E 'Tests?\.csproj$' | sed 's#.*/##; s#\.csproj$##' | head -n 6 | paste -sd, -)"
db=""; [ "$(hasp Npgsql.EntityFrameworkCore)" = yes ] && db="PostgreSQL"; [ "$(hasp EntityFrameworkCore.SqlServer)" = yes ] && db="${db:+$db, }SQL Server"
remote="$(git remote get-url origin 2>/dev/null)"
host="$(cfg_get pr_host auto)"
if [ "$host" = "auto" ]; then
  case "$remote" in *dev.azure.com*|*visualstudio.com*) host=azure-devops ;; *github*) host=github ;; *gitlab*) host=gitlab ;; "") host=none ;; *) host=unknown ;; esac
fi
overlays="$(ls .dotnet-agent-kit/overlays/*.md 2>/dev/null | grep -v '_example' | sed 's#.*/##; s#\.md$##' | paste -sd, -)"

echo "dotnet-agent-kit context:"
echo "- SDK (global.json): ${sdk:-not pinned}${runner:+; test runner: $runner}"
echo "- Solution: ${sln:-none at root}"
echo "- Test projects: ${tests:-none found}"
echo "- Database providers: ${db:-none detected}"
echo "- MassTransit: $(hasp '"MassTransit')  Redis: $(hasp 'StackExchangeRedis\|StackExchange.Redis')  ABP: $(hasp 'Volo.Abp')"
echo "- PR host: $host"
echo "- Overlays: ${overlays:-none}"
[ -f .dotnet-agent-kit/dotnet-agent-kit.yaml ] || echo "- Project config missing: run the kit installer (install.sh / install.ps1) for rules and config."
exit 0
