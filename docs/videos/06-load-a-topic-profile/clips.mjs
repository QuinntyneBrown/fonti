// The real screens this video walks through. Recorded by _build/record.mjs, in this order.
import { spawn } from 'node:child_process';
import { existsSync, mkdirSync } from 'node:fs';
import { join, parse } from 'node:path';

const repository = 'https://github.com/QuinntyneBrown/fonti';
// A short path outside every checkout, with a data folder of its own, so that recording changes nothing else.
const demo = join(parse(process.cwd()).root, 'fonti-demo-06');
// A new, empty data folder each time, with a two-letter name so that each line fits the terminal.
let data;
do data = join(demo, Math.random().toString(36).slice(2, 4)); while (existsSync(data));
mkdirSync(data, { recursive: true });
const shell = { DOTNET_NOLOGO: '1', DOTNET_CLI_TELEMETRY_OPTOUT: '1' };
const env = { ...shell, FONTI_HOME: data, PATH: `${join(demo, 'bin')};${process.env.PATH}` };
const profile = 'profiles/gta-pregnancy-early-years.json';

// Each browser clip has a browser of its own, so it starts fonti serve and signs in with the link it prints.
async function signIn(page, open) {
  const server = spawn(join(demo, 'bin', 'fonti.exe'), ['serve', '--no-open', '--json'], { env: { ...process.env, ...env } });
  const link = await new Promise((done, fail) => {
    let text = '';
    server.stdout.on('data', (chunk) => {
      text += chunk;
      const found = text.match(/"signIn"\s*:\s*"([^"]+)"/);
      if (found) done(found[1]);
    });
    server.on('exit', (code) => fail(new Error(`fonti serve exited with ${code}`)));
  });
  await open(link);
  await page.waitForURL((url) => !url.pathname.startsWith('/sign-in'));
  await page.getByRole('heading', { name: 'Dashboard' }).first().waitFor();
  return server;
}

export const clips = [
  {
    name: 'load', kind: 'terminal', title: 'PowerShell', cwd: data, env,
    before: [
      `cd ${demo}`,
      `if (-not (Test-Path fonti)) { git clone -q ${repository}.git } else { git -C fonti pull -q }`,
      // The web interface is built first, so that fonti serve hosts it.
      'npm ci --prefix fonti/src/frontend --silent',
      'npm run build --prefix fonti/src/frontend --silent',
      'dotnet publish fonti/src/backend/Fonti.Cli -o bin -v quiet',
      `cd ${data}`,
    ],
    run: async ({ hold, run, look }) => {
      look(0, 0, 1);
      await hold(0.5);
      await run('fonti profiles', { seconds: 1 });
      await hold(4);
      await run('fonti profile gta-pregnancy-early-years', { seconds: 1 });
      await hold(9);
    },
  },
  {
    name: 'screen', kind: 'browser', title: '127.0.0.1:4590',
    run: async ({ page, open, hold, click, scroll, look }) => {
      const server = await signIn(page, open);
      try {
        await click(page.getByRole('link', { name: 'Profiles' }).first(), () => page.waitForURL(/profiles$/));
        look(720, 405, 1);
        await hold(2.5);
        await click(page.getByRole('link', { name: 'Pregnancy and the early years in the GTA' }).first(), () => page.waitForURL(/profiles\/gta/));
        await hold(3);
        await scroll(700, 2.5);
        await hold(3);
        await scroll(900, 2.5);
        await hold(3);
      } finally {
        server.kill();
      }
    },
  },
  {
    name: 'broken', kind: 'terminal', title: 'PowerShell', cwd: data, env,
    run: async ({ hold, run, look }) => {
      look(0, 0, 1);
      await hold(0.5);
      // Two mistakes, as an edit by hand might make them: a word for a number, and a blank time zone.
      await run(`(Get-Content ${profile}) -replace '"oldestAge": 3', '"oldestAge": "three"' -replace 'America/Toronto', '' | Set-Content ${profile}`, { seconds: 0.5 });
      await hold(2.5);
      await run('fonti profiles', { seconds: 1 });
      await hold(7);
    },
  },
  {
    name: 'problems', kind: 'browser', title: '127.0.0.1:4590',
    run: async ({ page, open, hold, click, look }) => {
      const server = await signIn(page, open);
      try {
        await click(page.getByRole('link', { name: 'Profiles' }).first(), () => page.waitForURL(/profiles$/));
        look(720, 405, 1);
        await hold(3);
        await click(page.getByRole('link', { name: 'gta-pregnancy-early-years' }).first(), () => page.waitForURL(/profiles\/gta/));
        await hold(6);
      } finally {
        server.kill();
      }
    },
  },
  {
    name: 'tests', kind: 'terminal', title: 'PowerShell', cwd: join(demo, 'fonti'), env: shell,
    before: ['dotnet build tests/Fonti.Infrastructure.Tests -v quiet', 'dotnet build tests/Fonti.Cli.Tests -v quiet'],
    run: async ({ hold, run, look }) => {
      look(0, 0, 1);
      await hold(0.4);
      await run('dotnet test tests/Fonti.Infrastructure.Tests --no-build --filter ProfileFileTests', { seconds: 3 });
      await hold(2);
      await run('dotnet test tests/Fonti.Cli.Tests --no-build --filter "ProfileCommandTests|ProfilesCommandTests"', { seconds: 3 });
      await hold(3);
    },
  },
];
