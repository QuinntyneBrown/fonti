// Draws one frame of a film at any moment. Everything is a function of film time, so a frame is
// always the same however long it took to render. three.js draws on WebGPU; text is plain HTML.
import * as THREE from 'three/webgpu';
import { RoundedBoxGeometry } from 'three/addons/geometries/RoundedBoxGeometry.js';
import { SVGLoader } from 'three/addons/loaders/SVGLoader.js';

const W = 1920, H = 1080, SWIPE = 0.75;
const C = { spring: 0x0e7c70, deep: 0x0a5f56, bright: 0x3fc2ae, light: 0x7fd9ca, wash: 0xd7ede8, ink: 0x12201e, paper: 0xf6f5f0, night: 0x0c1514, amber: 0xf2c46b };
const folder = `../../../${new URLSearchParams(location.search).get('film')}`;
const film = await (await fetch(`${folder}/film.json`)).json();
const beat = 60 / film.bpm;

const clamp = (v, a = 0, b = 1) => Math.min(b, Math.max(a, v));
const lerp = (a, b, t) => a + (b - a) * t;
const out = (t) => 1 - (1 - clamp(t)) ** 4;
const inOut = (t) => ((t = clamp(t)) < 0.5 ? 8 * t ** 4 : 1 - (-2 * t + 2) ** 4 / 2);
const back = (t) => 1 + 2.2 * (clamp(t) - 1) ** 3 + 1.2 * (clamp(t) - 1) ** 2;
const noise = (n) => { const x = Math.sin(n * 127.1 + 311.7) * 43758.5453; return x - Math.floor(x); };

await Promise.all(['700 60px "Film Display"', '600 30px "Film Text"', '500 30px "Film Code"'].map((font) => document.fonts.load(font)));
const stage = document.getElementById('stage');
const el = (className, parent, html = '') => { const node = document.createElement('div'); node.className = className; node.innerHTML = html; parent.append(node); return node; };

// Two panels, one per scene, so that a swipe can show the end of one scene beside the start of the next.
const panels = [];
for (let i = 0; i < 2; i++) {
  const node = el('panel', stage);
  const renderer = new THREE.WebGPURenderer({ antialias: true, alpha: true });
  renderer.setPixelRatio(1);
  renderer.setSize(W, H);
  await renderer.init();
  renderer.setClearColor(0, 0);
  node.append(renderer.domElement);
  panels.push({ node, renderer });
}
const backend = panels[0].renderer.backend.isWebGPUBackend ? 'webgpu' : 'webgl';
const sweeps = [el('sweep', stage), el('sweep', stage)];
const DISTANCE = H / 2 / Math.tan(THREE.MathUtils.degToRad(17.5));

function canvasTexture(width, height, paint, onCpu = false) {
  const canvas = new OffscreenCanvas(width, height);
  const context = canvas.getContext('2d', { willReadFrequently: onCpu });
  paint?.(context);
  const texture = new THREE.CanvasTexture(canvas);
  texture.colorSpace = THREE.SRGBColorSpace;
  return { canvas, context, texture };
}
function flat(width, height, paint, scale = 2) {
  const painted = canvasTexture(width * scale, height * scale, (c) => { c.scale(scale, scale); paint(c); }, true); // The GPU cuts notches into small text.
  const mesh = new THREE.Mesh(new THREE.PlaneGeometry(width, height), new THREE.MeshBasicMaterial({ map: painted.texture, transparent: true, depthWrite: false }));
  return Object.assign(mesh, painted);
}
function roundedPlane(w, h, r) {
  const [x, y] = [-w / 2, -h / 2];
  const shape = new THREE.Shape();
  shape.moveTo(x + r, y).lineTo(x + w - r, y).absarc(x + w - r, y + r, r, -Math.PI / 2, 0).lineTo(x + w, y + h - r).absarc(x + w - r, y + h - r, r, 0, Math.PI / 2)
    .lineTo(x + r, y + h).absarc(x + r, y + h - r, r, Math.PI / 2, Math.PI).lineTo(x, y + r).absarc(x + r, y + r, r, Math.PI, Math.PI * 1.5);
  const geometry = new THREE.ShapeGeometry(shape, 16);
  const position = geometry.attributes.position;
  for (let i = 0; i < position.count; i++) geometry.attributes.uv.setXY(i, (position.getX(i) - x) / w, (position.getY(i) - y) / h);
  return geometry;
}

