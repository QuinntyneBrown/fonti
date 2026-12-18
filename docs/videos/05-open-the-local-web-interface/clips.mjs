// The real screens this video walks through. Recorded by _build/record.mjs, in this order.
import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, readFileSync } from 'node:fs';
import { join, parse } from 'node:path';

const repository = 'https://github.com/QuinntyneBrown/fonti';
// A short path outside every checkout, with a data folder of its own, so that recording changes nothing else.
const demo = join(parse(process.cwd()).root, 'fonti-demo-05');
// A new, empty data folder each time, with a two-letter name so that each line fits the terminal.
let data;
do data = join(demo, Math.random().toString(36).slice(2, 4)); while (existsSync(data));
mkdirSync(data, { recursive: true });
const shell = { DOTNET_NOLOGO: '1', DOTNET_CLI_TELEMETRY_OPTOUT: '1' };
const env = { ...shell, FONTI_HOME: data, PATH: `${join(demo, 'bin')};${process.env.PATH}` };
// The server the first clip starts keeps running for the next two, then is stopped.
const stop = () => execFileSync('pwsh', ['-NoProfile', '-Command', `Get-Process fonti -ErrorAction Ignore | Where-Object Path -eq '${join(demo, 'bin', 'fonti.exe')}' | Stop-Process`]);

export const clips = [
  {
    name: 'start', kind: 'terminal', title: 'PowerShell', cwd: data, env,
    before: [
      `cd ${demo}`,
      `if (-not (Test-Path fonti)) { git clone -q ${repository}.git } else { git -C fonti pull -q }`,
      // The web interface is built first, so that fonti serve hosts it.
      'npm ci --prefix fonti/src/frontend --silent',
      'npm run build --prefix fonti/src/frontend --silent',
      'dotnet publish fonti/src/backend/Fonti.Cli -o bin -v quiet',
      `cd ${data}`,
      'fonti config set contact https://github.com/QuinntyneBrown/fonti',
    ],
    run: async ({ hold, run, look }) => {
      look(0, 0, 1);
      await hold(0.5);
      // fonti serve runs in the background, so that this terminal stays free for the clips that follow.
      await run("Start-Process fonti 'serve --no-open' -WindowStyle Hidden -RedirectStandardOutput serve.txt", { seconds: 1 });
      await hold(5);
      await run('Get-Content serve.txt', { seconds: 0.5 });
      await hold(6);
    },
  },
  {
    name: 'signin', kind: 'browser', title: '127.0.0.1:4590',
    run: async ({ page, open, hold, look }) => {
      const link = readFileSync(join(data, 'serve.txt'), 'utf8').match(/http:\S+sign-in\?token=\S+/)[0];
      await open(link);
      await page.waitForURL((url) => !url.pathname.startsWith('/sign-in'));
      await page.getByRole('heading', { name: 'Dashboard' }).first().waitFor();
      look(720, 405, 1);
      await hold(6);
      // The same link again, without the session it made: it works only once.
      await page.context().clearCookies();
      await open(link);
      await page.waitForTimeout(1500);
      await hold(6);
    },
  },
  {
    name: 'guards', kind: 'terminal', title: 'PowerShell', cwd: data, env,
    run: async ({ hold, run, look }) => {
      look(0, 0, 1);
      await hold(0.5);
      await run('fonti serve --no-open', { seconds: 1 });
      await hold(3);
      await run('fonti serve --host 0.0.0.0', { seconds: 1 });
      await hold(4);
      await run('curl.exe -s -i http://127.0.0.1:4590/api/dashboard | Select-Object -First 1', { seconds: 0.5 });
      await hold(3.5);
      await run('curl.exe -s -i -H "Host: attacker.example" http://127.0.0.1:4590/ | Select-Object -First 1', { seconds: 0.5 });
      await hold(5);
      stop();
    },
  },
  {
    name: 'tests', kind: 'terminal', title: 'PowerShell', cwd: join(demo, 'fonti'), env: shell,
    before: ['dotnet build tests/Fonti.Cli.Tests -v quiet', 'dotnet build tests/Fonti.Api.Tests -v quiet'],
    run: async ({ hold, run, look }) => {
      look(0, 0, 1.25);
      await hold(0.4);
      await run('dotnet test tests/Fonti.Cli.Tests --no-build --filter ServeTests', { seconds: 3 });
      await hold(2);
      await run('dotnet test tests/Fonti.Api.Tests --no-build --filter WebSecurityTests', { seconds: 3 });
      await hold(3);
    },
  },
];
