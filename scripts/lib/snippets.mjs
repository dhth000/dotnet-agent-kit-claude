// Snippet extraction + verification shared by check-snippets and validate-kit.
// Source markers (any comment syntax):   <snippet:name> ... </snippet:name>
// Citation in Markdown:                  <!-- snippet: samples/ReferenceApp/<path>#<name> -->  followed by a fenced block
// Anti-pattern blocks (not compiled):    <!-- anti-pattern -->  followed by a fenced block
// External (ABP plugin only):            <!-- external-snippet: <url> -->  followed by a fenced block
import fs from 'node:fs';
import path from 'node:path';

export const CODE_LANGS = new Set(['csharp', 'cs', 'c#', 'xml', 'yaml', 'yml', 'dockerfile', 'msbuild']);

const norm = (s) => s.replace(/\r\n/g, '\n');

export function dedent(lines) {
  const indents = lines.filter((l) => l.trim().length > 0).map((l) => l.match(/^[ \t]*/)[0].length);
  const min = indents.length ? Math.min(...indents) : 0;
  return lines.map((l) => (l.trim().length ? l.slice(min) : '')).join('\n').replace(/\s+$/, '');
}

/** Returns the dedented body of <snippet:name> in file, or null. */
export function extractSnippet(file, name) {
  if (!fs.existsSync(file)) return null;
  const lines = norm(fs.readFileSync(file, 'utf8')).split('\n');
  const open = lines.findIndex((l) => l.includes(`<snippet:${name}>`));
  if (open < 0) return null;
  const close = lines.findIndex((l, i) => i > open && l.includes(`</snippet:${name}>`));
  if (close < 0) return null;
  return dedent(lines.slice(open + 1, close));
}

/** All snippet names defined under a directory (for reporting unused/duplicate snippets). */
export function listSnippets(root) {
  const out = [];
  const walk = (dir) => {
    for (const e of fs.readdirSync(dir, { withFileTypes: true })) {
      if (['bin', 'obj', '.git', 'node_modules', 'TestResults'].includes(e.name)) continue;
      const p = path.join(dir, e.name);
      if (e.isDirectory()) walk(p);
      else if (e.name.endsWith('.md')) continue;
      else {
        const text = fs.readFileSync(p, 'utf8');
        for (const m of text.matchAll(/<snippet:([a-z0-9-]+)>/g)) out.push({ file: p, name: m[1] });
      }
    }
  };
  walk(root);
  return out;
}

/** Parses fenced code blocks of a Markdown file with the HTML comment that precedes each (if any). */
export function codeBlocks(markdown) {
  const lines = norm(markdown).split('\n');
  const blocks = [];
  for (let i = 0; i < lines.length; i++) {
    const m = lines[i].match(/^(\s*)(```+|~~~+)\s*([\w#+-]*)\s*$/);
    if (!m) continue;
    const fence = m[2];
    const lang = m[3].toLowerCase();
    let j = i + 1;
    while (j < lines.length && !lines[j].trim().startsWith(fence)) j++;
    // nearest non-empty line above the fence
    let k = i - 1;
    while (k >= 0 && lines[k].trim() === '') k--;
    const marker = k >= 0 ? lines[k].trim() : '';
    blocks.push({ start: i, end: j, lang, indent: m[1], body: dedent(lines.slice(i + 1, j)), marker, markerLine: k });
    i = j;
  }
  return { lines, blocks };
}

export function parseMarker(marker) {
  let m = marker.match(/^<!--\s*snippet:\s*([^#\s]+)#([a-z0-9-]+)\s*-->$/);
  if (m) return { kind: 'snippet', file: m[1], name: m[2] };
  if (/^<!--\s*anti-pattern\b.*-->$/.test(marker)) return { kind: 'anti-pattern' };
  m = marker.match(/^<!--\s*external-snippet:\s*(\S+).*-->$/);
  if (m) return { kind: 'external', url: m[1] };
  return { kind: 'none' };
}

/**
 * Checks (and optionally rewrites) every cited snippet in a Markdown file.
 * Returns { errors: string[], changed: boolean, text }.
 */
export function checkMarkdown(mdFile, repoRoot, { fix = false, allowExternal = false } = {}) {
  const original = fs.readFileSync(mdFile, 'utf8');
  const { lines, blocks } = codeBlocks(original);
  const errors = [];
  const rel = path.relative(repoRoot, mdFile).replace(/\\/g, '/');
  // process bottom-up so line indexes stay valid when fixing
  for (const b of [...blocks].reverse()) {
    const mk = parseMarker(b.marker);
    if (mk.kind === 'snippet') {
      const src = path.join(repoRoot, mk.file);
      const expected = extractSnippet(src, mk.name);
      if (expected === null) {
        errors.push(`${rel}:${b.start + 1} snippet not found: ${mk.file}#${mk.name}`);
        continue;
      }
      if (expected !== b.body) {
        if (fix) {
          const body = expected.split('\n').map((l) => (l ? b.indent + l : l));
          lines.splice(b.start + 1, b.end - b.start - 1, ...body);
        } else {
          errors.push(`${rel}:${b.start + 1} code block differs from ${mk.file}#${mk.name} (run check-snippets --fix)`);
        }
      }
    } else if (mk.kind === 'external') {
      if (!allowExternal) errors.push(`${rel}:${b.start + 1} external-snippet is only allowed in the ABP plugin`);
    } else if (mk.kind === 'none' && CODE_LANGS.has(b.lang)) {
      errors.push(`${rel}:${b.start + 1} ${b.lang} block must cite a ReferenceApp snippet or be marked <!-- anti-pattern -->`);
    }
  }
  const text = lines.join('\n');
  const changed = fix && text !== norm(original);
  if (changed) fs.writeFileSync(mdFile, text);
  return { errors, changed, text };
}

export function walkMarkdown(dir, out = []) {
  if (!fs.existsSync(dir)) return out;
  for (const e of fs.readdirSync(dir, { withFileTypes: true })) {
    if (['node_modules', '.git', 'bin', 'obj'].includes(e.name)) continue;
    const p = path.join(dir, e.name);
    if (e.isDirectory()) walkMarkdown(p, out);
    else if (e.name.endsWith('.md')) out.push(p);
  }
  return out;
}
