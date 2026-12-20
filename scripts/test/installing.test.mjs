// Acceptance Test
// Traces to: L2-083, L2-084, L2-086
// Description: what install.mjs and uninstall.mjs would write on Windows and on macOS: the block in
// the hosts file, the task or agent that starts Fonti, the port forward, the commands that have the
// account trust Fonti's certificate, and the steps an administrator is asked to do. Nothing here touches the real hosts file or starts anything.
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import {
  agentPlist, checkStep, fingerprint, forwardPlist, forwardRules, hostsConflict, hostsName, labels, places, plan, readRecord, taskXml, trustCommands,
  validName, windowsArguments, withHostsBlock, withoutHostsBlock, writeRecord,
} from '../installing.mjs';

const scripts = join(dirname(fileURLToPath(import.meta.url)), '..');
const onWindows = places('win32', { LOCALAPPDATA: 'C:\\Users\\Ada\\AppData\\Local', SystemRoot: 'C:\\Windows' }, 'C:\\Users\\Ada', 'C:\\Users\\Ada\\.fonti');
const onMac = places('darwin', {}, '/Users/ada', '/Users/ada/.fonti');
const windowsPlan = (more = {}) => plan({ platform: 'win32', user: 'DESK\\Ada', where: onWindows, ...more });
const macPlan = (more = {}) => plan({ platform: 'darwin', shell: '/bin/zsh', where: onMac, ...more });

test('Fonti is installed outside the checkout, and its data stays in the data folder', () => {
  assert.equal(onWindows.command, 'C:\\Users\\Ada\\AppData\\Local\\Fonti\\app\\fonti.exe');
  assert.equal(onWindows.hosts, 'C:\\Windows\\System32\\drivers\\etc\\hosts');
  assert.equal(onWindows.linkFile, 'C:\\Users\\Ada\\.fonti\\sign-in-link');
  assert.equal(onMac.command, '/Users/ada/Library/Application Support/Fonti/app/fonti');
  assert.equal(onMac.hosts, '/etc/hosts');
  assert.equal(onMac.log, '/Users/ada/.fonti/logs/service-console.log');
  assert.ok(!onMac.root.startsWith(onMac.home) && !onWindows.root.startsWith(onWindows.home));
});

test('the hosts file gets one block that points the name at this computer', () => {
  const before = '# Copyright\r\n127.0.0.1 localhost\r\n';

  const after = withHostsBlock(before, 'www.fonti.com');

  assert.equal(after, `${before}# >>> fonti: added by scripts/install.mjs, removed by scripts/uninstall.mjs\r\n127.0.0.1 www.fonti.com\r\n::1 www.fonti.com\r\n# <<< fonti\r\n`);
  assert.equal(hostsName(after), 'www.fonti.com');
  assert.equal(hostsName(before), null);
});

test('installing again, or with another name, leaves one block', () => {
  const once = withHostsBlock('127.0.0.1 localhost', 'www.fonti.com');

  assert.equal(withHostsBlock(once, 'www.fonti.com'), once);
  const renamed = withHostsBlock(once, 'fonti.test');
  assert.equal(hostsName(renamed), 'fonti.test');
  assert.equal(renamed.match(/>>> fonti/g).length, 1);
  assert.ok(!renamed.includes('www.fonti.com'));
});

test('removing the block leaves every other line as it was', () => {
  for (const before of ['', '127.0.0.1 localhost\n', '127.0.0.1 localhost', '# a\r\n\r\n10.0.0.2 nas\r\n']) {
    const rest = withoutHostsBlock(withHostsBlock(before, 'www.fonti.com'));
    assert.equal(rest.trimEnd(), before.trimEnd());
    assert.ok(rest.startsWith(before));
  }

  const between = `127.0.0.1 a\n${withHostsBlock('', 'www.fonti.com')}127.0.0.1 b\n`;
  assert.equal(withoutHostsBlock(between), '127.0.0.1 a\n127.0.0.1 b\n');
});

test('a block that was never closed is left alone', () => {
  const broken = '127.0.0.1 localhost\n# >>> fonti\n127.0.0.1 www.fonti.com\n10.0.0.2 nas\n';

  assert.equal(withoutHostsBlock(broken), broken);
});

