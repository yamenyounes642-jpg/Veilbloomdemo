'use strict';
// Stormfall · Core: constants, renderer, sound, textures, collision and ray casting

// ===== Core constants =====
const MAP = 180;           // map half-size (world is -MAP..MAP)
const G = 4, H = 4;        // build grid cell width & height
const GRAV = 26, JUMP = 9.2, WALK = 7, SPRINT = 10.5;
const RAD = 0.4, CH = 1.8, STEP = 0.55;
const RAR = ['Common', 'Uncommon', 'Rare', 'Epic', 'Legendary'];
const RCOL = ['#b8b8b8', '#5ecb3c', '#3aa0ff', '#b452ff', '#f5a623'];
const MATS = ['wood', 'stone', 'metal'];
const MATNAME = { wood: 'Wood', stone: 'Brick', metal: 'Metal' };
const MATHP = { wood: 150, stone: 300, metal: 500 };
const MATBT = { wood: 2, stone: 4, metal: 6 };
const $ = id => document.getElementById(id);
const rand = (a, b) => a + Math.random() * (b - a);
const randi = (a, b) => Math.floor(rand(a, b + 1));
const pick = a => a[Math.floor(Math.random() * a.length)];
const clamp = (v, a, b) => v < a ? a : v > b ? b : v;
const V3 = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z);

// ===== Renderer / scene =====
const canvas = $('c');
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance' });
renderer.setPixelRatio(Math.min(devicePixelRatio || 1, 1.5));
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFSoftShadowMap;
renderer.outputEncoding = THREE.sRGBEncoding;
const scene = new THREE.Scene();
scene.background = new THREE.Color('#8fd3ff');
scene.fog = new THREE.Fog('#a9dcff', 120, 420);
const camera = new THREE.PerspectiveCamera(70, 1, 0.1, 800);
const hemi = new THREE.HemisphereLight('#cfeaff', '#5a7a3a', 0.75);
scene.add(hemi);
const sun = new THREE.DirectionalLight('#fff4dc', 1.05);
sun.position.set(60, 120, 40);
sun.castShadow = true;
sun.shadow.mapSize.set(2048, 2048);
const sc = sun.shadow.camera; sc.left = -70; sc.right = 70; sc.top = 70; sc.bottom = -70; sc.near = 1; sc.far = 320;
sun.shadow.bias = -0.0008;
scene.add(sun); scene.add(sun.target);
function resize() {
  const w = innerWidth, h = innerHeight;
  renderer.setSize(w, h, false); camera.aspect = w / h; camera.updateProjectionMatrix();
}
addEventListener('resize', resize); resize();

