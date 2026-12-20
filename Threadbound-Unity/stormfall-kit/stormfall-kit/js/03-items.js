'use strict';
// Stormfall · Items: weapons, heals, ammo, ground loot, chests, character physics, damage

// ===== Items =====
const WEP = {
  ar: { name: 'Assault Rifle', dmg: [30, 31, 33, 35, 37], rof: 5.5, mag: 30, ammo: 'medium', spread: 0.035, aim: 0.01, range: 240, reload: 2.2, auto: true, pellets: 1, hs: 1.5, snd: 'shot' },
  shotgun: { name: 'Pump Shotgun', dmg: [8, 9, 10, 11, 12], rof: 1.0, mag: 5, ammo: 'shells', spread: 0.085, aim: 0.07, range: 45, reload: 4, auto: false, pellets: 10, hs: 1.6, snd: 'shotgun' },
  smg: { name: 'SMG', dmg: [16, 17, 18, 19, 20], rof: 11, mag: 30, ammo: 'light', spread: 0.05, aim: 0.03, range: 130, reload: 2, auto: true, pellets: 1, hs: 1.5, snd: 'smg' },
  sniper: { name: 'Bolt Sniper', dmg: [95, 100, 105, 110, 116], rof: 0.45, mag: 1, ammo: 'heavy', spread: 0.12, aim: 0, range: 600, reload: 2.6, auto: false, pellets: 1, hs: 2.5, snd: 'sniper', scope: true },
  pistol: { name: 'Pistol', dmg: [22, 23, 24, 25, 27], rof: 6.5, mag: 16, ammo: 'light', spread: 0.03, aim: 0.012, range: 150, reload: 1.5, auto: false, pellets: 1, hs: 2, snd: 'shot' }
};
const CONS = {
  bandage: { name: 'Bandages', max: 15, time: 3.5, give: 5, col: '#f2f2f2' },
  medkit: { name: 'Med Kit', max: 3, time: 8, give: 1, col: '#e74c3c' },
  shieldS: { name: 'Shield Cell', max: 6, time: 2, give: 3, col: '#5fd0ff' },
  shieldB: { name: 'Shield Tonic', max: 3, time: 5, give: 1, col: '#2f6dff' }
};
const AMMO = { light: { name: 'Light Ammo', give: 36, col: '#9fe870' }, medium: { name: 'Medium Ammo', give: 30, col: '#7ab8ff' }, heavy: { name: 'Heavy Ammo', give: 6, col: '#ff6b6b' }, shells: { name: 'Shells', give: 10, col: '#ffd166' } };
function rollRarity(boost) {
  const w = boost ? [16, 30, 30, 16, 8] : [42, 30, 17, 8, 3]; let r = Math.random() * 100;
  for (let i = 0; i < 5; i++) { if ((r -= w[i]) < 0) return i; } return 0;
}
function randomWeapon(boost) {
  const t = pick(['ar', 'ar', 'ar', 'shotgun', 'shotgun', 'shotgun', 'smg', 'smg', 'pistol', 'pistol', 'sniper']);
  return { k: 'w', type: t, r: rollRarity(boost), mag: WEP[t].mag };
}
function randomCons() { const t = pick(['bandage', 'bandage', 'medkit', 'shieldS', 'shieldS', 'shieldB']); return { k: 'c', type: t, n: CONS[t].give }; }
const itemName = it => it.k === 'w' ? `${RAR[it.r]} ${WEP[it.type].name}` : CONS[it.type].name;

