'use strict';
// Stormfall · World: build pieces, island, towns, houses, trees, rocks, chests, character and ship models

// ===== Build pieces (shared by houses and player/bot building) =====
const RL = Math.hypot(G, H);
const geo = {
  wallZ: new THREE.BoxGeometry(G, H, 0.3), wallX: new THREE.BoxGeometry(0.3, H, G),
  floor: new THREE.BoxGeometry(G, 0.2, G), ramp: new THREE.BoxGeometry(G, 0.2, RL)
};
const RAMPROT = [0, Math.PI / 2, Math.PI, -Math.PI / 2];
// type: wall|floor|ramp ; (a,b) cell or edge coords ; L level ; o = axis ('x'|'z') for walls, dir 0..3 for ramps
function pieceKey(type, a, b, L, o) { return type === 'wall' ? `w${o}_${a}_${b}_${L}` : `${type[0]}_${a}_${b}_${L}`; }
function pieceGeom(type, a, b, L, o) {
  const y = L * H;
  if (type === 'wall') {
    if (o === 'z') return { min: [a * G, y, b * G - 0.15], max: [a * G + G, y + H, b * G + 0.15], pos: [a * G + G / 2, y + H / 2, b * G], g: geo.wallZ };
    return { min: [a * G - 0.15, y, b * G], max: [a * G + 0.15, y + H, b * G + G], pos: [a * G, y + H / 2, b * G + G / 2], g: geo.wallX };
  }
  if (type === 'floor') return { min: [a * G, y - 0.1, b * G], max: [a * G + G, y + 0.1, b * G + G], pos: [a * G + G / 2, y, b * G + G / 2], g: geo.floor };
  return { min: [a * G, y, b * G], max: [a * G + G, y + H, b * G + G], pos: [a * G + G / 2, y + H / 2, b * G + G / 2], g: geo.ramp, ramp: { dir: o } };
}
function placePieceMesh(m, type, pg, o) {
  m.position.set(...pg.pos);
  if (type === 'ramp') { m.rotation.order = 'YXZ'; m.rotation.set(-Math.atan2(H, G), RAMPROT[o], 0); }
  else m.rotation.set(0, 0, 0);
}
function makePiece(type, a, b, L, o, mat, opt = {}) {
  const pg = pieceGeom(type, a, b, L, o);
  const m = new THREE.Mesh(pg.g, opt.roof ? mats.roof : mats[mat]);
  placePieceMesh(m, type, pg, o); m.castShadow = true; m.receiveShadow = true;
  const hp = opt.hp || MATHP[mat];
  return { min: pg.min, max: pg.max, ramp: pg.ramp || null, kind: type, mat, hp, maxHp: hp, mesh: m, harvest: mat, key: pieceKey(type, a, b, L, o), build: true, house: !!opt.house };
}

// ===== Ground, sea, sand =====
{
  const sea = new THREE.Mesh(new THREE.PlaneGeometry(3000, 3000), new THREE.MeshLambertMaterial({ color: '#2a8bd8' }));
  sea.rotation.x = -Math.PI / 2; sea.position.y = -0.6; scene.add(sea);
  const sand = new THREE.Mesh(new THREE.PlaneGeometry(MAP * 2 + 34, MAP * 2 + 34), new THREE.MeshLambertMaterial({ color: '#ecd99b' }));
  sand.rotation.x = -Math.PI / 2; sand.position.y = -0.08; sand.receiveShadow = true; scene.add(sand);
  const grass = new THREE.Mesh(new THREE.PlaneGeometry(MAP * 2, MAP * 2), new THREE.MeshLambertMaterial({ map: texGrass }));
  grass.rotation.x = -Math.PI / 2; grass.receiveShadow = true; scene.add(grass);
}
const LAKE = { x: 40, z: 128, r: 17 };
{
  const lake = new THREE.Mesh(new THREE.CircleGeometry(LAKE.r, 40), new THREE.MeshLambertMaterial({ color: '#3fa7ee', transparent: true, opacity: 0.9 }));
  lake.rotation.x = -Math.PI / 2; lake.position.set(LAKE.x, 0.03, LAKE.z); scene.add(lake);
}

