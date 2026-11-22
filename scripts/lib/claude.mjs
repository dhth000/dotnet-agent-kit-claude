import { spawnSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';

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

