// The real screens this video walks through. Recorded by _build/record.mjs.
import { existsSync, mkdirSync } from 'node:fs';
import { join, parse } from 'node:path';

const repository = 'https://github.com/QuinntyneBrown/fonti';
// A short path outside every checkout, with a .NET home and a data folder of its own, so that recording changes nothing else.
const demo = join(parse(process.cwd()).root, 'fonti-demo');
const env = {
  DOTNET_CLI_HOME: join(demo, 'home'), DOTNET_ADD_GLOBAL_TOOLS_TO_PATH: '0', DOTNET_NOLOGO: '1', DOTNET_CLI_TELEMETRY_OPTOUT: '1',
  DOTNET_GENERATE_ASPNET_CERTIFICATE: '0', FONTI_HOME: join(demo, 'data'), PATH: `${join(demo, 'home', '.dotnet', 'tools')};${process.env.PATH}`,
};
const entry = (page, name) => page.locator('table[aria-labelledby="folders-and-files"] a:visible', { hasText: name }).first();

export const clips = [
  {
    name: 'backend', kind: 'browser', title: 'github.com',
    run: async ({ page, open, hold, click, scroll, zoom, look }) => {
      await open(repository);
      await hold(1.6);
      await click(entry(page, /^src$/), () => page.waitForURL(/tree\/main\/src/));
      await hold(0.7);
      await click(entry(page, /^backend$/), () => page.waitForURL(/src\/backend$/));
      await zoom(entry(page, /^Fonti\.Application$/), 1.45);
      await hold(3);
      await click(entry(page, /^Fonti\.Cli$/), () => page.waitForURL(/Fonti\.Cli$/));
      await hold(0.6);
      await click(entry(page, /^CommandTree\.cs$/), () => page.waitForURL(/CommandTree\.cs$/));
      await look(760, 560, 1.5);
      await hold(0.7);
      await scroll(760, 3.2);
      await hold(1.8);
    },
  },
  {
    name: 'frontend', kind: 'browser', title: 'github.com',
    run: async ({ page, open, hold, click, zoom, look }) => {
      await open(`${repository}/tree/main/src/frontend`);
      await hold(0.8);
      await click(entry(page, /^projects$/), () => page.waitForURL(/frontend\/projects$/));
      await zoom(entry(page, /^dashboard$/), 1.45);
      await hold(2.6);
      await click(entry(page, /^fonti$/), () => page.waitForURL(/projects\/fonti$/));
      await zoom(null);
      await hold(0.3);
      await click(entry(page, /^src$/), () => page.waitForURL(/fonti\/src$/));
      await hold(0.2);
      await click(entry(page, /^app$/), () => page.waitForURL(/src\/app$/));
      await hold(0.2);
      await click(entry(page, /^app\.routes\.ts$/), () => page.waitForURL(/app\.routes\.ts$/));
      await look(800, 560, 1.5);
      await hold(3.4);
    },
  },
  {
    name: 'verify', kind: 'terminal', title: 'PowerShell', cwd: ensure(demo), env,
    run: async ({ hold, run, look }) => {
      look(0, 0, 1.45);
      await hold(0.4);
      await run(`git clone ${repository}.git`, { seconds: 1.4 });
      await run('cd fonti', { seconds: 0.3 });
      await run('node scripts/verify.mjs', { seconds: 6 });
      look(0, 810, 1.45);
      await hold(3);
    },
  },
  {
    name: 'command', kind: 'terminal', title: 'PowerShell', cwd: demo, env, before: ['cd fonti'],
    run: async ({ hold, run, look }) => {
      look(0, 0, 1.45);
      await hold(0.3);
      await run('dotnet pack src/backend/Fonti.Cli -o artifacts', { seconds: 1.6 });
      await run('dotnet tool install --global fonti --add-source artifacts', { seconds: 1.2 });
      await run('fonti --help', { seconds: 1 });
      look(0, 810, 1.25);
      await hold(2.4);
      await run('cls', { seconds: 0.2 });
      look(0, 0, 1.45);
      await run('fonti sorces', { seconds: 1 });
      await hold(2.2);
      await run(`fonti config set contact ${repository}`, { seconds: 1.2 });
      await run('ls $env:FONTI_HOME -Name', { seconds: 0.5 });
      await hold(2.5);
    },
  },
  {
    name: 'ci', kind: 'browser', title: 'github.com',
    run: async ({ page, open, hold, click, look }) => {
      await open(`${repository}/actions/workflows/ci.yml`);
      await hold(1.4);
      await click(page.locator('a[href*="/actions/runs/"]:visible').first(), () => page.waitForURL(/actions\/runs\/\d+/));
      look(560, 560, 1.4);
      await hold(2);
      await click(page.locator('a:visible', { hasText: 'Backend tests' }).first(), () => page.waitForURL(/\/job\//));
      await hold(3);
    },
  },
];

/** The first terminal clip needs an empty demo folder. Nothing is deleted here: remove an old one yourself. */
function ensure(path) {
  const wanted = process.argv.slice(3);
  if ((wanted.length === 0 || wanted.includes('verify')) && existsSync(path)) throw new Error(`Remove ${path} first.`);
  mkdirSync(path, { recursive: true });
  return path;
}