// ===== Points of interest =====
const POIS = [
  { name: 'Crater Town', x: 0, z: 0, houses: 6, r: 34 },
  { name: 'Maple Grove', x: -112, z: -96, houses: 4, r: 28 },
  { name: 'Rusty Docks', x: 122, z: -118, houses: 2, r: 30, docks: true },
  { name: 'Sunny Shores', x: -122, z: 112, houses: 3, r: 26 },
  { name: 'Pine Ridge', x: 112, z: 98, houses: 3, r: 26 },
  { name: 'Old Mill', x: -8, z: -136, houses: 2, r: 20 },
  { name: 'Lucky Lake', x: 40, z: 128, houses: 1, r: 26 },
  { name: 'Windy Flats', x: -150, z: 0, houses: 2, r: 20 },
  { name: 'Dusty Barn', x: 150, z: 10, houses: 2, r: 20 }
];
const houseRects = []; // world rects for spacing
const chests = [];
const lootSpots = [];
const chestGeo = new THREE.BoxGeometry(1.2, 0.7, 0.8), lidGeo = new THREE.BoxGeometry(1.24, 0.22, 0.84);
const chestMat = new THREE.MeshLambertMaterial({ color: '#e0a526', emissive: '#6a4300' });
const chestTrim = new THREE.MeshLambertMaterial({ color: '#7a4a18' });
const sparkMat = new THREE.MeshBasicMaterial({ color: '#fff3a0', transparent: true, opacity: 0.8 });
function makeChest(x, y, z, rot = 0) {
  const g = new THREE.Group();
  const b = new THREE.Mesh(chestGeo, chestMat); b.position.y = 0.35; b.castShadow = true; g.add(b);
  const lid = new THREE.Mesh(lidGeo, chestTrim); lid.position.y = 0.8; g.add(lid);
  const sp = new THREE.Mesh(new THREE.OctahedronGeometry(0.16), sparkMat); sp.position.y = 1.4; g.add(sp);
  g.position.set(x, y, z); g.rotation.y = rot; scene.add(g);
  chests.push({ pos: V3(x, y, z), mesh: g, spark: sp, opened: false });
}
function rectFree(x0, z0, x1, z1, pad) {
  if (Math.abs(x0) > MAP - 8 || Math.abs(x1) > MAP - 8 || Math.abs(z0) > MAP - 8 || Math.abs(z1) > MAP - 8) return false;
  for (const r of houseRects) if (x0 - pad < r[2] && x1 + pad > r[0] && z0 - pad < r[3] && z1 + pad > r[1]) return false;
  return true;
}
function buildHouse(cx, cz, w, d, stories, mat) {
  const doorSide = randi(0, 3), doorIdx = randi(0, (doorSide % 2 ? d : w) - 1);
  const hp = mat === 'wood' ? 200 : mat === 'stone' ? 350 : 500;
  const add = (t, a, b, L, o, roof) => { const k = pieceKey(t, a, b, L, o); if (!buildMap.has(k)) addSolid(makePiece(t, a, b, L, o, mat, { house: true, roof, hp })); };
  for (let L = 0; L < stories; L++) {
    for (let i = 0; i < w; i++) {
      if (!(L === 0 && doorSide === 0 && doorIdx === i)) add('wall', cx + i, cz, L, 'z');
      if (!(L === 0 && doorSide === 2 && doorIdx === i)) add('wall', cx + i, cz + d, L, 'z');
    }
    for (let j = 0; j < d; j++) {
      if (!(L === 0 && doorSide === 1 && doorIdx === j)) add('wall', cx, cz + j, L, 'x');
      if (!(L === 0 && doorSide === 3 && doorIdx === j)) add('wall', cx + w, cz + j, L, 'x');
    }
  }
  for (let i = 0; i < w; i++) for (let j = 0; j < d; j++) {
    add('floor', cx + i, cz + j, 0);
    for (let L = 1; L < stories; L++) if (!(i === 0 && j === 0)) add('floor', cx + i, cz + j, L);
    add('floor', cx + i, cz + j, stories, null, true);
  }
  for (let L = 1; L < stories; L++) add('ramp', cx, cz, L - 1, 0);
  // chest + loot inside
  const cells = [];
  for (let i = 0; i < w; i++) for (let j = 0; j < d; j++) if (!(stories > 1 && i === 0 && j <= 1)) cells.push([i, j]);
  const c = pick(cells);
  makeChest((cx + c[0]) * G + G / 2, 0.1, (cz + c[1]) * G + G / 2, randi(0, 3) * Math.PI / 2);
  if (stories > 1 && Math.random() < 0.7) { const c2 = pick(cells); makeChest((cx + c2[0]) * G + G / 2, H + 0.1, (cz + c2[1]) * G + G / 2); }
  for (const [i, j] of cells) if (Math.random() < 0.35) lootSpots.push(V3((cx + i) * G + rand(1, 3), 0.15, (cz + j) * G + rand(1, 3)));
  houseRects.push([cx * G, cz * G, (cx + w) * G, (cz + d) * G]);
}
const containers = [];
const contCols = ['#c0392b', '#2471a3', '#1e8449', '#d68910', '#7d3c98'];
function buildContainer(x, z, rotX, y = 0) {
  const sx = rotX ? 7 : 3, sz = rotX ? 3 : 7;
  const m = new THREE.Mesh(new THREE.BoxGeometry(sx, 3, sz), new THREE.MeshLambertMaterial({ map: texMetal, color: pick(contCols) }));
  m.position.set(x, y + 1.5, z); m.castShadow = m.receiveShadow = true;
  addSolid({ min: [x - sx / 2, y, z - sz / 2], max: [x + sx / 2, y + 3, z + sz / 2], kind: 'container', mat: 'metal', hp: 400, maxHp: 400, mesh: m, harvest: 'metal' });
  houseRects.push([x - sx / 2, z - sz / 2, x + sx / 2, z + sz / 2]);
}
// ===== Trees & rocks =====
const trunkGeo = new THREE.CylinderGeometry(0.32, 0.45, 3, 7), leafGeo = new THREE.ConeGeometry(2.1, 3.4, 8), leafGeo2 = new THREE.ConeGeometry(1.5, 2.6, 8);
const trunkMat = lam('#7a4b26'), leafMats = [lam('#2f8f3a'), lam('#3aa349'), lam('#267a33')];
function clearSpot(x, z, pad) {
  if (Math.abs(x) > MAP - 4 || Math.abs(z) > MAP - 4) return false;
  if (Math.hypot(x - LAKE.x, z - LAKE.z) < LAKE.r + 2) return false;
  for (const r of houseRects) if (x > r[0] - pad && x < r[2] + pad && z > r[1] - pad && z < r[3] + pad) return false;
  return true;
}
function makeTree(x, z) {
  const g = new THREE.Group(), s = rand(0.85, 1.3);
  const t = new THREE.Mesh(trunkGeo, trunkMat); t.position.y = 1.5; t.castShadow = true; g.add(t);
  const lm = pick(leafMats);
  const l1 = new THREE.Mesh(leafGeo, lm); l1.position.y = 4.2; l1.castShadow = true; g.add(l1);
  const l2 = new THREE.Mesh(leafGeo2, lm); l2.position.y = 5.8; l2.castShadow = true; g.add(l2);
  g.scale.setScalar(s); g.position.set(x, 0, z); g.rotation.y = rand(0, 6);
  addSolid({ min: [x - 0.5 * s, 0, z - 0.5 * s], max: [x + 0.5 * s, 7 * s, z + 0.5 * s], kind: 'tree', mat: 'wood', hp: 200, maxHp: 200, mesh: g, harvest: 'wood' });
}
const rockMat = lam('#8d9096');
function makeRock(x, z) {
  const s = rand(1.2, 2.6), m = new THREE.Mesh(new THREE.DodecahedronGeometry(s, 0), rockMat);
  m.position.set(x, s * 0.45, z); m.scale.y = 0.75; m.rotation.set(rand(0, 3), rand(0, 3), 0); m.castShadow = m.receiveShadow = true;
  addSolid({ min: [x - s * 0.8, 0, z - s * 0.8], max: [x + s * 0.8, s * 1.1, z + s * 0.8], kind: 'rock', mat: 'stone', hp: 300, maxHp: 300, mesh: m, harvest: 'stone' });
}
function genWorld() {
  for (const x of solids.slice()) removeSolid(x);
  buildMap.clear(); houseRects.length = 0; lootSpots.length = 0;
  for (const ch of chests) scene.remove(ch.mesh); chests.length = 0;
  for (const e of loots.slice()) removeLoot(e);
  building.length = 0;
for (const p of POIS) {
  let placed = 0, tries = 0;
  while (placed < p.houses && tries++ < 200) {
    const w = randi(2, 3), d = randi(2, 3), st = Math.random() < 0.45 ? 2 : 1;
    const cx = Math.floor((p.x + rand(-p.r, p.r)) / G), cz = Math.floor((p.z + rand(-p.r, p.r)) / G);
    if (Math.hypot(cx * G - LAKE.x, cz * G - LAKE.z) < LAKE.r + 10) continue;
    if (!rectFree(cx * G, cz * G, (cx + w) * G, (cz + d) * G, 6)) continue;
    buildHouse(cx, cz, w, d, st, p.docks ? 'metal' : pick(['wood', 'wood', 'stone']));
    placed++;
  }
  if (p.docks) for (let i = 0; i < 12; i++) {
    const x = p.x + rand(-26, 26), z = p.z + rand(-26, 26), rx = Math.random() < 0.5;
    if (rectFree(x - 4, z - 4, x + 4, z + 4, 2)) { buildContainer(x, z, rx); if (Math.random() < 0.3) buildContainer(x, z, rx, 3); }
  }
}

for (let i = 0; i < 190; i++) {
  let x, z, k = 0;
  do {
    if (Math.random() < 0.3) { x = 112 + rand(-34, 34); z = 98 + rand(-34, 34); } else { x = rand(-MAP, MAP); z = rand(-MAP, MAP); }
  } while (!clearSpot(x, z, 3) && k++ < 20);
  if (k < 20) makeTree(x, z);
}
for (let i = 0; i < 55; i++) { const x = rand(-MAP, MAP), z = rand(-MAP, MAP); if (clearSpot(x, z, 4)) makeRock(x, z); }
for (let i = 0; i < 14; i++) { const x = rand(-MAP + 10, MAP - 10), z = rand(-MAP + 10, MAP - 10); if (clearSpot(x, z, 3)) makeChest(x, 0, z, rand(0, 6)); }
for (let i = 0; i < 40; i++) { const x = rand(-MAP + 10, MAP - 10), z = rand(-MAP + 10, MAP - 10); if (clearSpot(x, z, 2)) lootSpots.push(V3(x, 0.15, z)); }

}
// ===== Characters =====
const SKINS = ['#f1c27d', '#e0ac69', '#c68642', '#8d5524', '#ffdbac', '#a8714a'];
const SHIRTS = ['#e74c3c', '#3498db', '#9b59b6', '#1abc9c', '#f39c12', '#2ecc71', '#e84393', '#34495e', '#ff7f50', '#00b4d8', '#ffd166', '#6c5ce7'];
const PANTS = ['#2c3e50', '#34495e', '#5d4037', '#1b2631', '#4a235a', '#145a32', '#7b241c'];
const gliderTex = canvasTex(128, 64, (g, w, h) => { const cs = ['#ff4d6d', '#ffd166', '#06d6a0', '#118ab2']; for (let i = 0; i < 8; i++) { g.fillStyle = cs[i % 4]; g.fillRect(i * 16, 0, 16, h); } });
function box(w, h, d, mat, x = 0, y = 0, z = 0) { const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), mat); m.position.set(x, y, z); m.castShadow = true; return m; }
function makeCharMesh(isPlayer) {
  const skin = lam(pick(SKINS)), shirt = lam(isPlayer ? '#ff9f1c' : pick(SHIRTS)), pants = lam(isPlayer ? '#22223b' : pick(PANTS)), hair = lam(pick(['#2b1b0e', '#5a3a1a', '#d4a017', '#111', '#b03a2e', '#e8e8e8']));
  const g = new THREE.Group();
  const limb = (w, h, d, mat, x, y) => { const p = new THREE.Group(); p.position.set(x, y, 0); const m = box(w, h, d, mat, 0, -h / 2, 0); p.add(m); g.add(p); return p; };
  const legL = limb(0.27, 0.8, 0.3, pants, -0.16, 0.8), legR = limb(0.27, 0.8, 0.3, pants, 0.16, 0.8);
  g.add(box(0.62, 0.72, 0.36, shirt, 0, 1.15, 0));
  const head = new THREE.Group(); head.position.y = 1.52; g.add(head);
  head.add(box(0.44, 0.42, 0.42, skin, 0, 0.21, 0));
  head.add(box(0.47, 0.14, 0.46, hair, 0, 0.42, -0.01));
  const eyeM = lam('#111'); head.add(box(0.07, 0.08, 0.02, eyeM, -0.1, 0.24, 0.215)); head.add(box(0.07, 0.08, 0.02, eyeM, 0.1, 0.24, 0.215));
  if (isPlayer) head.add(box(0.48, 0.06, 0.2, lam('#ffffff'), 0, 0.36, 0.2));
  const armL = limb(0.2, 0.7, 0.22, shirt, -0.42, 1.46), armR = limb(0.2, 0.7, 0.22, shirt, 0.42, 1.46);
  armL.children[0].add(box(0.18, 0.14, 0.2, skin, 0, -0.38, 0)); armR.children[0].add(box(0.18, 0.14, 0.2, skin, 0, -0.38, 0));
  const hold = new THREE.Group(); hold.position.set(0, -0.62, 0.04); hold.rotation.x = Math.PI / 2; armR.add(hold);
  const glider = new THREE.Group();
  const wing = new THREE.Mesh(new THREE.BoxGeometry(3, 0.06, 1.3), new THREE.MeshLambertMaterial({ map: gliderTex })); wing.position.y = 3.1; glider.add(wing);
  const strut = lam('#333'); glider.add(box(0.05, 1.6, 0.05, strut, -0.9, 2.3, 0)); glider.add(box(0.05, 1.6, 0.05, strut, 0.9, 2.3, 0));
  glider.visible = false; g.add(glider);
  scene.add(g);
  return { g, legL, legR, armL, armR, head, hold, glider };
}
// weapon models
const gunMetal = lam('#2d3138'), gunDark = lam('#1a1c20'), woodBrown = lam('#6e4524');
function makeGunMesh(type, rarity) {
  const g = new THREE.Group(), acc = new THREE.MeshLambertMaterial({ color: rarity >= 0 ? RCOL[rarity] : '#999', emissive: rarity >= 3 ? RCOL[rarity] : '#000', emissiveIntensity: 0.3 });
  const b = (w, h, d, m, x, y, z) => g.add(box(w, h, d, m, x, y, z));
  if (type === 'pickaxe') { b(0.06, 0.06, 1.0, woodBrown, 0, 0, 0.3); b(0.9, 0.12, 0.12, lam('#8fd3ff'), 0, 0, 0.8); b(0.14, 0.14, 0.14, acc, 0, 0, 0.8); }
  else if (type === 'ar') { b(0.1, 0.16, 0.8, gunMetal, 0, 0.03, 0.25); b(0.08, 0.2, 0.12, gunDark, 0, -0.12, 0.18); b(0.1, 0.12, 0.25, acc, 0, 0.02, -0.2); b(0.05, 0.05, 0.3, gunDark, 0, 0.05, 0.75); }
  else if (type === 'shotgun') { b(0.09, 0.09, 1.0, gunDark, 0, 0.05, 0.4); b(0.12, 0.1, 0.3, woodBrown, 0, -0.04, 0.45); b(0.1, 0.16, 0.35, acc, 0, 0, -0.1); }
  else if (type === 'smg') { b(0.1, 0.17, 0.5, gunMetal, 0, 0.02, 0.15); b(0.07, 0.24, 0.08, gunDark, 0, -0.16, 0.18); b(0.1, 0.06, 0.2, acc, 0, 0.12, 0.1); }
  else if (type === 'sniper') { b(0.09, 0.13, 1.2, gunMetal, 0, 0.02, 0.4); b(0.07, 0.07, 0.4, gunDark, 0, 0.16, 0.3); b(0.12, 0.16, 0.35, acc, 0, -0.02, -0.25); }
  else if (type === 'pistol') { b(0.09, 0.14, 0.32, gunMetal, 0, 0.03, 0.12); b(0.08, 0.18, 0.1, acc, 0, -0.1, 0.02); }
  return g;
}
// drop ship
function makeShip() {
  const g = new THREE.Group();
  const body = new THREE.Mesh(new THREE.SphereGeometry(5, 18, 12), lam('#2ec4b6')); body.scale.set(1, 0.75, 2.3); body.position.y = 6; g.add(body);
  const stripe = new THREE.Mesh(new THREE.SphereGeometry(5.05, 18, 12, 0, Math.PI * 2, 1.35, 0.4), lam('#ff9f1c')); stripe.scale.copy(body.scale); stripe.position.y = 6; g.add(stripe);
  g.add(box(3.4, 2.2, 7, lam('#ffbf69'), 0, 0.6, 0));
  g.add(box(3.5, 0.8, 1.5, lam('#cbf3f0'), 0, 1.1, 3.2));
  for (const s of [-1, 1]) { g.add(box(4, 0.3, 1.6, lam('#ff9f1c'), s * 4.5, 5, -3)); const p = box(0.3, 3, 0.3, gunDark, s * 6.3, 5, -3.9); p.name = 'prop'; g.add(p); }
  g.add(box(0.3, 3, 2.2, lam('#ff9f1c'), 0, 9, -10));
  scene.add(g); return g;
}
