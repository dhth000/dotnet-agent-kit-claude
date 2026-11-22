#!/usr/bin/env bash
# dotnet-agent-kit project installer (idempotent).
# Usage: ./install.sh <repo-path> [--target claude|codex|copilot|cursor|all] [--with-abp]
#                     [--suggest-build-config] [--uninstall] [--purge] [--dry-run]
set -euo pipefail

KIT="$(cd "$(dirname "$0")" && pwd)"
CORE="$KIT/plugins/dotnet-agent-kit"
ABP="$KIT/plugins/dotnet-agent-kit-abp"
BEGIN='<!-- dotnet-agent-kit:begin'
END='<!-- dotnet-agent-kit:end -->'

REPO=""; TARGET="claude"; WITH_ABP=0; SUGGEST=0; UNINSTALL=0; PURGE=0; DRY=0
while [ $# -gt 0 ]; do
  case "$1" in
    --target) TARGET="$2"; shift 2 ;;
    --with-abp) WITH_ABP=1; shift ;;
    --suggest-build-config) SUGGEST=1; shift ;;
    --uninstall) UNINSTALL=1; shift ;;
    --purge) PURGE=1; shift ;;
    --dry-run) DRY=1; shift ;;
    -h|--help) sed -n '2,4p' "$0"; exit 0 ;;
    -*) echo "unknown option: $1" >&2; exit 2 ;;
    *) REPO="$1"; shift ;;
  esac
done
[ -z "$REPO" ] && { echo "usage: $0 <repo-path> [options]" >&2; exit 2; }
REPO="$(cd "$REPO" && pwd)"
case "$TARGET" in claude|codex|copilot|cursor|all) ;; *) echo "invalid --target: $TARGET" >&2; exit 2 ;; esac
want() { [ "$TARGET" = all ] || [ "$TARGET" = "$1" ]; }

say() { echo "  $*"; }
run() { if [ $DRY -eq 1 ]; then say "[dry-run] $*"; else "$@"; fi; }
TS="$(date +%Y%m%d%H%M%S)"
SKILLS="csharp clean-architecture dotnet-build-setup aspnetcore-webapi aspnetcore-auth efcore redis-caching masstransit dotnet-testing integration-testing code-review dotnet-devops"

# remove_block <file>: delete the managed marker block (keeps everything else)
remove_block() {
  local f="$1"; [ -f "$f" ] || return 0
  grep -q "$BEGIN" "$f" || return 0
  if [ $DRY -eq 1 ]; then say "[dry-run] remove managed block from $f"; return 0; fi
  awk -v b="$BEGIN" -v e="$END" 'index($0,b)==1{skip=1;next} index($0,e)==1{skip=0;next} !skip' "$f" > "$f.tmp" && mv "$f.tmp" "$f"
}
# upsert_block <file> <content-file>
upsert_block() {
  local f="$1" c="$2"
  remove_block "$f"
  if [ $DRY -eq 1 ]; then say "[dry-run] append managed block to $f"; return 0; fi
  [ -f "$f" ] && [ -s "$f" ] && [ -n "$(tail -c1 "$f")" ] && echo >> "$f"
  [ -f "$f" ] && [ -s "$f" ] && echo >> "$f"
  cat "$c" >> "$f"
}

copy_managed_dir() { # <src-files...> -> <dest dir>, backs up previous managed dir
  local dest="$1"; shift
  if [ -d "$dest" ]; then
    local bak; bak="$(dirname "$dest")/.backup-$TS/$(basename "$dest")"
    run mkdir -p "$(dirname "$bak")"; run cp -r "$dest" "$bak"; run rm -rf "$dest"
    say "backed up $dest -> $bak"
  fi
  run mkdir -p "$dest"
  for f in "$@"; do run cp "$f" "$dest/"; done
}

rules_files() {
  ls "$CORE"/templates/rules/*.md
  [ $WITH_ABP -eq 1 ] && ls "$ABP"/templates/rules/*.md
  return 0
}

to_mdc() { # <rule.md> <dest.mdc>: Cursor rule with globs from the 'paths' frontmatter
  local src="$1" dest="$2" globs always=false title
  globs="$(awk '/^---/{n++;next} n==1 && /^ *- /{gsub(/^ *- *"?|"$/,"");printf "%s%s",(c++?",":""),$0}' "$src")"
  [ "$globs" = "**/*" ] && always=true
  title="$(grep -m1 '^# ' "$src" | sed 's/^# //')"
  { echo "---"; echo "description: $title (dotnet-agent-kit)"; echo "globs: $globs"; echo "alwaysApply: $always"; echo "---";
    awk '/^---/{n++;next} n>=2' "$src"; } > "$dest"
}

