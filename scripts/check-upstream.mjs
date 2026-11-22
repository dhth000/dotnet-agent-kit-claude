#!/usr/bin/env node
// Detects changes in the upstream sources this kit ported from.
// Sources are git checkouts (compare HEAD) or plain snapshots (compare per-file SHA-256 against scripts/upstream-lock.json).
// Usage: node scripts/check-upstream.mjs --aaron <path> --ms <path> [--update]
import crypto from 'node:crypto';
import { spawnSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const lockFile = path.join(root, 'scripts', 'upstream-lock.json');
const arg = (k, d) => (process.argv.includes(k) ? process.argv[process.argv.indexOf(k) + 1] : d);
const parent = path.resolve(root, '..');
const sources = {
  SRC_AARON: { root: arg('--aaron', path.join(parent, 'Aaronontheweb-dotnet-skills')), paths: [
    'skills/csharp-coding-standards', 'skills/csharp-nullable-reference-types', 'skills/csharp-type-design-performance', 'skills/csharp-concurrency-patterns',
    'skills/project-structure', 'skills/package-management', 'skills/local-tools', 'skills/microsoft-extensions-dependency-injection',
    'skills/microsoft-extensions-configuration', 'skills/csharp-api-design', 'skills/efcore-patterns', 'skills/database-performance',
    'skills/testcontainers', 'skills/snapshot-testing', 'skills/crap-analysis', 'skills/sdk-container-publishing', 'skills/slopwatch',
    'agents/dotnet-concurrency-specialist.md'] },
  SRC_MS: { root: arg('--ms', path.join(parent, 'dotnet-skills-master')), paths: [
    'plugins/dotnet/.lsp.json', 'plugins/dotnet/skills/csharp-refactoring', 'plugins/dotnet-nuget/skills/convert-to-cpm',
    'plugins/dotnet-msbuild/skills/directory-build-organization', 'plugins/dotnet-aspnetcore/skills/dotnet-webapi',
    'plugins/dotnet-data/skills/optimizing-ef-core-queries', 'plugins/dotnet-test/skills/run-tests', 'plugins/dotnet-test/skills/platform-detection',
    'plugins/dotnet-test/skills/filter-syntax', 'plugins/dotnet-test/skills/scaffold-dotnet-test-project', 'plugins/dotnet-test/skills/coverage-analysis',
    'plugins/dotnet-test/skills/crap-score', 'plugins/dotnet-test/skills/test-anti-patterns', 'plugins/dotnet-test/skills/detect-static-dependencies',
    'plugins/dotnet-test/skills/generate-testability-wrappers', 'plugins/dotnet-test/agents/test-quality-auditor.agent.md',
    'plugins/dotnet-test/agents/testability-migration.agent.md', 'plugins/dotnet-test-migration/skills/migrate-xunit-to-xunit-v3'] },
};

const files = (p) => (fs.statSync(p).isDirectory() ? fs.readdirSync(p).flatMap((f) => files(path.join(p, f))) : [p]);
const hash = (f) => crypto.createHash('sha256').update(fs.readFileSync(f).toString('utf8').replace(/\r\n/g, '\n')).digest('hex');

const current = {};
for (const [k, s] of Object.entries(sources)) {
  if (!fs.existsSync(s.root)) { console.log(`${k}: not found at ${s.root} (pass --${k === 'SRC_AARON' ? 'aaron' : 'ms'} <path>)`); continue; }
  const git = spawnSync('git', ['-C', s.root, 'rev-parse', 'HEAD'], { encoding: 'utf8' });
  current[k] = { commit: git.status === 0 ? git.stdout.trim() : null, files: {} };
  for (const p of s.paths) {
    const full = path.join(s.root, p);
    if (!fs.existsSync(full)) { current[k].files[p] = 'MISSING'; continue; }
    for (const f of files(full)) current[k].files[path.relative(s.root, f).replace(/\\/g, '/')] = hash(f);
  }
}

if (process.argv.includes('--update') || !fs.existsSync(lockFile)) {
  fs.writeFileSync(lockFile, JSON.stringify({ recorded: new Date().toISOString().slice(0, 10), sources: current }, null, 2));
  console.log(`upstream lock written: ${path.relative(root, lockFile)}`);
  process.exit(0);
}
const lock = JSON.parse(fs.readFileSync(lockFile, 'utf8'));
let changes = 0;
for (const [k, cur] of Object.entries(current)) {
  const old = lock.sources[k]; if (!old) continue;
  if (cur.commit && old.commit && cur.commit !== old.commit) console.log(`${k}: commit ${old.commit} -> ${cur.commit}`);
  for (const [f, h] of Object.entries(cur.files)) if (old.files[f] !== h) { changes++; console.log(`${k}: ${old.files[f] ? 'changed' : 'added'} ${f}`); }
  for (const f of Object.keys(old.files)) if (!(f in cur.files)) { changes++; console.log(`${k}: removed ${f}`); }
}
console.log(changes ? `${changes} upstream change(s): review docs/upstream-mapping.md and re-port affected skills` : `upstream unchanged since ${lock.recorded}`);
process.exit(changes ? 1 : 0);
