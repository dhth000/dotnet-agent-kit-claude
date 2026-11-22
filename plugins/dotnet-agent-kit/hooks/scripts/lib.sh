#!/usr/bin/env bash
# Shared helpers for dotnet-agent-kit hooks (bash; works in Git Bash on Windows).
# Hooks read the event JSON from stdin. JSON parsing: jq -> node -> python3 -> sed fallback.

HOOK_INPUT=""

hook_read_input() {
  HOOK_INPUT="$(cat)"
}

# json_get <dot.path> : prints the string/bool value at path (top-level or one nested level), empty if absent.
json_get() {
  local path="$1"
  if command -v jq >/dev/null 2>&1; then
    printf '%s' "$HOOK_INPUT" | jq -r --arg p "$path" 'getpath($p | split(".")) // empty | if type == "string" then . else tostring end' 2>/dev/null
    return
  fi
  if command -v node >/dev/null 2>&1; then
    printf '%s' "$HOOK_INPUT" | node -e '
      let s="";process.stdin.on("data",d=>s+=d).on("end",()=>{try{let v=JSON.parse(s);for(const k of process.argv[1].split(".")){v=v==null?undefined:v[k]}
      if(v===undefined||v===null)return;process.stdout.write(typeof v==="string"?v:JSON.stringify(v))}catch(e){process.exit(3)}})' "$path" 2>/dev/null
    return
  fi
  if command -v python3 >/dev/null 2>&1 && python3 -c 'import sys' >/dev/null 2>&1; then
    printf '%s' "$HOOK_INPUT" | python3 -c '
import json,sys
try:
  v=json.load(sys.stdin)
  for k in sys.argv[1].split("."):
    v=v.get(k) if isinstance(v,dict) else None
  if v is not None: sys.stdout.write(v if isinstance(v,str) else json.dumps(v))
except Exception: sys.exit(3)' "$path" 2>/dev/null
    return
  fi
  # Last resort: regex on the leaf key (good enough for file_path/command/stop_hook_active).
  local key="${path##*.}"
  printf '%s' "$HOOK_INPUT" | tr -d '\n' | sed -n "s/.*\"$key\"[[:space:]]*:[[:space:]]*\"\(\([^\"\\\\]\|\\\\.\)*\)\".*/\1/p" | head -n1 | sed 's/\\"/"/g; s/\\\\/\\/g'
  printf '%s' "$HOOK_INPUT" | tr -d '\n' | sed -n "s/.*\"$key\"[[:space:]]*:[[:space:]]*\(true\|false\).*/\1/p" | head -n1
}

json_escape() {
  local s="$1"
  s="${s//\\/\\\\}"; s="${s//\"/\\\"}"; s="${s//$'\n'/\\n}"; s="${s//$'\r'/}"; s="${s//$'\t'/\\t}"
  printf '%s' "$s"
}

# PreToolUse decisions (JSON on stdout, exit 0).
emit_pretool_decision() { # <allow|deny|ask> <reason>
  printf '{"hookSpecificOutput":{"hookEventName":"PreToolUse","permissionDecision":"%s","permissionDecisionReason":"%s"}}\n' "$1" "$(json_escape "$2")"
  exit 0
}
deny() { emit_pretool_decision deny "$1"; }
ask()  { emit_pretool_decision ask "$1"; }

project_dir() {
  local d="${CLAUDE_PROJECT_DIR:-}"
  [ -z "$d" ] && d="$(json_get cwd)"
  [ -z "$d" ] && d="$PWD"
  printf '%s' "$d"
}

# cfg_get <key> <default> : scalar from .dotnet-agent-kit/dotnet-agent-kit.yaml
cfg_get() {
  local key="$1" def="$2" f
  f="$(project_dir)/.dotnet-agent-kit/dotnet-agent-kit.yaml"
  if [ -f "$f" ]; then
    local v
    v="$(sed -n "s/^[[:space:]]*$key:[[:space:]]*\([^#]*\).*/\1/p" "$f" | head -n1 | sed 's/[[:space:]]*$//; s/^"\(.*\)"$/\1/')"
    if [ -n "$v" ]; then printf '%s' "$v"; return; fi
  fi
  printf '%s' "$def"
}

# cfg_list <key> <default csv> : flow-style YAML list -> newline separated values
cfg_list() {
  local raw
  raw="$(cfg_get "$1" "[$2]")"
  printf '%s' "$raw" | sed 's/^\[//; s/\]$//' | tr ',' '\n' | sed 's/^[[:space:]]*//; s/[[:space:]]*$//; s/^"\(.*\)"$/\1/; s/^'"'"'\(.*\)'"'"'$/\1/' | sed '/^$/d'
}

to_lower() { printf '%s' "$1" | tr '[:upper:]' '[:lower:]'; }