// ===== Sound (synthesised with WebAudio) =====
let AC = null, master = null;
function audioInit() {
  if (AC) { AC.resume && AC.resume(); return; }
  try { AC = new (window.AudioContext || window.webkitAudioContext)(); master = AC.createGain(); master.gain.value = 0.35; master.connect(AC.destination); } catch (e) { AC = null; }
}
let noiseBuf = null;
function noise() {
  if (!noiseBuf) { noiseBuf = AC.createBuffer(1, AC.sampleRate * 0.6, AC.sampleRate); const d = noiseBuf.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1; }
  const s = AC.createBufferSource(); s.buffer = noiseBuf; return s;
}
function sfx(type, vol = 1) {
  if (!AC || vol <= 0.01) return;
  const t = AC.currentTime, g = AC.createGain(); g.connect(master);
  const env = (a, d) => { g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(a * vol, t + 0.005); g.gain.exponentialRampToValueAtTime(0.0001, t + d); };
  if (type === 'shot' || type === 'shotgun' || type === 'sniper' || type === 'smg') {
    const n = noise(), f = AC.createBiquadFilter(); f.type = 'lowpass';
    f.frequency.value = type === 'shotgun' ? 1400 : type === 'sniper' ? 2600 : type === 'smg' ? 3600 : 2600;
    n.connect(f); f.connect(g); env(type === 'smg' ? 0.5 : 0.9, type === 'shotgun' ? 0.35 : type === 'sniper' ? 0.5 : 0.14); n.start(t); n.stop(t + 0.6);
    const o = AC.createOscillator(); o.type = 'square'; o.frequency.setValueAtTime(type === 'shotgun' ? 90 : 160, t); o.frequency.exponentialRampToValueAtTime(40, t + 0.12);
    const g2 = AC.createGain(); g2.gain.setValueAtTime(0.25 * vol, t); g2.gain.exponentialRampToValueAtTime(0.0001, t + 0.12); o.connect(g2); g2.connect(master); o.start(t); o.stop(t + 0.15);
  } else if (type === 'pick' || type === 'build' || type === 'break') {
    const o = AC.createOscillator(); o.type = type === 'build' ? 'triangle' : 'square';
    o.frequency.setValueAtTime(type === 'build' ? 520 : type === 'break' ? 120 : 220, t); o.frequency.exponentialRampToValueAtTime(type === 'build' ? 880 : 70, t + 0.09);
    o.connect(g); env(type === 'break' ? 0.6 : 0.35, type === 'break' ? 0.3 : 0.1); o.start(t); o.stop(t + 0.3);
    if (type === 'break') { const n = noise(); n.connect(g); n.start(t); n.stop(t + 0.3); }
  } else if (type === 'hit' || type === 'head') {
    const o = AC.createOscillator(); o.type = 'sine'; o.frequency.value = type === 'head' ? 1600 : 1100; o.connect(g); env(0.4, 0.08); o.start(t); o.stop(t + 0.1);
  } else if (type === 'chest' || type === 'win' || type === 'elim') {
    const notes = type === 'chest' ? [660, 880, 1320] : type === 'elim' ? [880, 1175] : [523, 659, 784, 1047, 1319];
    notes.forEach((f, i) => { const o = AC.createOscillator(), gg = AC.createGain(); o.type = 'triangle'; o.frequency.value = f; const s = t + i * 0.09;
      gg.gain.setValueAtTime(0.0001, s); gg.gain.exponentialRampToValueAtTime(0.3 * vol, s + 0.01); gg.gain.exponentialRampToValueAtTime(0.0001, s + 0.4); o.connect(gg); gg.connect(master); o.start(s); o.stop(s + 0.45); });
  } else if (type === 'click' || type === 'reload') {
    const o = AC.createOscillator(); o.type = 'square'; o.frequency.value = type === 'reload' ? 300 : 900; o.connect(g); env(0.15, 0.04); o.start(t); o.stop(t + 0.05);
  } else if (type === 'hurt') {
    const o = AC.createOscillator(); o.type = 'sawtooth'; o.frequency.setValueAtTime(220, t); o.frequency.exponentialRampToValueAtTime(90, t + 0.2); o.connect(g); env(0.3, 0.2); o.start(t); o.stop(t + 0.22);
  } else if (type === 'glide') {
    const n = noise(), f = AC.createBiquadFilter(); f.type = 'bandpass'; f.frequency.value = 600; n.connect(f); f.connect(g); env(0.3, 0.5); n.start(t); n.stop(t + 0.55);
  }
}
// distance-based volume relative to the camera
const sfxAt = (type, pos, base = 1) => { const d = camera.position.distanceTo(pos); sfx(type, base * clamp(1 - d / 140, 0, 1) ** 1.6); };

