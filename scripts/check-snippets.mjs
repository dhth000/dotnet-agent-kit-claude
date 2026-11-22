#!/usr/bin/env node
// Verifies that every code block cited in plugins/** matches the ReferenceApp source it claims to come from.
// Usage: node scripts/check-snippets.mjs [--fix] [--list]
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { checkMarkdown, walkMarkdown, listSnippets } from './lib/snippets.mjs';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const fix = process.argv.includes('--fix');

if (process.argv.includes('--list')) {
  for (const s of listSnippets(path.join(root, 'samples', 'ReferenceApp'))) {
    console.log(`${path.relative(root, s.file).replace(/\\/g, '/')}#${s.name}`);
  }
  process.exit(0);
}

const files = walkMarkdown(path.join(root, 'plugins'));
let errors = [];
let changed = 0;
for (const f of files) {
  const allowExternal = f.replace(/\\/g, '/').includes('/plugins/dotnet-agent-kit-abp/');
  const r = checkMarkdown(f, root, { fix, allowExternal });
  errors = errors.concat(r.errors);
  if (r.changed) changed++;
}

// duplicate snippet names make citations ambiguous
const seen = new Map();
for (const s of listSnippets(path.join(root, 'samples', 'ReferenceApp'))) {
  const key = s.name;
  if (seen.has(key) && seen.get(key) !== s.file) errors.push(`duplicate snippet name '${key}' in ${s.file} and ${seen.get(key)}`);
  seen.set(key, s.file);
}

if (fix) console.log(`check-snippets: rewrote ${changed} file(s)`);
if (errors.length) {
  console.error(errors.join('\n'));
  console.error(`check-snippets: FAILED (${errors.length} problem(s))`);
  process.exit(1);
}
console.log(`check-snippets: OK (${files.length} markdown files checked)`);