// ===== Loot on the ground =====
const loots = [];
const beamGeo = new THREE.CylinderGeometry(0.08, 0.08, 6, 6, 1, true);
function lootMesh(e) {
  const g = new THREE.Group();
  if (e.item && e.item.k === 'w') {
    const gm = makeGunMesh(e.item.type, e.item.r); gm.scale.setScalar(1.3); gm.rotation.y = Math.PI / 2; g.add(gm);
    const beam = new THREE.Mesh(beamGeo, new THREE.MeshBasicMaterial({ color: RCOL[e.item.r], transparent: true, opacity: 0.35, depthWrite: false })); beam.position.y = 3; g.add(beam);
  } else if (e.item) {
    const c = CONS[e.item.type].col;
    if (e.item.type === 'bandage') g.add(box(0.35, 0.35, 0.35, lam(c)));
    else if (e.item.type === 'medkit') { g.add(box(0.6, 0.4, 0.4, lam(c))); g.add(box(0.3, 0.08, 0.42, lam('#fff'), 0, 0.05, 0)); }
    else { const b = new THREE.Mesh(new THREE.CylinderGeometry(0.16, 0.2, 0.45, 8), new THREE.MeshLambertMaterial({ color: c, emissive: c, emissiveIntensity: 0.4 })); g.add(b); }
  } else if (e.ammo) { g.add(box(0.4, 0.3, 0.3, lam('#333'))); g.add(box(0.42, 0.08, 0.32, lam(AMMO[e.ammo].col), 0, 0.16, 0)); }
  else if (e.mat) { const m = new THREE.Mesh(new THREE.BoxGeometry(0.5, 0.5, 0.5), mats[e.mat]); g.add(m); }
  scene.add(g); return g;
}
function dropLoot(e, pos, toss = true) {
  e.pos = pos.clone(); e.pos.y = Math.max(pos.y, 0) + 0.3; e.mesh = lootMesh(e); e.vel = toss ? V3(rand(-3, 3), 4, rand(-3, 3)) : V3(); e.spin = rand(0, 6); e.age = 0;
  e.mesh.position.copy(e.pos); loots.push(e); return e;
}
function removeLoot(e) { const i = loots.indexOf(e); if (i >= 0) loots.splice(i, 1); scene.remove(e.mesh); }
function updateLoot(dt) {
  for (const e of loots) {
    e.age += dt;
    if (e.vel.lengthSq() > 0.01) {
      e.vel.y -= 20 * dt; e.pos.addScaledVector(e.vel, dt);
      const gy = groundAt(e.pos.x, e.pos.z, e.pos.y) + 0.3;
      if (e.pos.y <= gy) { e.pos.y = gy; e.vel.set(0, 0, 0); }
    }
    e.spin += dt * 1.5; e.mesh.position.set(e.pos.x, e.pos.y + Math.sin(e.age * 2.5) * 0.08, e.pos.z); e.mesh.rotation.y = e.spin;
  }
  for (const c of chests) if (!c.opened) { c.spark.rotation.y += dt * 3; c.spark.position.y = 1.4 + Math.sin(performance.now() / 300) * 0.1; }
}
function openChest(ch) {
  if (ch.opened) return; ch.opened = true;
  ch.mesh.children[1].rotation.x = -1.2; ch.mesh.children[1].position.set(0, 1.0, -0.35); ch.spark.visible = false;
  const w = randomWeapon(true), p = ch.pos.clone(); p.y += 0.6;
  dropLoot({ item: w }, p); dropLoot({ item: randomCons() }, p);
  dropLoot({ ammo: WEP[w.type].ammo, n: AMMO[WEP[w.type].ammo].give }, p);
  dropLoot({ mat: pick(MATS), n: 30 }, p);
  if (Math.random() < 0.5) { const a = pick(Object.keys(AMMO)); dropLoot({ ammo: a, n: AMMO[a].give }, p); }
  sfxAt('chest', ch.pos);
  setTimeout(() => { scene.remove(ch.mesh); }, 4000);
}
function seedFloorLoot() {
  for (const s of lootSpots) {
    if (Math.random() < 0.55) dropLoot({ item: randomWeapon(false) }, s, false);
    else if (Math.random() < 0.6) dropLoot({ item: randomCons() }, s, false);
    const a = pick(Object.keys(AMMO)); dropLoot({ ammo: a, n: AMMO[a].give }, s.clone().add(V3(0.8, 0, 0.6)), false);
  }
}

