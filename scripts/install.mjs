// Installs Fonti on this computer as a web application that is always running (L2-083): a build of
// its own outside this checkout, a name in the hosts file that opens it, and an entry that starts
// it when you sign in. Run it again to upgrade. Remove it with: node scripts/uninstall.mjs
//
// It copes with: Fonti already installed, an install that was interrupted, a port or a name another
// program has, permission that is refused, and a start that fails. It never touches the data folder.
import { spawn, spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { lookup } from 'node:dns/promises';
import { copyFileSync, existsSync, mkdirSync, readFileSync, renameSync, rmSync, writeFileSync } from 'node:fs';
import { homedir } from 'node:os';
import { dirname, join } from 'node:path';
import {
  DEFAULT_NAME, DEFAULT_SERVICE, HTTPS_PORT, HTTP_PORT, InstallError, OWN_V4, OWN_V6, answersInstalled, inUse, withHostsBlock, agentFile, answersSecurely, asAdministrator, distrust, fingerprint, forwardFiles,
  forwardRules, hostsConflict, hostsName, performAll, places, plan, readRecord, startInstalled, stopInstalled, taskXml, trust, trusted, validName,
  windowsUser, writeRecord,
} from './installing.mjs';
import { DEPLOY_SCRIPTS, cliFile, cliScript, deployLabel, deployPlist, isOurCli, workerLabel, workerPlist } from './deploying.mjs';
import { DEFAULT_PORT, alive, buildInterface, dist, isFonti, readState, root, run, sleep, windows } from './serving.mjs';

const USAGE = `Usage: node scripts/install.mjs [--name <name>] [--port <n>] [--deploy | --no-deploy]
       node scripts/install.mjs --status | --open

  --name <name>  The name that opens Fonti on this computer. Without it: ${DEFAULT_NAME}
  --port <n>     The port in the address. Without it the address has no port and is https,
                 with a certificate Fonti makes and this computer is told to trust.
                 With a port it is http, as in http://${DEFAULT_NAME}:8080
  --no-deploy    On macOS, stop deploying each change that reaches main. --deploy starts it again.
                 It is on for a new install, and an upgrade keeps what was chosen.
  --status       Say whether Fonti is installed, running and reached by its name.
  --open         Open Fonti in the browser with a new sign-in link.

Installs or upgrades Fonti, points the name at this computer in the hosts file, and starts Fonti
now and each time you sign in. On macOS it also puts the fonti command in ~/.local/bin, and
upgrades Fonti each time a change reaches main on GitHub: a push to main, or a merged pull request.
Changing the hosts file needs an administrator: you are asked once.
So that the browser opens https://${DEFAULT_NAME} without a warning, your account is told to trust
Fonti's certificate for that one name: Windows or macOS asks you once.
The data folder is never changed. Remove Fonti with: node scripts/uninstall.mjs`;

const BUILD_ATTEMPTS = 3;
const START_SECONDS = 60;
const PORTS_TO_TRY = 20;

const where = places();
const service = process.env.FONTI_SERVICE?.trim() || DEFAULT_SERVICE;

function fail(message, code = 1) {
  console.error(message);
  process.exit(code);
}

function options(args) {
  const chosen = { name: null, port: null, deploy: null, mode: 'install' };
  for (let i = 0; i < args.length; i++) {
    const [flag, inline] = args[i].split('=', 2);
    const value = () => inline ?? args[++i];
    if (flag === '--name') {
      chosen.name = value();
      if (!validName(chosen.name)) {
        fail(`The name must be a host name with a dot, such as ${DEFAULT_NAME}.\n${USAGE}`, 2);
      }
    } else if (flag === '--port') {
      chosen.port = Number(value());
      if (!Number.isInteger(chosen.port) || chosen.port < 1 || chosen.port > 65535) {
        fail(`The port must be from 1 to 65535.\n${USAGE}`, 2);
      }
    } else if (args[i] === '--no-deploy' || args[i] === '--deploy') {
      chosen.deploy = args[i] === '--deploy';
    } else if (['--status', '--open'].includes(args[i]) && chosen.mode === 'install') {
      chosen.mode = args[i].slice(2);
    } else {
      fail(`${['--help', '-h'].includes(args[i]) ? '' : `Unknown argument: ${args[i]}\n`}${USAGE}`, 2);
    }
  }

  return chosen;
}

const cli = cliFile(homedir());

/** True if a new terminal finds the installed fonti command. */
function onPath() {
  const shell = process.env.SHELL || '/bin/zsh';
  const found = spawnSync(shell, ['-lic', 'command -v fonti'], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'], timeout: 10000 });
  return found.status === 0 && found.stdout.trim().split('\n').pop() === cli;
}

/** Puts the fonti command where a terminal finds it, unless something that is not ours is there. Returns what to tell the owner, or null. */
function installCli(planned) {
  const had = text(cli);
  if (had && !isOurCli(had)) {
    return `${cli} is not one install.mjs wrote, so it was left as it is, and the fonti command is not installed.`;
  }

  mkdirSync(dirname(cli), { recursive: true });
  writeFileSync(cli, cliScript(planned.command, planned.home), { mode: 0o755 });
  return onPath() ? null : `The fonti command is in ${cli}, but a new terminal does not find it. Add this line to ~/.zprofile: export PATH="$HOME/.local/bin:$PATH"`;
}

/** The checkout whose origin/main is deployed: the main checkout, also when this runs from one of its worktrees. */
function mainCheckout() {
  const common = spawnSync('git', ['rev-parse', '--path-format=absolute', '--git-common-dir'], { cwd: root, encoding: 'utf8' });
  return common.status === 0 && common.stdout.trim() ? dirname(common.stdout.trim()) : null;
}

/**
 * Has launchd deploy each change that reaches main (L2-088), from scripts copied beside the build.
 * A deploy runs this script, and reloading the agent would end that deploy, so then the reload waits until it has finished.
 */
function installDeploy(record, planned) {
  const scripts = join(where.root, 'scripts');
  mkdirSync(scripts, { recursive: true });
  for (const file of DEPLOY_SCRIPTS) {
    copyFileSync(join(root, 'scripts', file), join(scripts, file));
  }

  const label = deployLabel(record.service);
  const file = join(where.agents, `${label}.plist`);
  const wanted = deployPlist({
    service: record.service, shell: planned.shell, node: process.execPath, script: join(scripts, 'deploy.mjs'),
    checkout: record.deployFrom, log: join(record.home, 'logs', 'deploy.log'),
  });
  const domain = `gui/${process.getuid()}`;
  const loaded = spawnSync('launchctl', ['print', `${domain}/${label}`], { stdio: 'ignore' }).status === 0;
  if (text(file) === wanted && loaded) {
    return;
  }

  mkdirSync(where.agents, { recursive: true });
  writeFileSync(file, wanted);
  const reload = `launchctl bootout ${domain}/${label} 2>/dev/null; launchctl bootstrap ${domain} '${file.replace(/'/g, `'\\''`)}'`;
  if (process.env.FONTI_DEPLOYING) {
    spawn('/bin/sh', ['-c', `sleep 20; ${reload}`], { detached: true, stdio: 'ignore' }).unref();
  } else {
    spawnSync('/bin/sh', ['-c', reload], { stdio: 'ignore' });
  }
}

/**
 * Starts fonti agent in this login session, which answers Fonti's agent jobs with the installed Claude
 * Code (L2-095). It is started again each time, so that it runs the build just installed.
 */
function installWorker(record, planned) {
  const label = workerLabel(record.service);
  const file = join(where.agents, `${label}.plist`);
  const wanted = workerPlist({
    service: record.service, shell: planned.shell, command: planned.command, home: record.home,
    server: record.address, log: join(record.home, 'logs', 'agent.log'),
  });
  const domain = `gui/${process.getuid()}`;
  const loaded = () => spawnSync('launchctl', ['print', `${domain}/${label}`], { stdio: 'ignore' }).status === 0;
  let started;
  if (text(file) === wanted && loaded()) {
    started = spawnSync('launchctl', ['kickstart', '-k', `${domain}/${label}`], { stdio: 'ignore' }).status === 0;
  } else {
    mkdirSync(where.agents, { recursive: true });
    writeFileSync(file, wanted);
    // launchctl bootout returns before launchd has let the agent go, and bootstrap fails until it has.
    spawnSync('launchctl', ['bootout', `${domain}/${label}`], { stdio: 'ignore' });
    for (let i = 0; i < 50 && loaded(); i++) {
      spawnSync('sleep', ['0.2']);
    }

    started = false;
    for (let i = 0; i < 5 && !started; i++) {
      started = spawnSync('launchctl', ['bootstrap', domain, file], { stdio: 'ignore' }).status === 0 || loaded();
      if (!started) {
        spawnSync('sleep', ['1']);
      }
    }
  }

  if (!started) {
    return `fonti agent did not start. Start it with: launchctl bootstrap ${domain} '${file}'`;
  }

  return claudeFound() ? null : 'Claude Code was not found, so agent jobs fail until it is installed. Install it, sign in once with claude, and fonti agent finds it.';
}

/** True if Claude Code is where fonti agent looks for it (L2-092). */
function claudeFound() {
  const places = [process.env.FONTI_CLAUDE_BIN, join(homedir(), '.local', 'bin', 'claude'), '/opt/homebrew/bin/claude', '/usr/local/bin/claude',
    ...(process.env.PATH ?? '').split(':').filter(Boolean).map((folder) => join(folder, 'claude'))];
  return places.some((place) => place && existsSync(place));
}

function removeDeploy(service) {
  const label = deployLabel(service);
  spawnSync('launchctl', ['bootout', `gui/${process.getuid()}/${label}`], { stdio: 'ignore' });
  rmSync(join(where.agents, `${label}.plist`), { force: true });
}

const text = (file) => (existsSync(file) ? readFileSync(file, 'utf8') : '');
const hash = (value) => createHash('sha256').update(value).digest('hex');
const taskExists = () => spawnSync('schtasks', ['/query', '/tn', service], { stdio: 'ignore', windowsHide: true }).status === 0;

/** True if the name leads to this computer and nowhere else. */
async function pointsHere(name) {
  try {
    const found = await lookup(name, { all: true });
    return found.length > 0 && found.every(({ address }) => address === '::1' || address === OWN_V6 || address.startsWith('127.'));
  } catch {
    return false;
  }
}

async function status() {
  const record = readRecord(where);
  if (!record) {
    console.log('Fonti is not installed. Install it with: node scripts/install.mjs');
    return 1;
  }

  const address = record.address.replace('http://', '');
  const certificate = where.certificate(record.name);
  const checks = [
    ['Installed', existsSync(where.command), where.app],
    ['Starts when you sign in', windows ? taskExists() : existsSync(agentFile(where, record.service)), windows ? `the task "${record.service}"` : agentFile(where, record.service)],
    ['Running', await answersInstalled(record, where), `port ${record.listenPort}`],
    ['In the hosts file', hostsName(text(where.hosts)) === record.name, where.hosts],
    [`${record.name} leads to this computer`, await pointsHere(record.name), 'as this computer looks the name up'],
    ...(record.secure
      ? [
        ['This account trusts its certificate', trusted(where, record.name), certificate],
        [`Answers at ${record.address}`, await answersSecurely(record.name, certificate), 'through the name, with that certificate'],
      ]
      : [[`Answers at ${record.address}`, await isFonti(record.listenPort, address), 'through the name']]),
    ...(windows ? [] : [
      ['The fonti command is on the PATH', onPath(), cli]
    ]),
    ...(windows ? [] : [
      ['fonti agent runs, to answer agent jobs with Claude Code', existsSync(join(where.agents, `${workerLabel(record.service)}.plist`))
        && spawnSync('launchctl', ['print', `gui/${process.getuid()}/${workerLabel(record.service)}`], { stdio: 'ignore' }).status === 0,
      `log ${join(record.home, 'logs', 'agent.log')}`],
    ]),
    ...(windows || !record.deployFrom ? [] : [
      ['Deploys each change to main', existsSync(join(where.agents, `${deployLabel(record.service)}.plist`)), `from ${record.deployFrom}, log ${join(record.home, 'logs', 'deploy.log')}`],
    ]),
  ];
  for (const [what, ok, detail] of checks) {
    console.log(`${ok ? 'yes ' : 'NO  '} ${what} (${detail})`);
  }

  console.log(`Data folder: ${record.home}`);
  console.log(`Version: ${record.version ?? 'unknown'} (${record.revision?.slice(0, 7) ?? record.commit ?? 'unknown commit'})`);
  const deployed = text(join(record.home, 'logs', 'deploy.log')).trimEnd().split('\n').filter((line) => / (Deployed|FAILED)/.test(line)).pop();
  if (record.deployFrom && deployed) {
    console.log(`Last deploy: ${deployed}`);
  }
  return checks.every(([, ok]) => ok) ? 0 : 1;
}

function openBrowser(link) {
  const [program, args] = windows ? ['rundll32.exe', ['url.dll,FileProtocolHandler', link]] : ['open', [link]];
  spawn(program, args, { detached: true, stdio: 'ignore' }).on('error', () => {}).unref();
}

async function open() {
  const record = readRecord(where);
  if (!record) {
    return fail('Fonti is not installed. Install it with: node scripts/install.mjs');
  }

  const link = text(where.linkFile).trim();
  if (!link || !(await answersInstalled(record, where))) {
    return fail('Fonti is not running. Start it by installing it again: node scripts/install.mjs');
  }

  openBrowser(link);
  console.log(`Open this link to sign in: ${link}\nIt works once. For another: node scripts/install.mjs --open`);
  return 0;
}

/** A port Fonti can listen on when the port in the address is forwarded to it: the one it had, or one that is free and not `taken`. */
async function freePort(had, taken = null) {
  if (had) {
    return had;
  }

  for (let candidate = DEFAULT_PORT; candidate < DEFAULT_PORT + PORTS_TO_TRY; candidate++) {
    if (candidate !== taken && !(await inUse(candidate))) {
      return candidate;
    }
  }

  return fail(`Ports ${DEFAULT_PORT} to ${DEFAULT_PORT + PORTS_TO_TRY - 1} are all in use, so Fonti has none to listen on.`);
}

async function publish() {
  await buildInterface(BUILD_ATTEMPTS);
  rmSync(where.staging, { recursive: true, force: true });
  // With .NET inside it, so that the installed Fonti runs whatever becomes of the SDK. Its own folder, so that this checkout's builds are not in its way.
  const runtime = `${windows ? 'win' : 'osx'}-${process.arch === 'arm64' ? 'arm64' : 'x64'}`;
  await run('build fonti', 'dotnet',
    ['publish', 'src/backend/Fonti.Cli', '-c', 'Release', '-r', runtime, '--self-contained', 'true', '-o', windows ? `"${where.staging}"` : where.staging, '--nologo', '-v', 'q'],
    root, BUILD_ATTEMPTS);
  if (!existsSync(join(where.staging, windows ? 'fonti.exe' : 'fonti'))) {
    throw new InstallError('The build did not give a fonti command.');
  }

  if (!existsSync(dist) || !existsSync(join(where.staging, 'wwwroot', 'index.html'))) {
    throw new InstallError('The build did not give the web interface.');
  }
}

/** Puts the new build where the old one was. Windows keeps a file that was just in use for a moment, so it tries again. */
async function swap() {
  for (let attempt = 1; ; attempt++) {
    try {
      rmSync(where.previous, { recursive: true, force: true });
      if (existsSync(where.app)) {
        renameSync(where.app, where.previous);
      }

      renameSync(where.staging, where.app);
      rmSync(where.previous, { recursive: true, force: true });
      return;
    } catch (problem) {
      if (!existsSync(where.app) && existsSync(where.previous)) {
        renameSync(where.previous, where.app);
      }

      if (attempt === 5) {
        throw new InstallError(`The new build could not be put in ${where.app}: ${problem.message}`);
      }

      await sleep(1000 * attempt);
    }
  }
}

async function ready(planned) {
  for (const deadline = Date.now() + START_SECONDS * 1000; Date.now() < deadline; await sleep(300)) {
    const link = text(where.linkFile).trim();
    if (link && (await answersInstalled(planned, where))) {
      return link;
    }
  }

  return null;
}

async function install(chosen) {
  if (!windows && process.platform !== 'darwin') {
    fail('This installs Fonti on Windows and macOS. On another system, run it with: node scripts/start.mjs');
  }

  const previous = readRecord(where);
  const ours = previous !== null && (await answersInstalled(previous, where));
  const name = chosen.name ?? previous?.name ?? DEFAULT_NAME;
  const port = chosen.port ?? previous?.port ?? HTTP_PORT;
  const forwarded = !windows && port < 1024;
  const listenPort = forwarded ? await freePort(previous?.forward ? previous.listenPort : null) : null;
  const secureListenPort = forwarded && port === HTTP_PORT
    ? await freePort(previous?.forward && previous.secure ? previous.securePort : null, listenPort)
    : null;
  const planned = plan({
    name, port, service, where, listenPort, secureListenPort,
    user: windows ? windowsUser() : null, shell: process.env.SHELL,
  });

  // Two Fontis on one data folder would both run its campaigns and scheduled jobs.
  const started = readState();
  if (started && alive(started.pid) && (await isFonti(started.port))) {
    fail(`Fonti is running from this checkout at http://127.0.0.1:${started.port}\nStop it first: node scripts/stop.mjs`);
  }

  const elsewhere = `Choose another with --port, such as --port 8080. Fonti is then at http://${name}:8080`;
  if (!(ours && previous.listenPort === planned.listenPort) && (await inUse(planned.listenPort))) {
    fail(`Port ${planned.listenPort} is in use by another program. ${elsewhere}`);
  }

  if (planned.secure && !(ours && previous.secure && previous.securePort === planned.securePort) && (await inUse(planned.securePort))) {
    fail(`Port ${planned.securePort}, which https uses, is in use by another program. ${elsewhere}`);
  }

  // Ports 80 and 443 held by another program, as a web server for another app holds them on every
  // address: Fonti then has loopback addresses of its own, and only those are forwarded to it.
  const taken = async (wanted) => !(previous?.forward && (wanted === HTTPS_PORT ? previous.secure : previous.port === port)) && (await inUse(wanted));
  const own = planned.forward && (previous?.forward && previous.port === port
    ? previous.own === true
    : (await taken(port)) || (planned.secure && (await taken(HTTPS_PORT))));
  if (own && !previous?.own) {
    console.log(`Another program has port ${port}${planned.secure ? ` or ${HTTPS_PORT}` : ''} on this computer, so ${name} leads to loopback addresses of Fonti's own, ${OWN_V4} and ${OWN_V6}, and only those are forwarded to Fonti.`);
  }

  const hosts = text(where.hosts);
  const conflict = hostsConflict(hosts, name);
  if (conflict) {
    fail(`${where.hosts} already sends ${name} somewhere else:\n  ${conflict}\nRemove that line, or choose another name with --name.`);
  }

  await publish();

  // What may need an administrator comes first: if it is refused, nothing has changed.
  const task = windows ? hash(taskXml(planned)) : null;
  const files = forwardFiles(service);
  const forwardIsThere = !windows && existsSync(files.daemon) && text(files.rules) === forwardRules(port, planned.listenPort, planned.securePort, own);
  const hadTask = windows && taskExists();
  const hadForward = !windows && existsSync(files.daemon);
  const wanted = [
    withHostsBlock(hosts, name, own) !== hosts && { step: 'hosts-add', name, own },
    windows && !(hadTask && previous?.task === task) && {
      step: 'task-create', service, user: planned.user, name, port, listenPort: planned.listenPort,
      home: planned.home, command: planned.command, linkFile: planned.linkFile, log: planned.log,
    },
    planned.forward && !forwardIsThere && { step: 'forward-install', service, from: port, to: planned.listenPort, secureTo: planned.securePort, own },
    !windows && !planned.forward && hadForward && { step: 'forward-remove', service },
  ].filter(Boolean);
  const before = hostsName(hosts);
  const undo = (step) => ({
    'hosts-add': before ? { step: 'hosts-add', name: before, own: hosts.includes(`${OWN_V4} ${before}`) } : { step: 'hosts-remove' },
    'task-create': hadTask ? null : { step: 'task-delete', service },
    'forward-install': hadForward ? null : { step: 'forward-remove', service },
  })[step.step] ?? null;
  if (!performAll(wanted, undo)) {
    rmSync(where.staging, { recursive: true, force: true });
    fail(`Fonti was not ${previous ? 'upgraded' : 'installed'}: it needs an administrator's permission for the hosts file. Nothing was changed.`);
  }

  if (previous && !(await stopInstalled(previous, where))) {
    rmSync(where.staging, { recursive: true, force: true });
    fail('The Fonti that is installed did not stop, so it was not upgraded. Restart the computer, or end the fonti process, and run this again.');
  }

  await swap();
  let commit = null;
  let revision = null;
  try {
    revision = spawnSync('git', ['rev-parse', 'HEAD'], { cwd: root, encoding: 'utf8' }).stdout.trim() || null;
    commit = revision?.slice(0, 7) ?? null;
  } catch {
    // The record is as good without it.
  }

  const version = text(join(root, 'VERSION')).trim() || null;
  const deploy = !windows && (chosen.deploy ?? previous?.deploy ?? true);
  const deployFrom = deploy ? (previous?.deployFrom && process.env.FONTI_DEPLOYING ? previous.deployFrom : mainCheckout()) : null;

  const record = {
    name, port, own, listenPort: planned.listenPort, forward: planned.forward, secure: planned.secure, securePort: planned.securePort,
    address: planned.address, service, home: planned.home, certificate: previous?.certificate ?? null,
    task, commit, revision, version, deploy, deployFrom, installed: new Date().toISOString(),
  };
  writeRecord(where, record);
  rmSync(where.linkFile, { force: true });
  startInstalled(planned, where);
  const link = await ready(planned);
  if (!link) {
    const printed = text(planned.log).trimEnd().split(/\r?\n/).slice(-15).join('\n');
    fail(`${printed}\n\nFonti is installed but did not start within ${START_SECONDS} seconds. What it printed is in ${planned.log}`);
  }

  // Fonti made its certificate when it started. The account is asked to trust it once: after that it is found trusted.
  const certificate = where.certificate(name);
  if (planned.secure && !trusted(where, name)) {
    console.log(`\n${windows ? 'Windows' : 'macOS'} will ask whether to trust Fonti's certificate for ${name}, so that the browser opens ${planned.address} without a warning.
It is ${certificate}. It vouches for that name only, and only your account trusts it.`);
    if (!trust(where, name)) {
      fail(`\nFonti is running at ${planned.address}, but this account does not trust its certificate, so a browser will warn about it.\nRun this again and allow it. Or use a port, which keeps the address http: node scripts/install.mjs --port 8080`);
    }
  }

  const print = planned.secure ? fingerprint(certificate) : null;
  if (record.certificate && record.certificate !== print) {
    // The one before it, which Fonti replaced or no longer uses.
    distrust(where, previous.name, record.certificate);
  }

  writeRecord(where, { ...record, certificate: print });
  const notes = [];
  if (!windows) {
    notes.push(installCli(planned));
    notes.push(installWorker(record, planned));
    if (deployFrom) {
      installDeploy(record, planned);
    } else {
      removeDeploy(service);
    }
  }
  console.log(`\nFonti is ${previous ? 'upgraded' : 'installed'} and running at ${planned.address}
It starts each time you sign in to this computer, and its data stays in ${planned.home}
Open this link to sign in: ${link}
It works once. For another at any time: node scripts/install.mjs --open
Check it with: node scripts/install.mjs --status. Remove it with: node scripts/uninstall.mjs
Version ${version ?? 'unknown'} (${commit ?? 'unknown commit'})`);
  if (!windows) {
    console.log(`The fonti command runs this build in any new terminal: ${cli}`);
  }

  if (deployFrom) {
    console.log(`Each change that reaches main is deployed here: a push to main, or a merged pull request. Its log is ${join(planned.home, 'logs', 'deploy.log')}`);
  }

  notes.filter(Boolean).forEach((note) => console.log(note));
  if (!windows) {
    console.log('Fonti asks the Claude Code installed on this computer, signed in with your own Claude account. It needs no API key.');
  }

  if (!(planned.secure ? await answersSecurely(name, certificate) : await isFonti(planned.listenPort, planned.address.replace('http://', '')))) {
    fail(`\nBut ${planned.address} does not reach it yet. See what is missing with: node scripts/install.mjs --status\nA browser, a VPN or a proxy that looks names up elsewhere does not read the hosts file.`);
  }
}

const args = process.argv.slice(2);
if (args[0] === '--as-administrator' && args.length === 2) {
  process.exit(asAdministrator(args[1]));
}

const chosen = options(args);
try {
  if (chosen.mode === 'status') {
    process.exit(await status());
  } else if (chosen.mode === 'open') {
    process.exit(await open());
  }

  await install(chosen);
  process.exit(0);
} catch (problem) {
  fail(problem instanceof InstallError ? problem.message : `${problem.stack ?? problem}`);
}
