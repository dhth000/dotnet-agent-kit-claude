#!/usr/bin/env node
// Checks that skill descriptions route prompts to the expected skill.
//   static (default): keyword scoring of prompts against descriptions + pairwise description overlap report.
//   --headless: runs `claude -p` with the kit plugin loaded and records which skill the model invokes first.
// Usage: node scripts/eval-triggers.mjs [--headless] [--model haiku] [--skill efcore] [--out evals/results/<date>/triggers.json]
import { spawnSync } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const arg = (k, d) => (process.argv.includes(k) ? process.argv[process.argv.indexOf(k) + 1] : d);
const headless = process.argv.includes('--headless');
const only = arg('--skill');
const model = arg('--model', 'haiku');

const skillRoots = [path.join(root, 'plugins', 'dotnet-agent-kit', 'skills'), path.join(root, 'plugins', 'dotnet-agent-kit-abp', 'skills')];
const skills = {};
for (const r of skillRoots) for (const s of fs.readdirSync(r)) {
  const text = fs.readFileSync(path.join(r, s, 'SKILL.md'), 'utf8');
  const desc = (text.match(/^description:\s*"?(.*?)"?\s*$/m) ?? [])[1] ?? '';
  const trig = fs.readFileSync(path.join(r, s, 'evals', 'triggers.yaml'), 'utf8');
  const should = [...trig.split('should_not_trigger:')[0].matchAll(/^\s+- "(.*)"\s*$/gm)].map((m) => m[1]);
  const shouldNot = [...(trig.split('should_not_trigger:')[1] ?? '').matchAll(/- prompt: "(.*)"\s*\n\s+expected: ([a-z0-9-]+)/g)].map((m) => ({ prompt: m[1], expected: m[2] }));
  skills[s] = { desc, should, shouldNot, plugin: r.includes('-abp') ? 'abp' : 'core' };
}