test('a line that already sends the name elsewhere is found', () => {
  assert.equal(hostsConflict('10.0.0.5 intranet WWW.Fonti.com # office\n', 'www.fonti.com'), '10.0.0.5 intranet WWW.Fonti.com # office');
  assert.equal(hostsConflict('# 10.0.0.5 www.fonti.com\n127.0.0.1 www.fonti.com\n', 'www.fonti.com'), null);
  assert.equal(hostsConflict(withHostsBlock('10.0.0.5 other.example\n', 'www.fonti.com'), 'www.fonti.com'), null);
});

test('only a host name with a dot is taken as a name', () => {
  for (const name of ['www.fonti.com', 'fonti.test', 'a-b.example']) {
    assert.ok(validName(name), name);
  }

  for (const name of ['localhost', '127.0.0.1', 'fonti', 'www.fonti.com:80', 'www fonti.com', 'a.com\n10.0.0.1 b', '-a.com', '', null]) {
    assert.ok(!validName(name), String(name));
  }

  assert.throws(() => withHostsBlock('', '127.0.0.1 evil'), /not a host name/);
});

test('on Windows Fonti listens on the port in the address, which is left out when it is 80', () => {
  const planned = windowsPlan();

  assert.equal(planned.address, 'https://www.fonti.com');
  assert.deepEqual([planned.listenPort, planned.forward], [80, false]);
  assert.deepEqual(planned.serveArgs, ['serve', '--port', '80', '--name', 'www.fonti.com', '--https', '443', '--no-open', '--link-file', 'C:\\Users\\Ada\\.fonti\\sign-in-link']);
  assert.equal(windowsPlan({ port: 8080 }).address, 'http://www.fonti.com:8080');
});

test('on macOS a port below 1024 is forwarded to the port Fonti listens on', () => {
  const planned = macPlan();

  assert.deepEqual([planned.listenPort, planned.forward], [4590, true]);
  assert.deepEqual(planned.serveArgs.slice(0, 7), ['serve', '--port', '4590', '--name', 'www.fonti.com:80', '--https', '4591:443']);
  assert.equal(forwardRules(80, 4590),
    'rdr pass on lo0 inet proto tcp from any to 127.0.0.1 port 80 -> 127.0.0.1 port 4590\nrdr pass on lo0 inet6 proto tcp from any to ::1 port 80 -> ::1 port 4590\n');
  const high = macPlan({ port: 8080 });
  assert.deepEqual([high.listenPort, high.forward, high.address], [8080, false, 'http://www.fonti.com:8080']);
  assert.deepEqual(high.serveArgs.slice(0, 5), ['serve', '--port', '8080', '--name', 'www.fonti.com']);
});

test('without a port the address is https, on 443 beside 80, and with a port it stays http', () => {
  const onWindowsPlan = windowsPlan();
  const onMacPlan = macPlan({ listenPort: 4592, secureListenPort: 4595 });

  assert.deepEqual([onWindowsPlan.secure, onWindowsPlan.securePort, onWindowsPlan.address], [true, 443, 'https://www.fonti.com']);
  assert.deepEqual([onMacPlan.secure, onMacPlan.securePort, onMacPlan.address], [true, 4595, 'https://www.fonti.com']);
  assert.ok(onMacPlan.serveArgs.join(' ').includes('--port 4592 --name www.fonti.com:80 --https 4595:443'));
  assert.equal(forwardRules(80, 4592, 4595),
    'rdr pass on lo0 inet proto tcp from any to 127.0.0.1 port 80 -> 127.0.0.1 port 4592\nrdr pass on lo0 inet6 proto tcp from any to ::1 port 80 -> ::1 port 4592\n'
    + 'rdr pass on lo0 inet proto tcp from any to 127.0.0.1 port 443 -> 127.0.0.1 port 4595\nrdr pass on lo0 inet6 proto tcp from any to ::1 port 443 -> ::1 port 4595\n');
  for (const high of [windowsPlan({ port: 8080 }), macPlan({ port: 8080 })]) {
    assert.deepEqual([high.secure, high.securePort, high.address], [false, null, 'http://www.fonti.com:8080']);
    assert.ok(!high.serveArgs.includes('--https'));
  }

  assert.throws(() => macPlan({ listenPort: 4590, secureListenPort: 4590 }), /HTTPS port/);
  assert.doesNotThrow(() => checkStep({ step: 'forward-install', service: 'Fonti', from: 80, to: 4590, secureTo: 4591 }));
  assert.throws(() => checkStep({ step: 'forward-install', service: 'Fonti', from: 80, to: 4590, secureTo: '4591; rm' }), /not a step/);
});

