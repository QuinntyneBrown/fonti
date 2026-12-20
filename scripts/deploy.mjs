// Deploys main to the installed Fonti (L2-088). launchd runs it when the checkout's remote branches
// move and every few minutes: it fetches, and if origin/main is not the commit that is installed, it
// checks that commit out in a worktree of its own and upgrades the installed Fonti from there.
//
// Usage: node scripts/deploy.mjs --checkout <folder> [--force]
// What it did is in logs/deploy.log in the data folder. It never changes the checkout's own files.
import { spawnSync } from 'node:child_process';
import { existsSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { parseArgs } from 'node:util';
import { places, readRecord } from './installing.mjs';
import { alive } from './serving.mjs';

const { values } = parseArgs({ options: { checkout: { type: 'string' }, force: { type: 'boolean', default: false } } });
const where = places();
const source = join(where.root, 'source');
const lock = join(where.root, 'deploy.lock');
const say = (message) => console.log(`${new Date().toISOString()} ${message}`);
const fail = (message) => {
  say(`FAILED: ${message}`);
  process.exit(1);
};

function run(command, args, cwd) {
  const result = spawnSync(command, args, { cwd, encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
  return { ok: result.status === 0, out: (result.stdout ?? '').trim(), err: `${result.stderr ?? ''}${result.error?.message ?? ''}`.trim() };
}

const checkout = values.checkout;
if (!checkout || !existsSync(join(checkout, '.git'))) {
  fail(`--checkout must name a git checkout of Fonti, not ${checkout ?? 'nothing'}.`);
}

const record = readRecord(where);
if (!record) {
  fail('Fonti is not installed, so there is nothing to deploy to. Install it with: node scripts/install.mjs');
}

if (existsSync(lock)) {
  const pid = Number(readFileSync(lock, 'utf8'));
  if (Number.isInteger(pid) && alive(pid)) {
    process.exit(0);
  }
}
writeFileSync(lock, String(process.pid));
// process.exit skips finally blocks, but not this.
process.on('exit', () => rmSync(lock, { force: true }));

{
  const fetched = run('git', ['fetch', '--quiet', 'origin', 'main'], checkout);
  if (!fetched.ok) {
    fail(`git fetch: ${fetched.err}`);
  }

  const target = run('git', ['rev-parse', 'origin/main'], checkout).out;
  if (!target) {
    fail('The checkout has no origin/main.');
  }

  if (!values.force && record.revision === target) {
    process.exit(0);
  }

  say(`Deploying ${target.slice(0, 7)} (installed: ${record.revision?.slice(0, 7) ?? record.commit ?? 'unknown'})`);
  if (!existsSync(join(source, '.git'))) {
    rmSync(source, { recursive: true, force: true });
    run('git', ['worktree', 'prune'], checkout);
    const added = run('git', ['worktree', 'add', '--detach', '--force', source, target], checkout);
    if (!added.ok) {
      fail(`git worktree add: ${added.err}`);
    }
  } else {
    const moved = run('git', ['checkout', '--quiet', '--detach', '--force', target], source);
    if (!moved.ok) {
      fail(`git checkout: ${moved.err}`);
    }

    run('git', ['clean', '-fdq', '-e', 'node_modules'], source);
  }

  const installed = run('npm', ['ci', '--no-audit', '--no-fund', '--prefer-offline'], join(source, 'src', 'frontend'));
  if (!installed.ok) {
    fail(`npm ci: ${installed.err.split('\n').slice(-15).join('\n')}`);
  }

  // install.mjs keeps the name, port and data folder the first install chose, and asks nothing when none of them changed.
  const upgrade = spawnSync(process.execPath, [join(source, 'scripts', 'install.mjs')], {
    cwd: source, stdio: ['ignore', 'inherit', 'inherit'], env: { ...process.env, FONTI_DEPLOYING: '1' },
  });
  if (upgrade.status !== 0) {
    fail(`install.mjs ended with ${upgrade.status}. The Fonti that was running before is still installed unless it says otherwise above.`);
  }

  say(`Deployed ${target.slice(0, 7)}, version ${readFileSync(join(source, 'VERSION'), 'utf8').trim()}`);
}
