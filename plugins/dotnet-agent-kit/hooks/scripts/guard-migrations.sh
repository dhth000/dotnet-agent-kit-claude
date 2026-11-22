#!/usr/bin/env bash
# PreToolUse (Edit|Write|MultiEdit on Migrations/*.cs; Bash dotnet ef): protect applied/committed migrations
# and remote databases. Safety hook: fails closed only for the dangerous cases it recognizes.
. "$(dirname "$0")/lib.sh"
hook_read_input
tool="$(json_get tool_name)"
dir="$(project_dir)"

case "$tool" in
  Edit|Write|MultiEdit)
    fp="$(json_get tool_input.file_path)"
    norm="$(printf '%s' "$fp" | tr '\\' '/')"
    case "$norm" in
      */Migrations/*.cs) ;;
      *) exit 0 ;;
    esac
    if command -v git >/dev/null 2>&1 && git -C "$dir" rev-parse --is-inside-work-tree >/dev/null 2>&1; then
      if git -C "$dir" ls-files --error-unmatch -- "$fp" >/dev/null 2>&1; then
        deny "guard-migrations: '$(basename "$norm")' is tracked by git (committed or staged). Never edit an existing migration; change the model and create a new one with 'dotnet ef migrations add <Name>'. Remove the last migration only if it was never committed/applied ('dotnet ef migrations remove')."
      fi
    fi
    exit 0 ;;
  Bash)
    cmd="$(json_get tool_input.command)"
    lc="$(to_lower "$cmd")"
    if printf '%s' "$lc" | grep -Eq 'dotnet[[:space:]]+ef[[:space:]]+migrations[[:space:]]+remove'; then
      ask "guard-migrations: 'dotnet ef migrations remove' deletes the last migration. Confirm it has not been committed or applied to any database."
    fi
    if printf '%s' "$lc" | grep -Eq '(dotnet[[:space:]]+ef[[:space:]]+database[[:space:]]+(update|drop))|efbundle'; then
      conn="$(printf '%s' "$cmd" | sed -n 's/.*--connection[[:space:]=]*["'"'"']\{0,1\}\([^"'"'"']*\).*/\1/p' | head -n1)"
      if [ -n "$conn" ]; then
        host="$(printf '%s' "$conn" | tr ';' '\n' | grep -iE '^[[:space:]]*(host|server|data source|address|addr)[[:space:]]*=' | head -n1 | sed 's/^[^=]*=[[:space:]]*//; s/^tcp://I; s/[,:].*$//' )"
        h="$(to_lower "$host")"
        case "$h" in
          localhost|127.0.0.1|::1|\(localdb\)*|.|host.docker.internal|"") exit 0 ;;
          *) deny "guard-migrations: refusing to change database schema on non-local host '$host'. Apply migrations to shared environments through the pipeline (migration bundle / idempotent script)." ;;
        esac
      fi
      envname="$(printf '%s' "$cmd" | sed -n 's/.*\(aspnetcore_environment\|dotnet_environment\)=\([A-Za-z]*\).*/\2/Ip' | head -n1)"
      [ -z "$envname" ] && envname="${ASPNETCORE_ENVIRONMENT:-${DOTNET_ENVIRONMENT:-}}"
      e="$(to_lower "$envname")"
      case "$e" in
        ""|development|local|testing|test) exit 0 ;;
        *) deny "guard-migrations: environment '$envname' is not local. Apply migrations to shared environments through the pipeline (migration bundle / idempotent script)." ;;
      esac
    fi
    exit 0 ;;
esac
exit 0