test('only this account is told to trust the certificate, by commands that name it and nothing else', () => {
  const print = 'A'.repeat(40);
  const windowsFile = onWindows.certificate('WWW.fonti.com');
  const macFile = onMac.certificate('www.fonti.com');

  assert.equal(windowsFile, 'C:\\Users\\Ada\\.fonti\\certificates\\www.fonti.com.crt');
  assert.equal(macFile, '/Users/ada/.fonti/certificates/www.fonti.com.crt');
  assert.deepEqual(trustCommands({ platform: 'win32', file: windowsFile, print, name: 'www.fonti.com' }), {
    check: [['certutil', ['-user', '-verifystore', 'Root', print]]],
    add: [['certutil', ['-user', '-addstore', 'Root', windowsFile]]],
    remove: [['certutil', ['-user', '-delstore', 'Root', print]]],
  });
  assert.deepEqual(trustCommands({ platform: 'darwin', file: macFile, print, name: 'www.fonti.com', keychain: onMac.keychain }), {
    check: [['security', ['verify-cert', '-c', macFile, '-p', 'ssl', '-s', 'www.fonti.com']]],
    add: [['security', ['add-trusted-cert', '-r', 'trustRoot', '-p', 'ssl', '-k', '/Users/ada/Library/Keychains/login.keychain-db', macFile]]],
    remove: [['security', ['remove-trusted-cert', macFile]], ['security', ['delete-certificate', '-Z', print, '/Users/ada/Library/Keychains/login.keychain-db']]],
  });
  for (const bad of ['', 'abc', `${print}0`, '*', 'www.fonti.com']) {
    assert.throws(() => trustCommands({ platform: 'win32', file: windowsFile, print: bad, name: 'www.fonti.com' }), /not a certificate Fonti made/);
  }

  assert.equal(fingerprint(join(scripts, 'no-such-file.crt')), null);
  assert.equal(fingerprint(join(scripts, 'install.mjs')), null);
});

test('the Windows task starts Fonti at sign-in, as that person, unseen, and again after it fails', () => {
  const task = taskXml(windowsPlan(), { SystemRoot: 'C:\\Windows' });

  assert.match(task, /<LogonTrigger>\s*<Enabled>true<\/Enabled>\s*<UserId>DESK\\Ada<\/UserId>/);
  assert.match(task, /<RunLevel>LeastPrivilege<\/RunLevel>/);
  assert.match(task, /<RestartOnFailure>\s*<Interval>PT1M<\/Interval>/);
  assert.match(task, /<ExecutionTimeLimit>PT0S<\/ExecutionTimeLimit>/);
  assert.match(task, /<Command>C:\\Windows\\System32\\conhost\.exe<\/Command>/);
  assert.equal(windowsArguments(windowsPlan()),
    '--headless cmd.exe /d /s /c "set "FONTI_HOME=C:\\Users\\Ada\\.fonti"&& "C:\\Users\\Ada\\AppData\\Local\\Fonti\\app\\fonti.exe" '
    + 'serve --port 80 --name www.fonti.com --https 443 --no-open --link-file "C:\\Users\\Ada\\.fonti\\sign-in-link" > "C:\\Users\\Ada\\.fonti\\logs\\service-console.log" 2>&1"');
  assert.ok(task.includes('&amp;&amp;') && !task.includes('"&&'));
});

test('a Windows folder that a command line would misread is refused', () => {
  const where = { ...onWindows, home: 'C:\\Users\\A&B\\.fonti' };

  assert.throws(() => taskXml(plan({ platform: 'win32', user: 'DESK\\Ada', where })), /cannot start Fonti from a folder/);
});

