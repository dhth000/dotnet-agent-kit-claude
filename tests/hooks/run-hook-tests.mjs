#!/usr/bin/env node
// Runs every case in cases.json against the bash and PowerShell implementation of each hook.
// Usage: node tests/hooks/run-hook-tests.mjs [--shell bash|powershell|all] [--skip-slow]
import { spawnSync } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here, '..', '..');
const scripts = path.join(root, 'plugins', 'dotnet-agent-kit', 'hooks', 'scripts');
const cases = JSON.parse(fs.readFileSync(path.join(here, 'cases.json'), 'utf8'));
const argv = process.argv.slice(2);
const shellArg = argv.includes('--shell') ? argv[argv.indexOf('--shell') + 1] : 'all';
const skipSlow = argv.includes('--skip-slow');

const has = (cmd, args = ['--version']) => spawnSync(cmd, args, { stdio: 'ignore', shell: false }).status === 0;
const shells = [];
if ((shellArg === 'all' || shellArg === 'bash') && has('bash', ['-c', 'exit 0'])) shells.push('bash');
if (shellArg === 'all' || shellArg === 'powershell') {
  if (has('pwsh', ['-NoProfile', '-Command', 'exit 0'])) shells.push('pwsh');
  else if (process.platform === 'win32' && has('powershell', ['-NoProfile', '-Command', 'exit 0'])) shells.push('powershell');
}

const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'dak-hooks-'));
const neutral = path.join(tmp, 'neutral');
fs.mkdirSync(neutral);
const git = (cwd, ...a) => spawnSync('git', a, { cwd, stdio: 'ignore' });

const fixtures = {};
function fixture(name) {
  if (fixtures[name]) return fixtures[name];
  const dir = path.join(tmp, name);
  fs.mkdirSync(dir, { recursive: true });
  git(dir, 'init', '-q');
  git(dir, 'config', 'user.email', 'test@example.invalid');
  git(dir, 'config', 'user.name', 'hook-tests');
  if (name === 'git-tracked-migration') {
    const m = path.join(dir, 'src', 'App.Migrations', 'Migrations');
    fs.mkdirSync(m, { recursive: true });
    fs.writeFileSync(path.join(m, '20260101000000_Init.cs'), '// migration\n');
    git(dir, 'add', '.'); git(dir, 'commit', '-q', '-m', 'init');
  } else if (name === 'clean-repo') {
    fs.writeFileSync(path.join(dir, 'README.md'), 'x\n');
    git(dir, 'add', '.'); git(dir, 'commit', '-q', '-m', 'init');
  } else if (name === 'broken-build') {
    fs.writeFileSync(path.join(dir, 'App.csproj'), '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>\n');
    fs.writeFileSync(path.join(dir, 'Program.cs'), 'System.Console.WriteLine("ok");\n');
    spawnSync('dotnet', ['restore'], { cwd: dir, stdio: 'ignore' });
    git(dir, 'add', 'App.csproj', 'Program.cs'); git(dir, 'commit', '-q', '-m', 'init');
    fs.writeFileSync(path.join(dir, 'Program.cs'), 'System.Console.WriteLine("ok")\nint x = "not an int";\n');
  }
  return (fixtures[name] = dir);
}

function substitute(obj, fx) {
  const json = JSON.stringify(obj ?? {})
    .replaceAll('{FIXTURE}', (fx ?? '').replace(/\\/g, '/'))
    .replaceAll('{REFERENCEAPP}', path.join(root, 'samples', 'ReferenceApp').replace(/\\/g, '/'));
  return json;
}

function run(shell, hook, stdin, projectDir) {
  const env = { ...process.env, CLAUDE_PROJECT_DIR: projectDir };
  delete env.ASPNETCORE_ENVIRONMENT; delete env.DOTNET_ENVIRONMENT;
  const file = path.join(scripts, `${hook}.${shell === 'bash' ? 'sh' : 'ps1'}`);
  const args = shell === 'bash' ? [file] : ['-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass', '-File', file];
  const started = Date.now();
  const r = spawnSync(shell, args, { input: stdin, env, encoding: 'utf8', timeout: 240000 });
  return { code: r.status, out: r.stdout ?? '', err: r.stderr ?? '', ms: Date.now() - started };
}

function outcome(r) {
  const m = r.out.match(/"permissionDecision"\s*:\s*"(\w+)"/);
  if (m) return m[1];
  if (/"decision"\s*:\s*"block"/.test(r.out)) return 'block';
  if (r.code === 2) return 'block';
  if (r.code === 0) return 'allow';
  return `exit-${r.code}`;
}

let failed = 0, passed = 0, skipped = 0;
for (const shell of shells) {
  for (const c of cases) {
    if (c.slow && skipSlow) { skipped++; continue; }
    if (c.fixture === 'broken-build' && !has('dotnet', ['--version'])) { skipped++; continue; }
    const fx = c.fixture ? fixture(c.fixture) : undefined;
    const stdin = c.raw !== undefined ? c.raw : substitute(c.input, fx);
    const projectDir = fx ?? (c.input?.cwd?.includes('{REFERENCEAPP}') ? path.join(root, 'samples', 'ReferenceApp') : neutral);
    const r = run(shell, c.hook, stdin, projectDir);
    let ok;
    if (c.expect.startsWith('stdout:')) ok = r.code === 0 && r.out.includes(c.expect.slice(7));
    else ok = outcome(r) === c.expect;
    const fast = c.slow || c.hook === 'build-check-on-stop' || c.hook === 'session-context' || r.ms < 5000;
    if (ok) passed++; else failed++;
    console.log(`${ok ? 'PASS' : 'FAIL'} [${shell}] ${c.name} (${r.ms} ms)${ok ? '' : ` -> got ${outcome(r)}; stdout=${r.out.trim().slice(0, 200)} stderr=${r.err.trim().slice(0, 200)}`}${fast ? '' : ' [slow]'}`);
  }
}
fs.rmSync(tmp, { recursive: true, force: true });
console.log(`\nhook tests: ${passed} passed, ${failed} failed, ${skipped} skipped; shells: ${shells.join(', ') || 'none'}`);
process.exit(failed ? 1 : 0);
