#!/usr/bin/env node
// Installer tests: install twice (idempotent), all targets + ABP, project content preserved, uninstall.
import { spawnSync } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
let failures = 0;
const check = (cond, msg) => { console.log(`${cond ? 'PASS' : 'FAIL'} ${msg}`); if (!cond) failures++; };
const read = (p) => fs.readFileSync(p, 'utf8');

const runners = [];
if (spawnSync('bash', ['-c', 'exit 0']).status === 0) runners.push(['bash', (repo, extra) => ['bash', [path.join(root, 'install.sh'), repo, ...extra]]]);
const ps = spawnSync('pwsh', ['-NoProfile', '-Command', 'exit 0']).status === 0 ? 'pwsh'
  : (process.platform === 'win32' ? 'powershell' : null);
if (ps) runners.push([ps, (repo, extra) => [ps, ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', path.join(root, 'install.ps1'), '-Target', repo,
  ...extra.flatMap((a, i, arr) => a === '--target' ? ['-Agents', arr[i + 1]] : (arr[i - 1] === '--target' ? [] :
    ({ '--with-abp': ['-WithAbp'], '--uninstall': ['-Uninstall'], '--suggest-build-config': ['-SuggestBuildConfig'], '--dry-run': ['-DryRun'], '--purge': ['-Purge'] }[a] ?? [a])))]]]);

for (const [name, cmd] of runners) {
  const repo = fs.mkdtempSync(path.join(os.tmpdir(), `dak-install-${name}-`));
  fs.mkdirSync(path.join(repo, 'src', 'App'), { recursive: true });
  fs.writeFileSync(path.join(repo, 'src', 'App', 'App.csproj'), '<Project Sdk="Microsoft.NET.Sdk"><ItemGroup><PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" /></ItemGroup></Project>\n');
  fs.writeFileSync(path.join(repo, 'CLAUDE.md'), '# My project\n\nOwn instructions stay.\n');
  fs.mkdirSync(path.join(repo, '.claude', 'rules'), { recursive: true });
  fs.writeFileSync(path.join(repo, '.claude', 'rules', 'team.md'), 'team rule\n');
  const exec = (extra) => { const [c, a] = cmd(repo, extra); const r = spawnSync(c, a, { encoding: 'utf8' }); if (r.status !== 0) console.log(r.stdout, r.stderr); return r; };

  check(exec(['--dry-run']).status === 0 && !fs.existsSync(path.join(repo, '.claude', 'rules', 'dotnet-kit')), `[${name}] dry-run changes nothing`);
  check(exec(['--target', 'all', '--with-abp', '--suggest-build-config']).status === 0, `[${name}] install all + abp`);
  check(exec(['--target', 'all', '--with-abp']).status === 0, `[${name}] second install succeeds`);
  const rules = fs.readdirSync(path.join(repo, '.claude', 'rules', 'dotnet-kit'));
  check(rules.length === 11 && rules.includes('abp-overrides.md'), `[${name}] 10 rules + abp-overrides installed (${rules.length})`);
  check(read(path.join(repo, '.claude', 'rules', 'team.md')) === 'team rule\n', `[${name}] project's own rule untouched`);
  const claude = read(path.join(repo, 'CLAUDE.md'));
  check(claude.includes('Own instructions stay.') && claude.split('dotnet-agent-kit:begin').length === 2, `[${name}] CLAUDE.md keeps own text, exactly one managed block`);
  check(read(path.join(repo, 'AGENTS.md')).split('dotnet-agent-kit:begin').length === 2, `[${name}] AGENTS.md has one managed block`);
  check(fs.existsSync(path.join(repo, '.github', 'skills', 'efcore', 'SKILL.md')) && fs.existsSync(path.join(repo, '.agents', 'skills', 'abp-framework', 'SKILL.md')), `[${name}] skills copied for Copilot and Codex`);
  check(fs.readdirSync(path.join(repo, '.cursor', 'rules', 'dotnet-kit')).filter((f) => f.endsWith('.mdc')).length === 11, `[${name}] Cursor .mdc rules`);
  check(/globs: \*\*\/\*\.cs/.test(read(path.join(repo, '.cursor', 'rules', 'dotnet-kit', 'csharp-style.mdc'))), `[${name}] .mdc globs converted from paths`);
  const cfg = read(path.join(repo, '.dotnet-agent-kit', 'dotnet-agent-kit.yaml'));
  check(/db_providers: \[postgresql\]/.test(cfg) && /uses_abp: false/.test(cfg), `[${name}] config detects PostgreSQL, no ABP`);
  fs.writeFileSync(path.join(repo, '.dotnet-agent-kit', 'dotnet-agent-kit.yaml'), cfg.replace('slopwatch: false', 'slopwatch: true'));
  exec(['--target', 'claude']);
  check(read(path.join(repo, '.dotnet-agent-kit', 'dotnet-agent-kit.yaml')).includes('slopwatch: true'), `[${name}] user config preserved on re-install`);
  check(fs.existsSync(path.join(repo, 'Directory.Build.props.suggested')) && !fs.existsSync(path.join(repo, 'Directory.Build.props')), `[${name}] only *.suggested build files written`);
  check(fs.readdirSync(path.join(repo, '.claude', 'rules')).some((d) => d.startsWith('.backup-')), `[${name}] previous managed rules backed up`);
  check(exec(['--uninstall', '--target', 'all']).status === 0, `[${name}] uninstall`);
  check(!fs.existsSync(path.join(repo, '.claude', 'rules', 'dotnet-kit')) && !read(path.join(repo, 'CLAUDE.md')).includes('dotnet-agent-kit:begin') && read(path.join(repo, 'CLAUDE.md')).includes('Own instructions stay.'), `[${name}] uninstall removes managed parts only`);
  check(fs.existsSync(path.join(repo, '.dotnet-agent-kit', 'dotnet-agent-kit.yaml')), `[${name}] config kept without --purge`);
  fs.rmSync(repo, { recursive: true, force: true });
}
console.log(`\ninstaller tests: ${failures ? 'FAILED' : 'OK'} (${runners.map((r) => r[0]).join(', ')})`);
process.exit(failures ? 1 : 0);
