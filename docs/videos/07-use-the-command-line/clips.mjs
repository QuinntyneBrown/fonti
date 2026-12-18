// The real screens this video walks through. Recorded by _build/record.mjs, in this order.
import { existsSync, mkdirSync } from 'node:fs';
import { join, parse } from 'node:path';

const repository = 'https://github.com/QuinntyneBrown/fonti';
// A short path outside every checkout, with a data folder of its own, so that recording changes nothing else.
const demo = join(parse(process.cwd()).root, 'fonti-demo-07');
// A new, empty data folder each time, with a two-letter name so that each line fits the terminal.
let data;
do data = join(demo, Math.random().toString(36).slice(2, 4)); while (existsSync(data));
mkdirSync(data, { recursive: true });
const shell = { DOTNET_NOLOGO: '1', DOTNET_CLI_TELEMETRY_OPTOUT: '1' };
const env = { ...shell, FONTI_HOME: data, PATH: `${join(demo, 'bin')};${process.env.PATH}` };

export const clips = [
  {
    name: 'help', kind: 'terminal', title: 'PowerShell', cwd: data, env,
    before: [
      `cd ${demo}`,
      `if (-not (Test-Path fonti)) { git clone -q ${repository}.git } else { git -C fonti pull -q }`,
      'dotnet publish fonti/src/backend/Fonti.Cli -o bin -v quiet -p:FontiWithoutInterface=true',
      `cd ${data}`,
    ],
    run: async ({ hold, run, look }) => {
      look(0, 0, 1);
      await hold(0.5);
      await run('fonti --help', { seconds: 0.5 });
      await hold(6);
      await run('Clear-Host', { seconds: 0.2 });
      await run('fonti run --help', { seconds: 0.5 });
      await hold(7);
    },
  },
  {
    name: 'json', kind: 'terminal', title: 'PowerShell', cwd: data, env,
    run: async ({ hold, run, look }) => {
      look(0, 0, 1.12);
      await hold(0.5);
      await run('fonti profiles', { seconds: 0.5 });
      await hold(3);
      await run('fonti profiles --json', { seconds: 0.5 });
      await hold(4);
      await run('fonti profiles --json | ConvertFrom-Json | Select-Object id, sources', { seconds: 0.5 });
      await hold(5);
    },
  },
  {
    name: 'exits', kind: 'terminal', title: 'PowerShell', cwd: data, env,
    run: async ({ hold, run, look }) => {
      look(0, 0, 1.12);
      await hold(0.5);
      await run('fonti profiles > $null; $LASTEXITCODE', { seconds: 0.5 });
      await hold(2.5);
      await run('fonti discover "baby programs in Toronto"; $LASTEXITCODE', { seconds: 0.5 });
      await hold(4);
      await run('fonti source library-events; $LASTEXITCODE', { seconds: 0.5 });
      await hold(3.5);
      await run('fonti profils; $LASTEXITCODE', { seconds: 0.5 });
      await hold(4);
      await run('fonti source library-events --json 2> problems.txt', { seconds: 0.5 });
      await hold(2.5);
      await run('Get-Content problems.txt', { seconds: 0.3 });
      await hold(4);
    },
  },
  {
    name: 'tests', kind: 'terminal', title: 'PowerShell', cwd: join(demo, 'fonti'), env: shell,
    before: ['dotnet build tests/Fonti.Cli.Tests -v quiet'],
    run: async ({ hold, run, look }) => {
      look(0, 0, 1);
      await hold(0.4);
      await run('dotnet test tests/Fonti.Cli.Tests --no-build --filter "CommandLineHelpTests|CommandLineOutputTests"', { seconds: 3 });
      await hold(4);
    },
  },
];
