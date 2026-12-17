// Renders the film with three.js on WebGPU and encodes it: node render.mjs <video folder> [--frame <seconds> <file.jpg>]...
import { execFileSync, spawn } from 'node:child_process';
import { once } from 'node:events';
import { basename, join, relative, resolve } from 'node:path';
import { chromium } from 'playwright';
import { root, serve } from './serve.mjs';

const FPS = 30;
const folder = resolve(process.argv[2]);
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

const first = await open();
const { total, backend } = await first.evaluate(() => ({ total: window.film.total, backend: window.film.backend }));
if (backend !== 'webgpu') throw new Error('This browser has no WebGPU.');
if (stills.length > 0) {
  const { writeFileSync } = await import('node:fs');
  for (const [seconds, file] of stills) writeFileSync(file, await draw(first, seconds));
} else {
  const output = join(folder, `${basename(folder)}.mp4`);
  const ffmpeg = spawn('ffmpeg', ['-y', '-v', 'error', '-f', 'image2pipe', '-framerate', String(FPS), '-c:v', 'mjpeg', '-i', '-',
    '-i', join(folder, '.cache', 'audio.wav'), '-vf', 'scale=out_color_matrix=bt709:out_range=tv,format=yuv420p', '-c:v', 'libx264', '-preset', 'slow', '-crf', '28', '-tune', 'animation',
    '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-c:a', 'aac', '-b:a', '160k', '-shortest', '-movflags', '+faststart', output], { stdio: ['pipe', 'inherit', 'inherit'] });
  const count = Math.round(total * FPS);
  for (let frame = 0; frame < count; frame++) {
    if (!ffmpeg.stdin.write(await draw(first, frame / FPS))) await once(ffmpeg.stdin, 'drain');
    if (frame % 300 === 0) console.log(`${frame}/${count}`);
  }
  ffmpeg.stdin.end();
  const [code] = await once(ffmpeg, 'close');
  if (code !== 0) throw new Error('ffmpeg failed.');
  console.log(execFileSync('ffprobe', ['-v', 'error', '-show_entries', 'format=duration,size:stream=codec_name,width,height', '-of', 'compact', output], { encoding: 'utf8' }));
}
await browser.close();
server.close();