/** Records drifting through the background like water: small squares, the shape in Fonti's mark. */
function stream(scene, theme, count = 420) {
  const color = { paper: C.deep, night: C.bright, spring: 0xbdf3e8 }[theme];
  const mesh = new THREE.InstancedMesh(new RoundedBoxGeometry(14, 12, 6, 2, 3), new THREE.MeshBasicMaterial({ color, transparent: true, opacity: theme === 'paper' ? 0.45 : 0.26, depthWrite: false }), count);
  const item = new THREE.Object3D();
  mesh.frustumCulled = false;
  scene.add(mesh);
  return (time) => {
    const pulse = 1 + 0.35 * Math.exp(-((time / beat) % 1) * 5);
    for (let i = 0; i < count; i++) {
      const lane = i % 3;
      const u = (noise(i) + time * (0.018 + 0.03 * noise(i + 50))) % 1;
      const x = lerp(-1300, 1300, u);
      const base = [-430, 440, -250][lane] + Math.sin(u * 5 + lane * 2 + time * 0.12) * [90, 60, 190][lane];
      item.position.set(x, base + (noise(i + 99) - 0.5) * 210, -260 - 420 * noise(i + 7));
      item.rotation.set(time * 0.5 * noise(i + 3), time * 0.6 * noise(i + 4), 0);
      item.scale.setScalar((0.35 + 1.1 * noise(i + 21)) * pulse * Math.sin(u * Math.PI) ** 0.5);
      item.updateMatrix();
      mesh.setMatrixAt(i, item.matrix);
    }
    mesh.instanceMatrix.needsUpdate = true;
  };
}

function lights(scene) {
  scene.add(new THREE.AmbientLight(0xffffff, 1.5));
  const key = new THREE.DirectionalLight(0xffffff, 2.6);
  key.position.set(-500, 900, 1200);
  scene.add(key);
}

/** Fonti's mark in three dimensions: two streams run together and leave a record. */
function mark(scene) {
  const group = new THREE.Group();
  const size = 15.5;
  const point = (x, y) => new THREE.Vector3((x - 16) * size, (17 - y) * size, 0);
  const svg = new SVGLoader().parse('<svg xmlns="http://www.w3.org/2000/svg"><path d="M6.5 4.5v3.2c0 6.3 9.5 6.6 9.5 12.8"/><path d="M25.5 4.5v3.2c0 6.3-9.5 6.6-9.5 12.8"/><path d="M16 3.5v17"/></svg>');
  const tubes = svg.paths.map((path) => {
    const points = path.subPaths[0].getSpacedPoints(60).map((p) => point(p.x, p.y));
    const curve = new THREE.CatmullRomCurve3(points);
    const geometry = new THREE.TubeGeometry(curve, 120, 1.5 * size, 20);
    const material = new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.32, metalness: 0.05 });
    const caps = [points[0], points.at(-1)].map((at) => { const cap = new THREE.Mesh(new THREE.SphereGeometry(1.5 * size, 24, 16), material); cap.position.copy(at); group.add(cap); return cap; });
    group.add(new THREE.Mesh(geometry, material));
    return { curve, geometry, caps, total: geometry.index.count };
  });
  const record = new THREE.Mesh(new RoundedBoxGeometry(9 * size, 7.5 * size, 4.5 * size, 5, 2 * size), new THREE.MeshStandardMaterial({ color: 0x8ff0de, roughness: 0.3, emissive: 0x17a191, emissiveIntensity: 0.25 }));
  record.position.copy(point(16, 26.75));
  group.add(record);
  scene.add(group);
  return {
    group,
    draw: (progress, time) => {
      tubes.forEach((tube, i) => {
        const p = clamp(progress * 1.5 - [0, 0.12, 0.25][i]);
        tube.geometry.setDrawRange(0, Math.floor((tube.total * p) / 120) * 120);
        tube.caps.forEach((cap) => (cap.visible = p > 0.01));
        tube.caps[1].position.copy(tube.curve.getPointAt(p));
      });
      const pop = back((progress - 0.72) / 0.28);
      record.visible = progress > 0.72;
      record.scale.setScalar(Math.max(0.001, pop) * (1 + 0.05 * Math.exp(-((time / beat) % 1) * 6)));
    },
  };
}

