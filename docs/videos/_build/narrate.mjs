// Speaks film.json and mixes the music under it: node narrate.mjs <video folder>
// The voice is Kokoro-82M through a free Hugging Face Space; MUSIC is the track's file (docs/videos/README.md).
import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';

const SPACE = 'https://hysts-mcp-kokoro-tts.hf.space';
const folder = resolve(process.argv[2]);
const film = JSON.parse(readFileSync(join(folder, 'film.json'), 'utf8'));
const music = process.env.MUSIC;
if (!music || !existsSync(music)) throw new Error('Set MUSIC to the music file. See docs/videos/README.md.');
const beat = 60 / film.bpm;
const cache = join(folder, '.cache', 'voice');
mkdirSync(cache, { recursive: true });

const path = (engine, text) => join(cache, `${engine}-${createHash('sha1').update(`${film.voice}|${film.speed}|${text}`).digest('hex').slice(0, 12)}.wav`);

async function speakOnSpace(text) {
  const file = path('space', text);
  if (existsSync(file)) return file;
  const headers = { 'content-type': 'application/json', ...(process.env.HF_TOKEN && { authorization: `Bearer ${process.env.HF_TOKEN}` }) };
  const call = await fetch(`${SPACE}/gradio_api/call/generate`, { method: 'POST', headers, body: JSON.stringify({ data: [text, film.voice, film.speed] }) });
  const { event_id: id } = await call.json();
  const stream = await (await fetch(`${SPACE}/gradio_api/call/generate/${id}`, { headers })).text();
  const data = stream.match(/event: complete\s*data: (.*)/)?.[1];
  if (!data) throw new Error('The Space refused: its free quota is probably used up.');
  writeFileSync(file, Buffer.from(await (await fetch(JSON.parse(data)[0].url, { headers })).arrayBuffer()));
  return file;
}

/** One engine speaks the whole film, so that the voice never changes between lines. */
async function speakAll(texts) {
  try {
    for (const text of texts) await speakOnSpace(text);
    return (text) => path('space', text);
  } catch (problem) {
    if (!process.env.KOKORO) throw new Error(`${problem.message} Set KOKORO to a folder with the model to speak on this computer.`);
    console.log(`${problem.message} Speaking with the same model on this computer.`);
  }
  const missing = texts.map((text) => [text, path('local', text)]).filter(([, file]) => !existsSync(file));
  if (missing.length) {
    execFileSync('python', [join(import.meta.dirname, 'speak.py'), process.env.KOKORO, film.voice, String(film.speed)], { input: JSON.stringify(missing), stdio: ['pipe', 'inherit', 'inherit'] });
  }
  return (text) => path('local', text);
}

const duration = (file) => Number(execFileSync('ffprobe', ['-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', file], { encoding: 'utf8' }));
const lines = [];
const spoken = await speakAll(film.scenes.flatMap((scene) => (scene.lines ?? []).map((line) => line.text)));
let sceneStart = 0;
let problems = 0;
for (const scene of film.scenes) {
  const length = scene.bars * 4 * beat;
  for (const line of scene.lines ?? []) {
    const file = spoken(line.text);
    const start = sceneStart + line.beat * beat;
    const end = start + duration(file);
    const previous = lines.at(-1);
    const late = end > sceneStart + length - 0.1 || (previous && previous.end > start);
    if (late) problems++;
    lines.push({ scene: scene.id, text: line.text, file, start, end });
    console.log(`${late ? 'LATE' : 'ok  '} ${scene.id.padEnd(10)} ${start.toFixed(2)}-${end.toFixed(2)} of ${(sceneStart + length).toFixed(2)}  ${line.text}`);
  }
  sceneStart += length;
}
if (problems) throw new Error('A line overlaps the next line or its scene. Move it, shorten it or add a bar.');

const total = sceneStart;
const inputs = lines.flatMap((line) => ['-i', line.file]);
const delayed = lines.map((line, i) => `[${i + 1}:a]aresample=48000,aformat=channel_layouts=stereo,adelay=${Math.round(line.start * 1000)}:all=1[v${i}]`).join(';');
const mix = `${delayed};${lines.map((_, i) => `[v${i}]`).join('')}amix=inputs=${lines.length}:normalize=0,apad,atrim=0:${total},highpass=f=70,acompressor=threshold=-20dB:ratio=2.5:attack=8:release=120,volume=2.2,asplit[voice][key];`
  + `[0:a]aresample=48000,atrim=${film.musicStart}:${film.musicStart + total},asetpts=PTS-STARTPTS,volume=0.42,afade=t=out:st=${total - 2.5}:d=2.5[bed];`
  + `[bed][key]sidechaincompress=threshold=0.02:ratio=7:attack=30:release=450[ducked];`
  + '[voice][ducked]amix=inputs=2:normalize=0,loudnorm=I=-15:TP=-1.5:LRA=9,aresample=48000[out]';
execFileSync('ffmpeg', ['-y', '-v', 'error', '-stream_loop', '-1', '-i', music, ...inputs, '-filter_complex', mix, '-map', '[out]', '-t', String(total), join(folder, '.cache', 'audio.wav')], { stdio: 'inherit' });
console.log(`audio: ${total.toFixed(2)} s`);