const STOP = new Set('a an the and or of to for in on with without use using do not is are be this that it its by as at from into my our your we i me can how what why which should when after before only all any one new add make get run write'.split(' '));
const tokens = (s) => s.replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase().replace(/[^a-z0-9#.+\- ]/g, ' ').split(/\s+/).map((t) => t.replace(/^[.\-/]+|[.\-/]+$/g, '')).filter((t) => t.length > 1 && !STOP.has(t));
const useFor = (d) => (d.split('DO NOT USE FOR:')[0]);
const df = new Map();
for (const s of Object.values(skills)) for (const t of new Set(tokens(useFor(s.desc)))) df.set(t, (df.get(t) ?? 0) + 1);
const N = Object.keys(skills).length;
function score(prompt, name) {
  const doc = tokens(useFor(skills[name].desc)); const set = new Set(doc);
  let sc = 0;
  for (const t of new Set(tokens(prompt))) {
    for (const d of set) if (d === t || (t.length > 4 && d.startsWith(t.slice(0, 5)))) { sc += Math.log(1 + N / (df.get(d) ?? 1)); break; }
  }
  if (prompt.toLowerCase().includes(name.replace(/-/g, ' '))) sc += 2;
  return sc;
}
const rank = (prompt) => Object.keys(skills).map((n) => [n, score(prompt, n)]).sort((a, b) => b[1] - a[1]);

function runStatic() {
  let ok = 0, total = 0; const misses = [];
  for (const [name, s] of Object.entries(skills)) {
    if (only && only !== name) continue;
    for (const p of s.should) { total++; const top = rank(p).slice(0, 2).map((r) => r[0]); if (top.includes(name)) ok++; else misses.push(`should  [${name}] "${p}" -> ${top.join(', ')}`); }
    for (const { prompt, expected } of s.shouldNot) { total++; const top = rank(prompt)[0][0]; if (top !== name) ok++; else misses.push(`shouldn't [${name}] "${prompt}" -> ${top} (expected ${expected})`); }
  }
  // pairwise overlap of USE FOR vocabularies
  const names = Object.keys(skills); const overlaps = [];
  for (let i = 0; i < names.length; i++) for (let j = i + 1; j < names.length; j++) {
    const a = new Set(tokens(useFor(skills[names[i]].desc))), b = new Set(tokens(useFor(skills[names[j]].desc)));
    const inter = [...a].filter((t) => b.has(t)); const jac = inter.length / new Set([...a, ...b]).size;
    if (jac >= 0.12) overlaps.push(`${names[i]} <-> ${names[j]}: jaccard ${jac.toFixed(2)} (${inter.slice(0, 8).join(', ')})`);
  }
  console.log(`static trigger check: ${ok}/${total} prompts routed as expected (top-2 for should, top-1 != skill for should-not)`);
  for (const m of misses) console.log(`  MISS ${m}`);
  console.log(overlaps.length ? `description overlap (review wording):\n  ${overlaps.join('\n  ')}` : 'no description pairs above overlap threshold');
  return { mode: 'static', ok, total, misses, overlaps };
}

// On Windows the npm shim (claude.cmd) cannot be spawned without a shell; resolve the real executable.
export function resolveClaude() {
  if (process.env.CLAUDE_BIN) return process.env.CLAUDE_BIN;
  if (process.platform !== 'win32') return 'claude';
  const where = spawnSync('where', ['claude.cmd'], { encoding: 'utf8', shell: true });
  for (const line of (where.stdout ?? '').split(/\r?\n/).filter(Boolean)) {
    const exe = path.join(path.dirname(line), 'node_modules', '@anthropic-ai', 'claude-code', 'bin', 'claude.exe');
    if (fs.existsSync(exe)) return exe;
  }
  const w2 = spawnSync('where', ['claude.exe'], { encoding: 'utf8', shell: true });
  return (w2.stdout ?? '').split(/\r?\n/)[0] || 'claude';
}

function runHeadless() {
  const bin = resolveClaude();
  const claude = spawnSync(bin, ['--version'], { encoding: 'utf8' });
  if (claude.status !== 0) { console.log('NOT RUN: claude CLI not available; falling back to static mode'); return runStatic(); }
  const work = fs.mkdtempSync(path.join(os.tmpdir(), 'dak-trig-'));
  fs.writeFileSync(path.join(work, 'README.md'), 'Empty .NET service repository used for skill-trigger evaluation.\n');
  const cases = [];
  for (const [name, s] of Object.entries(skills)) {
    if (only && only !== name) continue;
    for (const p of s.should) cases.push({ skill: name, prompt: p, expect: name, kind: 'should' });
    for (const { prompt, expected } of s.shouldNot) cases.push({ skill: name, prompt, expect: expected, kind: 'should-not' });
  }
  const results = [];
  for (const c of cases) {
    const args = ['-p', `${c.prompt}\n\n(Evaluation run: if a skill applies, load it first; do not edit files.)`,
      '--plugin-dir', path.join(root, 'plugins', 'dotnet-agent-kit'), '--plugin-dir', path.join(root, 'plugins', 'dotnet-agent-kit-abp'),
      '--model', model, '--output-format', 'stream-json', '--verbose', '--max-turns', '2',
      '--permission-mode', 'dontAsk', '--allowedTools', 'Skill', '--disallowedTools', 'Bash,Edit,Write,WebFetch,WebSearch,Agent'];
    const r = spawnSync(bin, args, { cwd: work, encoding: 'utf8', timeout: 180000, shell: false, maxBuffer: 64 * 1024 * 1024 });
    let invoked = null;
    for (const line of (r.stdout ?? '').split('\n')) {
      try { const ev = JSON.parse(line); for (const b of ev?.message?.content ?? []) if (b.type === 'tool_use' && b.name === 'Skill' && !invoked) invoked = String(b.input?.skill ?? b.input?.name ?? '').replace(/^.*:/, ''); } catch { /* not json */ }
    }
    const pass = c.kind === 'should' ? invoked === c.expect : invoked !== c.skill;
    results.push({ ...c, invoked, pass });
    console.log(`${pass ? 'PASS' : 'FAIL'} [${c.kind}] ${c.skill}: "${c.prompt}" -> ${invoked ?? 'none'}`);
  }
  fs.rmSync(work, { recursive: true, force: true });
  const ok = results.filter((r) => r.pass).length;
  console.log(`headless trigger check (${model}): ${ok}/${results.length}`);
  return { mode: 'headless', model, ok, total: results.length, results };
}

const out = headless ? runHeadless() : runStatic();
const outFile = arg('--out');
if (outFile) { fs.mkdirSync(path.dirname(outFile), { recursive: true }); fs.writeFileSync(outFile, JSON.stringify(out, null, 2)); }