detect_providers() {
  local p=""
  if grep -rqs --include='*.csproj' --include='Directory.Packages.props' 'Npgsql.EntityFrameworkCore' "$REPO"; then p="postgresql"; fi
  if grep -rqs --include='*.csproj' --include='Directory.Packages.props' 'EntityFrameworkCore.SqlServer' "$REPO"; then p="${p:+$p, }sqlserver"; fi
  echo "$p"
}

echo "dotnet-agent-kit installer -> $REPO (target: $TARGET$([ $WITH_ABP -eq 1 ] && echo ', with ABP'))"

if [ $UNINSTALL -eq 1 ]; then
  run rm -rf "$REPO/.claude/rules/dotnet-kit" "$REPO/.cursor/rules/dotnet-kit"
  for s in $SKILLS abp-framework; do run rm -rf "$REPO/.github/skills/$s" "$REPO/.agents/skills/$s"; done
  remove_block "$REPO/CLAUDE.md"; remove_block "$REPO/AGENTS.md"
  [ $PURGE -eq 1 ] && run rm -rf "$REPO/.dotnet-agent-kit"
  say "uninstalled (project config kept unless --purge). Remove the plugin with: /plugin uninstall dotnet-agent-kit"
  exit 0
fi

# 1) rules
if want claude; then
  # shellcheck disable=SC2046
  copy_managed_dir "$REPO/.claude/rules/dotnet-kit" $(rules_files)
  upsert_block "$REPO/CLAUDE.md" "$CORE/templates/CLAUDE.md.snippet"
  say "rules -> .claude/rules/dotnet-kit/, CLAUDE.md block updated"
fi
if want cursor; then
  dest="$REPO/.cursor/rules/dotnet-kit"
  [ -d "$dest" ] && { run mkdir -p "$REPO/.cursor/rules/.backup-$TS"; run cp -r "$dest" "$REPO/.cursor/rules/.backup-$TS/"; run rm -rf "$dest"; }
  run mkdir -p "$dest"
  for r in $(rules_files); do n="$(basename "$r" .md)"; if [ $DRY -eq 1 ]; then say "[dry-run] $dest/$n.mdc"; else to_mdc "$r" "$dest/$n.mdc"; fi; done
  say "rules -> .cursor/rules/dotnet-kit/*.mdc"
fi
# 2) skills for other agents (Claude Code gets them from the plugin)
copy_skills() { # <dest-root>
  for s in $SKILLS; do run rm -rf "$1/$s"; run mkdir -p "$1"; run cp -r "$CORE/skills/$s" "$1/$s"; done
  if [ $WITH_ABP -eq 1 ]; then run rm -rf "$1/abp-framework"; run cp -r "$ABP/skills/abp-framework" "$1/abp-framework"; fi
}
if want copilot; then copy_skills "$REPO/.github/skills"; say "skills -> .github/skills/"; fi
if want codex; then copy_skills "$REPO/.agents/skills"; say "skills -> .agents/skills/"; fi
# 3) AGENTS.md (Codex, Copilot, Cursor; Claude reads it only when CLAUDE.md is absent)
upsert_block "$REPO/AGENTS.md" "$CORE/templates/AGENTS.md.tmpl"; say "AGENTS.md block updated"
# 4) project config + overlays (never overwritten)
cfg="$REPO/.dotnet-agent-kit/dotnet-agent-kit.yaml"
if [ ! -f "$cfg" ]; then
  prov="$(detect_providers)"; abp=false
  grep -rqs --include='*.csproj' --include='Directory.Packages.props' 'Volo.Abp' "$REPO" && abp=true
  run mkdir -p "$REPO/.dotnet-agent-kit"
  if [ $DRY -eq 0 ]; then sed "s/__DB_PROVIDERS__/$prov/; s/__USES_ABP__/$abp/" "$CORE/templates/dotnet-agent-kit.yaml" > "$cfg"; fi
  say "created .dotnet-agent-kit/dotnet-agent-kit.yaml (providers: ${prov:-none}, abp: $abp)"
else
  say "kept existing .dotnet-agent-kit/dotnet-agent-kit.yaml"
fi
run mkdir -p "$REPO/.dotnet-agent-kit/overlays"
run cp "$CORE/templates/overlays/_example.md" "$REPO/.dotnet-agent-kit/overlays/_example.md"
# 5) build config suggestions only on request
if [ $SUGGEST -eq 1 ]; then
  run cp "$CORE/templates/Directory.Build.props.analyzers" "$REPO/Directory.Build.props.suggested"
  run cp "$CORE/templates/.editorconfig.dotnet" "$REPO/.editorconfig.suggested"
  say "wrote Directory.Build.props.suggested and .editorconfig.suggested (merge by hand)"
else
  say "build files untouched (use --suggest-build-config for *.suggested copies)"
fi
echo "done. Plugin (skills, agents, hooks): /plugin marketplace add <kit path or URL> then /plugin install dotnet-agent-kit@dotnet-agent-kit-claude"
