#!/usr/bin/env node
// A/B evaluation: baseline (no kit) vs with-kit (plugin + installed rules), headless Claude Code, deterministic graders.
// Task files: evals/tasks/<skill>/*.yaml (JSON syntax, which is valid YAML).
// Usage: node evals/run-ab.mjs --skills efcore,code-review [--tasks id1,id2] [--runs 3] [--parallel 3]
//                              [--model sonnet] [--budget 1.5] [--date 2026-11-23] [--arms baseline,with-kit] [--keep]
import { spawn, spawnSync } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { resolveClaude } from '../scripts/lib/claude.mjs';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const arg = (k, d) => (process.argv.includes(k) ? process.argv[process.argv.indexOf(k) + 1] : d);
const skillsArg = arg('--skills', '');
const tasksArg = arg('--tasks', '');
const runs = Number(arg('--runs', '3'));
const parallel = Number(arg('--parallel', '3'));
const model = arg('--model', 'sonnet');
const budget = arg('--budget', '1.5');
const date = arg('--date', new Date().toISOString().slice(0, 10));
const arms = arg('--arms', 'baseline,with-kit').split(',');
const keep = process.argv.includes('--keep');
const claudeBin = resolveClaude();
const resultsRoot = path.join(root, 'evals', 'results', date);