// ===== Characters =====
function createChar(isPlayer, name) {
  const c = {
    name, isPlayer, pos: V3(0, 120, 0), vel: V3(), yaw: 0, pitch: 0, hp: 100, shield: 0, alive: true, mode: 'bus', onGround: false,
    mesh: makeCharMesh(isPlayer), inv: [null, null, null, null, null], sel: 0, ammo: { light: 0, medium: 0, heavy: 0, shells: 0 },
    mats: { wood: 0, stone: 0, metal: 0 }, kills: 0, fireCd: 0, reloadT: 0, using: null, walk: 0, gunKey: '', swing: 0, deadT: 0
  };
  chars.push(c); return c;
}
const curItem = c => c.sel === 0 ? null : c.inv[c.sel - 1];
function updateHeld(c) {
  const it = curItem(c), key = it ? (it.k === 'w' ? it.type + it.r : 'c' + it.type) : 'pick';
  if (key === c.gunKey) return; c.gunKey = key;
  const h = c.mesh.hold; while (h.children.length) h.remove(h.children[0]);
  if (!it) h.add(makeGunMesh('pickaxe', -1));
  else if (it.k === 'w') h.add(makeGunMesh(it.type, it.r));
  else { const m = lootMesh({ item: it }); scene.remove(m); m.scale.setScalar(0.8); m.position.z = 0.1; h.add(m); }
}
function addItem(c, it) {
  if (it.k === 'c') {
    for (const s of c.inv) if (s && s.k === 'c' && s.type === it.type && s.n < CONS[it.type].max) {
      const add = Math.min(it.n, CONS[it.type].max - s.n); s.n += add; it.n -= add; if (it.n <= 0) return true;
    }
  }
  const i = c.inv.indexOf(null); if (i < 0) return false;
  c.inv[i] = it; return true;
}

