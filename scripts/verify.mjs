// Builds, lints and tests everything, in under two minutes. CI runs this same file.
// Usage and rules: docs/verification.md
import { execFileSync, spawn } from 'node:child_process';
import { existsSync, statSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const BUDGET_SECONDS = 120;
const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const frontend = join(root, 'src/frontend');
const windows = process.platform === 'win32';

const args = process.argv.slice(2);
// --shard=1/6 runs the first of six parts of the browser tests. CI uses it to run the parts on that many machines at once.
const shard = args.find((arg) => /^--shard=\d+\/\d+$/.test(arg));
const unknown = args.filter((arg) => !['backend', 'frontend', '--changed', shard].includes(arg));
if (unknown.length > 0) {
  console.error(`Unknown argument: ${unknown.join(' ')}\nUsage: node scripts/verify.mjs [backend] [frontend] [--changed] [--shard=N/M]`);
  process.exit(2);
}

// Reused MSBuild nodes are shared by every checkout on the machine, so a build in another worktree
// could end them in the middle of this one.
const env = { ...process.env, MSBUILDDISABLENODEREUSE: '1' };
const running = new Set();
const timings = [];

function stop(child) {
  if (windows) {
    spawn('taskkill', ['/pid', String(child.pid), '/t', '/f'], { stdio: 'ignore' });
  } else {
    try {
      process.kill(-child.pid, 'SIGKILL');
    } catch {
      // It has already ended.
    }
  }
}

/** Runs one command quietly. Its output is shown only if it fails. */
function step(name, command, cwd = root) {
  return new Promise((resolve, reject) => {
    const started = Date.now();
    const child = spawn(command, { cwd, env, shell: true, detached: !windows, stdio: ['ignore', 'pipe', 'pipe'] });
    running.add(child);
    let output = '';
    child.stdout.on('data', (data) => (output += data));
    child.stderr.on('data', (data) => (output += data));
    // Not 'close': the compiler server outlives the build and can hold the output pipes open.
    child.on('exit', (code) =>
      setTimeout(() => {
        running.delete(child);
        const seconds = ((Date.now() - started) / 1000).toFixed(1);
        timings.push(`${code === 0 ? 'ok  ' : 'FAIL'} ${name} ${seconds}s`);
        if (code === 0) {
          resolve();
        } else {
          reject(new Error(`${output.trim()}\n\n${name} failed: ${command}`));
        }
      }, 100),
    );
  });
}

function changedAreas() {
  const git = (...params) => execFileSync('git', params, { cwd: root, encoding: 'utf8' }).split('\n').filter(Boolean);
  const [base] = git('merge-base', 'origin/main', 'HEAD');
  const files = [...git('diff', '--name-only', base), ...git('ls-files', '--others', '--exclude-standard')];
  const touches = (...prefixes) => files.some((file) => prefixes.some((prefix) => file.startsWith(prefix)));
  const shared = touches('scripts/', '.github/workflows/');
  return {
    backend: shared || touches('src/backend/', 'tests/', 'profiles/', 'docs/schema/', 'Directory.', 'global.json', 'VERSION'),
    frontend: shared || touches('src/frontend/', 'docs/design-system/assets/'),
  };
}

/** Installs what a fresh clone lacks. It is quick when nothing is missing, and outside the budget. */
async function installFrontend() {
  const installed = join(frontend, 'node_modules/.package-lock.json');
  if (!existsSync(installed) || statSync(installed).mtimeMs < statSync(join(frontend, 'package-lock.json')).mtimeMs) {
    await step('npm ci', 'npm ci --no-audit --no-fund --prefer-offline', frontend);
  }
  if (!process.env.PLAYWRIGHT_CHROMIUM_PATH) {
    await step('browser', 'npx playwright install --only-shell chromium', frontend);
  }
}

async function verifyFrontend() {
  await Promise.all([step('frontend lint', 'npm run lint', frontend), step('frontend build', 'npm run build', frontend)]);
  await oneAtATime(() => step(shard ? `frontend e2e ${shard.slice(8)}` : 'frontend e2e', shard ? `npm run e2e:built -- ${shard}` : 'npm run e2e:built', frontend));
}

// Built once and then tested: faster than letting dotnet test build each test project, and it shows which part is slow.
// Builds run side by side, but the two test runs take turns. Each uses every core, and run together
// the browser tests timed out at random on a busy computer. Taking turns costs some seconds, not failures.
let testing = Promise.resolve();
function oneAtATime(run) {
  const turn = testing.then(run);
  testing = turn.catch(() => {});
  return turn;
}

async function verifyBackend() {
  // The scripts' own tests take a second, and run beside the build. They run nothing as an administrator.
  await Promise.all([
    step('scripts test', 'node --test scripts/test/installing.test.mjs scripts/test/versioning.test.mjs scripts/test/deploying.test.mjs'),
    step('backend build', 'dotnet build src/backend/Fonti.sln --nologo -p:FontiWithoutInterface=true'),
  ]);
  await oneAtATime(() => step('backend test', 'dotnet test src/backend/Fonti.sln --nologo --no-build'));
}

const named = { backend: args.includes('backend'), frontend: args.includes('frontend') };
let areas = named.backend || named.frontend ? named : { backend: true, frontend: true };
if (args.includes('--changed')) {
  const changed = changedAreas();
  areas = { backend: areas.backend && changed.backend, frontend: areas.frontend && changed.frontend };
}
if (!areas.backend && !areas.frontend) {
  console.log('Nothing to verify: no code changed.');
  process.exit(0);
}

let started = Date.now();
const finish = (problem) => {
  running.forEach(stop);
  if (problem) {
    console.error(problem.message);
  }
  console.log(`\n${timings.join('\n')}\n${problem ? 'FAILED' : 'PASSED'} in ${((Date.now() - started) / 1000).toFixed(1)}s (budget ${BUDGET_SECONDS}s)`);
  // Give taskkill a moment to start before leaving.
  setTimeout(() => process.exit(problem ? 1 : 0), problem ? 500 : 0);
};

try {
  if (areas.frontend) {
    await installFrontend();
  }
  started = Date.now();
  setTimeout(
    () => finish(new Error(`Verification went over its ${BUDGET_SECONDS}s budget. Make it faster; do not raise the budget.`)),
    BUDGET_SECONDS * 1000,
  );
  await Promise.all([areas.backend && verifyBackend(), areas.frontend && verifyFrontend()]);
  finish();
} catch (problem) {
  finish(problem);
}
