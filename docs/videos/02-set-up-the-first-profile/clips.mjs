// The real screens this video walks through. Recorded by _build/record.mjs.
import { mkdirSync } from 'node:fs';
import { join, parse } from 'node:path';

const repository = 'https://github.com/QuinntyneBrown/fonti';
// A short path outside every checkout, with a data folder of its own, so that recording changes nothing else.
const demo = join(parse(process.cwd()).root, 'fonti-demo-02');
mkdirSync(demo, { recursive: true });
const data = join(demo, `data-${Date.now()}`);
const entry = (page, name) => page.locator('table[aria-labelledby="folders-and-files"] a:visible', { hasText: name }).first();

export const clips = [
  {
    name: 'profile', kind: 'browser', title: 'github.com',
    run: async ({ page, open, hold, click, scroll, look }) => {
      await open(repository);
      await hold(1);
      await click(entry(page, /^profiles$/), () => page.waitForURL(/tree\/main\/profiles/));
      await hold(0.5);
      await click(entry(page, /^gta-pregnancy-early-years\.json$/), () => page.waitForURL(/early-years\.json$/));
      look(760, 520, 1.5);
      await hold(4);
      await scroll(460, 3);
      await hold(2);
    },
  },
  {
    name: 'searches', kind: 'browser', title: 'github.com',
    run: async ({ open, hold, scroll, look }) => {
      await open(`${repository}/blob/main/profiles/gta-pregnancy-early-years.json`);
      look(760, 520, 1.5);
      await scroll(1330, 2);
      await hold(4);
    },
  },
  {
    name: 'source', kind: 'browser', title: 'open.toronto.ca',
    run: async ({ page, open, hold, click, scroll, look }) => {
      await open('https://open.toronto.ca/dataset/earlyon-child-and-family-centres/');
      look(0, 330, 1.12);
      await hold(3.5);
      await scroll(560, 1.6);
      await click(page.getByText('EarlyON Child and Family Centres Locations - JSON').first());
      look(0, 480, 1.12);
      await hold(1);
      await scroll(330, 1.4);
      await hold(3);
    },
  },
  {
    name: 'command', kind: 'terminal', title: 'PowerShell', cwd: demo,
    env: { FONTI_HOME: data, DOTNET_NOLOGO: '1', DOTNET_CLI_TELEMETRY_OPTOUT: '1', PATH: `${join(demo, 'bin')};${process.env.PATH}` },
    before: [
      `if (-not (Test-Path fonti)) { git clone -q ${repository}.git } else { git -C fonti pull -q }`,
      'cd fonti',
      'dotnet publish src/backend/Fonti.Cli -o ../bin -v quiet',
    ],
    run: async ({ hold, run, look }) => {
      look(0, 0, 1.18);
      await hold(0.5);
      await run('fonti profiles', { seconds: 1 });
      await hold(3.5);
      await run('ls $env:FONTI_HOME/profiles -Name', { seconds: 0.5 });
      await hold(2);
      await run('$file = "$env:FONTI_HOME/profiles/gta-pregnancy-early-years.json"', { seconds: 0.2 });
      await run('(Get-Content $file) -replace \'in the GTA",\', \'near me",\' | Set-Content $file', { seconds: 0.4 });
      await run('fonti profiles', { seconds: 1 });
      await hold(3);
    },
  },
  {
    name: 'tests', kind: 'terminal', title: 'PowerShell', cwd: demo, env: { DOTNET_NOLOGO: '1', DOTNET_CLI_TELEMETRY_OPTOUT: '1' },
    before: ['cd fonti', 'dotnet build tests/Fonti.Infrastructure.Tests -v quiet'],
    run: async ({ hold, run, look }) => {
      look(0, 0, 1.25);
      await hold(0.4);
      await run('dotnet test tests/Fonti.Infrastructure.Tests --no-build --filter FirstProfile', { seconds: 3 });
      await hold(3);
    },
  },
];
