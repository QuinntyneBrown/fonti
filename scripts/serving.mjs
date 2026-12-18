// What start.mjs and stop.mjs share: where Fonti's data folder is, what is known about the
// Fonti that start.mjs left running, and how to ask a port and a process whether they are alive.
import { execFileSync, spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import net from 'node:net';
import { homedir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

export const root = join(dirname(fileURLToPath(import.meta.url)), '..');
export const windows = process.platform === 'win32';
export const DEFAULT_PORT = 4590;

/** The data folder, as `fonti` finds it: FONTI_HOME, or .fonti in the home folder. */
export const home = process.env.FONTI_HOME?.trim() || join(homedir(), '.fonti');
export const stateFile = join(home, 'serve.json');
export const logFile = join(home, 'logs', 'serve-console.log');

export const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

/** What start.mjs wrote about the Fonti it started, or null if there is nothing readable. */
export function readState() {
  try {
    const state = JSON.parse(readFileSync(stateFile, 'utf8'));
    return Number.isInteger(state.pid) && Number.isInteger(state.port) ? state : null;
  } catch {
    return null;
  }
}

export function writeState(state) {
  mkdirSync(home, { recursive: true });
  writeFileSync(stateFile, `${JSON.stringify(state, null, 2)}\n`);
}

export function clearState() {
  rmSync(stateFile, { force: true });
}

/** True while a process with this ID exists. */
export function alive(pid) {
  try {
    process.kill(pid, 0);
    return true;
  } catch (problem) {
    // EPERM: it exists, and belongs to someone else.
    return problem.code === 'EPERM';
  }
}

/** True if something accepts connections on this loopback port. */
export function listening(port) {
  return new Promise((resolve) => {
    const socket = net.connect({ host: '127.0.0.1', port });
    const answer = (open) => {
      socket.destroy();
      resolve(open);
    };
    socket.setTimeout(1000, () => answer(false));
    socket.once('connect', () => answer(true));
    socket.once('error', () => answer(false));
  });
}

/** True if what listens on this port answers as Fonti's API does. */
export async function isFonti(port) {
  try {
    const response = await fetch(`http://127.0.0.1:${port}/api/session`, { signal: AbortSignal.timeout(2000) });
    // Signed in or not, Fonti answers this address with JSON; another program gives a page, or 404.
    return (response.status === 200 || response.status === 401) && (response.headers.get('content-type') ?? '').includes('json');
  } catch {
    return false;
  }
}

/** Ends a process and everything it started, at once. */
export function kill(pid) {
  if (windows) {
    spawnSync('taskkill', ['/pid', String(pid), '/t', '/f'], { stdio: 'ignore' });
    return;
  }

  for (const target of [-pid, pid]) {
    try {
      process.kill(target, 'SIGKILL');
    } catch {
      // It has already ended, or it leads no group.
    }
  }
}

/** The last lines of what Fonti printed, for when it did not start or stop. */
export function logTail(lines = 15) {
  if (!existsSync(logFile)) {
    return '';
  }

  return readFileSync(logFile, 'utf8').trimEnd().split(/\r?\n/).slice(-lines).join('\n');
}

/** True if this command can be run. */
export function has(command) {
  try {
    execFileSync(windows ? 'where' : 'which', [command], { stdio: 'ignore' });
    return true;
  } catch {
    return false;
  }
}
