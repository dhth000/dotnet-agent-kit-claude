#!/usr/bin/env bash
# PreToolUse (Read|Edit|Write|Bash): block access to secret-bearing files. Security hook: fail-closed.
. "$(dirname "$0")/lib.sh"
hook_read_input

if [ -z "$HOOK_INPUT" ]; then
  deny "protect-secrets: could not read hook input; blocking to be safe. Disable the hook in /hooks if this persists."
fi

tool="$(json_get tool_name)"
allow_dev="$(to_lower "$(cfg_get allow_read_appsettings_development true)")"
extra="$(cfg_list secret_file_globs_extra '')"

HINT="Secrets must not be read or edited by the agent. Use 'dotnet user-secrets' locally, or environment variables / Azure Key Vault; ask the user for the non-secret value you need."

# is_secret_name <basename> -> 0 if secret
is_secret_name() {
  local b; b="$(to_lower "$1")"
  case "$b" in
    .env.example|.env.sample|.env.template) return 1 ;;
    appsettings.development.json|appsettings.development.*.json)
      [ "$allow_dev" = "true" ] && return 1 || return 0 ;;
    appsettings.production*.json|appsettings.staging*.json) return 0 ;;
    secrets.json|*.pfx|*.pem|*.key|*.p12|*.publishsettings|.env|.env.*) return 0 ;;
  esac
  local g
  while IFS= read -r g; do
    [ -z "$g" ] && continue
    # shellcheck disable=SC2254
    case "$b" in $(to_lower "$g")) return 0 ;; esac
  done <<EOF
$extra
EOF
  return 1
}

case "$tool" in
  Read|Edit|Write|MultiEdit|NotebookEdit)
    fp="$(json_get tool_input.file_path)"
    [ -z "$fp" ] && fp="$(json_get tool_input.notebook_path)"
    if [ -z "$fp" ]; then deny "protect-secrets: no file path found in tool input; blocking to be safe."; fi
    base="${fp##*/}"; base="${base##*\\}"
    if is_secret_name "$base"; then deny "protect-secrets: '$base' is a secret-bearing file. $HINT"; fi
    exit 0 ;;
  Bash)
    cmd="$(json_get tool_input.command)"
    [ -z "$cmd" ] && exit 0
    lc="$(to_lower "$cmd")"
    # only inspect commands that read/print/edit file contents
    if printf '%s' "$lc" | grep -Eq '(^|[^a-z-])(cat|grep|egrep|rg|sed|awk|type|get-content|gc|head|tail|less|more|bat|nl|strings|xxd|od|cp|copy|base64)([^a-z-]|$)'; then
      for tok in $lc; do
        tok="${tok//\"/}"; tok="${tok//\'/}"; b="${tok##*/}"; b="${b##*\\}"
        if is_secret_name "$b"; then deny "protect-secrets: command reads secret-bearing file '$b'. $HINT"; fi
      done
    fi
    exit 0 ;;
esac
exit 0
