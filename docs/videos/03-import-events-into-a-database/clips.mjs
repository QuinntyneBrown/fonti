// The real screens this video walks through. Recorded by _build/record.mjs.
import { existsSync, mkdirSync } from 'node:fs';
import { join, parse } from 'node:path';

const repository = 'https://github.com/QuinntyneBrown/fonti';
const feed = 'https://ckan0.cf.opendata.inter.prod-toronto.ca/dataset/fb343332-03cd-40b9-a1c8-c03a4a85ca1e/resource/aa5e1425-77f4-4cb4-a8ea-eb5ce7d4f34c/download/tpl-events-feed.json';
// A short path outside every checkout, with a data folder of its own, so that recording changes nothing else.
const demo = join(parse(process.cwd()).root, 'fonti-demo-03');
// A new data folder each time, with a two-letter name so that each line the import prints fits the terminal.
let data;
do data = join(demo, Math.random().toString(36).slice(2, 4)); while (existsSync(data));
mkdirSync(data, { recursive: true });
const shell = { DOTNET_NOLOGO: '1', DOTNET_CLI_TELEMETRY_OPTOUT: '1' };

export const clips = [
  {
    name: 'source', kind: 'browser', title: 'open.toronto.ca',
    run: async ({ open, hold, scroll, look }) => {
      await open('https://open.toronto.ca/dataset/library-branch-programs-and-events-feed/');
      look(0, 330, 1.12);
      await hold(4);
      await scroll(560, 2);
      await hold(3);
    },
  },
  {
    name: 'import', kind: 'terminal', title: 'PowerShell', cwd: data,
    env: { ...shell, FONTI_HOME: data, PATH: `${join(demo, 'bin')};${process.env.PATH}` },
    before: [
      `cd ${demo}`,
      `if (-not (Test-Path fonti)) { git clone -q ${repository}.git } else { git -C fonti pull -q }`,
      'dotnet publish fonti/src/backend/Fonti.Cli -o bin -v quiet',
      `cd ${data}`,
      // Two files in Oggio's format, a day apart, from the library's live feed (see prepare.py).
      `python -I ${join(import.meta.dirname, 'prepare.py')} output/tpl 2026-12-18`,
      `Invoke-WebRequest '${feed}' -OutFile tpl-events-feed.json`,
    ],
    run: async ({ hold, run, look }) => {
      look(0, 0, 1);
      await hold(0.5);
      await run('ls output/tpl -Name', { seconds: 0.5 });
      await hold(1.5);
      await run('fonti target add library --kind sqlite --path events.db', { seconds: 1 });
      await hold(3);
      await run('fonti import output/tpl/20261218T120000Z.json --target library', { seconds: 1 });
      await hold(3.5);
      await run('fonti import output/tpl/20261218T120000Z.json --target library', { seconds: 1 });
      await hold(3.5);
      await run('fonti import output/tpl --target library', { seconds: 1 });
      await hold(4);
      await run('fonti import tpl-events-feed.json --target library', { seconds: 1 });
      await hold(4);
    },
  },
  {
    name: 'rows', kind: 'terminal', title: 'PowerShell', cwd: data, env: shell,
    // Any SQLite tool can read the table; this one uses Python's.
    before: ['function query($sql) { python -c "import sqlite3,sys; [print(*r, sep=\'  \') for r in sqlite3.connect(\'events.db\').execute(sys.argv[1])]" $sql }'],
    run: async ({ hold, run, look }) => {
      look(0, 0, 1);
      await hold(0.4);
      await run('query "select start, title, venue from fonti_events order by start limit 12"', { seconds: 0.5 });
      await hold(7);
    },
  },
  {
    name: 'code', kind: 'browser', title: 'github.com',
    run: async ({ open, hold, scroll, look }) => {
      await open(`${repository}/blob/main/src/backend/Fonti.Infrastructure/Imports/DatabaseTargets.cs`);
      look(760, 520, 1.5);
      await hold(3);
      await scroll(560, 3);
      await hold(3);
    },
  },
  {
    name: 'tests', kind: 'terminal', title: 'PowerShell', cwd: join(demo, 'fonti'), env: shell,
    before: ['dotnet build tests/Fonti.Cli.Tests -v quiet'],
    run: async ({ hold, run, look }) => {
      look(0, 0, 1.25);
      await hold(0.4);
      await run('dotnet test tests/Fonti.Cli.Tests --no-build --filter ImportTests', { seconds: 3 });
      await hold(3);
    },
  },
];
