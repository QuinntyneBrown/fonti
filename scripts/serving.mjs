// What start.mjs, stop.mjs, install.mjs and uninstall.mjs share: where Fonti's data folder is, what
// is known about the Fonti that start.mjs left running, how to ask a port and a process whether they
// are alive, how to ask Fonti to stop, and how to build the interface.
import { execFileSync, spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, readFileSync, readdirSync, rmSync, statSync, writeFileSync } from 'node:fs';
import net from 'node:net';
import { homedir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

export const root = join(dirname(fileURLToPath(import.meta.url)), '..');
export const windows = process.platform === 'win32';
export const DEFAULT_PORT = 4590;

/** The data folder, as `fonti` finds it: FONTI_HOME, or .fonti in the home folder. */
export const home = resolve(process.env.FONTI_HOME?.trim() || join(homedir(), '.fonti'));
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

/** True if what listens on this port, or at this address, answers as Fonti's API does. */
export async function isFonti(port, address = `127.0.0.1:${port}`) {
  try {
    const response = await fetch(`http://${address}/api/session`, { signal: AbortSignal.timeout(2000) });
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

/** Sends Ctrl+C to Fonti, so that jobs stop and campaigns pause at a checkpoint. Returns false if it could not be sent. */
export function interrupt(pid) {
  if (!windows) {
    try {
      // The group: Fonti leads its own, so a job's helper processes hear it too.
      process.kill(-pid, 'SIGINT');
      return true;
    } catch {
      try {
        process.kill(pid, 'SIGINT');
        return true;
      } catch {
        return false;
      }
    }
  }

  // Windows sends Ctrl+C to a console, not to a process: join Fonti's hidden console, and send it there.
  const sent = spawnSync('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command', `
    $api = Add-Type -Name Console -Namespace FontiStop -PassThru -MemberDefinition @'
      [DllImport("kernel32.dll")] public static extern bool FreeConsole();
      [DllImport("kernel32.dll")] public static extern bool AttachConsole(uint id);
      [DllImport("kernel32.dll")] public static extern bool SetConsoleCtrlHandler(IntPtr handler, bool add);
      [DllImport("kernel32.dll")] public static extern bool GenerateConsoleCtrlEvent(uint signal, uint group);
'@
    [void]$api::FreeConsole()
    if (-not $api::AttachConsole([uint32]$env:FONTI_STOP_PID)) { exit 3 }
    [void]$api::SetConsoleCtrlHandler([IntPtr]::Zero, $true)
    if (-not $api::GenerateConsoleCtrlEvent(0, 0)) { exit 4 }
    Start-Sleep -Milliseconds 500
    exit 0`], { stdio: 'ignore', env: { ...process.env, FONTI_STOP_PID: String(pid) } });
  return sent.status === 0;
}

/**
 * Runs a command, showing its output only if it fails. Tries again after a pause, because a locked
 * file or a dropped download often passes the second time. Throws when the last try fails.
 */
export async function run(name, program, programArgs, cwd, attempts) {
  for (let attempt = 1; ; attempt++) {
    const started = Date.now();
    // Reused MSBuild nodes are shared by every checkout, so a build elsewhere could end them during this one.
    // npm is a script on Windows, which only a shell can run; a shell takes the command as one line.
    const result = spawnSync(windows ? `${program} ${programArgs.join(' ')}` : program, windows ? [] : programArgs, {
      cwd, shell: windows, encoding: 'utf8', env: { ...process.env, MSBUILDDISABLENODEREUSE: '1' }, maxBuffer: 64 * 1024 * 1024,
    });
    const seconds = ((Date.now() - started) / 1000).toFixed(1);
    if (result.status === 0) {
      console.log(`ok   ${name} ${seconds}s`);
      return;
    }

    const said = `${result.stdout ?? ''}${result.stderr ?? ''}${result.error?.message ?? ''}`.trim();
    if (attempt === attempts) {
      throw new Error(`${said.split(/\r?\n/).slice(-40).join('\n')}\n\nFAIL ${name}, after ${attempts} ${attempts === 1 ? 'try' : 'tries'}: ${program} ${programArgs.join(' ')}`);
    }

    console.log(`FAIL ${name} ${seconds}s. Trying again (${attempt + 1} of ${attempts})…`);
    await sleep(2000 * attempt);
  }
}

/** The time of the newest file under a folder. */
function newest(folder) {
  let latest = 0;
  for (const entry of readdirSync(folder, { withFileTypes: true })) {
    const path = join(folder, entry.name);
    latest = Math.max(latest, entry.isDirectory() ? newest(path) : statSync(path).mtimeMs);
  }

  return latest;
}

export const frontend = join(root, 'src/frontend');
export const dist = join(frontend, 'dist/fonti/browser/index.html');

/** Checks for the tools a build needs, installs the npm packages a fresh clone lacks, and builds the interface if its sources are newer. */
export async function buildInterface(attempts) {
  for (const [tool, why] of [['dotnet', 'the .NET 10 SDK'], ['node', 'Node.js'], ['npm', 'npm, which comes with Node.js']]) {
    if (!has(tool)) {
      throw new Error(`Fonti needs ${why}: "${tool}" was not found. Install it and run this again.`);
    }
  }

  if (!existsSync(join(frontend, 'node_modules'))) {
    await run('install npm packages', 'npm', ['ci', '--no-audit', '--no-fund'], frontend, attempts);
  }

  const sources = Math.max(newest(join(frontend, 'projects')), statSync(join(frontend, 'package-lock.json')).mtimeMs);
  if (!existsSync(dist) || statSync(dist).mtimeMs < sources) {
    await run('build the interface', 'npm', ['run', 'build'], frontend, 2);
  } else {
    console.log('ok   the interface is up to date');
  }
}
