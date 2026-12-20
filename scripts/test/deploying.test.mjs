// Acceptance Test
// Traces to: L2-088, L2-089, L2-083
// Description: what install.mjs writes on macOS for the fonti command in a terminal and for the agent
// that deploys each change to main, and the command macOS's password window runs. Nothing here starts anything.
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { chmodSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test } from 'node:test';
import { cliFile, cliScript, deployLabel, deployPlist, isOurCli, shellQuote, watchedPaths, workerLabel, workerPlist } from '../deploying.mjs';
import { ADMIN_PROMPT, adminCommand } from '../installing.mjs';

const unix = process.platform !== 'win32';

test('L2-089 the fonti command goes in ~/.local/bin and runs the installed build on its data folder', () => {
  assert.equal(cliFile('/Users/ada'), '/Users/ada/.local/bin/fonti');
  const script = cliScript('/Users/ada/Library/Application Support/Fonti/app/fonti', '/Users/ada/.fonti');
  assert.ok(script.startsWith('#!/bin/sh\n'));
  assert.ok(isOurCli(script));
  assert.ok(!isOurCli('#!/bin/sh\nexec something-else "$@"\n'));
});

test('L2-089 the fonti command passes every argument on as it is, and FONTI_HOME wins over the default', { skip: !unix }, () => {
  const folder = mkdtempSync(join(tmpdir(), "fonti cli's test-"));
  try {
    const fake = join(folder, "app's fonti");
    writeFileSync(fake, '#!/bin/sh\nprintf "%s|" "$FONTI_HOME" "$@"\n', { mode: 0o755 });
    const cli = join(folder, 'fonti');
    writeFileSync(cli, cliScript(fake, '/data/"$x`'), { mode: 0o755 });
    chmodSync(cli, 0o755);
    const env = { PATH: process.env.PATH };
    assert.equal(spawnSync(cli, ['run', 'a b', "it's"], { encoding: 'utf8', env }).stdout, '/data/"$x`|run|a b|it\'s|');
    assert.equal(spawnSync(cli, ['serve'], { encoding: 'utf8', env: { ...env, FONTI_HOME: '/elsewhere' } }).stdout, '/elsewhere|serve|');
  } finally {
    rmSync(folder, { recursive: true, force: true });
  }
});

test('L2-088 the deploy agent runs at login, when the remote branches move, and every five minutes, through the login shell', () => {
  const plist = deployPlist({
    service: 'Fonti', shell: '/bin/zsh', node: '/usr/local/bin/node', script: '/Users/ada/Library/Application Support/Fonti/scripts/deploy.mjs',
    checkout: '/Users/ada/fonti', log: '/Users/ada/.fonti/logs/deploy.log',
  });
  assert.equal(deployLabel('Fonti'), 'com.fonti.deploy');
  assert.match(plist, /<string>com\.fonti\.deploy<\/string>/);
  assert.match(plist, /<string>\/bin\/zsh<\/string>\n {4}<string>-lc<\/string>/);
  assert.match(plist, /<string>--checkout<\/string>\n {4}<string>\/Users\/ada\/fonti<\/string>/);
  assert.deepEqual(watchedPaths('/Users/ada/fonti'), ['/Users/ada/fonti/.git/refs/remotes/origin', '/Users/ada/fonti/.git/packed-refs']);
  for (const watched of watchedPaths('/Users/ada/fonti')) {
    assert.ok(plist.includes(`<string>${watched}</string>`));
  }
  assert.match(plist, /<key>StartInterval<\/key>\n {2}<integer>300<\/integer>/);
  assert.match(plist, /<key>RunAtLoad<\/key>\n {2}<true\/>/);
  assert.ok(!plist.includes('KeepAlive'), 'a deploy ends when it is done');
});

test('L2-095 fonti agent runs in the login session at login and whenever it ends, through the login shell, against the installed address', () => {
  const plist = workerPlist({
    service: 'Fonti', shell: '/bin/zsh', command: '/Users/ada/Library/Application Support/Fonti/app/fonti',
    home: '/Users/ada/.fonti', server: 'https://fonti.local', log: '/Users/ada/.fonti/logs/agent.log',
  });
  assert.equal(workerLabel('Fonti'), 'com.fonti.agent');
  assert.match(plist, /<string>com\.fonti\.agent<\/string>/);
  assert.match(plist, /<string>\/bin\/zsh<\/string>\n {4}<string>-lc<\/string>/);
  assert.match(plist, /<string>agent<\/string>\n {4}<string>--server<\/string>\n {4}<string>https:\/\/fonti\.local<\/string>/);
  assert.match(plist, /<key>LimitLoadToSessionType<\/key>\n {2}<string>Aqua<\/string>/);
  assert.match(plist, /<key>KeepAlive<\/key>\n {2}<true\/>/);
  assert.match(plist, /<key>FONTI_HOME<\/key>\n {4}<string>\/Users\/ada\/\.fonti<\/string>/);
  assert.match(plist, /<key>StandardErrorPath<\/key>\n {2}<string>\/Users\/ada\/\.fonti\/logs\/agent\.log<\/string>/);
  assert.ok(!/ANTHROPIC/.test(plist), 'it needs no API key');
});

test('L2-083 without a terminal, macOS asks for the password in its own window, for install.mjs and the steps file only', { skip: !unix }, () => {
  const command = adminCommand('/usr/local/bin/node', "/Users/o'neil/fonti/scripts/install.mjs", '/tmp/fonti-install-x/steps.json');
  const words = spawnSync('/bin/sh', ['-c', `printf '%s\\n' ${command}`], { encoding: 'utf8' }).stdout.trim().split('\n');
  assert.deepEqual(words, ['/usr/local/bin/node', "/Users/o'neil/fonti/scripts/install.mjs", '--as-administrator', '/tmp/fonti-install-x/steps.json']);
  assert.match(ADMIN_PROMPT, /system attribute "FONTI_ELEVATE_COMMAND"/);
  assert.match(ADMIN_PROMPT, /with administrator privileges/);
  assert.equal(shellQuote("a'b"), "'a'\\''b'");
});
