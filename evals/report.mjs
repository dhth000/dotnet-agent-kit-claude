#!/usr/bin/env node
// Aggregates evals/results/<date>/<skill>/<task>/<arm>-<n>.json into docs/eval-results.md.
// Usage: node evals/report.mjs --date 2026-11-23
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const arg = (k, d) => (process.argv.includes(k) ? process.argv[process.argv.indexOf(k) + 1] : d);
const date = arg('--date', new Date().toISOString().slice(0, 10));
const dir = path.join(root, 'evals', 'results', date);
const allSkills = fs.readdirSync(path.join(root, 'evals', 'tasks'));
const GRADERS = ['build', 'tests', 'rules', 'review-recall'];

const data = {};
let model = '', cc = '';
for (const skill of allSkills) {
  const sdir = path.join(dir, skill);
  if (!fs.existsSync(sdir)) continue;
  for (const task of fs.readdirSync(sdir)) {
    for (const f of fs.readdirSync(path.join(sdir, task)).filter((x) => x.endsWith('.json'))) {
      const r = JSON.parse(fs.readFileSync(path.join(sdir, task, f), 'utf8'));
      if (r.error) continue;
      model = r.model ?? model;
      const t = (((data[skill] ??= {})[task] ??= {})[r.arm] ??= []);
      t.push(r);
    }
  }
}
const sumFiles = fs.existsSync(dir) ? fs.readdirSync(dir).filter((f) => f.startsWith('summary-')) : [];
for (const f of sumFiles) { try { cc = JSON.parse(fs.readFileSync(path.join(dir, f), 'utf8')).claudeCode || cc; } catch { /* ignore */ } }

const pct = (a, b) => (b ? `${Math.round((100 * a) / b)}%` : '–');
const rate = (runs, g) => { const xs = runs.filter((r) => typeof r.grades[g] === 'boolean'); return xs.length ? [xs.filter((r) => r.grades[g]).length, xs.length] : null; };

let md = `# Eval results\n\nNgày chạy: ${date}. Model: \`${model || 'n/a'}\`. Claude Code: ${cc || 'n/a'}. Mỗi tác vụ chạy ở hai nhánh — **baseline** (không plugin, không rules) và **with-kit** (plugin \`dotnet-agent-kit\` + rules cài bằng installer) — headless (\`claude -p\`), grader tất định: build (warnings-as-errors), tests (unit + architecture), rules (regex trên diff/file), review-recall (tỉ lệ lỗi cài sẵn được tìm ra).\n\n> Kết quả chỉ chứng minh **mức cải thiện so với baseline trên bộ tác vụ này**, không chứng minh kit là tối ưu. Cỡ mẫu nhỏ (3 lần/nhánh) và model có dao động; chênh lệch 1/3 lần chạy không có ý nghĩa thống kê.\n\n`;
md += `## Tổng hợp theo skill\n\n| Skill | Tác vụ | Grader | Baseline | With-kit | Khác biệt | Chi phí TB/run (baseline → kit) | Trạng thái |\n|---|---|---|---|---|---|---|---|\n`;
const verdicts = {};
for (const skill of allSkills) {
  const tasks = data[skill];
  if (!tasks) { md += `| ${skill} | – | – | – | – | – | – | **NOT RUN** |\n`; verdicts[skill] = 'NOT RUN'; continue; }
  let worse = false, better = false; const rows = [];
  for (const g of GRADERS) {
    let bA = 0, bN = 0, kA = 0, kN = 0;
    for (const arms of Object.values(tasks)) {
      const b = arms.baseline ? rate(arms.baseline, g) : null, k = arms['with-kit'] ? rate(arms['with-kit'], g) : null;
      if (b) { bA += b[0]; bN += b[1]; } if (k) { kA += k[0]; kN += k[1]; }
    }
    if (!bN && !kN) continue;
    const d = (kN ? kA / kN : 0) - (bN ? bA / bN : 0);
    if (d < -1e-9) worse = true; if (d > 1e-9) better = true;
    rows.push([g, `${bA}/${bN} (${pct(bA, bN)})`, `${kA}/${kN} (${pct(kA, kN)})`, `${d >= 0 ? '+' : ''}${Math.round(d * 100)} pp`]);
  }
  const cost = (arm) => { const xs = Object.values(tasks).flatMap((a) => a[arm] ?? []).map((r) => r.cost ?? 0); return xs.length ? (xs.reduce((a, b) => a + b, 0) / xs.length).toFixed(2) : '–'; };
  const verdict = worse ? 'kém baseline ở ≥1 grader → xem decision-log' : better ? 'đạt (không kém, tốt hơn ≥1 grader)' : 'không kém nhưng chưa tốt hơn → experimental';
  verdicts[skill] = verdict;
  rows.forEach((r, i) => { md += `| ${i ? '' : skill} | ${i ? '' : Object.keys(tasks).length} | ${r[0]} | ${r[1]} | ${r[2]} | ${r[3]} | ${i ? '' : `$${cost('baseline')} → $${cost('with-kit')}`} | ${i ? '' : verdict} |\n`; });
}
md += `\n## Chi tiết theo tác vụ\n\n| Tác vụ | Nhánh | build | tests | rules | review recall (TB) | lỗi rules thường gặp |\n|---|---|---|---|---|---|---|\n`;
for (const [skill, tasks] of Object.entries(data)) for (const [task, arms] of Object.entries(tasks)) for (const arm of ['baseline', 'with-kit']) {
  const runs = arms[arm]; if (!runs) continue;
  const f = (g) => { const r = rate(runs, g); return r ? `${r[0]}/${r[1]}` : '–'; };
  const rec = runs.filter((r) => r.grades.review_recall !== undefined);
  const recall = rec.length ? (rec.reduce((a, r) => a + r.grades.review_recall, 0) / rec.length).toFixed(2) : '–';
  const fails = {}; for (const r of runs) for (const x of r.grades.rules_failures ?? []) { const k = x.split(':')[0]; fails[k] = (fails[k] ?? 0) + 1; }
  md += `| ${skill}/${task} | ${arm} | ${f('build')} | ${f('tests')} | ${f('rules')} | ${recall} | ${Object.entries(fails).map(([k, v]) => `${k}×${v}`).join(', ') || '–'} |\n`;
}
md += `\n## Hạn chế\n- 3 lần/nhánh; dao động model lớn hơn nhiều khác biệt nhỏ.\n- Grader rules là regex: có thể bỏ sót cách giải đúng nhưng viết khác, hoặc chấp nhận cách giải sai nhưng khớp mẫu.\n- Integration tests (Docker) không chạy trong grader để giữ thời gian; chỉ build + unit + architecture tests.\n- Nhánh with-kit tốn thêm token (skills/rules/hooks) — chi phí ghi ở bảng trên.\n- masstransit được chạy bù riêng (cùng ngày, cùng model) sau khi lượt chạy đầu dừng vì hết usage; các lần chạy dở đã bị xoá trước khi chạy bù.\n\n## Chạy lại\n\`\`\`bash\nnode evals/run-ab.mjs --skills <skill,...> --runs 3 --parallel 2 --date <YYYY-MM-DD>\nnode evals/report.mjs --date <YYYY-MM-DD>\n\`\`\`\n`;
fs.writeFileSync(path.join(root, 'docs', 'eval-results.md'), md);
console.log(JSON.stringify(verdicts, null, 1));