// ===== Procedural textures =====
function canvasTex(w, h, draw, rep = 1) {
  const c = document.createElement('canvas'); c.width = w; c.height = h; const g = c.getContext('2d'); draw(g, w, h);
  const t = new THREE.CanvasTexture(c); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.repeat.set(rep, rep); t.encoding = THREE.sRGBEncoding; t.anisotropy = 4; return t;
}
const texGrass = canvasTex(256, 256, (g, w, h) => {
  g.fillStyle = '#5fae46'; g.fillRect(0, 0, w, h);
  for (let i = 0; i < 2600; i++) { g.fillStyle = `hsl(${rand(85, 115)},${rand(40, 60)}%,${rand(32, 52)}%)`; g.fillRect(rand(0, w), rand(0, h), 2, rand(2, 6)); }
}, 90);
const texWood = canvasTex(128, 128, (g, w, h) => {
  g.fillStyle = '#b57a40'; g.fillRect(0, 0, w, h);
  for (let y = 0; y < h; y += 16) { g.fillStyle = `hsl(28,${rand(45, 60)}%,${rand(38, 50)}%)`; g.fillRect(0, y + 1, w, 14); g.fillStyle = '#5a3415'; g.fillRect(0, y, w, 2); }
  for (let i = 0; i < 60; i++) { g.fillStyle = 'rgba(80,40,10,.25)'; g.fillRect(rand(0, w), rand(0, h), rand(10, 40), 1); }
  g.fillStyle = '#4a2a0f'; for (let y = 0; y < h; y += 16) { g.fillRect(6, y + 7, 3, 3); g.fillRect(w - 9, y + 7, 3, 3); }
});
const texBrick = canvasTex(128, 128, (g, w, h) => {
  g.fillStyle = '#d8d0c4'; g.fillRect(0, 0, w, h);
  for (let r = 0; r < 8; r++) for (let c = -1; c < 4; c++) { g.fillStyle = `hsl(${rand(8, 18)},${rand(35, 50)}%,${rand(42, 55)}%)`; g.fillRect(c * 36 + (r % 2) * 18 + 2, r * 16 + 2, 32, 12); }
});
const texMetal = canvasTex(128, 128, (g, w, h) => {
  const gr = g.createLinearGradient(0, 0, w, h); gr.addColorStop(0, '#9aa3ad'); gr.addColorStop(1, '#6d7580'); g.fillStyle = gr; g.fillRect(0, 0, w, h);
  g.strokeStyle = '#4b525b'; g.lineWidth = 3; g.strokeRect(2, 2, w - 4, h - 4); g.beginPath(); g.moveTo(0, h / 2); g.lineTo(w, h / 2); g.stroke();
  g.fillStyle = '#d7dde3'; [[10, 10], [w - 14, 10], [10, h - 14], [w - 14, h - 14], [10, h / 2 - 8], [w - 14, h / 2 - 8]].forEach(([x, y]) => { g.beginPath(); g.arc(x + 2, y + 2, 3, 0, 7); g.fill(); });
});
const texRoof = canvasTex(128, 128, (g, w, h) => {
  g.fillStyle = '#b0413e'; g.fillRect(0, 0, w, h);
  for (let y = 0; y < h; y += 16) for (let x = 0; x < w; x += 16) { g.fillStyle = `hsl(2,${rand(45, 60)}%,${rand(36, 46)}%)`; g.fillRect(x + ((y / 16) % 2) * 8, y, 15, 15); }
});
const MATTEX = { wood: texWood, stone: texBrick, metal: texMetal };
const mats = {};
for (const m of MATS) {
  mats[m] = new THREE.MeshLambertMaterial({ map: MATTEX[m] });
  mats[m + '_b'] = new THREE.MeshLambertMaterial({ map: MATTEX[m], transparent: true, opacity: 0.55, color: '#bfe6ff' });
}
mats.roof = new THREE.MeshLambertMaterial({ map: texRoof });
const lam = c => new THREE.MeshLambertMaterial({ color: c });

// ===== Solids: everything that blocks movement / bullets =====
// s = {min:[x,y,z], max:[x,y,z], kind, mat, hp, maxHp, mesh, ramp, harvest, key, build}
const solids = [];
const SG = 16, sgrid = new Map();
const gkey = (ix, iz) => ix * 4096 + iz;
function gridCells(s, fn) {
  const x0 = Math.floor(s.min[0] / SG), x1 = Math.floor(s.max[0] / SG), z0 = Math.floor(s.min[2] / SG), z1 = Math.floor(s.max[2] / SG);
  for (let ix = x0; ix <= x1; ix++) for (let iz = z0; iz <= z1; iz++) fn(gkey(ix, iz));
}
const buildMap = new Map();
function addSolid(s) {
  s.alive = true; solids.push(s);
  gridCells(s, k => { let a = sgrid.get(k); if (!a) sgrid.set(k, a = []); a.push(s); });
  if (s.key) buildMap.set(s.key, s);
  if (s.mesh && !s.mesh.parent) scene.add(s.mesh);
  return s;
}
function removeSolid(s) {
  if (!s.alive) return; s.alive = false;
  const i = solids.indexOf(s); if (i >= 0) solids.splice(i, 1);
  gridCells(s, k => { const a = sgrid.get(k); if (a) { const j = a.indexOf(s); if (j >= 0) a.splice(j, 1); } });
  if (s.key && buildMap.get(s.key) === s) buildMap.delete(s.key);
  if (s.mesh) scene.remove(s.mesh);
}
let qstamp = 1;
function near(x, z, r) {
  const out = []; qstamp++;
  const x0 = Math.floor((x - r) / SG), x1 = Math.floor((x + r) / SG), z0 = Math.floor((z - r) / SG), z1 = Math.floor((z + r) / SG);
  for (let ix = x0; ix <= x1; ix++) for (let iz = z0; iz <= z1; iz++) {
    const a = sgrid.get(gkey(ix, iz)); if (!a) continue;
    for (const s of a) if (s._q !== qstamp) { s._q = qstamp; out.push(s); }
  }
  return out;
}
// ramp surface fraction (0 at the low edge, 1 at the high edge)
function rampT(s, x, z) {
  const r = s.ramp, x0 = s.min[0], z0 = s.min[2];
  return r.dir === 0 ? (z - z0) / G : r.dir === 1 ? (x - x0) / G : r.dir === 2 ? 1 - (z - z0) / G : 1 - (x - x0) / G;
}
function rampCoef(s) { // t = a*x + b*z + c
  const d = s.ramp.dir, x0 = s.min[0], z0 = s.min[2];
  return d === 0 ? [0, 1 / G, -z0 / G] : d === 1 ? [1 / G, 0, -x0 / G] : d === 2 ? [0, -1 / G, 1 + z0 / G] : [-1 / G, 0, 1 + x0 / G];
}

