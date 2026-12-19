// Stops the Fonti that start.mjs started. It asks first, as Ctrl+C does, so that jobs stop and
// campaigns pause at a checkpoint; if Fonti has not gone in time, it ends it.
//
// It copes with: Fonti not running, a record left by a Fonti that has gone, a request to stop that
// does not arrive, and a Fonti that does not answer it.
import { alive, clearState, interrupt, isFonti, kill, listening, logFile, readState, sleep } from './serving.mjs';

const USAGE = `Usage: node scripts/stop.mjs [--force]

  --force   End Fonti at once, without waiting for jobs to stop and campaigns to pause.`;

// Fonti stops its jobs within 30 seconds of Ctrl+C (L2-051).
const STOP_SECONDS = 40;
const ASK_ATTEMPTS = 3;

const args = process.argv.slice(2);
if (args.some((arg) => arg !== '--force')) {
  const help = args.some((arg) => ['--help', '-h'].includes(arg));
  console.error(help ? USAGE : `Unknown argument: ${args.filter((arg) => arg !== '--force').join(' ')}\n${USAGE}`);
  process.exit(2);
}

/** True once the process has gone and nothing answers on the port. */
async function gone(state) {
  return !alive(state.pid) && !(await listening(state.port));
}

async function waitUntilGone(state, seconds) {
  const deadline = Date.now() + seconds * 1000;
  while (Date.now() < deadline) {
    if (await gone(state)) {
      return true;
    }

    await sleep(300);
  }

  return false;
}

const state = readState();
if (!state) {
  clearState();
  console.log('Fonti is not running: start.mjs has no record of one. A Fonti started with `fonti serve` stops with Ctrl+C in its terminal.');
  process.exit(0);
}

if (!alive(state.pid)) {
  clearState();
  console.log('Fonti is not running. It had already stopped.');
  process.exit(0);
}

// The process ID could by now belong to another program: only a Fonti that answers, or one still starting, is stopped.
if ((await listening(state.port)) && !(await isFonti(state.port))) {
  clearState();
  console.log(`Fonti is not running: port ${state.port} now belongs to another program, which was left alone.`);
  process.exit(0);
}

if (args.includes('--force')) {
  kill(state.pid);
} else {
  console.log('Stopping Fonti. Jobs stop and campaigns pause at their checkpoint…');
  let asked = false;
  for (let attempt = 1; attempt <= ASK_ATTEMPTS && !asked; attempt++) {
    asked = interrupt(state.pid);
    if (!asked && attempt < ASK_ATTEMPTS) {
      await sleep(1000 * attempt);
    }
  }

  if (asked && (await waitUntilGone(state, STOP_SECONDS))) {
    clearState();
    console.log('Stopped.');
    process.exit(0);
  }

  console.log(asked
    ? `Fonti did not stop within ${STOP_SECONDS} seconds, so it was ended. A campaign carries on from its last checkpoint at the next start.`
    : 'Fonti could not be asked to stop, so it was ended. A campaign carries on from its last checkpoint at the next start.');
  kill(state.pid);
}

if (await waitUntilGone(state, 10)) {
  clearState();
  console.log('Stopped.');
  process.exit(0);
}

console.error(`Fonti is still running as process ${state.pid} on port ${state.port} and could not be ended. End that process yourself. What it printed is in ${logFile}`);
process.exit(1);
