// Renders the film with three.js on WebGPU and encodes it: node render.mjs <video folder> [--frame <seconds> <file.jpg>]...
// It works in parts and keeps the finished ones, so a render that was interrupted carries on when you run it again.
import { execFileSync, spawn } from 'node:child_process';
import { createHash } from 'node:crypto';
import { once } from 'node:events';
import { existsSync, mkdirSync, readFileSync, renameSync, writeFileSync } from 'node:fs';
import { basename, join, relative, resolve } from 'node:path';
import { chromium } from 'playwright';
import { root, serve } from './serve.mjs';

const FPS = 30;
const PART = 450;
const folder = resolve(process.argv[2]);
const film = JSON.parse(readFileSync(join(folder, 'film.json'), 'utf8'));
const stills = [];
process.argv.forEach((arg, i) => arg === '--frame' && stills.push([Number(process.argv[i + 1]), process.argv[i + 2]]));

const server = await serve();
const browser = await chromium.launch({ channel: 'chromium', args: ['--enable-unsafe-webgpu', '--ignore-gpu-blocklist'] });

async function open() {
  const page = await browser.newPage({ viewport: { width: 1920, height: 1080 } });
  page.on('pageerror', (problem) => console.error('page:', problem.message));
  page.on('console', (message) => message.type() === 'error' && console.error('page:', message.text()));
  await page.goto(`${server.url}/docs/videos/_build/film.html?film=${relative(root, folder).replaceAll('\\', '/')}`);
  await page.waitForFunction('window.film', null, { timeout: 60000 });
  return page;
}
const draw = async (page, seconds) => {
  await page.evaluate((t) => window.film.draw(t), seconds);
  return page.screenshot({ type: 'jpeg', quality: 96 });
};

let page = await open();
const { total, backend } = await page.evaluate(() => ({ total: window.film.total, backend: window.film.backend }));
if (backend !== 'webgpu') throw new Error('This browser has no WebGPU.');
if (stills.length > 0) {
  for (const [seconds, file] of stills) writeFileSync(file, await draw(page, seconds));
} else {
  const output = join(folder, `${basename(folder)}.mp4`);
  const clips = film.scenes.filter((scene) => scene.clip).map((scene) => join(folder, '.cache', 'clips', scene.clip, 'clip.json'));
  const inputs = ['film.js', 'film.css', 'film.html'].map((file) => join(import.meta.dirname, file)).concat(join(folder, 'film.json'), clips);
  const key = createHash('sha1').update(inputs.map((file) => readFileSync(file)).join()).digest('hex').slice(0, 10);
  const parts = join(folder, '.cache', `parts-${key}`);
  mkdirSync(parts, { recursive: true });
  const count = Math.round(total * FPS);
  const files = [];
  for (let start = 0; start < count; start += PART) {
    const file = join(parts, `${String(start).padStart(6, '0')}.mp4`);
    files.push(file);
    if (existsSync(file)) continue;
    page ??= await open();
    const ffmpeg = spawn('ffmpeg', ['-y', '-v', 'error', '-f', 'image2pipe', '-framerate', String(FPS), '-c:v', 'mjpeg', '-i', '-',
      '-vf', 'scale=out_color_matrix=bt709:out_range=tv,format=yuv420p', '-c:v', 'libx264', '-preset', 'slow', '-crf', '28', '-tune', 'animation',
      '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-f', 'mp4', `${file}.partial`], { stdio: ['pipe', 'inherit', 'inherit'] });
    for (let frame = start; frame < Math.min(count, start + PART); frame++) {
      if (!ffmpeg.stdin.write(await draw(page, frame / FPS))) await once(ffmpeg.stdin, 'drain');
    }
    ffmpeg.stdin.end();
    const [code] = await once(ffmpeg, 'close');
    if (code !== 0) throw new Error('ffmpeg failed.');
    renameSync(`${file}.partial`, file);
    console.log(`${Math.min(count, start + PART)}/${count}`);
    await page.close(); // A fresh page for each part keeps memory flat.
    page = null;
  }
  const list = join(parts, 'list.txt');
  writeFileSync(list, files.map((file) => `file '${file.replaceAll('\\', '/')}'`).join('\n'));
  execFileSync('ffmpeg', ['-y', '-v', 'error', '-f', 'concat', '-safe', '0', '-i', list, '-i', join(folder, '.cache', 'audio.wav'),
    '-map', '0:v', '-map', '1:a', '-c:v', 'copy', '-c:a', 'aac', '-b:a', '160k', '-shortest', '-movflags', '+faststart', output], { stdio: 'inherit' });
  console.log(execFileSync('ffprobe', ['-v', 'error', '-show_entries', 'format=duration,size:stream=codec_name,width,height', '-of', 'compact', output], { encoding: 'utf8' }));
}
await browser.close();
server.close();