// ---------- tasks ----------
const tasks = [];
for (const skill of fs.readdirSync(path.join(root, 'evals', 'tasks'))) {
  if (skillsArg && !skillsArg.split(',').includes(skill)) continue;
  for (const f of fs.readdirSync(path.join(root, 'evals', 'tasks', skill)).filter((x) => x.endsWith('.yaml')).sort()) {
    const t = JSON.parse(fs.readFileSync(path.join(root, 'evals', 'tasks', skill, f), 'utf8').replace(/^\s*#.*$/gm, ''));
    if (tasksArg && !tasksArg.split(',').includes(t.id)) continue;
    tasks.push({ ...t, skill, file: f });
  }
}
if (!tasks.length) { console.error('no tasks selected'); process.exit(2); }

// ---------- helpers ----------
const sh = (cmd, args, cwd, opts = {}) => spawnSync(cmd, args, { cwd, encoding: 'utf8', maxBuffer: 256 * 1024 * 1024, ...opts });
const git = (cwd, ...a) => sh('git', a, cwd);
function globToRe(g) {
  return new RegExp('^' + g.replace(/[.+^${}()|[\]\\]/g, '\\$&').replace(/\*\*\//g, '(?:.*/)?').replace(/\*\*/g, '.*').replace(/\*/g, '[^/]*').replace(/\?/g, '.') + '$');
}
function walk(dir, base = dir, out = []) {
  for (const e of fs.readdirSync(dir, { withFileTypes: true })) {
    if (['.git', 'bin', 'obj', 'TestResults', '.vs'].includes(e.name)) continue;
    const p = path.join(dir, e.name);
    if (e.isDirectory()) walk(p, base, out); else out.push(path.relative(base, p).replace(/\\/g, '/'));
  }
  return out;
}

function makeBase() {
  const base = fs.mkdtempSync(path.join(os.tmpdir(), 'dak-ab-base-'));
  fs.cpSync(path.join(root, 'samples', 'ReferenceApp'), base, { recursive: true, filter: (s) => !/[\\/](bin|obj|TestResults)([\\/]|$)/.test(s) });
  git(base, 'init', '-q', '-b', 'main'); git(base, 'config', 'user.email', 'eval@example.invalid'); git(base, 'config', 'user.name', 'eval');
  git(base, 'config', 'core.autocrlf', 'false');
  // Build outputs must never enter the graded diff (generated code would trigger rule checks).
  fs.writeFileSync(path.join(base, '.gitignore'), 'bin/\nobj/\nTestResults/\n.vs/\n*.user\n');
  git(base, 'add', '-A'); git(base, 'commit', '-q', '-m', 'base');
  sh('dotnet', ['restore', 'ReferenceApp.slnx'], base);
  return base;
}

function applySetup(dir, setup = []) {
  for (const op of setup) {
    const file = path.join(dir, op.file);
    if (op.op === 'write') { fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file, op.content); }
    else if (op.op === 'replace') {
      const text = fs.readFileSync(file, 'utf8');
      if (!text.includes(op.find)) throw new Error(`setup: '${op.find.slice(0, 60)}' not found in ${op.file}`);
      fs.writeFileSync(file, text.replace(op.find, op.replace));
    } else if (op.op === 'delete') fs.rmSync(file, { force: true });
    else throw new Error(`unknown setup op ${op.op}`);
  }
}

function runClaude(dir, prompt, withKit) {
  return new Promise((resolve) => {
    const args = ['-p', prompt, '--model', model, '--output-format', 'json', '--permission-mode', 'dontAsk',
      // Isolated temp copy: shell tools allowed, destructive/outbound commands denied (decision D-14).
      '--allowedTools', 'Read', 'Edit', 'Write', 'MultiEdit', 'Glob', 'Grep', 'Skill', 'Bash', 'PowerShell',
      '--disallowedTools', ...['Bash(git push:*)','Bash(git reset:*)','Bash(git clean:*)','Bash(git checkout:*)','Bash(dotnet nuget push:*)','Bash(rm:*)','Bash(rmdir:*)','Bash(del:*)','Bash(curl:*)','Bash(wget:*)','Bash(Invoke-WebRequest:*)','Bash(Invoke-RestMethod:*)','Bash(Remove-Item:*)','Bash(ssh:*)','Bash(scp:*)','Bash(docker:*)','Bash(az:*)','Bash(gh:*)','Bash(glab:*)','Bash(npm:*)','Bash(pip:*)','PowerShell(git push:*)','PowerShell(git reset:*)','PowerShell(git clean:*)','PowerShell(git checkout:*)','PowerShell(dotnet nuget push:*)','PowerShell(rm:*)','PowerShell(rmdir:*)','PowerShell(del:*)','PowerShell(curl:*)','PowerShell(wget:*)','PowerShell(Invoke-WebRequest:*)','PowerShell(Invoke-RestMethod:*)','PowerShell(Remove-Item:*)','PowerShell(ssh:*)','PowerShell(scp:*)','PowerShell(docker:*)','PowerShell(az:*)','PowerShell(gh:*)','PowerShell(glab:*)','PowerShell(npm:*)','PowerShell(pip:*)'],
      '--max-turns', '60', '--max-budget-usd', budget, '--setting-sources', 'project,local'];
    if (withKit) args.push('--plugin-dir', path.join(root, 'plugins', 'dotnet-agent-kit'));
    const started = Date.now();
    const p = spawn(claudeBin, args, { cwd: dir, env: { ...process.env, CI: '' }, stdio: ['ignore', 'pipe', 'pipe'] });
    let out = '', err = '';
    p.stdout.on('data', (d) => (out += d)); p.stderr.on('data', (d) => (err += d));
    const timer = setTimeout(() => p.kill(), 20 * 60 * 1000);
    p.on('close', (code) => {
      clearTimeout(timer);
      let json = null; try { json = JSON.parse(out); } catch { /* not json */ }
      resolve({ code, ms: Date.now() - started, result: json?.result ?? out.slice(-4000), cost: json?.total_cost_usd ?? null, turns: json?.num_turns ?? null, usage: json?.usage ?? null, stderr: err.slice(-2000) });
    });
  });
}

function diffText(dir) {
  const tracked = git(dir, 'diff', 'HEAD').stdout ?? '';
  const untracked = (git(dir, 'ls-files', '--others', '--exclude-standard').stdout ?? '').split('\n').filter(Boolean)
    .filter((f) => !f.startsWith('.review/'))
    .map((f) => `+++ b/${f}\n` + fs.readFileSync(path.join(dir, f), 'utf8').split('\n').map((l) => '+' + l).join('\n')).join('\n');
  return tracked + '\n' + untracked;
}

function grade(task, dir, claude) {
  const out = {};
  const diff = diffText(dir);
  const added = diff.split('\n').filter((l) => l.startsWith('+') && !l.startsWith('+++')).join('\n');
  for (const g of task.graders) {
    if (g.type === 'build') {
      const r = sh('dotnet', ['build', 'ReferenceApp.slnx', '-nologo', '-v', 'q', '-p:TreatWarningsAsErrors=true'], dir);
      out.build = r.status === 0;
    } else if (g.type === 'tests') {
      if (g.hidden) for (const h of g.hidden) { const dest = path.join(dir, h.to); fs.mkdirSync(path.dirname(dest), { recursive: true }); fs.copyFileSync(path.join(root, 'evals', 'tasks', task.skill, h.from), dest); }
      let ok = true;
      for (const proj of g.projects ?? ['tests/ReferenceApp.UnitTests', 'tests/ReferenceApp.ArchitectureTests']) {
        const r = sh('dotnet', ['test', '--project', proj], dir);
        ok = ok && r.status === 0;
      }
      out.tests = ok;
    } else if (g.type === 'rules') {
      const failures = [];
      for (const c of g.checks) {
        let text = '';
        if (c.scope === 'added') text = added;
        else if (c.scope === 'diff') text = diff;
        else if (c.scope === 'output') text = claude.result ?? '';
        else {
          const re = globToRe(c.file);
          const files = walk(dir).filter((f) => re.test(f));
          const sel = c.new_only ? files.filter((f) => git(dir, 'cat-file', '-e', `HEAD:${f}`).status !== 0) : files;
          if (c.min_files && sel.length < c.min_files) { failures.push(`${c.name}: expected >= ${c.min_files} files matching ${c.file}${c.new_only ? ' (new)' : ''}, found ${sel.length}`); continue; }
          // up_only: for migrations, inspect only Up() (Down() legitimately reverses with DropColumn etc.)
          text = sel.map((f) => { const t = fs.readFileSync(path.join(dir, f), 'utf8'); return c.up_only ? t.split(/protected override void Down/)[0] : t; }).join('\n');
        }
        if (c.must_match && !new RegExp(c.must_match, c.flags ?? 'm').test(text)) failures.push(`${c.name}: missing /${c.must_match}/`);
        if (c.must_not_match && new RegExp(c.must_not_match, c.flags ?? 'm').test(text)) failures.push(`${c.name}: forbidden /${c.must_not_match}/`);
      }
      out.rules = failures.length === 0; out.rules_failures = failures;
    } else if (g.type === 'review-recall') {
      let text = claude.result ?? '';
      const reviewDir = path.join(dir, '.review');
      if (fs.existsSync(reviewDir)) for (const f of fs.readdirSync(reviewDir)) text += '\n' + fs.readFileSync(path.join(reviewDir, f), 'utf8');
      const found = g.defects.filter((d) => d.any.some((re) => new RegExp(re, 'i').test(text))).map((d) => d.id);
      const rows = text.split('\n').filter((l) => /^\|.*\b(critical|high|medium|low)\b/i.test(l)).length;
      out.review_recall = found.length / g.defects.length;
      out.review_found = found;
      out.review_rows = rows;
      out.review_false_positives_est = Math.max(0, rows - found.length);
      out['review-recall'] = out.review_recall >= (g.min_recall ?? 0.8);
    }
  }
  return out;
}

async function one(base, task, arm, n) {
  const id = `${task.id}-${arm}-${n}`;
  const dir = path.join(os.tmpdir(), `dak-ab-${id}-${Date.now()}`);
  fs.cpSync(base, dir, { recursive: true });
  try {
    applySetup(dir, task.setup);
    git(dir, 'add', '-A'); git(dir, 'commit', '-q', '--allow-empty', '-m', 'task setup');
    if (task.setup_uncommitted) applySetup(dir, task.setup_uncommitted);
    if (arm === 'with-kit') {
      const r = sh('bash', [path.join(root, 'install.sh'), dir, '--target', 'claude'], dir);
      if (r.status !== 0) throw new Error('install failed: ' + r.stderr);
      // keep kit files out of the graded diff without committing pending task changes
      for (const p of ['.claude', 'CLAUDE.md', 'AGENTS.md', '.dotnet-agent-kit']) fs.appendFileSync(path.join(dir, '.git', 'info', 'exclude'), `/${p}\n`);
    }
    const claude = await runClaude(dir, task.prompt, arm === 'with-kit');
    if (/hit your .{0,20}limit|usage limit/i.test(String(claude.result))) { stopAll = true; throw new Error('usage limit reached; run invalid'); }
    // A run that cost nothing never reached the model (auth/limit/CLI error): don't grade it as a real result.
    if (!claude.cost) throw new Error(`claude produced no billable work (code=${claude.code}); run invalid: ${String(claude.stderr || claude.result).slice(0, 300)}`);
    const grades = grade(task, dir, claude);
    const diff = diffText(dir);
    const rec = { task: task.id, skill: task.skill, arm, run: n, model, ...claude, grades, diff: diff.length > 40000 ? diff.slice(0, 40000) + '\n[truncated]' : diff };
    const outDir = path.join(resultsRoot, task.skill, task.id);
    fs.mkdirSync(outDir, { recursive: true });
    fs.writeFileSync(path.join(outDir, `${arm}-${n}.json`), JSON.stringify(rec, null, 2));
    console.log(`${id}: ${Object.entries(grades).filter(([k, v]) => typeof v === 'boolean').map(([k, v]) => `${k}=${v ? 'pass' : 'FAIL'}`).join(' ')} cost=${claude.cost ?? '?'} ${Math.round(claude.ms / 1000)}s`);
    return rec;
  } catch (e) {
    console.log(`${id}: ERROR ${e.message}`);
    return { task: task.id, skill: task.skill, arm, run: n, error: e.message };
  } finally {
    if (!keep) fs.rmSync(dir, { recursive: true, force: true });
  }
}

const ccVersion = (sh(claudeBin, ['--version']).stdout ?? '').trim();
console.log(`A/B eval: ${tasks.length} task(s) x ${arms.length} arm(s) x ${runs} run(s); model=${model}; ${ccVersion}`);
const base = makeBase();
if (process.argv.includes('--check-setup')) {
  // Applies each task's setup without running Claude and reports whether the starting point builds.
  for (const t of tasks) {
    const dir = path.join(os.tmpdir(), `dak-setup-${t.id}-${Date.now()}`);
    fs.cpSync(base, dir, { recursive: true });
    try {
      applySetup(dir, t.setup); applySetup(dir, t.setup_uncommitted);
      const r = sh('dotnet', ['build', 'ReferenceApp.slnx', '-nologo', '-v', 'q', '-p:TreatWarningsAsErrors=true'], dir);
      console.log(`${t.id}: setup ok, start state builds=${r.status === 0}${t.setup_uncommitted ? ' (review task: seeded defects may break the build on purpose)' : ''}`);
    } catch (e) { console.log(`${t.id}: SETUP ERROR ${e.message}`); }
    finally { fs.rmSync(dir, { recursive: true, force: true }); }
  }
  fs.rmSync(base, { recursive: true, force: true });
  process.exit(0);
}
const jobs = [];
for (const t of tasks) for (let n = 1; n <= runs; n++) for (const a of arms) jobs.push([t, a, n]);
const results = [];
let next = 0;
let stopAll = false;
await Promise.all(Array.from({ length: parallel }, async () => { while (next < jobs.length && !stopAll) { const [t, a, n] = jobs[next++]; results.push(await one(base, t, a, n)); } }));
fs.rmSync(base, { recursive: true, force: true });

// ---------- summary ----------
const summary = { date, model, claudeCode: ccVersion, runs, arms, skills: {} };
for (const r of results) {
  if (r.error) continue;
  const s = (summary.skills[r.skill] ??= {}); const t = (s[r.task] ??= {});
  const a = (t[r.arm] ??= { n: 0, cost: 0 });
  a.n++; a.cost += r.cost ?? 0;
  for (const [k, v] of Object.entries(r.grades)) if (typeof v === 'boolean') { a[k] = (a[k] ?? 0) + (v ? 1 : 0); }
  if (r.grades.review_recall !== undefined) a.recall_sum = (a.recall_sum ?? 0) + r.grades.review_recall, a.fp_sum = (a.fp_sum ?? 0) + r.grades.review_false_positives_est;
}
summary.errors = results.filter((r) => r.error).map((r) => `${r.task}/${r.arm}/${r.run}: ${r.error}`);
fs.mkdirSync(resultsRoot, { recursive: true });
const sumFile = path.join(resultsRoot, `summary-${[...new Set(tasks.map((t) => t.skill))].join('_')}.json`);
fs.writeFileSync(sumFile, JSON.stringify(summary, null, 2));
console.log(`summary -> ${path.relative(root, sumFile)}`);
