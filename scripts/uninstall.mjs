// Removes the Fonti that install.mjs installed (L2-084): its name from the hosts file, the entry
// that starts it, the trust in its certificate, and its build. The data folder stays, unless --purge is given and confirmed.
//
// It copes with: Fonti not installed, an install that was interrupted, permission that is refused,
// and a Fonti that does not stop.
import { spawnSync } from 'node:child_process';
import { existsSync, readFileSync, rmSync } from 'node:fs';
import { homedir } from 'node:os';
import { join } from 'node:path';
import { createInterface } from 'node:readline/promises';
import {
  DEFAULT_SERVICE, InstallError, agentFile, distrust, forwardFiles, hostsName, performAll, places, readRecord, stopInstalled,
} from './installing.mjs';
import { cliFile, deployLabel, isOurCli, workerLabel } from './deploying.mjs';
import { sleep, windows } from './serving.mjs';

const USAGE = `Usage: node scripts/uninstall.mjs [--purge]

  --purge   Also delete the data folder: the catalog, adapters, output and logs. You are asked first.

Stops Fonti and removes its name from the hosts file, the entry that starts it, the trust in its
certificate and its build, and on macOS the fonti command and the agent that deploys main.
Changing the hosts file needs an administrator: you are asked once. Without --purge the data stays.`;

const args = process.argv.slice(2);
if (args.some((arg) => arg !== '--purge')) {
  const help = args.some((arg) => ['--help', '-h'].includes(arg));
  console.error(help ? USAGE : `Unknown argument: ${args.filter((arg) => arg !== '--purge').join(' ')}\n${USAGE}`);
  process.exit(2);
}

const where = places();
const record = readRecord(where);
const service = record?.service ?? (process.env.FONTI_SERVICE?.trim() || DEFAULT_SERVICE);
const home = record?.home ?? where.home;

function fail(message) {
  console.error(message);
  process.exit(1);
}

async function remove(folder) {
  for (let attempt = 1; ; attempt++) {
    try {
      rmSync(folder, { recursive: true, force: true });
      return;
    } catch (problem) {
      if (attempt === 5) {
        throw new InstallError(`${folder} could not be removed: ${problem.message}`);
      }

      await sleep(1000 * attempt);
    }
  }
}

async function purge() {
  if (!existsSync(home)) {
    console.log(`There is no data folder at ${home}`);
    return;
  }

  if (!process.stdin.isTTY) {
    fail(`The data folder was kept: --purge asks before it deletes, and there is nobody to ask. It is ${home}`);
  }

  const terminal = createInterface({ input: process.stdin, output: process.stdout });
  const answer = await terminal.question(`Delete ${home} and everything Fonti collected? This cannot be undone. Type "delete" to confirm: `);
  terminal.close();
  if (answer.trim() !== 'delete') {
    console.log(`The data folder was kept: ${home}`);
    return;
  }

  await remove(home);
  console.log(`Deleted ${home}`);
}

try {
  const hosts = existsSync(where.hosts) ? readFileSync(where.hosts, 'utf8') : '';
  const blocked = hosts.includes('# >>> fonti');
  if (!record && !blocked && !existsSync(where.root)) {
    console.log('Fonti is not installed.');
  } else {
    // What may need an administrator comes first: if it is refused, Fonti is still installed and running.
    const wanted = [
      (hostsName(hosts) !== null || blocked) && { step: 'hosts-remove' },
      windows && { step: 'task-delete', service },
      !windows && existsSync(forwardFiles(service).daemon) && { step: 'forward-remove', service },
    ].filter(Boolean);
    if (!performAll(wanted)) {
      fail("Fonti was not removed: it needs an administrator's permission for the hosts file. It is still installed.");
    }

    if (record && !(await stopInstalled(record))) {
      fail('Fonti did not stop, so its files were kept. Restart the computer, or end the fonti process, and run this again.');
    }

    if (!windows) {
      rmSync(agentFile(where, service), { force: true });
      // Nothing deploys to it any more (L2-088), and the fonti command it put on the PATH goes with it (L2-089).
      for (const label of [deployLabel(service), workerLabel(service)]) {
        spawnSync('launchctl', ['bootout', `gui/${process.getuid()}/${label}`], { stdio: 'ignore' });
        rmSync(join(where.agents, `${label}.plist`), { force: true });
      }
      const cli = cliFile(homedir());
      if (existsSync(cli) && isOurCli(readFileSync(cli, 'utf8'))) {
        rmSync(cli, { force: true });
      }
    }

    if (record?.certificate) {
      // The name no longer leads here, so nothing should vouch for it. Windows asks before it removes it.
      distrust(where, record.name, record.certificate);
    }

    rmSync(where.linkFile, { force: true });
    await remove(where.root);
    if (record?.deployFrom && existsSync(record.deployFrom)) {
      // The worktree deploys were built in was inside the install folder.
      spawnSync('git', ['worktree', 'prune'], { cwd: record.deployFrom, stdio: 'ignore' });
    }
    console.log(`Fonti is removed${record ? `: ${record.address} no longer opens it, and nothing starts it` : ''}.`);
    if (!args.includes('--purge')) {
      console.log(`Your data is kept in ${home}\nInstall Fonti again and it is all there. To delete it too: node scripts/uninstall.mjs --purge`);
    }
  }

  if (args.includes('--purge')) {
    await purge();
  }

  process.exit(0);
} catch (problem) {
  fail(problem instanceof InstallError ? problem.message : `${problem.stack ?? problem}`);
}