// ===== Collision & physics =====
function overlaps(x, y, z, s) {
  return !(x + RAD <= s.min[0] || x - RAD >= s.max[0] || z + RAD <= s.min[2] || z - RAD >= s.max[2] || y + CH <= s.min[1] || y >= s.max[1]);
}
function blocked(c, x, y, z) {
  const p = c.pos;
  for (const s of near(x, z, 2)) {
    if (s.ramp) continue;
    if (!overlaps(x, y, z, s)) continue;
    if (s.max[1] - y <= STEP) continue;
    if (overlaps(p.x, p.y, p.z, s)) continue; // already inside: let them walk out
    return s;
  }
  return null;
}
function groundAt(x, z, y) {
  let gy = 0;
  for (const s of near(x, z, 1)) {
    if (s.ramp) {
      if (x < s.min[0] || x > s.max[0] || z < s.min[2] || z > s.max[2]) continue;
      const sy = s.min[1] + H * clamp(rampT(s, x, z), 0, 1) + 0.1;
      if (sy <= y + 1.0 && sy > gy) gy = sy;
    } else {
      const r = RAD * 0.7;
      if (x + r <= s.min[0] || x - r >= s.max[0] || z + r <= s.min[2] || z - r >= s.max[2]) continue;
      if (s.max[1] <= y + STEP && s.max[1] > gy) gy = s.max[1];
    }
  }
  return gy;
}
function ceilingAt(x, z, y0, y1) {
  for (const s of near(x, z, 1)) {
    if (s.ramp) continue;
    const r = RAD * 0.8;
    if (x + r <= s.min[0] || x - r >= s.max[0] || z + r <= s.min[2] || z - r >= s.max[2]) continue;
    if (s.min[1] >= y0 && s.min[1] < y1) return s.min[1];
  }
  return null;
}
const LIM = MAP + 14;
function groundPhysics(c, dt, wx, wz, jump) {
  const p = c.pos; c.hitWall = false;
  const nx = clamp(p.x + wx * dt, -LIM, LIM);
  if (!blocked(c, nx, p.y, p.z)) p.x = nx; else c.hitWall = true;
  const nz = clamp(p.z + wz * dt, -LIM, LIM);
  if (!blocked(c, p.x, p.y, nz)) p.z = nz; else c.hitWall = true;
  if (jump && c.onGround) { c.vel.y = JUMP; c.onGround = false; }
  c.vel.y -= GRAV * dt;
  let ny = p.y + c.vel.y * dt;
  if (c.vel.y > 0) { const cy = ceilingAt(p.x, p.z, p.y + CH - 0.3, ny + CH); if (cy !== null) { ny = cy - CH; c.vel.y = 0; } }
  const gy = groundAt(p.x, p.z, p.y);
  if (ny <= gy) {
    if (c.vel.y < -21 && c.mode === 'ground') applyDamage(c, Math.round((-c.vel.y - 21) * 4.5), null, false, 'fall', null, true);
    ny = gy; c.vel.y = 0; c.onGround = true;
  } else if (c.onGround && c.vel.y <= 0 && p.y - gy < 0.7) { ny = gy; c.vel.y = 0; }
  else c.onGround = false;
  p.y = ny;
}
// sky diving / gliding
function airPhysics(c, dt, fx, fz) {
  const p = c.pos, gy = groundAt(p.x, p.z, p.y), h = p.y - gy;
  if (c.mode === 'fall') {
    const dive = c.isPlayer ? clamp(-c.pitch, 0, 1) : 0.6;
    c.vel.y = -(26 + dive * 16);
    if (h < 32) { c.mode = 'glide'; c.mesh.glider.visible = true; if (c.isPlayer) sfx('glide'); }
  } else c.vel.y = -7;
  const sp = c.mode === 'fall' ? 16 : 13;
  p.x = clamp(p.x + fx * sp * dt, -LIM, LIM); p.z = clamp(p.z + fz * sp * dt, -LIM, LIM);
  p.y += c.vel.y * dt;
  const g2 = groundAt(p.x, p.z, p.y + 2);
  if (p.y <= g2) { p.y = g2; c.vel.set(0, 0, 0); c.mode = 'ground'; c.onGround = true; c.mesh.glider.visible = false; c.landed && c.landed(); }
}

// ===== Damage & eliminations =====
let onElim = () => {}, onPlayerHurt = () => {}, onDmgNum = () => {};
function applyDamage(t, dmg, attacker, head, wname, srcPos, ignoreShield) {
  if (!t.alive || dmg <= 0) return;
  let d = dmg, sh = 0;
  if (!ignoreShield && t.shield > 0) { sh = Math.min(t.shield, d); t.shield -= sh; d -= sh; }
  t.hp -= d;
  if (attacker && attacker.isPlayer) onDmgNum(t, dmg, head, sh > 0 && d === 0);
  if (t.isPlayer) onPlayerHurt(srcPos);
  if (t.onHurt) t.onHurt(attacker);

  if (t.hp <= 0) eliminate(t, attacker, wname);
}
function eliminate(t, killer, wname) {
  t.alive = false; t.hp = 0;
  const center = t.pos.clone(); center.y += 1;
  burst(center, '#ffffff', 14, 6); burst(center, t.isPlayer ? '#ff9f1c' : '#9b4dff', 10, 4);
  t.mesh.g.visible = false;
  for (const it of t.inv) if (it) dropLoot({ item: it }, center);
  for (const a in t.ammo) if (t.ammo[a] > 0) dropLoot({ ammo: a, n: t.ammo[a] }, center);
  for (const m of MATS) if (t.mats[m] > 0) dropLoot({ mat: m, n: Math.min(t.mats[m], 150) }, center);
  t.inv = [null, null, null, null, null];
  if (killer && killer !== t) killer.kills++;
  onElim(t, killer, wname);
}
const aliveCount = () => chars.filter(c => c.alive).length;
