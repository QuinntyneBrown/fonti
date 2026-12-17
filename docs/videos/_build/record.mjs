// Records the real screens a video walks through: node record.mjs <video folder> [clip ...]
// Browser clips are captured frame by frame, so clicks and scrolling are smooth. Terminal clips run
// the commands in a real shell; a long command is shortened, and the film says by how much.
import { mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { chromium } from 'playwright';
import { serve } from './serve.mjs';

const FPS = 30;
const size = { width: 1440, height: 810 };
const folder = resolve(process.argv[2]);
const only = process.argv.slice(3);
const { clips } = await import(pathToFileURL(join(folder, 'clips.mjs')));
const ease = (t) => (t < 0.5 ? 4 * t ** 3 : 1 - (-2 * t + 2) ** 3 / 2);
const sleep = (ms) => new Promise((done) => setTimeout(done, ms));

const server = await serve();
const browser = await chromium.launch({ channel: 'chromium' });
for (const clip of clips.filter((c) => only.length === 0 || only.includes(c.name))) {
  await record(clip);
}
await browser.close();
server.close();
process.exit(0); // The shell's handles would keep the process alive.

async function record(clip) {
  const out = join(folder, '.cache', 'clips', clip.name);
  rmSync(out, { recursive: true, force: true });
  mkdirSync(out, { recursive: true });
  const context = await browser.newContext({ viewport: size, deviceScaleFactor: 2, colorScheme: 'light' });
  const page = await context.newPage();
  const frames = [];
  let images = 0;
  let cursor = { x: 720, y: 560, down: 0 };
  let view = { x: 720, y: 405, zoom: 1 };
  let url = '';

  const shoot = async () => {
    await page.screenshot({ path: join(out, `${images}.jpg`), type: 'jpeg', quality: 90 });
    return images++;
  };
  const push = (image, extra = {}) => frames.push({ image, ...cursor, view: { ...view }, url, ...extra });
  const hold = async (seconds) => {
    const image = await shoot();
    for (let i = 0; i < seconds * FPS; i++) push(image);
  };
  const center = async (target) => {
    const box = await target.boundingBox();
    return { x: box.x + Math.min(box.width / 2, 160), y: box.y + box.height / 2 };
  };

  const tools = {
    page, hold,
    open: async (address) => {
      await page.goto(address, { waitUntil: 'networkidle' });
      url = page.url();
    },
    zoom: async (target, zoom = 1.5) => {
      view = target ? { ...(await center(target)), zoom } : { x: 720, y: 405, zoom: 1 };
    },
    look: (x, y, zoom) => {
      view = { x, y, zoom };
    },
    click: async (target, until) => {
      await target.waitFor();
      const from = { ...cursor };
      const to = await center(target);
      const image = await shoot();
      const steps = Math.round(FPS * Math.min(0.9, 0.35 + Math.hypot(to.x - from.x, to.y - from.y) / 1400));
      for (let i = 1; i <= steps; i++) {
        const t = ease(i / steps);
        cursor = { x: from.x + (to.x - from.x) * t, y: from.y + (to.y - from.y) * t, down: 0 };
        push(image);
      }
      await page.mouse.move(to.x, to.y);
      const hovered = await shoot();
      for (let i = 0; i < 10; i++) {
        cursor.down = Math.sin((Math.PI * (i + 1)) / 11);
        push(hovered);
      }
      cursor.down = 0;
      await target.click();
      await until?.();
      await page.waitForLoadState('networkidle').catch(() => {});
      await sleep(500);
      url = page.url();
    },
    scroll: async (distance, seconds) => {
      const start = await page.evaluate(() => scrollY);
      const steps = Math.round(seconds * FPS);
      for (let i = 1; i <= steps; i++) {
        await page.evaluate((y) => scrollTo({ top: y, behavior: 'instant' }), start + distance * ease(i / steps));
        push(await shoot());
      }
    },
  };

  let log = '';
  if (clip.kind === 'terminal') {
    const { default: pty } = await import('node-pty');
    const marker = join(out, 'prompts.txt');
    writeFileSync(marker, '0');
    await page.goto(`${server.url}/docs/videos/_build/terminal.html`);
    await page.waitForFunction('window.ready');
    // Windows treats Path and PATH as one variable, so the clip's values replace any spelling of them.
    const replaced = new Set(Object.keys(clip.env ?? {}).map((name) => name.toUpperCase()));
    const inherited = Object.entries(process.env).filter(([name]) => !replaced.has(name.toUpperCase()));
    const env = { ...Object.fromEntries(inherited), ...clip.env };
    const shell = pty.spawn(process.platform === 'win32' ? 'pwsh.exe' : 'pwsh', ['-NoProfile', '-NoLogo'], { cols: 112, rows: 26, cwd: clip.cwd, env });
    await page.exposeFunction('reply', (data) => shell.write(data));
    let writing = Promise.resolve();
    const listening = shell.onData((data) => {
      log += data;
      writing = writing.then(() => page.evaluate((text) => window.write(text), data));
    });
    const prompts = () => Number(readFileSync(marker, 'utf8') || 0);
    const run = async (command) => {
      const before = prompts();
      shell.write(`${command}\r`);
      while (prompts() <= before) await sleep(50);
      await sleep(250);
      await writing;
    };
    await sleep(2500);
    shell.write(`$global:n=0; Set-PSReadLineOption -PredictionSource None -HistorySaveStyle SaveNothing; function prompt { $global:n++; [IO.File]::WriteAllText('${marker}', "$n"); "$([char]27)[36m$(Split-Path -Leaf $PWD)$([char]27)[0m > " }\r`);
    while (prompts() < 1) await sleep(50);
    for (const command of clip.before ?? []) await run(command);
    await run('Clear-Host');

    cursor = { x: -100, y: -100, down: 0 };
    tools.run = async (command, { seconds = 1 } = {}) => {
      for (const letter of command) {
        shell.write(letter);
        await sleep(35);
        await writing;
        const image = await shoot();
        push(image);
        if (letter === ' ') push(image);
      }
      await hold(0.3);
      const taken = [];
      const started = Date.now();
      const before = prompts();
      shell.write('\r');
      let finished = 0;
      while (!finished || Date.now() < finished + 400) {
        await writing;
        taken.push({ image: await shoot(), at: Date.now() - started });
        if (!finished && prompts() > before) finished = Date.now();
      }
      const total = taken.at(-1).at;
      const shown = Math.min(seconds, total / 1000);
      const speed = Math.round(total / 1000 / shown);
      for (let i = 0; i < shown * FPS; i++) {
        const at = (i / (shown * FPS)) * total;
        push(taken.findLast((t) => t.at <= at)?.image ?? taken[0].image, speed > 1 ? { speed } : {});
      }
      const last = taken.at(-1).image;
      for (let i = 0; i < 6; i++) push(last);
      console.log(`  ${command}: ${(total / 1000).toFixed(1)} s`);
    };
    await clip.run(tools);
    listening.dispose();
    const exited = new Promise((done) => shell.onExit(done));
    shell.write('exit\r');
    await Promise.race([exited, sleep(3000)]);
    await writing;
  } else {
    await clip.run(tools);
  }
  writeFileSync(join(out, 'clip.json'), JSON.stringify({ name: clip.name, kind: clip.kind, title: clip.title, fps: FPS, size, frames }));
  if (log) writeFileSync(join(out, 'log.txt'), log.replace(/\x1b\][^\x07]*\x07|\x1b\[[0-9;?]*[A-Za-z]/g, ''));
  console.log(`${clip.name}: ${(frames.length / FPS).toFixed(1)} s, ${images} images`);
  await context.close();
}