// ===== Ray casting =====
function rayBox(o, d, mn, mx, tmax) {
  let t0 = 0, t1 = tmax, ax = -1;
  for (let i = 0; i < 3; i++) {
    const oi = i === 0 ? o.x : i === 1 ? o.y : o.z, di = i === 0 ? d.x : i === 1 ? d.y : d.z;
    if (Math.abs(di) < 1e-9) { if (oi < mn[i] || oi > mx[i]) return -1; continue; }
    let a = (mn[i] - oi) / di, b = (mx[i] - oi) / di; if (a > b) { const tmp = a; a = b; b = tmp; }
    if (a > t0) { t0 = a; ax = i; } if (b < t1) t1 = b; if (t0 > t1) return -1;
  }
  return t0;
}
function rayRamp(o, d, s, tmax) {
  const [a, b, c] = rampCoef(s), y0 = s.min[1];
  const den = d.y - H * (a * d.x + b * d.z); if (Math.abs(den) < 1e-6) return -1;
  const t = (y0 + H * (a * o.x + b * o.z + c) - o.y) / den;
  if (t < 0 || t > tmax) return -1;
  const x = o.x + d.x * t, z = o.z + d.z * t;
  if (x < s.min[0] || x > s.max[0] || z < s.min[2] || z > s.max[2]) return -1;
  return t;
}
const chars = []; // player + bots
// returns {t, solid?, char?, head}
function rayCast(o, d, tmax, ignore, noChars) {
  let best = { t: tmax, solid: null, char: null, head: false };
  for (const s of solids) {
    const t = s.ramp ? rayRamp(o, d, s, best.t) : rayBox(o, d, s.min, s.max, best.t);
    if (t >= 0 && t < best.t) { best.t = t; best.solid = s; }
  }
  if (!noChars) for (const c of chars) {
    if (!c.alive || c === ignore || c.mode === 'bus') continue;
    const p = c.pos, mn = [p.x - 0.45, p.y, p.z - 0.45], mx = [p.x + 0.45, p.y + 1.85, p.z + 0.45];
    const t = rayBox(o, d, mn, mx, best.t);
    if (t >= 0 && t < best.t) { best.t = t; best.char = c; best.solid = null; best.head = (o.y + d.y * t) > p.y + 1.42; }
  }
  return best;
}
const lineOfSight = (a, b, ignore) => { const d = b.clone().sub(a), L = d.length(); d.divideScalar(L); return rayCast(a, d, L, ignore, true).solid === null; };

// ===== Particles (tiny cubes) =====
const parts = [];
const partGeo = new THREE.BoxGeometry(0.18, 0.18, 0.18);
function burst(pos, color, n = 8, spd = 5) {
  const m = new THREE.MeshBasicMaterial({ color });
  for (let i = 0; i < n; i++) {
    const p = new THREE.Mesh(partGeo, m); p.position.copy(pos); scene.add(p);
    parts.push({ m: p, v: V3(rand(-1, 1), rand(0.3, 1.4), rand(-1, 1)).multiplyScalar(spd), life: rand(0.4, 0.8) });
  }
}
// bullet tracers
const tracers = [];
function tracer(a, b, color = '#fff6c0') {
  const g = new THREE.BufferGeometry().setFromPoints([a, b]);
  const l = new THREE.Line(g, new THREE.LineBasicMaterial({ color, transparent: true, opacity: 0.9 }));
  scene.add(l); tracers.push({ l, life: 0.07 });
}
function updateFx(dt) {
  for (let i = parts.length - 1; i >= 0; i--) {
    const p = parts[i]; p.life -= dt; p.v.y -= 18 * dt; p.m.position.addScaledVector(p.v, dt); p.m.rotation.x += dt * 8;
    if (p.life <= 0 || p.m.position.y < 0) { scene.remove(p.m); parts.splice(i, 1); }
  }
  for (let i = tracers.length - 1; i >= 0; i--) {
    const t = tracers[i]; t.life -= dt; t.l.material.opacity = Math.max(0, t.life / 0.07);
    if (t.life <= 0) { scene.remove(t.l); t.l.geometry.dispose(); t.l.material.dispose(); tracers.splice(i, 1); }
  }
}