test('the macOS agent starts Fonti at login through the login shell, keeps it running and names its data folder', () => {
  const agent = agentPlist(macPlan());

  assert.match(agent, /<key>Label<\/key>\s*<string>com\.fonti\.serve<\/string>/);
  assert.match(agent, /<string>\/bin\/zsh<\/string>\s*<string>-lc<\/string>\s*<string>exec &quot;\$0&quot; &quot;\$@&quot;<\/string>\s*<string>\/Users\/ada\/Library\/Application Support\/Fonti\/app\/fonti<\/string>\s*<string>serve<\/string>/);
  assert.match(agent, /<key>RunAtLoad<\/key>\s*<true\/>\s*<key>KeepAlive<\/key>\s*<true\/>/);
  assert.match(agent, /<key>FONTI_HOME<\/key>\s*<string>\/Users\/ada\/\.fonti<\/string>/);
  assert.match(agentPlist(macPlan({ shell: '/opt/homebrew/bin/fish' })), /<string>\/bin\/zsh<\/string>\s*<string>-lc<\/string>/);
});

test('the macOS port forward is loaded when the computer starts', () => {
  const daemon = forwardPlist('Fonti');

  assert.deepEqual(labels('Fonti'), { agent: 'com.fonti.serve', forward: 'com.fonti.forward', anchor: 'com.apple/fonti' });
  assert.match(daemon, /\/sbin\/pfctl -a com\.apple\/fonti -f \/etc\/pf\.anchors\/com\.fonti\.forward; \/sbin\/pfctl -E/);
  assert.match(daemon, /<key>RunAtLoad<\/key>\s*<true\/>/);
});

test('an administrator is asked for known steps with safe values only', () => {
  const task = {
    step: 'task-create', service: 'Fonti', user: 'DESK\\Ada', name: 'www.fonti.com', port: 80, listenPort: 80,
    home: onWindows.home, command: onWindows.command, linkFile: onWindows.linkFile, log: onWindows.log,
  };
  for (const step of [{ step: 'hosts-add', name: 'www.fonti.com' }, { step: 'hosts-remove' }, task, { step: 'task-delete', service: 'Fonti' },
    { step: 'forward-install', service: 'Fonti', from: 80, to: 4590 }, { step: 'forward-remove', service: 'Fonti' }]) {
    checkStep(step);
  }

  for (const step of [null, {}, { step: 'run', command: 'calc' }, { step: 'hosts-add', name: 'a.com\n1.2.3.4 bank.example' }, { ...task, command: 'C:\\x" & calc & "' },
    { ...task, user: 'a"b' }, { step: 'task-delete', service: '..\\Other' }, { step: 'forward-install', service: 'Fonti', from: '80; rm', to: 4590 }]) {
    assert.throws(() => checkStep(step), /not a step/, JSON.stringify(step));
  }
});

test('install.mjs as an administrator does the steps it is given, and refuses any other', () => {
  const folder = mkdtempSync(join(tmpdir(), 'fonti-steps-'));
  try {
    const hosts = join(folder, 'hosts');
    const steps = join(folder, 'steps.json');
    const asAdministrator = (wanted) => {
      writeFileSync(steps, JSON.stringify(wanted));
      return spawnSync(process.execPath, [join(scripts, 'install.mjs'), '--as-administrator', steps], { encoding: 'utf8', env: { ...process.env, FONTI_HOSTS_FILE: hosts } });
    };
    writeFileSync(hosts, '127.0.0.1 localhost\n');

    assert.equal(asAdministrator([{ step: 'hosts-add', name: 'www.fonti.com' }]).status, 0);
    assert.equal(hostsName(readFileSync(hosts, 'utf8')), 'www.fonti.com');
    const refused = asAdministrator([{ step: 'hosts-remove' }, { step: 'run', command: 'calc' }]);
    assert.equal(refused.status, 1);
    assert.match(refused.stderr, /not a step/);
    assert.equal(hostsName(readFileSync(hosts, 'utf8')), 'www.fonti.com');
    assert.match(readFileSync(`${steps}.failed`, 'utf8'), /not a step/);
    assert.equal(asAdministrator([{ step: 'hosts-remove' }]).status, 0);
    assert.equal(readFileSync(hosts, 'utf8'), '127.0.0.1 localhost\n');
  } finally {
    rmSync(folder, { recursive: true, force: true });
  }
});

