// Builds Fonti if it needs building, starts `fonti serve` in the background and prints the sign-in link.
// Stop it with: node scripts/stop.mjs
//
// It copes with: Fonti already running, a record left by a Fonti that has gone, npm packages not
// installed, a build that fails once, a port another program holds, and a start that fails once.
import { spawn, spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, openSync, readdirSync, statSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import {
  DEFAULT_PORT, alive, clearState, has, home, isFonti, kill, listening, logFile, logTail, readState, root, sleep, windows, writeState,
} from './serving.mjs';

const USAGE = `Usage: node scripts/start.mjs [--port <n>] [--no-open] [--no-build] [--restart]

  --port <n>   Listen on this port. Without it: ${DEFAULT_PORT}, or the next free port after it.
  --no-open    Print the sign-in link without opening the browser.
  --no-build   Start what is already built.
  --restart    Stop the Fonti that is running, then start, for a new sign-in link.`;

const BUILD_ATTEMPTS = 3;
const START_ATTEMPTS = 3;
const START_SECONDS = 60;
const PORTS_TO_TRY = 20;

const frontend = join(root, 'src/frontend');
const dist = join(frontend, 'dist/fonti/browser/index.html');
const output = join(root, 'src/backend/Fonti.Cli/bin/Release/net10.0');
const command = join(output, windows ? 'fonti.exe' : 'fonti');

const args = process.argv.slice(2);
const flags = new Set();
let port = null;
for (let i = 0; i < args.length; i++) {
  if (args[i] === '--port' || args[i].startsWith('--port=')) {
    const value = args[i].includes('=') ? args[i].split('=')[1] : args[++i];
    port = Number(value);
    if (!Number.isInteger(port) || port < 1 || port > 65535) {
      fail(`The port must be from 1 to 65535.\n${USAGE}`, 2);
    }
  } else if (['--no-open', '--no-build', '--restart'].includes(args[i])) {
    flags.add(args[i]);
  } else {
    fail(`${['--help', '-h'].includes(args[i]) ? '' : `Unknown argument: ${args[i]}\n`}${USAGE}`, 2);
  }
}

function fail(message, code = 1) {
  console.error(message);
  process.exit(code);
}

/** Runs a command, showing its output only if it fails. Tries again after a pause, because a locked file or a dropped download often passes the second time. */
async function run(name, program, programArgs, cwd, attempts) {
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
      fail(`${said.split(/\r?\n/).slice(-40).join('\n')}\n\nFAIL ${name}, after ${attempts} ${attempts === 1 ? 'try' : 'tries'}: ${program} ${programArgs.join(' ')}`);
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

async function build() {
  for (const [tool, why] of [['dotnet', 'the .NET 10 SDK'], ['node', 'Node.js'], ['npm', 'npm, which comes with Node.js']]) {
    if (!has(tool)) {
      fail(`Fonti needs ${why}: "${tool}" was not found. Install it and run this again.`);
    }
  }

  if (!existsSync(join(frontend, 'node_modules'))) {
    await run('install npm packages', 'npm', ['ci', '--no-audit', '--no-fund'], frontend, BUILD_ATTEMPTS);
  }

  const sources = Math.max(newest(join(frontend, 'projects')), statSync(join(frontend, 'package-lock.json')).mtimeMs);
  if (!existsSync(dist) || statSync(dist).mtimeMs < sources) {
    await run('build the interface', 'npm', ['run', 'build'], frontend, 2);
  } else {
    console.log('ok   the interface is up to date');
  }

  // Release, so that a Debug build or test run in this checkout never meets files a running Fonti holds.
  await run('build fonti', 'dotnet', ['build', 'src/backend/Fonti.Cli', '-c', 'Release', '--nologo', '-v', 'q'], root, BUILD_ATTEMPTS);
}

/** The port to use: the one asked for, or the default, or the next free one after it. */
async function freePort() {
  if (port !== null) {
    if (await listening(port)) {
      fail(`Port ${port} is in use by another program. Choose another with --port, or leave --port out and Fonti finds a free one.`);
    }

    return port;
  }

  for (let candidate = DEFAULT_PORT; candidate < DEFAULT_PORT + PORTS_TO_TRY; candidate++) {
    if (!(await listening(candidate))) {
      if (candidate !== DEFAULT_PORT) {
        console.log(`Port ${DEFAULT_PORT} is in use by another program, so Fonti uses ${candidate}.`);
      }

      return candidate;
    }
  }

  return fail(`Ports ${DEFAULT_PORT} to ${DEFAULT_PORT + PORTS_TO_TRY - 1} are all in use. Choose one with --port.`);
}

/** Starts `fonti serve` so that it outlives this script, and returns the ID of the process to stop later. */
function launch(onPort) {
  mkdirSync(dirname(logFile), { recursive: true });
  writeFileSync(logFile, '');
  const serveArgs = ['serve', '--port', String(onPort), ...(flags.has('--no-open') ? ['--no-open'] : [])];

  if (!windows) {
    const log = openSync(logFile, 'a');
    const child = spawn(command, serveArgs, { cwd: root, detached: true, stdio: ['ignore', log, log] });
    child.unref();
    return child.pid;
  }

  // On Windows only a process with a console can be sent Ctrl+C, which is how Fonti stops its jobs
  // in order. So Fonti gets a hidden console of its own, and stop.mjs sends Ctrl+C to that.
  // The paths travel in the environment, where no quoting can break them.
  // A process started from a script or an editor can inherit "ignore Ctrl+C", and would pass it on: switch it back first.
  const started = spawnSync('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command',
    "$api = Add-Type -Name Console -Namespace FontiStart -PassThru -MemberDefinition '[DllImport(\"kernel32.dll\")] public static extern bool SetConsoleCtrlHandler(IntPtr handler, bool add);';"
    + ' [void]$api::SetConsoleCtrlHandler([IntPtr]::Zero, $false);'
    + " (Start-Process -FilePath $env:ComSpec -ArgumentList '/d /s /c \"\"%FONTI_START_COMMAND%\" %FONTI_START_ARGS% > \"%FONTI_START_LOG%\" 2>&1\"'"
    + ' -WorkingDirectory $env:FONTI_START_FOLDER -WindowStyle Hidden -PassThru).Id'], {
    encoding: 'utf8',
    env: { ...process.env, FONTI_START_COMMAND: command, FONTI_START_ARGS: serveArgs.join(' '), FONTI_START_LOG: logFile, FONTI_START_FOLDER: root },
  });
  const pid = Number(started.stdout?.trim());
  if (started.status !== 0 || !Number.isInteger(pid) || pid <= 0) {
    throw new Error(`Windows did not start Fonti: ${`${started.stderr ?? ''}${started.error?.message ?? ''}`.trim() || 'no reason given'}`);
  }

  return pid;
}

/** Waits until Fonti answers and has printed its sign-in link. Returns the link, or null if Fonti ended or took too long. */
async function ready(pid, onPort) {
  const deadline = Date.now() + START_SECONDS * 1000;
  while (Date.now() < deadline) {
    const link = /Open this link to sign in: (\S+)/.exec(logTail(50))?.[1];
    if (link && (await isFonti(onPort))) {
      return link;
    }

    if (!alive(pid)) {
      return null;
    }

    await sleep(300);
  }

  return null;
}

async function alreadyRunning() {
  const state = readState();
  if (state && alive(state.pid) && (await isFonti(state.port))) {
    if (!flags.has('--restart')) {
      console.log(`Fonti is already running at http://127.0.0.1:${state.port}\nIts sign-in link works once. For a new one: node scripts/start.mjs --restart`);
      process.exit(0);
    }

    const stopped = spawnSync(process.execPath, [join(root, 'scripts/stop.mjs')], { stdio: 'inherit' });
    if (stopped.status !== 0) {
      fail('Fonti did not stop, so it was not started again.');
    }
  } else if (state) {
    // A record of a Fonti that has gone: the computer restarted, or it was ended some other way.
    if (alive(state.pid) && !(await listening(state.port))) {
      kill(state.pid);
    }

    clearState();
  }

  for (const candidate of new Set([port ?? DEFAULT_PORT, DEFAULT_PORT])) {
    if (await isFonti(candidate)) {
      fail(`A Fonti that this script did not start is running at http://127.0.0.1:${candidate}\nStop it with Ctrl+C in its terminal, then run this again${port === null ? ', or choose another port with --port' : ''}.`);
    }
  }
}

await alreadyRunning();
if (!flags.has('--no-build')) {
  await build();
}

if (!existsSync(command)) {
  fail(`Fonti is not built: ${command} is missing. Run this again without --no-build.`);
}

if (!existsSync(dist)) {
  console.log('The web interface is not built, so only the API will answer.');
}

for (let attempt = 1; attempt <= START_ATTEMPTS; attempt++) {
  const onPort = await freePort();
  let pid;
  try {
    pid = launch(onPort);
  } catch (problem) {
    fail(problem.message);
  }

  // Written before Fonti is ready, so that stop.mjs can end a start that was interrupted.
  writeState({ pid, port: onPort, started: new Date().toISOString() });
  const link = await ready(pid, onPort);
  if (link) {
    console.log(`\nFonti is running at http://127.0.0.1:${onPort}\nOpen this link to sign in: ${link}\nIt works once. Stop Fonti with: node scripts/stop.mjs\nData folder: ${home}`);
    process.exit(0);
  }

  kill(pid);
  clearState();
  const said = logTail();
  if (attempt === START_ATTEMPTS) {
    fail(`${said}\n\nFonti did not start, after ${START_ATTEMPTS} tries. What it printed is in ${logFile}`);
  }

  // Most often another program took the port in the moment between the check and the start.
  console.log(`Fonti did not start${said ? `: ${said.split(/\r?\n/).at(-1)}` : ''}. Trying again (${attempt + 1} of ${START_ATTEMPTS})…`);
  await sleep(1500 * attempt);
}
