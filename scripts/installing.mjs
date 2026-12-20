// What install.mjs and uninstall.mjs share (L2-083, L2-084): where an installed Fonti lives, the
// block it keeps in the hosts file, the entry that starts it with the computer, and the few steps
// that may need an administrator.
//
// The functions that only work something out take the platform and the folders as arguments, so
// that scripts/test can check what would be written on Windows and on macOS from any computer.
import { spawn, spawnSync } from 'node:child_process';
import { X509Certificate } from 'node:crypto';
import { existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { request } from 'node:https';
import { homedir, tmpdir, userInfo } from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { DEFAULT_PORT, home as dataFolder, interrupt, isFonti, kill, listening, sleep } from './serving.mjs';

export const DEFAULT_NAME = 'www.fonti.com';
export const HTTP_PORT = 80;
export const HTTPS_PORT = 443;
export const DEFAULT_SERVICE = 'Fonti';

/**
 * The loopback addresses the name leads to on macOS when another program holds ports 80 and 443 on
 * every address, as a web server for another app may: the port forward then takes these two only.
 */
export const OWN_V4 = '127.0.0.70';
export const OWN_V6 = 'fd66:6f6e:7469::1';
export const loopbackOf = (own) => (own ? [OWN_V4, OWN_V6] : ['127.0.0.1', '::1']);

const BEGIN = '# >>> fonti';
const END = '# <<< fonti';

/** A problem to tell the owner about as it is, without a stack. */
export class InstallError extends Error {}

/** A step that needs an administrator. */
export class Denied extends Error {}

// ───────────────────────── names and folders ─────────────────────────

/** True for a host name with a dot, such as www.fonti.com: not an address, and nothing a hosts file or a command line could misread. */
export function validName(name) {
  return typeof name === 'string' && name.length <= 253 && /^(?=.*[a-z])[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?(\.[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?)+$/i.test(name);
}

export function validPort(port) {
  return Number.isInteger(port) && port >= 1 && port <= 65535;
}

/** The task's name on Windows, and the middle of the labels on macOS. */
export function validService(service) {
  return typeof service === 'string' && /^[A-Za-z][A-Za-z0-9]{0,30}$/.test(service);
}

const pathsOf = (platform) => (platform === 'win32' ? path.win32 : path.posix);

/** Where an installed Fonti lives. FONTI_INSTALL and FONTI_HOSTS_FILE move it, for a trial that touches nothing else. */
export function places(platform = process.platform, env = process.env, userHome = homedir(), data = dataFolder) {
  const p = pathsOf(platform);
  const windows = platform === 'win32';
  const root = env.FONTI_INSTALL?.trim()
    || (windows ? p.join(env.LOCALAPPDATA?.trim() || p.join(userHome, 'AppData', 'Local'), 'Fonti') : p.join(userHome, 'Library', 'Application Support', 'Fonti'));
  const app = p.join(root, 'app');
  return {
    root,
    app,
    staging: p.join(root, 'app.new'),
    previous: p.join(root, 'app.old'),
    record: p.join(root, 'install.json'),
    command: p.join(app, windows ? 'fonti.exe' : 'fonti'),
    hosts: hostsFile(platform, env),
    home: data,
    linkFile: p.join(data, 'sign-in-link'),
    // Fonti makes it there when it starts with --https (L2-086).
    certificate: (name) => p.join(data, 'certificates', `${name.toLowerCase()}.crt`),
    keychain: p.join(userHome, 'Library', 'Keychains', 'login.keychain-db'),
    log: p.join(data, 'logs', 'service-console.log'),
    agents: p.join(userHome, 'Library', 'LaunchAgents'),
  };
}

export function hostsFile(platform = process.platform, env = process.env) {
  return env.FONTI_HOSTS_FILE?.trim()
    || (platform === 'win32' ? path.win32.join(env.SystemRoot?.trim() || 'C:\\Windows', 'System32', 'drivers', 'etc', 'hosts') : '/etc/hosts');
}

/** The labels launchd knows Fonti and its port forward by. */
export function labels(service) {
  const middle = service.toLowerCase();
  return { agent: `com.${middle}.serve`, forward: `com.${middle}.forward`, anchor: `com.apple/${middle}` };
}

// ───────────────────────── the hosts file ─────────────────────────

/** The hosts file without Fonti's block. A block that was never closed is left alone, so that nothing else is lost. */
export function withoutHostsBlock(text) {
  const eol = text.includes('\r\n') ? '\r\n' : '\n';
  const lines = text.split(/\r?\n/);
  const first = lines.findIndex((line) => line.trim().startsWith(BEGIN));
  const last = lines.findIndex((line, index) => index > first && line.trim().startsWith(END));
  if (first < 0 || last < 0) {
    return text;
  }

  lines.splice(first, last - first + 1);
  return lines.join(eol);
}

/** The hosts file with one block that points the name at this computer, whatever block it had. `own` takes Fonti's own loopback addresses. */
export function withHostsBlock(text, name, own = false) {
  if (!validName(name)) {
    throw new InstallError(`"${name}" is not a host name such as ${DEFAULT_NAME}.`);
  }

  const eol = text.includes('\r\n') ? '\r\n' : '\n';
  const rest = withoutHostsBlock(text);
  const [v4, v6] = loopbackOf(own);
  const block = [`${BEGIN}: added by scripts/install.mjs, removed by scripts/uninstall.mjs`, `${v4} ${name}`, `${v6} ${name}`, END];
  return `${rest}${rest === '' || rest.endsWith('\n') ? '' : eol}${block.join(eol)}${eol}`;
}

/** The name Fonti's block points at this computer, or null if the file has no block. */
export function hostsName(text) {
  const lines = text.split(/\r?\n/).map((line) => line.trim());
  const first = lines.findIndex((line) => line.startsWith(BEGIN));
  const last = lines.findIndex((line, index) => index > first && line.startsWith(END));
  if (first < 0 || last < 0) {
    return null;
  }

  const names = lines.slice(first + 1, last).map((line) => line.split(/\s+/));
  const name = names[0]?.[1] ?? null;
  const pairs = [loopbackOf(false), loopbackOf(true)];
  return names.length === 2 && pairs.some(([v4, v6]) => names[0][0] === v4 && names[1][0] === v6) && names[1][1] === name ? name : null;
}

/** A line outside Fonti's block that already sends the name somewhere else, or null. The first line for a name wins, so the block would not. */
export function hostsConflict(text, name) {
  const wanted = name.toLowerCase();
  for (const line of withoutHostsBlock(text).split(/\r?\n/)) {
    const [address, ...names] = line.split('#')[0].trim().split(/\s+/);
    if (address && names.some((other) => other.toLowerCase() === wanted) && ![...loopbackOf(false), ...loopbackOf(true)].includes(address)) {
      return line.trim();
    }
  }

  return null;
}

// ───────────────────────── the plan ─────────────────────────

/**
 * What an install will run. The owner types the name, with the port after it unless it is 80.
 * On Windows Fonti listens on that port. On macOS only an administrator's program may listen below
 * 1024, so Fonti listens on its own port and the port in the address is forwarded to it.
 *
 * With port 80 the address is `https://name` (L2-086): a browser asks for https first and warns
 * about a name that has none. Fonti answers on 443 as well, with a certificate of its own, and
 * sends `http://name` there. With another port the address stays `http://name:port`.
 */
export function plan({ platform = process.platform, name = DEFAULT_NAME, port = HTTP_PORT, listenPort = null, secureListenPort = null, service = DEFAULT_SERVICE, user, shell, where }) {
  if (!validName(name)) {
    throw new InstallError(`"${name}" is not a host name such as ${DEFAULT_NAME}.`);
  }

  if (!validPort(port)) {
    throw new InstallError('The port must be from 1 to 65535.');
  }

  if (!validService(service)) {
    throw new InstallError(`"${service}" is not a name for the start-up entry: use letters and digits.`);
  }

  const forward = platform !== 'win32' && port < 1024;
  const listens = forward ? listenPort ?? DEFAULT_PORT : port;
  const secure = port === HTTP_PORT;
  const secureListens = !secure ? null : forward ? secureListenPort ?? listens + 1 : HTTPS_PORT;
  if (secure && (!validPort(secureListens) || secureListens === listens)) {
    throw new InstallError('The HTTPS port must be from 1 to 65535, and not the port Fonti listens on.');
  }

  return {
    platform,
    name,
    port,
    listenPort: listens,
    forward,
    service,
    user,
    shell: launchShell(shell),
    secure,
    securePort: secureListens,
    address: secure ? `https://${name}` : `http://${name}:${port}`,
    home: where.home,
    command: where.command,
    linkFile: where.linkFile,
    log: where.log,
    serveArgs: [
      'serve', '--port', String(listens), '--name', listens === port ? name : `${name}:${port}`,
      ...(secure ? ['--https', secureListens === HTTPS_PORT ? String(HTTPS_PORT) : `${secureListens}:${HTTPS_PORT}`] : []),
      '--no-open', '--link-file', where.linkFile,
    ],
  };
}

/** A shell that reads the owner's profile and takes `-lc command name arguments`, so that Fonti sees the language model's key. */
function launchShell(shell) {
  return shell && ['zsh', 'bash', 'sh', 'ksh', 'dash'].includes(path.posix.basename(shell)) ? shell : '/bin/zsh';
}

// ───────────────────────── Windows: a task at sign-in ─────────────────────────

const xml = (text) => String(text).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');

/**
 * What the task runs: Fonti in a console nobody sees, with its data folder named and what it prints
 * kept. It is one command, not a batch file, so that Ctrl+C ends it without a question.
 */
export function windowsArguments(planned) {
  for (const part of [planned.home, planned.command, planned.linkFile, planned.log]) {
    if (/[%"&^!<>|]/.test(part)) {
      throw new InstallError(`Windows cannot start Fonti from a folder whose name has one of % " & ^ ! < > | in it: ${part}`);
    }
  }

  const serve = planned.serveArgs.map((arg) => (arg === planned.linkFile ? `"${arg}"` : arg)).join(' ');
  return `--headless cmd.exe /d /s /c "set "FONTI_HOME=${planned.home}"&& "${planned.command}" ${serve} > "${planned.log}" 2>&1"`;
}

export function conhost(env = process.env) {
  return path.win32.join(env.SystemRoot?.trim() || 'C:\\Windows', 'System32', 'conhost.exe');
}

/** The task: start Fonti when this person signs in, as them, and again a minute after it fails. */
export function taskXml(planned, env = process.env) {
  return `<?xml version="1.0" encoding="UTF-16"?>
<Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
  <RegistrationInfo>
    <Description>Runs Fonti at ${xml(planned.address)}. Added by scripts/install.mjs; remove it with scripts/uninstall.mjs.</Description>
  </RegistrationInfo>
  <Triggers>
    <LogonTrigger>
      <Enabled>true</Enabled>
      <UserId>${xml(planned.user)}</UserId>
    </LogonTrigger>
  </Triggers>
  <Principals>
    <Principal id="Author">
      <UserId>${xml(planned.user)}</UserId>
      <LogonType>InteractiveToken</LogonType>
      <RunLevel>LeastPrivilege</RunLevel>
    </Principal>
  </Principals>
  <Settings>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
    <RestartOnFailure>
      <Interval>PT1M</Interval>
      <Count>999</Count>
    </RestartOnFailure>
  </Settings>
  <Actions Context="Author">
    <Exec>
      <Command>${xml(conhost(env))}</Command>
      <Arguments>${xml(windowsArguments(planned))}</Arguments>
    </Exec>
  </Actions>
</Task>
`;
}

// ───────────────────────── macOS: launchd ─────────────────────────

const plist = (body) => `<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
${body}
</dict>
</plist>
`;

const strings = (values) => `  <array>\n${values.map((value) => `    <string>${xml(value)}</string>`).join('\n')}\n  </array>`;

/** The agent: start Fonti when this person logs in, through their shell, and again whenever it ends. */
export function agentPlist(planned) {
  return plist(`  <key>Label</key>
  <string>${xml(labels(planned.service).agent)}</string>
  <key>ProgramArguments</key>
${strings([planned.shell, '-lc', 'exec "$0" "$@"', planned.command, ...planned.serveArgs])}
  <key>EnvironmentVariables</key>
  <dict>
    <key>FONTI_HOME</key>
    <string>${xml(planned.home)}</string>
  </dict>
  <key>RunAtLoad</key>
  <true/>
  <key>KeepAlive</key>
  <true/>
  <key>ThrottleInterval</key>
  <integer>10</integer>
  <key>ExitTimeOut</key>
  <integer>40</integer>
  <key>ProcessType</key>
  <string>Background</string>
  <key>StandardOutPath</key>
  <string>${xml(planned.log)}</string>
  <key>StandardErrorPath</key>
  <string>${xml(planned.log)}</string>`);
}

/**
 * The rules that send the port in the address to the port Fonti listens on, and 443 to its HTTPS port if it has one, on this computer's own addresses only.
 * With `own`, only Fonti's own loopback addresses are forwarded, so that another program can keep those ports on the rest.
 */
export function forwardRules(from, to, secureTo = null, own = false) {
  const [v4, v6] = loopbackOf(own);
  const rules = (a, b) => `rdr pass on lo0 inet proto tcp from any to ${v4} port ${a} -> 127.0.0.1 port ${b}\n`
    + `rdr pass on lo0 inet6 proto tcp from any to ${v6} port ${a} -> ::1 port ${b}\n`;
  return rules(from, to) + (secureTo ? rules(HTTPS_PORT, secureTo) : '');
}

export const forwardFiles = (service) => ({
  rules: `/etc/pf.anchors/${labels(service).forward}`,
  daemon: `/Library/LaunchDaemons/${labels(service).forward}.plist`,
});

/** Adds Fonti's own loopback addresses to lo0, which has only 127.0.0.1 and ::1 when the computer starts. */
const ALIASES = `/sbin/ifconfig lo0 alias ${OWN_V4} up; /sbin/ifconfig lo0 inet6 ${OWN_V6} prefixlen 128 alias; `;

/** The daemon: load the rules when the computer starts. macOS's own rules already read every anchor under com.apple. */
export function forwardPlist(service, own = false) {
  const { forward, anchor } = labels(service);
  return plist(`  <key>Label</key>
  <string>${xml(forward)}</string>
  <key>ProgramArguments</key>
${strings(['/bin/sh', '-c', `${own ? ALIASES : ''}/sbin/pfctl -a ${anchor} -f ${forwardFiles(service).rules}; /sbin/pfctl -E`])}
  <key>RunAtLoad</key>
  <true/>`);
}

// ───────────────────────── the record of an install ─────────────────────────

/** What install.mjs wrote about the Fonti it installed, or null. */
export function readRecord(where = places()) {
  try {
    const record = JSON.parse(readFileSync(where.record, 'utf8'));
    return validName(record.name) && validPort(record.port) && validPort(record.listenPort) && validService(record.service)
      && (!record.secure || validPort(record.securePort)) ? record : null;
  } catch {
    return null;
  }
}

export function writeRecord(where, record) {
  mkdirSync(where.root, { recursive: true });
  writeFileSync(where.record, `${JSON.stringify(record, null, 2)}\n`);
}

// ───────────────────────── steps that may need an administrator ─────────────────────────

const quiet = (program, args) => spawnSync(program, args, { encoding: 'utf8', windowsHide: true });
const said = (result) => `${result.stdout ?? ''}${result.stderr ?? ''}${result.error?.message ?? ''}`.trim();

/** True if this process may change what only an administrator may. */
export function administrator() {
  return process.platform === 'win32' ? quiet('net', ['session']).status === 0 : process.getuid() === 0;
}

/** Throws unless the step is one this file knows, with values that are safe to act on as an administrator. */
export function checkStep(step) {
  const safePath = (value) => typeof value === 'string' && value.length > 0 && value.length < 1024 && !/[%"&^!<>|\r\n\0]/.test(value);
  const ok = {
    'hosts-add': () => validName(step.name) && (step.own == null || typeof step.own === 'boolean'),
    'hosts-remove': () => true,
    'task-create': () => validService(step.service) && typeof step.user === 'string' && /^[^"<>|&\r\n]{1,256}$/.test(step.user)
      && validName(step.name) && validPort(step.port) && validPort(step.listenPort) && [step.home, step.command, step.linkFile, step.log].every(safePath),
    'task-delete': () => validService(step.service),
    'forward-install': () => validService(step.service) && validPort(step.from) && validPort(step.to) && (step.secureTo == null || validPort(step.secureTo))
      && (step.own == null || typeof step.own === 'boolean'),
    'forward-remove': () => validService(step.service),
  }[step?.step];
  if (!ok || !ok()) {
    throw new InstallError(`This is not a step install.mjs takes: ${JSON.stringify(step)}`);
  }
}

function writeHosts(change) {
  const file = hostsFile();
  let text;
  try {
    text = readFileSync(file, 'utf8');
  } catch (problem) {
    if (problem.code !== 'ENOENT') {
      throw problem;
    }

    text = '';
  }

  const next = change(text);
  if (next === text) {
    return;
  }

  try {
    // In place: a new file would lose the permissions the system gave this one.
    writeFileSync(file, next);
  } catch (problem) {
    if (['EACCES', 'EPERM'].includes(problem.code)) {
      throw new Denied(`${file} can only be changed by an administrator.`);
    }

    throw problem;
  }

  // So that a name looked up a moment ago is looked up again.
  if (process.platform === 'win32') {
    quiet('ipconfig', ['/flushdns']);
  } else if (process.platform === 'darwin') {
    quiet('dscacheutil', ['-flushcache']);
    quiet('killall', ['-HUP', 'mDNSResponder']);
  }
}

function schtasks(args, what) {
  const result = quiet('schtasks', args);
  if (result.status !== 0) {
    const reason = said(result);
    throw new (/denied/i.test(reason) ? Denied : InstallError)(`Windows did not ${what}: ${reason || 'no reason given'}`);
  }
}

function rootOnly(what) {
  if (process.getuid() !== 0) {
    throw new Denied(`Only an administrator can ${what}.`);
  }
}

const steps = {
  'hosts-add': (step) => writeHosts((text) => withHostsBlock(text, step.name, step.own === true)),
  'hosts-remove': () => writeHosts(withoutHostsBlock),
  'task-create': (step) => {
    const where = { home: step.home, command: step.command, linkFile: step.linkFile, log: step.log };
    const planned = plan({ platform: 'win32', name: step.name, port: step.port, service: step.service, user: step.user, where });
    const folder = mkdtempSync(path.join(tmpdir(), 'fonti-task-'));
    try {
      const file = path.join(folder, 'task.xml');
      writeFileSync(file, `\ufeff${taskXml(planned)}`, 'utf16le');
      schtasks(['/create', '/tn', step.service, '/xml', file, '/f'], 'add the start-up task');
    } finally {
      rmSync(folder, { recursive: true, force: true });
    }
  },
  'task-delete': (step) => {
    if (quiet('schtasks', ['/query', '/tn', step.service]).status === 0) {
      schtasks(['/delete', '/tn', step.service, '/f'], 'remove the start-up task');
    }
  },
  'forward-install': (step) => {
    rootOnly('forward a port below 1024');
    const files = forwardFiles(step.service);
    const { forward } = labels(step.service);
    writeFileSync(files.rules, forwardRules(step.from, step.to, step.secureTo ?? null, step.own === true), { mode: 0o644 });
    writeFileSync(files.daemon, forwardPlist(step.service, step.own === true), { mode: 0o644 });
    quiet('launchctl', ['bootout', `system/${forward}`]);
    const loaded = quiet('launchctl', ['bootstrap', 'system', files.daemon]);
    if (loaded.status !== 0) {
      throw new InstallError(`macOS did not start the port forward: ${said(loaded) || 'no reason given'}`);
    }
  },
  'forward-remove': (step) => {
    const files = forwardFiles(step.service);
    if (!existsSync(files.daemon) && !existsSync(files.rules)) {
      return;
    }

    rootOnly('remove the port forward');
    const { forward, anchor } = labels(step.service);
    quiet('launchctl', ['bootout', `system/${forward}`]);
    quiet('/sbin/pfctl', ['-a', anchor, '-F', 'all']);
    rmSync(files.daemon, { force: true });
    rmSync(files.rules, { force: true });
    // Fonti's own loopback addresses, if it had them. Nothing else uses them.
    quiet('/sbin/ifconfig', ['lo0', '-alias', OWN_V4]);
    quiet('/sbin/ifconfig', ['lo0', 'inet6', OWN_V6, '-alias']);
  },
};

/** Does one step. Throws Denied if it needs an administrator. */
export function perform(step) {
  checkStep(step);
  steps[step.step](step);
}

/**
 * Does the steps, asking for an administrator once, and only for those that need one. Returns false,
 * having undone what it did, if the owner refuses or a step fails; `undo` gives the step that takes a step back.
 */
export function performAll(wanted, undo = () => null) {
  const done = [];
  const denied = [];
  const takeBack = () => done.reverse().forEach((step) => {
    try {
      const back = undo(step);
      if (back) {
        perform(back);
      }
    } catch {
      // It is left as it is: the message that follows says the install did not finish.
    }
  });

  for (const step of wanted) {
    try {
      perform(step);
      done.push(step);
    } catch (problem) {
      if (!(problem instanceof Denied)) {
        takeBack();
        throw problem;
      }

      denied.push(step);
    }
  }

  if (denied.length > 0 && !elevate(denied)) {
    takeBack();
    return false;
  }

  return true;
}

/** Runs install.mjs again as an administrator, to do these steps and nothing else. Returns false if that was refused or failed. */
function elevate(denied) {
  const folder = mkdtempSync(path.join(tmpdir(), 'fonti-install-'));
  const file = path.join(folder, 'steps.json');
  const script = path.join(path.dirname(fileURLToPath(import.meta.url)), 'install.mjs');
  writeFileSync(file, JSON.stringify(denied));
  try {
    if (process.platform === 'win32') {
      console.log('Windows will ask for permission to change the hosts file.');
      const asked = spawnSync('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command',
        '$p = Start-Process -FilePath $env:FONTI_ELEVATE_NODE -ArgumentList $env:FONTI_ELEVATE_ARGS -Verb RunAs -WindowStyle Hidden -Wait -PassThru; exit $p.ExitCode'], {
        stdio: 'ignore',
        env: { ...process.env, FONTI_ELEVATE_NODE: process.execPath, FONTI_ELEVATE_ARGS: `"${script}" --as-administrator "${file}"` },
      });
      if (asked.status !== 0) {
        // The administrator's window is hidden, so what it could not do is in a file.
        const why = existsSync(`${file}.failed`) ? readFileSync(`${file}.failed`, 'utf8').trim() : 'Permission was not given.';
        console.error(why);
        return false;
      }

      return true;
    }

    if (process.stdin.isTTY) {
      console.log('macOS needs your password to change /etc/hosts and to forward the port. sudo asks for it:');
      return spawnSync('sudo', [process.execPath, script, '--as-administrator', file], { stdio: 'inherit' }).status === 0;
    }

    // No terminal to type a password in, as when another program or a deploy runs this: macOS's own window asks instead.
    console.log('macOS will ask for your password, in a window of its own, to change /etc/hosts and to forward the port.');
    return spawnSync('osascript', ['-e', ADMIN_PROMPT], {
      stdio: ['ignore', 'inherit', 'inherit'],
      env: { ...process.env, FONTI_ELEVATE_COMMAND: adminCommand(process.execPath, script, file) },
    }).status === 0;
  } finally {
    rmSync(folder, { recursive: true, force: true });
  }
}

const shellWord = (value) => `'${String(value).replace(/'/g, `'\\''`)}'`;

/** The command macOS's administrator window runs: install.mjs again, to do the steps in the file and nothing else. */
export const adminCommand = (node, script, file) => [node, script, '--as-administrator', file].map(shellWord).join(' ');

/** AppleScript that runs that command, which it reads from the environment so that nothing in it needs quoting twice. */
export const ADMIN_PROMPT = 'do shell script (system attribute "FONTI_ELEVATE_COMMAND") with prompt "Fonti needs to change /etc/hosts and forward its ports." with administrator privileges';

/** What install.mjs does when it was started again as an administrator. */
export function asAdministrator(file) {
  try {
    const wanted = JSON.parse(readFileSync(file, 'utf8'));
    if (!Array.isArray(wanted) || wanted.length === 0 || wanted.length > 8) {
      throw new InstallError('There are no steps to do.');
    }

    wanted.forEach(checkStep);
    wanted.forEach(perform);
    return 0;
  } catch (problem) {
    console.error(problem.message);
    try {
      writeFileSync(`${file}.failed`, `${problem.message}\n`);
    } catch {
      // The exit code still says that it failed.
    }

    return 1;
  }
}

// ───────────────────────── the certificate this computer trusts ─────────────────────────

/** The certificate's SHA-1 fingerprint, as Windows and macOS name a certificate, or null if the file holds none. */
export function fingerprint(file) {
  try {
    return new X509Certificate(readFileSync(file)).fingerprint.replace(/:/g, '');
  } catch {
    return null;
  }
}

/**
 * The commands that ask whether this person's account trusts Fonti's certificate, that make it so,
 * and that take it back. Only this account, and only this certificate, which vouches for the one name:
 * no administrator is needed. Windows and macOS each ask the owner themselves before they add it.
 */
export function trustCommands({ platform = process.platform, file, print, name, keychain }) {
  if (!/^[0-9A-F]{40}$/.test(print ?? '') || !validName(name)) {
    throw new InstallError('That is not a certificate Fonti made.');
  }

  return platform === 'win32'
    ? {
      check: [['certutil', ['-user', '-verifystore', 'Root', print]]],
      add: [['certutil', ['-user', '-addstore', 'Root', file]]],
      remove: [['certutil', ['-user', '-delstore', 'Root', print]]],
    }
    : {
      check: [['security', ['verify-cert', '-c', file, '-p', 'ssl', '-s', name]]],
      add: [['security', ['add-trusted-cert', '-r', 'trustRoot', '-p', 'ssl', '-k', keychain, file]]],
      remove: [['security', ['remove-trusted-cert', file]], ['security', ['delete-certificate', '-Z', print, keychain]]],
    };
}

const every = (commands) => commands.every(([program, args]) => quiet(program, args).status === 0);

/** True if this account trusts the certificate in the file. */
export function trusted(where, name) {
  const file = where.certificate(name);
  const print = fingerprint(file);
  return print !== null && every(trustCommands({ file, print, name, keychain: where.keychain }).check);
}

/** Has this account trust the certificate in the file. The system asks the owner; returns false if they refuse. */
export function trust(where, name) {
  const file = where.certificate(name);
  const print = fingerprint(file);
  return print !== null && every(trustCommands({ file, print, name, keychain: where.keychain }).add) && trusted(where, name);
}

/** Takes back the trust in a certificate Fonti made, by the fingerprint the install recorded. It may already be gone. */
export function distrust(where, name, print) {
  const file = where.certificate(name);
  // macOS takes its trust back from the file, which Fonti may have replaced since; the certificate itself goes by its fingerprint.
  trustCommands({ file, print, name, keychain: where.keychain }).remove
    .filter(([, args]) => args[0] !== 'remove-trusted-cert' || fingerprint(file) === print)
    .forEach(([program, args]) => quiet(program, args));
}

/** True if Fonti answers at https://name with the certificate in the file, as a browser that trusts it would find. */
export function answersSecurely(name, file, port = HTTPS_PORT) {
  return new Promise((resolve) => {
    let ca;
    try {
      ca = readFileSync(file);
    } catch {
      resolve(false);
      return;
    }

    const asked = request({ host: name, port, path: '/api/session', ca, timeout: 2000, agent: false }, (response) => {
      response.resume();
      resolve([200, 401].includes(response.statusCode) && (response.headers['content-type'] ?? '').includes('json'));
    });
    asked.on('timeout', () => asked.destroy(new Error('timeout')));
    asked.on('error', () => resolve(false));
    asked.end();
  });
}

/** The account as Windows names it in a task, such as DESKTOP\quinn. */
export function windowsUser() {
  const who = quiet('whoami', []);
  return who.status === 0 && who.stdout.trim() ? who.stdout.trim() : userInfo().username;
}

// ───────────────────────── starting and stopping the installed Fonti ─────────────────────────

/** The process that listens on this loopback port, or null. */
export function listenerPid(port) {
  const result = process.platform === 'win32'
    ? quiet('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command',
      `(Get-NetTCPConnection -LocalPort ${Number(port)} -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1).OwningProcess`])
    : quiet('lsof', ['-nP', `-iTCP:${Number(port)}`, '-sTCP:LISTEN', '-t']);
  const pid = Number((result.stdout ?? '').trim().split(/\r?\n/)[0]);
  return Number.isInteger(pid) && pid > 0 ? pid : null;
}

export const agentFile = (where, service) => path.join(where.agents, `${labels(service).agent}.plist`);

/**
 * True if a program listens on this loopback port. On macOS it asks lsof as well: pf drops a
 * connection made straight to a port it forwards to, so trying to connect finds nothing there.
 */
export async function inUse(port) {
  return (process.platform !== 'win32' && listenerPid(port) !== null) || listening(port);
}

/**
 * True if the installed Fonti answers. With a port forward it is asked through the forward, at its
 * name, as a browser asks: pf drops a connection made straight to the port it forwards to.
 */
export async function answersInstalled(record, where) {
  if (!record.forward) {
    return isFonti(record.listenPort);
  }

  return record.secure ? answersSecurely(record.name, where.certificate(record.name)) : isFonti(record.listenPort, `${record.name}:${record.port}`);
}

async function closed(port, seconds) {
  for (const deadline = Date.now() + seconds * 1000; Date.now() < deadline; await sleep(300)) {
    if (!(await inUse(port))) {
      return true;
    }
  }

  return false;
}

/**
 * Stops the installed Fonti as Ctrl+C does, so that jobs stop and campaigns pause at a checkpoint
 * (L2-051), and ends it if it has not gone in time. Another program on its port is left alone.
 * Returns false if Fonti is still there.
 */
export async function stopInstalled(record, where = places()) {
  if (process.platform === 'darwin') {
    // launchd asks Fonti to stop, and ends it after the agent's ExitTimeOut.
    quiet('launchctl', ['bootout', `gui/${process.getuid()}/${labels(record.service).agent}`]);
  }

  if (!(await answersInstalled(record, where))) {
    // What is left on the port, if anything, is Fonti only if it runs the installed build.
    const left = listenerPid(record.listenPort);
    const command = left ? quiet('ps', ['-o', 'command=', '-p', String(left)]).stdout ?? '' : '';
    if (!left || process.platform === 'win32' || !command.includes(where.command)) {
      return true;
    }
  }

  const pid = listenerPid(record.listenPort);
  if (process.platform === 'win32' && pid) {
    interrupt(pid);
  }

  if (await closed(record.listenPort, 45)) {
    return true;
  }

  if (pid) {
    kill(pid);
  }

  return closed(record.listenPort, 10);
}

/** Starts the installed Fonti through the entry that starts it with the computer, so that it is watched from now on. */
export function startInstalled(planned, where) {
  mkdirSync(path.dirname(planned.log), { recursive: true });
  if (planned.platform === 'win32') {
    if (quiet('schtasks', ['/run', '/tn', planned.service]).status !== 0) {
      // The task belongs to an administrator: start the same command now, and the task starts it from the next sign-in.
      spawn(conhost(), [windowsArguments(planned)], { detached: true, stdio: 'ignore', windowsVerbatimArguments: true, windowsHide: true }).unref();
    }

    return;
  }

  const file = agentFile(where, planned.service);
  const domain = `gui/${process.getuid()}`;
  mkdirSync(where.agents, { recursive: true });
  writeFileSync(file, agentPlist(planned));
  quiet('launchctl', ['bootout', `${domain}/${labels(planned.service).agent}`]);
  const loaded = quiet('launchctl', ['bootstrap', domain, file]);
  if (loaded.status !== 0) {
    throw new InstallError(`macOS did not start Fonti: ${said(loaded) || 'no reason given'}`);
  }
}