test('the record of an install is read back, and a damaged one counts as none', () => {
  const folder = mkdtempSync(join(tmpdir(), 'fonti-record-'));
  try {
    const where = { root: join(folder, 'Fonti'), record: join(folder, 'Fonti', 'install.json') };
    assert.equal(readRecord(where), null);

    writeRecord(where, { name: 'www.fonti.com', port: 80, listenPort: 4590, service: 'Fonti', address: 'http://www.fonti.com' });
    assert.equal(readRecord(where).address, 'http://www.fonti.com');

    writeRecord(where, { name: 'www.fonti.com', port: 80, listenPort: 80, secure: true, securePort: 443, service: 'Fonti', address: 'https://www.fonti.com' });
    assert.equal(readRecord(where).securePort, 443);

    writeFileSync(where.record, '{"name":"www.fonti.com"');
    assert.equal(readRecord(where), null);
  } finally {
    rmSync(folder, { recursive: true, force: true });
  }
});

test('the scripts say how they are used, and refuse what they do not know', () => {
  for (const [script, flag] of [['install.mjs', '--status'], ['uninstall.mjs', '--purge']]) {
    const help = spawnSync(process.execPath, [join(scripts, script), '--help'], { encoding: 'utf8' });
    assert.equal(help.status, 2);
    assert.ok(help.stderr.startsWith(`Usage: node scripts/${script}`) && help.stderr.includes(flag));
    const unknown = spawnSync(process.execPath, [join(scripts, script), '--everything'], { encoding: 'utf8' });
    assert.equal(unknown.status, 2);
    assert.match(unknown.stderr, /^Unknown argument: --everything/);
  }

  const name = spawnSync(process.execPath, [join(scripts, 'install.mjs'), '--name', '127.0.0.1'], { encoding: 'utf8' });
  assert.equal(name.status, 2);
  assert.match(name.stderr, /^The name must be a host name with a dot, such as www\.fonti\.com\./);
});

test('L2-083 with ports 80 and 443 held by another program, the name leads to loopback addresses of its own, and only they are forwarded', () => {
  const hosts = withHostsBlock('127.0.0.1 localhost\n', 'fonti.local', true);
  assert.match(hosts, /^127\.0\.0\.70 fonti\.local$/m);
  assert.match(hosts, /^fd66:6f6e:7469::1 fonti\.local$/m);
  assert.equal(hostsName(hosts), 'fonti.local');
  assert.equal(hostsConflict(hosts, 'fonti.local'), null);
  assert.equal(withHostsBlock(hosts, 'fonti.local', true), hosts);
  assert.notEqual(withHostsBlock(hosts, 'fonti.local', false), hosts);

  const rules = forwardRules(80, 4590, 4591, true);
  assert.equal(rules, [
    'rdr pass on lo0 inet proto tcp from any to 127.0.0.70 port 80 -> 127.0.0.1 port 4590',
    'rdr pass on lo0 inet6 proto tcp from any to fd66:6f6e:7469::1 port 80 -> ::1 port 4590',
    'rdr pass on lo0 inet proto tcp from any to 127.0.0.70 port 443 -> 127.0.0.1 port 4591',
    'rdr pass on lo0 inet6 proto tcp from any to fd66:6f6e:7469::1 port 443 -> ::1 port 4591',
    '',
  ].join('\n'));
  assert.match(forwardPlist('Fonti', true), /ifconfig lo0 alias 127\.0\.0\.70 up; \/sbin\/ifconfig lo0 inet6 fd66:6f6e:7469::1 prefixlen 128 alias; \/sbin\/pfctl/);
  assert.ok(!forwardPlist('Fonti').includes('ifconfig'));
  checkStep({ step: 'hosts-add', name: 'fonti.local', own: true });
  checkStep({ step: 'forward-install', service: 'Fonti', from: 80, to: 4590, secureTo: 4591, own: true });
  assert.throws(() => checkStep({ step: 'hosts-add', name: 'fonti.local', own: 'yes' }));
});