const makers = {
  title(scene) {
    lights(scene);
    const logo = mark(scene);
    logo.group.position.y = 150;
    return { hero: true, update: (t, time) => { logo.draw(inOut(t / 2.1), time); logo.group.rotation.y = lerp(-0.9, 0.12, out(t / 3)) + Math.sin(time * 0.7) * 0.1; logo.group.rotation.x = 0.08; } };
  },
  close(scene) {
    lights(scene);
    const logo = mark(scene);
    logo.group.position.y = 150;
    return { hero: true, update: (t, time) => { logo.draw(1, time); logo.group.rotation.y = lerp(Math.PI * 2, 0, out(t / 2.4)) + Math.sin(time * 0.7) * 0.12; logo.group.scale.setScalar(lerp(0.4, 1, out(t / 1.4))); } };
  },

  blocks(scene, spec) {
    lights(scene);
    const group = new THREE.Group();
    scene.add(group);
    const blocks = [];
    spec.groups.forEach((set, side) => {
      const columns = set.columns;
      const left = set.left ?? (side === 0 ? -800 : 60);
      const title = flat(700, 60, (c) => { c.font = '600 32px "Film Text"'; c.fillStyle = '#93a39f'; c.fillText(set.title, 0, 40); });
      title.position.set(left + 350, 265, 10);
      group.add(title);
      set.names.forEach((name, i) => {
        const [w, h] = [set.width, 128];
        const block = new THREE.Group();
        block.add(new THREE.Mesh(new RoundedBoxGeometry(w, h, 70, 4, 16), new THREE.MeshStandardMaterial({ color: side === 0 ? C.spring : 0x24463f, roughness: 0.45 })));
        const label = flat(w, h, (c) => { c.font = `600 ${set.size ?? 31}px "Film Display"`; c.fillStyle = '#fff'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillText(name, w / 2, h / 2 + 1); });
        label.position.z = 44;
        block.add(label);
        block.userData = { x: left + w / 2 + (i % columns) * (w + 26), y: 150 - Math.floor(i / columns) * (h + 18), at: 0.35 + (side * 8 + i) * beat * 0.5 };
        group.add(block);
        blocks.push(block);
      });
    });
    return {
      update: (t, time) => {
        group.rotation.set(lerp(0.3, 0.06, out(t / 5)), lerp(-0.3, 0.1, inOut(t / 10)), 0);
        for (const block of blocks) {
          const p = clamp((t - block.userData.at) / 0.7);
          block.visible = p > 0;
          block.position.set(block.userData.x, block.userData.y + (1 - back(p)) * 900, (1 - out(p)) * 500 + Math.sin(time * 1.4 + block.userData.x) * 5);
          block.rotation.set((1 - out(p)) * 1.2, 0, (1 - out(p)) * 0.5);
        }
      },
    };
  },

  /** Every combination of two lists, as a field of tiles that rises from the first column to the last. */
  grid(scene, spec) {
    lights(scene);
    const group = new THREE.Group();
    scene.add(group);
    const { columns, rows } = spec;
    const [dx, dy] = [1280 / columns, 560 / rows];
    const tiles = new THREE.InstancedMesh(new RoundedBoxGeometry(dx - 9, dy - 9, 30, 3, 7), new THREE.MeshStandardMaterial({ roughness: 0.4 }), columns * rows);
    tiles.frustumCulled = false;
    const tints = [C.bright, 0x17a191, C.light, 0x2fb5a2].map((color) => new THREE.Color(color));
    for (let i = 0; i < columns * rows; i++) tiles.setColorAt(i, tints[Math.floor(i / columns) % tints.length]);
    group.add(tiles);
    const counter = flat(460, 330, () => {});
    counter.position.set(650, 0, 60);
    scene.add(counter);
    const item = new THREE.Object3D();
    let shown = -1;
    return {
      update: (t, time) => {
        group.position.set(-165, -60, 0);
        group.scale.setScalar(0.9);
        group.rotation.set(lerp(-0.95, -0.5, out(t / 4)), lerp(0.1, 0.22, out(t / 5)), 0.04);
        let up = 0;
        for (let i = 0; i < columns * rows; i++) {
          const [x, y] = [i % columns, Math.floor(i / columns)];
          const p = clamp((t - 0.6 - x * 0.13 - y * 0.03) / 0.55);
          if (p > 0.5) up++;
          item.position.set((x - (columns - 1) / 2) * dx, ((rows - 1) / 2 - y) * dy, (1 - back(p)) * -300 + Math.sin(x * 0.55 + y * 0.4 - time * 2.2) * 16 * p);
          item.scale.setScalar(Math.max(0.0001, back(p)));
          item.updateMatrix();
          tiles.setMatrixAt(i, item.matrix);
        }
        tiles.instanceMatrix.needsUpdate = true;
        if (up === shown) return;
        shown = up;
        const c = counter.context;
        c.clearRect(0, 0, 460, 330);
        c.textAlign = 'center';
        c.fillStyle = '#ffffff';
        c.font = '800 170px "Film Display"';
        c.fillText(String(up), 230, 150);
        c.font = '600 34px "Film Text"';
        c.fillStyle = '#cfeee8';
        spec.caption.forEach((line, i) => c.fillText(line, 230, 215 + i * 46));
        counter.texture.needsUpdate = true;
      },
    };
  },

  timing(scene, spec) {
    lights(scene);
    const group = new THREE.Group();
    scene.add(group);
    const left = -620, width = 1320, seconds = (s) => (s / spec.budget) * width;
    const text = (string, font, color, w, h, x, y, align = 'left') => {
      const label = flat(w, h, (c) => { c.font = font; c.fillStyle = color; c.textAlign = align; c.textBaseline = 'middle'; c.fillText(string, align === 'right' ? w : align === 'center' ? w / 2 : 0, h / 2); });
      label.position.set(x, y, 45);
      group.add(label);
      return label;
    };
    const rows = spec.steps.map((step, i) => {
      const y = 190 - i * 150;
      const bar = new THREE.Mesh(new RoundedBoxGeometry(1, 92, 64, 4, 14), new THREE.MeshStandardMaterial({ color: [C.ink, C.bright, C.spring, 0x17a191][i % 4], roughness: 0.4 }));
      group.add(bar);
      text(step.name, '600 30px "Film Text"', '#12201e', 250, 60, left - 155, y, 'right');
      const value = flat(220, 60, () => {});
      group.add(value);
      return { ...step, y, bar, value, shown: '' };
    });
    const limit = new THREE.Mesh(new RoundedBoxGeometry(8, 640, 40, 2, 4), new THREE.MeshStandardMaterial({ color: 0xb3261e, roughness: 0.5 }));
    group.add(limit);
    const limitLabel = text(`${spec.budget} s budget`, '700 32px "Film Text"', '#b3261e', 320, 60, left + width, 330, 'center');
    return {
      update: (t) => {
        group.rotation.set(0.1, lerp(-0.35, -0.06, out(t / 3)), 0);
        const now = inOut((t - 0.7) / 4.2) * spec.total;
        for (const row of rows) {
          const length = clamp(now - row.from, 0, row.to - row.from);
          const w = Math.max(30, seconds(length));
          row.bar.visible = length > 0;
          row.bar.scale.x = w;
          row.bar.position.set(left + seconds(row.from) + w / 2, row.y, 0);
          const shown = length > 0 ? `${length.toFixed(1)} s` : '';
          if (shown !== row.shown) {
            row.context.clearRect(0, 0, 220, 60);
            row.context.font = '600 30px "Film Code"';
            row.context.fillStyle = '#12201e';
            row.context.textBaseline = 'middle';
            row.context.fillText(shown, 0, 30);
            row.value.texture.needsUpdate = true;
            row.shown = shown;
          }
          row.value.position.set(left + seconds(row.from) + w + 135, row.y, 45);
        }
        const drop = back((t - 1.2) / 0.7);
        limit.position.set(left + width, -35 + (1 - drop) * 900, 0);
        limitLabel.position.y = 330 + (1 - drop) * 900;
      },
      setup: () => rows.forEach((row) => { row.context = row.value.context; }),
    };
  },

  async clip(scene, spec, panel, length) {
    const clip = await (await fetch(`${folder}/.cache/clips/${spec.clip}/clip.json`)).json();
    const [w, h, bar] = [1440, 810, 46];
    const dark = clip.kind === 'terminal';
    const group = new THREE.Group();
    scene.add(group);
    const shadow = flat(w + 400, h + bar + 400, (c) => { c.filter = 'blur(45px)'; c.fillStyle = 'rgba(8,24,21,.5)'; c.beginPath(); c.roundRect(200, 225, w, h + bar, 30); c.fill(); }, 0.5);
    shadow.position.set(0, bar / 2 - 12, -30);
    group.add(shadow);

    const frame = new THREE.Mesh(roundedPlane(w, h + bar, 20), null);
    const chrome = canvasTexture(w * 2, (h + bar) * 2);
    frame.material = new THREE.MeshBasicMaterial({ map: chrome.texture });
    frame.position.set(0, bar / 2, -1);
    group.add(frame);
    let address = null;
    const paintChrome = (url) => {
      if (url === address) return;
      address = url;
      const c = chrome.context;
      c.setTransform(2, 0, 0, 2, 0, 0);
      c.fillStyle = dark ? '#1a2a27' : '#e9e7df';
      c.fillRect(0, 0, w, h + bar);
      ['#e2776f', '#e2b86a', '#6fbf86'].forEach((color, i) => { c.fillStyle = color; c.beginPath(); c.arc(30 + i * 24, bar / 2, 7, 0, 7); c.fill(); });
      const text = dark ? clip.title : url.replace('https://', '');
      c.font = dark ? '600 17px "Film Text"' : '500 17px "Film Text"';
      c.textBaseline = 'middle';
      if (!dark) { c.fillStyle = '#fff'; c.beginPath(); c.roundRect(120, 8, w - 240, bar - 16, 15); c.fill(); }
      c.textAlign = dark ? 'center' : 'left';
      c.fillStyle = dark ? '#93a39f' : '#5d6b68';
      c.fillText(text, dark ? w / 2 : 140, bar / 2 + 1);
      chrome.texture.needsUpdate = true;
    };

    const picture = canvasTexture(w * 2, h * 2);
    const screen = new THREE.Mesh(new THREE.PlaneGeometry(w, h - 16), new THREE.MeshBasicMaterial({ map: picture.texture }));
    const screenHeight = h - 16;
    screen.position.y = 8;
    group.add(screen);

    const pointer = flat(44, 52, (c) => { c.shadowColor = 'rgba(0,0,0,.45)'; c.shadowBlur = 8; c.shadowOffsetY = 3; c.lineWidth = 2.4; c.lineJoin = 'round'; c.fillStyle = '#12201e'; c.strokeStyle = '#fff'; c.beginPath(); [[8, 5], [8, 37], [16.5, 29.5], [22, 42], [28, 39.5], [22.5, 27.5], [33.5, 27]].forEach(([x, y]) => c.lineTo(x, y)); c.closePath(); c.fill(); c.stroke(); });
    const ring = new THREE.Mesh(new THREE.RingGeometry(0.82, 1, 48), new THREE.MeshBasicMaterial({ color: C.spring, transparent: true, depthWrite: false }));
    group.add(ring, pointer);
    const speed = el('speed', panel);

    // The view follows its target smoothly. Worked out once, so any frame can be drawn alone.
    const views = [];
    let view = { ...clip.frames[0].view };
    for (const { view: target } of clip.frames) {
      const k = 0.085;
      view = { x: lerp(view.x, target.x, k), y: lerp(view.y, target.y, k), zoom: lerp(view.zoom, target.zoom, k) };
      views.push(view);
    }
    const start = 0.45;
    const rate = clip.frames.length / clip.fps / (length - start - 0.1);
    console.info(`${spec.id}: clip plays at ${rate.toFixed(2)}x`);
    const pictures = new Map();
    let painted = -1;
    const indexAt = (t) => Math.round(clamp((t - start) * rate * clip.fps, 0, clip.frames.length - 1));
    return {
      prepare: async (t) => {
        const { image } = clip.frames[indexAt(t)];
        if (image === painted) return;
        if (!pictures.has(image)) {
          const blob = await (await fetch(`${folder}/.cache/clips/${spec.clip}/${image}.jpg`)).blob();
          if (pictures.size > 4) { const [oldest] = pictures.keys(); pictures.get(oldest).close(); pictures.delete(oldest); }
          pictures.set(image, await createImageBitmap(blob));
        }
        picture.context.drawImage(pictures.get(image), 0, 0);
        picture.texture.needsUpdate = true;
        painted = image;
      },
      update: (t) => {
        const index = indexAt(t);
        const now = clip.frames[index];
        paintChrome(now.url);
        const enter = out(t / 1.1);
        group.position.set((1 - enter) * 260, -92 - (1 - enter) * 60, -(1 - enter) * 420);
        group.rotation.set((1 - enter) * 0.16, (1 - enter) * -0.5, 0);
        const { zoom, x, y } = views[index];
        const [vw, vh] = [w / zoom, (screenHeight / zoom)];
        const vx = clamp(x - vw / 2, 0, w - vw);
        const vy = clamp(y - vh / 2, 0, h - vh);
        picture.texture.repeat.set(vw / w, vh / h);
        picture.texture.offset.set(vx / w, 1 - (vy + vh) / h);
        const px = (now.x - vx) * zoom - w / 2;
        const py = screenHeight / 2 + 8 - (now.y - vy) * zoom;
        pointer.visible = now.x > 0 && Math.abs(px) < w / 2 - 20 && Math.abs(py) < h / 2 - 20;
        pointer.scale.setScalar(1.25 - now.down * 0.25);
        pointer.position.set(px + 18, py - 26, 6);
        ring.visible = pointer.visible && now.down > 0.02;
        ring.position.set(px, py, 4);
        ring.scale.setScalar(16 + 34 * now.down);
        ring.material.opacity = 0.75 * now.down;
        speed.style.display = now.speed && t > start ? '' : 'none';
        speed.textContent = `Sped up ${Math.max(2, Math.round(now.speed * rate))}×`;
      },
    };
  },
};

