// The real screens this video walks through. Recorded by _build/record.mjs.
import { spawn } from 'node:child_process';
import { existsSync, mkdirSync } from 'node:fs';
import { join, parse } from 'node:path';

const repository = 'https://github.com/QuinntyneBrown/fonti';
// A short path outside every checkout, with a data folder of its own, so that recording changes nothing else.
const demo = join(parse(process.cwd()).root, 'fonti-demo-04');
// A new, empty data folder each time, with a two-letter name so that each line fits the terminal.
let data;
do data = join(demo, Math.random().toString(36).slice(2, 4)); while (existsSync(data));
mkdirSync(data, { recursive: true });
const shell = { DOTNET_NOLOGO: '1', DOTNET_CLI_TELEMETRY_OPTOUT: '1' };
const fonti = join(demo, 'bin', 'fonti.exe');

export const clips = [
  {
    name: 'config', kind: 'terminal', title: 'PowerShell', cwd: data,
    env: { ...shell, FONTI_HOME: data, PATH: `${join(demo, 'bin')};${process.env.PATH}` },
    before: [
      `cd ${demo}`,
      `if (-not (Test-Path fonti)) { git clone -q ${repository}.git } else { git -C fonti pull -q }`,
      // The web interface is built first, so that fonti serve in the next clip hosts it.
      'npm ci --prefix fonti/src/frontend --silent',
      'npm run build --prefix fonti/src/frontend --silent',
      'dotnet publish fonti/src/backend/Fonti.Cli -o bin -v quiet',
      `cd ${data}`,
    ],
    run: async ({ hold, run, look }) => {
      look(0, 0, 1);
      await hold(0.5);
      await run('fonti discover "baby programs in Toronto"', { seconds: 1 });
      await hold(4);
      await run(`fonti config set contact ${repository}`, { seconds: 1 });
      await hold(3);
      await run('fonti config set delay 0', { seconds: 1 });
      await hold(3);
      await run('fonti config set delay 2', { seconds: 1 });
      await hold(2.5);
      await run('fonti config set modle claude-opus-5-5', { seconds: 1 });
      await hold(3.5);
      await run('fonti config set model-key-env sk-ant-not-a-real-key', { seconds: 1 });
      await hold(4.5);
      await run('Get-Content config.json', { seconds: 0.5 });
      await hold(5);
    },
  },
  {
    name: 'settings', kind: 'browser', title: '127.0.0.1:4590',
    run: async ({ page, open, hold, click, look }) => {
      // fonti serve, on the data folder the last clip set up, prints its one-time sign-in link.
      const server = spawn(fonti, ['serve', '--no-open', '--json'], { env: { ...process.env, ...shell, FONTI_HOME: data } });
      const link = await new Promise((done, fail) => {
        let text = '';
        server.stdout.on('data', (chunk) => {
          text += chunk;
          const found = text.match(/"signIn"\s*:\s*"([^"]+)"/);
          if (found) done(found[1]);
        });
        server.on('exit', (code) => fail(new Error(`fonti serve exited with ${code}`)));
      });
      try {
        await open(link);
        await page.waitForURL((url) => !url.pathname.startsWith('/sign-in'));
        await click(page.getByRole('link', { name: 'Settings' }).first(), () => page.waitForURL(/settings/));
        await page.getByLabel('Contact (required)').waitFor();
        look(720, 405, 1);
        await hold(4);
        const delay = page.getByLabel('Time between requests to one site, in seconds');
        await click(delay);
        await delay.fill('0');
        await hold(0.5);
        await click(page.getByRole('button', { name: /save/i }).first());
        await hold(3.5);
        await click(delay);
        await delay.fill('3');
        await hold(0.5);
        await click(page.getByRole('button', { name: /save/i }).first());
        await hold(4);
      } finally {
        server.kill();
      }
    },
  },
  {
    name: 'file', kind: 'terminal', title: 'PowerShell', cwd: data, env: { ...shell, FONTI_HOME: data },
    run: async ({ hold, run, look }) => {
      look(0, 0, 1.25);
      await hold(0.4);
      await run('Get-Content config.json', { seconds: 0.5 });
      await hold(5);
    },
  },
  {
    name: 'tests', kind: 'terminal', title: 'PowerShell', cwd: join(demo, 'fonti'), env: shell,
    before: ['dotnet build tests/Fonti.Cli.Tests -v quiet', 'dotnet build tests/Fonti.Api.Tests -v quiet'],
    run: async ({ hold, run, look }) => {
      look(0, 0, 1.25);
      await hold(0.4);
      await run('dotnet test tests/Fonti.Cli.Tests --no-build --filter ConfigSetTests', { seconds: 3 });
      await hold(2);
      await run('dotnet test tests/Fonti.Api.Tests --no-build --filter SettingsTests', { seconds: 3 });
      await hold(3);
    },
  },
];
