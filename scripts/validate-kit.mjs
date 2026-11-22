#!/usr/bin/env node
// Validates kit structure, frontmatter, sizes, links, banned content, evidence labels, sources and snippets.
// Usage: node scripts/validate-kit.mjs [--check-urls] [--quiet]
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { checkMarkdown, walkMarkdown } from './lib/snippets.mjs';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const core = path.join(root, 'plugins', 'dotnet-agent-kit');
const abp = path.join(root, 'plugins', 'dotnet-agent-kit-abp');
const errors = [], warnings = [];
const err = (m) => errors.push(m), warn = (m) => warnings.push(m);
const rel = (p) => path.relative(root, p).replace(/\\/g, '/');
const read = (p) => fs.readFileSync(p, 'utf8').replace(/\r\n/g, '\n');
const ls = (d, f = () => true) => (fs.existsSync(d) ? fs.readdirSync(d).filter(f) : []);

// ---------- frontmatter (minimal YAML: scalars, quoted strings, lists, one nested map) ----------
function frontmatter(text) {
  const m = text.match(/^---\n([\s\S]*?)\n---\n/);
  if (!m) return null;
  const fm = {}; let key = null;
  for (const line of m[1].split('\n')) {
    let mm;
    if ((mm = line.match(/^([A-Za-z_-]+):\s*(.*)$/))) {
      key = mm[1]; let v = mm[2].trim();
      if (v === '') fm[key] = [];
      else fm[key] = v.replace(/^"(.*)"$/s, '$1').replace(/^'(.*)'$/s, '$1');
    } else if ((mm = line.match(/^\s+-\s+(.*)$/)) && key) {
      if (!Array.isArray(fm[key])) fm[key] = [];
      fm[key].push(mm[1].replace(/^"(.*)"$/, '$1'));
    } else if ((mm = line.match(/^\s+([A-Za-z_-]+):\s*(.*)$/)) && key) {
      if (Array.isArray(fm[key]) && fm[key].length === 0) fm[key] = {};
      if (typeof fm[key] === 'object' && !Array.isArray(fm[key])) fm[key][mm[1]] = mm[2].replace(/^"(.*)"$/s, '$1');
    }
  }
  return fm;
}

// ---------- counts ----------
const coreSkills = ls(path.join(core, 'skills'), (d) => fs.existsSync(path.join(core, 'skills', d, 'SKILL.md')));
const abpSkills = ls(path.join(abp, 'skills'), (d) => fs.existsSync(path.join(abp, 'skills', d, 'SKILL.md')));
const allSkills = new Set([...coreSkills, ...abpSkills]);
const rules = ls(path.join(core, 'templates', 'rules'), (f) => f.endsWith('.md'));
const agents = ls(path.join(core, 'agents'), (f) => f.endsWith('.md'));
const hooksJson = JSON.parse(read(path.join(core, 'hooks', 'hooks.json')));
const hookScripts = new Set();
for (const groups of Object.values(hooksJson.hooks)) for (const g of groups) for (const h of g.hooks)
  for (const m of h.command.matchAll(/scripts\/([a-z-]+)\.sh/g)) hookScripts.add(m[1]);

if (rules.length !== 10) err(`expected 10 rules, found ${rules.length}`);
if (agents.length !== 7) err(`expected 7 agents, found ${agents.length}`);
if (hookScripts.size !== 7) err(`expected 7 hooks in hooks.json, found ${hookScripts.size}`);
if (abpSkills.length !== 1) err(`expected 1 ABP skill, found ${abpSkills.length}`);
if (coreSkills.length > 12) err(`at most 12 core skills allowed, found ${coreSkills.length}`);
if (coreSkills.length < 12) {
  const log = fs.existsSync(path.join(root, 'docs', 'decision-log.md')) ? read(path.join(root, 'docs', 'decision-log.md')) : '';
  if (!/merged skill|skill merge|gộp/i.test(log)) err(`only ${coreSkills.length} core skills and no merge decision recorded in docs/decision-log.md`);
}
for (const h of hookScripts) for (const ext of ['sh', 'ps1'])
  if (!fs.existsSync(path.join(core, 'hooks', 'scripts', `${h}.${ext}`))) err(`hook ${h} is missing its .${ext} implementation`);