const logos = { paper: 'logo.svg', night: 'logo-dark.svg', spring: 'logo-dark.svg' };
let at = 0;
const scenes = [];
for (const [index, spec] of film.scenes.entries()) {
  const length = spec.bars * 4 * beat;
  const panel = el('scene', panels[index % 2].node);
  const scene = new THREE.Scene();
  const camera = new THREE.PerspectiveCamera(35, W / H, 300, 4000);
  camera.position.z = DISTANCE;
  const drift = stream(scene, spec.theme);
  const made = await makers[spec.type](scene, spec, panel, length);
  made.setup?.();
  const words = spec.headline.split(/(\*[^*]+\*)/).filter((part) => part.trim())
    .flatMap((part) => part.replaceAll('*', '').trim().split(' ').map((word) => ({ word, accent: part.startsWith('*') })));
  const heading = el(`heading ${made.hero ? 'hero' : ''}`, panel, `<div class="kicker">${spec.kicker}</div><div class="headline">${words.map(({ word, accent }) => `<span class="word ${accent ? 'accent' : ''}"><span>${word}</span></span>`).join('')}</div>`);
  if (!made.hero) el('mark', panel, `<img src="../../design-system/assets/${logos[spec.theme]}" width="148" alt="">`);
  scenes.push({ spec, panel, scene, camera, drift, made, start: at, length, kicker: heading.children[0], words: [...heading.querySelectorAll('.word > span')] });
  at += length;
}
const total = at;
for (const { panel } of scenes) await Promise.all([...panel.querySelectorAll('img')].map((image) => image.decode()));

