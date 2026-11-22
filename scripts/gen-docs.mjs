#!/usr/bin/env node
// Regenerates docs/source-register.md (all URLs from "## Sources" sections) and the snippet usage table
// in samples/ReferenceApp/README.md (between <!-- snippets:begin --> and <!-- snippets:end -->).
// Usage: node scripts/gen-docs.mjs
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { walkMarkdown, codeBlocks, parseMarker, listSnippets } from './lib/snippets.mjs';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const rel = (p) => path.relative(root, p).replace(/\\/g, '/');
const files = walkMarkdown(path.join(root, 'plugins'));

// ---- source register ----
const urls = new Map();
for (const f of files) {
  const text = fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n');
  const i = text.search(/^## Sources\s*$/m);
  if (i < 0) continue;
  for (const m of text.slice(i).matchAll(/\[([^\]]+)\]\((https?:\/\/[^)\s]+)\)/g)) {
    const e = urls.get(m[2]) ?? { title: m[1], used: new Set() };
    e.used.add(rel(f).replace('plugins/dotnet-agent-kit/', '').replace('plugins/dotnet-agent-kit-abp/', 'abp/'));
    urls.set(m[2], e);
  }
}
const tier = (u) => /learn\.microsoft\.com|devblogs\.microsoft\.com|code\.claude\.com|xunit\.net|masstransit\.io|npgsql\.org|testcontainers\.org|docs\.docker\.com|abp\.io|redis\.io|stackexchange\.github\.io|rfc-editor\.org|datatracker\.ietf\.org|owasp\.org|nuget\.org|postgresql\.org|git-scm\.com|cli\.github\.com|docs\.github\.com|docs\.gitlab\.com|gitlab\.com\/gitlab-org\/cli|conventionalcommits\.org|w3\.org|docs\.oasis-open\.org|agentskills\.io/.test(u) ? '1 official/standard'
  : /github\.com\/(dotnet|microsoft|AzureAD|efcore|jbogard|TNG|abpframework|rabbitmq|VerifyTests|TestableIO|danielpalme|BurntSushi|dotnet\/sdk-container-builds)/.test(u) ? '2 official repo'
  : /docs\.fluentvalidation\.net|docs\.shouldly\.org|mapperly\.riok\.app|archunitnet/.test(u) ? '1 official (library docs)'
  : '3-4 maintainer/community';
const rows = [...urls.entries()].sort((a, b) => a[0].localeCompare(b[0]))
  .map(([u, e]) => `| [${e.title.replace(/\|/g, '\\|')}](${u}) | ${tier(u)} | ${[...e.used].sort().join('<br>')} | 2026-11-23 |`);
fs.writeFileSync(path.join(root, 'docs', 'source-register.md'), `# Source register

Mọi URL được trích trong mục \`## Sources\` của rules, skills và references (sinh tự động bằng \`node scripts/gen-docs.mjs\`; kiểm khả năng truy cập bằng \`node scripts/validate-kit.mjs --check-urls\`). Cột "Bậc" theo thứ bậc nguồn của chính sách bằng chứng: 1 = tài liệu chính thức/chuẩn, 2 = repo chính thức, 3–4 = maintainer/cộng đồng (chỉ để định hướng, không làm căn cứ duy nhất).

Tổng số URL: **${urls.size}**. Ngày kiểm: 2026-11-23.

| Nguồn | Bậc | Dùng ở | Ngày kiểm |
|---|---|---|---|
${rows.join('\n')}
`);

// ---- snippet usage ----
const usage = new Map();
for (const f of files) {
  const { blocks } = codeBlocks(fs.readFileSync(f, 'utf8'));
  for (const b of blocks) {
    const mk = parseMarker(b.marker);
    if (mk.kind !== 'snippet') continue;
    const k = `${mk.file.replace('samples/ReferenceApp/', '')}#${mk.name}`;
    (usage.get(k) ?? usage.set(k, new Set()).get(k)).add(rel(f).replace('plugins/dotnet-agent-kit/', ''));
  }
}
const defined = listSnippets(path.join(root, 'samples', 'ReferenceApp')).map((s) => `${rel(s.file).replace('samples/ReferenceApp/', '')}#${s.name}`);
const table = ['| Snippet | Used by |', '|---|---|', ...[...new Set(defined)].sort().map((k) => `| \`${k}\` | ${usage.has(k) ? [...usage.get(k)].sort().join('<br>') : '_(not cited yet)_'} |`)].join('\n');
const readme = path.join(root, 'samples', 'ReferenceApp', 'README.md');
const text = fs.readFileSync(readme, 'utf8');
fs.writeFileSync(readme, text.replace(/<!-- snippets:begin -->[\s\S]*<!-- snippets:end -->/, `<!-- snippets:begin -->\n${table}\n<!-- snippets:end -->`));
console.log(`source register: ${urls.size} URLs; snippets: ${defined.length} defined, ${usage.size} cited`);