if (!fs.existsSync(path.join(abp, 'templates', 'rules', 'abp-overrides.md'))) err('ABP plugin is missing templates/rules/abp-overrides.md');

// ---------- labels ----------
const LABEL = /^- \[(Official|Convention|Team choice|Opinion)\] /;
function checkLabels(file, text, wholeFile) {
  let section = '', inFence = false;
  for (const [i, line] of text.split('\n').entries()) {
    if (/^\s*(```|~~~)/.test(line)) inFence = !inFence;
    if (inFence) continue;
    const h = line.match(/^##\s+(.*)/); if (h) section = h[1].trim().toLowerCase();
    if (!line.startsWith('- ')) continue;
    const inScope = wholeFile ? !['sources'].includes(section) : ['recommendations', 'pitfalls'].includes(section);
    if (!inScope) continue;
    const labels = line.match(/\[(Official|Convention|Team choice|Opinion)\]/g) ?? [];
    if (!LABEL.test(line) || labels.length !== 1) { err(`${rel(file)}:${i + 1} bullet needs exactly one leading label [Official]/[Convention]/[Team choice]/[Opinion]`); continue; }
    if (line.startsWith('- [Opinion]') && !/Alternative/i.test(line)) err(`${rel(file)}:${i + 1} [Opinion] must state an alternative ("Alternative: ...")`);
    if (line.startsWith('- [Team choice]') && !/Reason:/i.test(line)) err(`${rel(file)}:${i + 1} [Team choice] must give a short reason ("Reason: ...")`);
  }
}
function checkSources(file, text) {
  const idx = text.search(/^## Sources\s*$/m);
  if (idx < 0) return err(`${rel(file)} has no "## Sources" section`);
  if (!/https?:\/\/\S+/.test(text.slice(idx))) err(`${rel(file)} "## Sources" lists no URL`);
}

// ---------- rules ----------
for (const dir of [path.join(core, 'templates', 'rules'), path.join(abp, 'templates', 'rules')]) {
  for (const f of ls(dir, (x) => x.endsWith('.md'))) {
    const file = path.join(dir, f), text = read(file), fm = frontmatter(text);
    if (!fm || !fm.paths || (Array.isArray(fm.paths) && fm.paths.length === 0)) err(`${rel(file)} needs a "paths:" frontmatter list`);
    const lines = text.split('\n').length;
    if (lines > 100) err(`${rel(file)} has ${lines} lines (max 100)`);
    if (!/^Details: skill/m.test(text)) err(`${rel(file)} must end with "Details: skill <name>"`);
    checkLabels(file, text, true);
    checkSources(file, text);
  }
}

// ---------- skills ----------
const DESC_MAX = 1024;
const skillDirs = [...coreSkills.map((s) => path.join(core, 'skills', s)), ...abpSkills.map((s) => path.join(abp, 'skills', s))];
for (const dir of skillDirs) {
  const name = path.basename(dir), file = path.join(dir, 'SKILL.md'), text = read(file), fm = frontmatter(text);
  if (!fm) { err(`${rel(file)} has no frontmatter`); continue; }
  if (fm.name !== name) err(`${rel(file)} name "${fm.name}" must equal folder "${name}"`);
  if (!/^[a-z0-9]+(-[a-z0-9]+)*$/.test(fm.name ?? '')) err(`${rel(file)} name must be kebab-case`);
  const d = fm.description ?? '';
  if (!d.includes('USE FOR:') || !d.includes('DO NOT USE FOR:')) err(`${rel(file)} description needs "USE FOR:" and "DO NOT USE FOR:"`);
  if (d.length > DESC_MAX) err(`${rel(file)} description is ${d.length} chars (max ${DESC_MAX})`);
  if (fm.license !== 'MIT') err(`${rel(file)} needs license: MIT`);
  if (!fm.metadata || typeof fm.metadata !== 'object' || !fm.metadata.sources) err(`${rel(file)} needs metadata.sources`);
  if (dir.startsWith(abp) && !/Volo\.Abp/.test(d)) err(`${rel(file)} ABP skill description must say it activates only with Volo.Abp.* packages`);
  for (const m of d.matchAll(/\(use ([a-z0-9-]+)/g)) if (!allSkills.has(m[1])) err(`${rel(file)} description references unknown skill "${m[1]}"`);
  const lines = text.split('\n').length;
  if (lines > 500) err(`${rel(file)} has ${lines} lines (max 500)`); else if (lines > 300) warn(`${rel(file)} has ${lines} lines (target <= 300)`);
  if (!/## Project overlay/.test(text) || !text.includes(`.dotnet-agent-kit/overlays/${name}.md`)) err(`${rel(file)} needs a "Project overlay" section for overlays/${name}.md`);
  if (!/## Evidence/.test(text)) err(`${rel(file)} needs an "Evidence" section`);
  checkLabels(file, text, false);
  // references: linked from SKILL.md and existing
  const linked = new Set([...text.matchAll(/\]\((references\/[^)#]+)\)/g)].map((m) => m[1]));
  for (const l of linked) if (!fs.existsSync(path.join(dir, l))) err(`${rel(file)} links missing ${l}`);
  for (const r of ls(path.join(dir, 'references'), (f) => f.endsWith('.md'))) {
    if (!linked.has(`references/${r}`)) err(`${rel(dir)}/references/${r} is not linked from SKILL.md`);
    const rf = path.join(dir, 'references', r), rt = read(rf);
    checkSources(rf, rt); checkLabels(rf, rt, false);
    if (/\]\(references\//.test(rt)) err(`${rel(rf)} nests references (one level only)`);
  }
  // triggers
  const tf = path.join(dir, 'evals', 'triggers.yaml');
  if (!fs.existsSync(tf)) err(`${rel(dir)} is missing evals/triggers.yaml`);
  else {
    const t = read(tf);
    const should = (t.split('should_not_trigger:')[0].match(/^\s+- "/gm) ?? []).length;
    const shouldNot = (t.split('should_not_trigger:')[1]?.match(/^\s+- prompt:/gm) ?? []).length;
    if (should < 4) err(`${rel(tf)} needs >= 4 should_trigger prompts (has ${should})`);
    if (shouldNot < 3) err(`${rel(tf)} needs >= 3 should_not_trigger prompts (has ${shouldNot})`);
    for (const m of t.matchAll(/expected:\s*([a-z0-9-]+)/g)) if (!allSkills.has(m[1])) err(`${rel(tf)} expects unknown skill ${m[1]}`);
  }
}

// ---------- skill mentions anywhere in plugins (skill `x`, skills `a` and `b`) ----------
const md = walkMarkdown(path.join(root, 'plugins'));
for (const f of md) {
  const text = read(f);
  for (const m of text.matchAll(/skills? ((?:`[a-z0-9-]+`(?:,? (?:and |or )?)?)+)/g))
    for (const s of m[1].matchAll(/`([a-z0-9-]+)`/g))
      if (!allSkills.has(s[1])) err(`${rel(f)} mentions unknown skill \`${s[1]}\``);
}

// ---------- agents ----------
for (const a of agents) {
  const file = path.join(core, 'agents', a), fm = frontmatter(read(file));
  for (const k of ['name', 'description', 'tools', 'model']) if (!fm?.[k] || (Array.isArray(fm[k]) && !fm[k].length)) err(`${rel(file)} frontmatter needs ${k}`);
  if (fm?.name !== path.basename(a, '.md')) err(`${rel(file)} name must equal file name`);
  const review = /reviewer|auditor|specialist/.test(a);
  if (review && /\b(Edit|Write)\b/.test(String(fm?.tools))) err(`${rel(file)} is read-only and must not have Edit/Write tools`);
}

// ---------- banned content ----------
const bannedFile = path.join(root, 'scripts', 'banned-terms.txt');
const extraBanned = fs.existsSync(bannedFile) ? read(bannedFile).split('\n').map((s) => s.trim()).filter((s) => s && !s.startsWith('#')) : [];
const banned = [
  [/\bAkka\b/i], [/\bAspire\b/i, /out of scope/i], [/\bBlazor\b/i], [/\bMAUI\b/], [/\bWinForms\b/i], [/\bPlaywright\b/i],
  [/\bMJML\b/i], [/\bMailpit\b/i], [/\bR3\b/], [/\bILSpy\b/i], [/\bDocFX\b/i], [/\bMSTest\b/i], [/\bNUnit\b/i], [/\bTUnit\b/i],
  [/\bMediatR\b/i], [/pipeline behaviou?r/i], [/\bCQRS\b/, /(CQRS (is )?not used|no CQRS|without CQRS|CQRS\)? is not used)/i],
  [/Version="\*"/], [/FluentAssertions/, /licen[cs]e/i],
  ...extraBanned.map((t) => [new RegExp(t.replace(/[.*+?^${}()|[\]\\]/g, '\\$&'), 'i')]),
];
const scanFiles = [...md, ...ls(path.join(core, 'agents')).map((f) => path.join(core, 'agents', f)),
  path.join(core, 'templates', 'AGENTS.md.tmpl'), path.join(core, 'templates', 'CLAUDE.md.snippet')];
for (const f of scanFiles) {
  if (!fs.existsSync(f)) continue;
  read(f).split('\n').forEach((line, i) => {
    for (const [re, allow] of banned) if (re.test(line) && !(allow && allow.test(line))) err(`${rel(f)}:${i + 1} banned content ${re}`);
  });
}

// ---------- snippets ----------
for (const f of md) {
  const r = checkMarkdown(f, root, { allowExternal: f.replace(/\\/g, '/').includes('/plugins/dotnet-agent-kit-abp/') });
  for (const e of r.errors) err(e);
}

// ---------- source register URLs (network: warn only) ----------
if (process.argv.includes('--check-urls')) {
  const reg = path.join(root, 'docs', 'source-register.md');
  const urls = fs.existsSync(reg) ? [...new Set([...read(reg).matchAll(/\((https?:\/\/[^)\s]+)\)/g)].map((m) => m[1]))] : [];
  const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
  const probe = async (u) => {
    for (let attempt = 0; attempt < 4; attempt++) {
      try {
        let r = await fetch(u, { method: 'HEAD', redirect: 'follow', signal: AbortSignal.timeout(15000) });
        if (r.status >= 400 && r.status !== 429) r = await fetch(u, { method: 'GET', redirect: 'follow', signal: AbortSignal.timeout(15000) });
        if (r.status !== 429) return [u, r.status];
        await sleep(2000 * (attempt + 1)); // rate limited: back off
      } catch (e) { if (attempt === 3) return [u, `network: ${e.name}`]; await sleep(1000); }
    }
    return [u, 429];
  };
  const results = [];
  for (let i = 0; i < urls.length; i += 4) results.push(...(await Promise.all(urls.slice(i, i + 4).map(probe))));
  for (const [u, s] of results) if (typeof s !== 'number' || s >= 400) warn(`source URL not reachable (${s}): ${u}`);
  console.log(`checked ${urls.length} source URLs`);
}

if (!process.argv.includes('--quiet')) for (const w of warnings) console.log(`WARN  ${w}`);
for (const e of errors) console.log(`ERROR ${e}`);
console.log(`validate-kit: ${errors.length} error(s), ${warnings.length} warning(s); skills core=${coreSkills.length} abp=${abpSkills.length}, rules=${rules.length}, agents=${agents.length}, hooks=${hookScripts.size}`);
process.exit(errors.length ? 1 : 0);