async function show(index, time) {
  const s = scenes[index];
  const { node, renderer } = panels[index % 2];
  const t = Math.min(time - s.start, s.length);
  node.className = `panel ${s.spec.theme}`;
  scenes.forEach((other, i) => { if (i % 2 === index % 2) other.panel.style.display = other === s ? '' : 'none'; });
  s.drift(time);
  await s.made.prepare?.(t);
  s.made.update(t, time);
  const delay = s.made.hero && index === 0 ? 1.4 : 0.35;
  s.kicker.style.opacity = out((t - delay) / 0.5);
  s.kicker.style.transform = `translateY(${(1 - out((t - delay) / 0.5)) * 16}px)`;
  s.words.forEach((word, i) => { word.style.transform = `translateY(${(1 - out((t - delay - 0.12 - i * 0.07) / 0.6)) * 130}%)`; });
  await renderer.renderAsync(s.scene, s.camera);
}

async function draw(time) {
  const index = Math.max(0, scenes.findLastIndex((s) => s.start <= time + 1e-6));
  const current = panels[index % 2].node;
  const other = panels[1 - (index % 2)].node;
  const t = time - scenes[index].start;
  const swiping = index > 0 && t < SWIPE;
  await show(index, time);
  other.style.display = swiping ? '' : 'none';
  current.style.display = '';
  current.style.zIndex = 2;
  other.style.zIndex = 1;
  const p = swiping ? inOut(t / SWIPE) : 1;
  const x = (1 - p) * W;
  current.style.transform = `translateX(${x}px)`;
  if (swiping) {
    await show(index - 1, time);
    other.style.transform = `translateX(${-p * W * 0.45}px) scale(${1 - 0.06 * p})`;
  }
  sweeps.forEach((sweep, i) => {
    sweep.style.display = swiping ? '' : 'none';
    sweep.style.zIndex = 3;
    sweep.style.transform = `translateX(${x - 170 * (i + 1) * Math.sin(p * Math.PI) ** 0.6}px) scaleX(${Math.sin(p * Math.PI) ** 0.6})`;
    sweep.style.transformOrigin = 'left';
  });
  const fade = Math.min(clamp(time / 0.4), clamp((total - time) / 1.1));
  stage.style.opacity = fade;
  await Promise.all(panels.map(({ renderer }) => renderer.backend.device?.queue.onSubmittedWorkDone()));
}

await draw(0);
window.film = { draw, total, backend };
