'use strict';
// Stormfall · Sky ship, storm and bot AI, character animation

// ===== Drop ship =====
const ship = { mesh: makeShip(), from: V3(), to: V3(), t: 0, dur: 1, canJump: false, wasIn: false, active: false };
ship.mesh.visible = false;
function startShip() {
  const ang = rand(0, Math.PI * 2), off = rand(-50, 50);
  const d = V3(Math.cos(ang), 0, Math.sin(ang)), pp = V3(-d.z, 0, d.x);
  ship.from.copy(d).multiplyScalar(-(MAP + 70)).addScaledVector(pp, off); ship.from.y = 125;
  ship.to.copy(d).multiplyScalar(MAP + 70).addScaledVector(pp, off); ship.to.y = 125;
  ship.dur = ship.from.distanceTo(ship.to) / 30; ship.t = 0; ship.active = true; ship.wasIn = false; ship.canJump = false;
  ship.mesh.position.copy(ship.from); ship.mesh.lookAt(ship.to); ship.mesh.visible = true;
}
function ejectAll() {
  for (const c of chars) if (c.alive && c.mode === 'bus') {
    c.mode = 'fall'; c.pos.copy(ship.mesh.position).add(V3(rand(-2, 2), -3, rand(-2, 2)));
    if (c.isPlayer) c.pos.set(clamp(c.pos.x, -MAP + 8, MAP - 8), c.pos.y, clamp(c.pos.z, -MAP + 8, MAP - 8));
    else c.pos.set(clamp(c.pos.x, -MAP + 8, MAP - 8), c.pos.y, clamp(c.pos.z, -MAP + 8, MAP - 8));
    c.mesh.g.visible = true;
  }
}
function updateShip(dt) {
  if (!ship.active) return;
  ship.t += dt; const k = Math.min(1, ship.t / ship.dur);
  ship.mesh.position.lerpVectors(ship.from, ship.to, k);
  ship.mesh.children.forEach(ch => { if (ch.name === 'prop') ch.rotation.y += dt * 20; });
  const p = ship.mesh.position, inside = Math.abs(p.x) < MAP - 6 && Math.abs(p.z) < MAP - 6;
  if (inside) ship.wasIn = true;
  ship.canJump = inside;
  if ((ship.wasIn && !inside) || k >= 1) { ejectAll(); ship.active = false; setTimeout(() => { ship.mesh.visible = false; }, 6000); }
}

// ===== Storm =====
const PHASES = [
  { wait: 70, shrink: 45, r: 112, dmg: 1 }, { wait: 45, shrink: 35, r: 62, dmg: 2 }, { wait: 35, shrink: 28, r: 32, dmg: 5 },
  { wait: 25, shrink: 22, r: 14, dmg: 8 }, { wait: 15, shrink: 30, r: 0, dmg: 10 }
];
const storm = { cx: 0, cz: 0, r: 270, nx: 0, nz: 0, nr: 112, phase: 0, state: 'wait', t: 0, from: null, tick: 1 };
const stormTex = canvasTex(256, 256, (g, w, h) => {
  const gr = g.createLinearGradient(0, h, 0, 0); gr.addColorStop(0, 'rgba(170,80,255,.8)'); gr.addColorStop(0.55, 'rgba(120,40,230,.45)'); gr.addColorStop(1, 'rgba(90,20,200,0)');
  g.fillStyle = gr; g.fillRect(0, 0, w, h);
  for (let i = 0; i < 40; i++) { g.strokeStyle = `rgba(230,200,255,${rand(0.05, 0.25)})`; g.lineWidth = rand(1, 5); g.beginPath(); const x = rand(0, w); g.moveTo(x, h); g.bezierCurveTo(x + rand(-60, 60), h * 0.6, x + rand(-60, 60), h * 0.3, x + rand(-40, 40), 0); g.stroke(); }
});
stormTex.repeat.set(10, 1);
const stormWall = new THREE.Mesh(new THREE.CylinderGeometry(1, 1, 170, 96, 1, true), new THREE.MeshBasicMaterial({ map: stormTex, transparent: true, side: THREE.DoubleSide, depthWrite: false }));
stormWall.position.y = 80; scene.add(stormWall);
const ring = new THREE.Mesh(new THREE.RingGeometry(0.985, 1, 128), new THREE.MeshBasicMaterial({ color: '#ffffff', transparent: true, opacity: 0.7, side: THREE.DoubleSide, depthWrite: false }));
ring.rotation.x = -Math.PI / 2; ring.position.y = 0.25; scene.add(ring);
function pickNext() {
  const ph = PHASES[storm.phase]; storm.nr = ph.r;
  const room = Math.max(0, storm.r - ph.r) * 0.9;
  for (let i = 0; i < 30; i++) {
    const a = rand(0, Math.PI * 2), d = Math.sqrt(Math.random()) * room;
    const x = storm.cx + Math.cos(a) * d, z = storm.cz + Math.sin(a) * d;
    if (Math.abs(x) < MAP - ph.r * 0.5 - 10 && Math.abs(z) < MAP - ph.r * 0.5 - 10) { storm.nx = x; storm.nz = z; return; }
  }
  storm.nx = storm.cx; storm.nz = storm.cz;
}
function initStorm() {
  Object.assign(storm, { cx: 0, cz: 0, r: 330, phase: 0, state: 'wait', tick: 1 });
  storm.r = 330; storm.cx = 0; storm.cz = 0;
  const ph = PHASES[0]; storm.nr = ph.r; const a = rand(0, 6.28), d = rand(0, 55); storm.nx = Math.cos(a) * d; storm.nz = Math.sin(a) * d;
  storm.t = ph.wait;
}
const stormDmg = () => PHASES[Math.min(storm.phase, PHASES.length - 1)].dmg;
const inZone = (p, pad = 0) => Math.hypot(p.x - storm.cx, p.z - storm.cz) < storm.r - pad;
const inNext = (p, pad = 0) => Math.hypot(p.x - storm.nx, p.z - storm.nz) < storm.nr - pad;
function updateStorm(dt) {
  storm.t -= dt;
  const ph = PHASES[Math.min(storm.phase, PHASES.length - 1)];
  if (storm.phase < PHASES.length) {
    if (storm.state === 'wait' && storm.t <= 0) { storm.state = 'shrink'; storm.t = ph.shrink; storm.from = { cx: storm.cx, cz: storm.cz, r: storm.r }; banner('', 'The storm is closing in!', 2.5); }
    else if (storm.state === 'shrink') {
      const k = clamp(1 - storm.t / ph.shrink, 0, 1), f = storm.from;
      storm.cx = f.cx + (storm.nx - f.cx) * k; storm.cz = f.cz + (storm.nz - f.cz) * k; storm.r = f.r + (storm.nr - f.r) * k;
      if (storm.t <= 0) {
        storm.cx = storm.nx; storm.cz = storm.nz; storm.r = storm.nr; storm.phase++;
        if (storm.phase < PHASES.length) { pickNext(); storm.state = 'wait'; storm.t = PHASES[storm.phase].wait; banner('', 'Storm eye has shrunk. New safe zone marked.', 2.5); }
        else storm.state = 'final';
      }
    }
  }
  storm.tick -= dt;
  if (storm.tick <= 0) {
    storm.tick = 1;
    for (const c of chars) if (c.alive && c.mode !== 'bus' && !inZone(c.pos)) applyDamage(c, stormDmg(), null, false, 'storm', null, true);
  }
  stormWall.visible = storm.r > 0.5; stormWall.scale.set(Math.max(storm.r, 0.5), 1, Math.max(storm.r, 0.5)); stormWall.position.x = storm.cx; stormWall.position.z = storm.cz;
  stormTex.offset.x += dt * 0.01;
  ring.visible = storm.phase < PHASES.length && storm.nr > 0.5; ring.position.x = storm.nx; ring.position.z = storm.nz; ring.scale.setScalar(Math.max(storm.nr, 0.5));
}

// ===== Bots =====
const BOT_NAMES = ['PixelPanda', 'NoScopeNoah', 'BuildBoss99', 'CrankCat', 'TurboTaco', 'GlideGoat', 'LootLlama', 'StormDodger', 'RampRacer', 'SneakySquid', 'BushCamper', 'JellyJumper', 'ZapZebra', 'MossyMango', 'FrostFox', 'RocketRiri', 'ChillChimp', 'DizzyDuck', 'SaltySeal', 'VoltVulture', 'CrispyCactus', 'MegaMoth', 'LuckyLynx', 'NovaNarwhal', 'HyperHippo', 'QuietQuokka', 'BlazeBadger', 'EchoEel'];
const bots = [];
function landSpot() {
  if (Math.random() < 0.55) { const p = pick(POIS); return V3(p.x + rand(-p.r, p.r), 0, p.z + rand(-p.r, p.r)); }
  return V3(rand(-MAP + 15, MAP - 15), 0, rand(-MAP + 15, MAP - 15));
}
function spawnBots(n) {
  const names = BOT_NAMES.slice().sort(() => Math.random() - 0.5);
  for (let i = 0; i < n; i++) {
    const c = createChar(false, names[i % names.length]);
    c.bot = { jumpAt: 0, land: landSpot(), skill: rand(0.25, 0.9), think: rand(0, 0.3), target: null, react: 0, strafe: 1, strafeT: 0, goal: null, goalT: 0, stuckT: 0, detourT: 0, detour: V3(), buildCd: 0, hurtBy: null, hurtT: -99, jumpT: rand(1, 3), lastP: V3() };
    c.bot.jumpFrac = rand(0.05, 0.9);
    c.landed = () => { c.mats.wood = randi(30, 160); c.mats.stone = randi(0, 60); };
    c.onHurt = a => botHurt(c, a);
    c.mesh.g.visible = false;
    bots.push(c);
  }
}
const weaponScore = (it, d) => {
  if (!it || it.k !== 'w') return -1;
  const pref = d < 10 ? { shotgun: 6, smg: 5, ar: 3, pistol: 2, sniper: 0 } : d < 40 ? { ar: 6, smg: 4, shotgun: 1, pistol: 3, sniper: 3 } : { sniper: 6, ar: 5, pistol: 2, smg: 1, shotgun: 0 };
  return pref[it.type] + it.r * 1.2;
};
function botHurt(c, a) {
  const b = c.bot; b.hurtBy = a; b.hurtT = game.time;
  if (a && a !== c && (!b.target || !b.target.alive)) { b.target = a; b.react = rand(0.2, 0.5); }
  if (a && b.buildCd <= 0 && c.mats.wood >= 10 && Math.random() < 0.15 + 0.5 * b.skill) {
    const yaw = Math.atan2(a.pos.x - c.pos.x, a.pos.z - c.pos.z);
    placePiece(c, buildTarget(c, 'wall', yaw, 0), 'wood');
    if (c.mats.wood >= 10 && Math.random() < 0.35) placePiece(c, buildTarget(c, 'ramp', yaw, 0), 'wood');
    b.buildCd = rand(1.2, 2.5);
  }
}
function botThink(c) {
  const b = c.bot, p = c.pos;
  // pick best weapon for current range
  const d0 = b.target && b.target.alive ? b.target.pos.distanceTo(p) : 30;
  let bi = -1, bs = -1;
  c.inv.forEach((it, i) => { const s = weaponScore(it, d0); if (s > bs) { bs = s; bi = i; } });
  if (!c.using && bi >= 0 && c.sel !== bi + 1 && c.reloadT <= 0) { c.sel = bi + 1; c.fireCd = Math.max(c.fireCd, 0.3); }
  const hasW = bi >= 0;
  // find a target
  const cand = [];
  const hurtRecent = game.time - b.hurtT < 3;
  for (const o of chars) if (o !== c && o.alive && o.mode !== 'bus' && o.mode !== 'fall') {
    const d = o.pos.distanceTo(p); if (d > (hasW ? 65 : 20)) continue;
    if (o !== b.target && !hurtRecent && d > 8) { let e = Math.atan2(o.pos.x - p.x, o.pos.z - p.z) - c.yaw; e = Math.atan2(Math.sin(e), Math.cos(e)); if (Math.abs(e) > 1.2) continue; }
    cand.push([d, o]);
  }
  cand.sort((a, b2) => a[0] - b2[0]);
  let tgt = null; const eye = p.clone(); eye.y += 1.5;
  for (let i = 0; i < Math.min(3, cand.length); i++) { const o = cand[i][1], oe = o.pos.clone(); oe.y += 1.4; if (lineOfSight(eye, oe, c)) { tgt = o; break; } }
  if (!tgt && b.hurtBy && b.hurtBy.alive && game.time - b.hurtT < 3) tgt = b.hurtBy;
  if (tgt !== b.target) { b.react = rand(0.5, 1.1) * (1.6 - b.skill); b.target = tgt; }
  // heal when safe
  const heal = c.inv.findIndex(it => it && it.k === 'c' && canUse(c, it.type));
  if (!tgt && heal >= 0 && (c.hp < 70 || c.shield < 50) && game.time - b.hurtT > 3 && inZone(p, 3)) { b.state = 'heal'; if (c.sel !== heal + 1) { c.sel = heal + 1; } return; }
  if (tgt && hasW) { b.state = 'fight'; return; }
  if (tgt && !hasW && tgt.pos.distanceTo(p) < 4) { b.state = 'melee'; return; }
  b.state = 'move';
  // storm first
  if (!inZone(p, 4) || (storm.state === 'shrink' || storm.t < 20) && !inNext(p, 3)) {
    const tx = storm.state === 'final' ? storm.cx : storm.nx, tz = storm.state === 'final' ? storm.cz : storm.nz;
    if (!b.goal || !b.goal.zone) b.goal = { pos: V3(tx + rand(-1, 1) * storm.nr * 0.5, 0, tz + rand(-1, 1) * storm.nr * 0.5), zone: true };
    return;
  }
  if (b.goal && b.goal.zone && inNext(p, 3)) b.goal = null;
  // loot: chests and items
  const weaps = c.inv.filter(it => it && it.k === 'w').length;
  if (weaps < 2 || heal < 0) {
    let best = null, bd = weaps === 0 ? 80 : 40;
    for (const ch of chests) if (!ch.opened) { const d = ch.pos.distanceTo(p); if (d < bd) { bd = d; best = { pos: ch.pos, chest: ch }; } }
    for (const e of loots) if (e.item && e.vel.lengthSq() < 0.01) { const d = e.pos.distanceTo(p) * 0.8; if (d < bd && (e.item.k === 'w' ? weaponScore(e.item, 30) > bs : heal < 0)) { bd = d; best = { pos: e.pos, loot: e }; } }
    if (best) { b.goal = best; return; }
  }
  if (!b.goal || b.goal.pos.distanceTo(p) < 3 || game.time > b.goalT) {
    const zx = storm.phase > 0 || storm.state === 'shrink' ? storm.nx : storm.cx, zz = storm.phase > 0 || storm.state === 'shrink' ? storm.nz : storm.cz;
    const rr = Math.min(storm.nr * 0.8, 60);
    b.goal = { pos: V3(clamp(zx + rand(-rr, rr), -MAP + 6, MAP - 6), 0, clamp(zz + rand(-rr, rr), -MAP + 6, MAP - 6)) }; b.goalT = game.time + rand(8, 20);
  }
}
function botFire(c, tgt, dist) {
  const it = curItem(c); if (!it || it.k !== 'w') return;
  const W = WEP[it.type], b = c.bot;
  if (it.mag <= 0) { if (c.ammo[W.ammo] <= 0) c.ammo[W.ammo] = W.mag * 2; startReload(c); return; }
  if (c.reloadT > 0 || c.fireCd > 0 || dist > W.range) return;
  const eye = c.pos.clone(); eye.y += 1.5;
  const aimP = tgt.pos.clone(); aimP.y += Math.random() < b.skill * 0.3 ? 1.65 : 1.15;
  const dir = aimP.sub(eye).normalize();
  const mv = Math.hypot(tgt.vel.x, tgt.vel.z);
  let sig = 0.035 + 0.07 * (1 - b.skill) + dist * 0.0005 + (mv > 3 ? 0.025 : 0) + (tgt.isPlayer ? 0.008 : 0);
  if (!c.onGround) sig += 0.03;
  it.mag--; c.fireCd = (1 / W.rof) * rand(1.4, 2.0);
  const from = muzzle(c), base = coneDir(dir, sig);
  for (let i = 0; i < W.pellets; i++) fireRay(c, eye, W.pellets > 1 ? coneDir(base, W.spread) : base, it, from);
  sfxAt(W.snd, c.pos, 0.9);
}
function updateBot(c, dt) {
  if (!c.alive) return;
  const b = c.bot, p = c.pos;
  c.fireCd = Math.max(0, c.fireCd - dt); b.buildCd -= dt; b.react -= dt;
  if (c.reloadT > 0) { c.reloadT -= dt; if (c.reloadT <= 0) { c.reloadT = 0; finishReload(c); } }
  if (c.mode === 'bus') {
    p.copy(ship.mesh.position); c.mesh.g.visible = false;
    if (ship.canJump && ship.t / ship.dur > b.jumpFrac) { c.mode = 'fall'; p.add(V3(0, -3, 0)); c.mesh.g.visible = true; }
    return;
  }
  if (c.mode === 'fall' || c.mode === 'glide') {
    const d = V3(b.land.x - p.x, 0, b.land.z - p.z), L = d.length();
    if (L > 2) d.divideScalar(L); else d.set(0, 0, 0);
    if (L > 2) c.yaw = Math.atan2(d.x, d.z);
    airPhysics(c, dt, d.x, d.z); return;
  }
  b.think -= dt; if (b.think <= 0) { b.think = rand(0.22, 0.4); botThink(c); }
  let wx = 0, wz = 0, sp = WALK, faceYaw = null, jump = false;
  const tgt = b.target;
  if (b.state === 'fight' && tgt && tgt.alive) {
    const to = V3(tgt.pos.x - p.x, 0, tgt.pos.z - p.z), dist = to.length(); to.divideScalar(dist || 1);
    const it = curItem(c), want = it && it.k === 'w' ? { shotgun: 5, smg: 12, pistol: 16, ar: 24, sniper: 55 }[it.type] : 3;
    const perp = V3(-to.z, 0, to.x);
    b.strafeT -= dt; if (b.strafeT <= 0) { b.strafe = Math.random() < 0.5 ? -1 : 1; b.strafeT = rand(0.6, 1.8); }
    const fwdK = dist > want + 5 ? 1 : dist < want - 3 ? -0.8 : 0;
    wx = to.x * fwdK + perp.x * b.strafe * 0.8; wz = to.z * fwdK + perp.z * b.strafe * 0.8;
    if (!inZone(p, 3)) { const zx = storm.cx - p.x, zz = storm.cz - p.z, zl = Math.hypot(zx, zz) || 1; wx = zx / zl; wz = zz / zl; sp = SPRINT; }
    faceYaw = Math.atan2(to.x, to.z);
    const dy = tgt.pos.y - p.y; c.pitch = Math.atan2(dy, dist);
    b.jumpT -= dt; if (b.jumpT <= 0) { jump = Math.random() < 0.5; b.jumpT = rand(1, 3); }
    let e = faceYaw - c.yaw; e = Math.atan2(Math.sin(e), Math.cos(e));
    if (b.react <= 0 && Math.abs(e) < 0.25) botFire(c, tgt, tgt.pos.distanceTo(p));
  } else if (b.state === 'melee' && tgt && tgt.alive) {
    const to = V3(tgt.pos.x - p.x, 0, tgt.pos.z - p.z), dist = to.length(); to.divideScalar(dist || 1);
    c.sel = 0; wx = to.x; wz = to.z; faceYaw = Math.atan2(to.x, to.z); if (dist < 2.4) swingPickaxe(c);
  } else if (b.state === 'heal') {
    const it = curItem(c); if (it && it.k === 'c' && !c.using) startUse(c); if (!c.using && (!it || it.k !== 'c')) b.state = 'move';
  } else if (b.goal) {
    const g = b.goal.pos, to = V3(g.x - p.x, 0, g.z - p.z), dist = to.length();
    if (b.goal.chest && dist < 2) { openChest(b.goal.chest); b.goal = null; }
    else if (b.goal.loot && dist < 1.8) {
      const e = b.goal.loot; b.goal = null;
      if (loots.includes(e)) {
        const it = e.item;
        if (addItem(c, it)) removeLoot(e);
        else if (it.k === 'w') { let wi = -1, ws = 99; c.inv.forEach((x, i) => { const s = x && x.k === 'w' ? weaponScore(x, 30) : 99; if (s < ws) { ws = s; wi = i; } }); if (wi >= 0 && ws < weaponScore(it, 30)) { c.inv[wi] = it; removeLoot(e); } }
        if (it.k === 'w') c.ammo[WEP[it.type].ammo] += WEP[it.type].mag * 2;
      }
    } else if (dist > 0.5) { wx = to.x / dist; wz = to.z / dist; if (b.goal.zone || dist > 30) sp = SPRINT; }
  }
  if (b.detourT > 0) { b.detourT -= dt; wx = b.detour.x; wz = b.detour.z; }
  if (c.using) sp *= 0.45;
  if (faceYaw === null && (wx || wz)) faceYaw = Math.atan2(wx, wz);
  if (faceYaw !== null) { let e = faceYaw - c.yaw; e = Math.atan2(Math.sin(e), Math.cos(e)); c.yaw += clamp(e, -dt * (4 + 6 * b.skill), dt * (4 + 6 * b.skill)); }
  const k = Math.min(1, dt * 12);
  c.vel.x += (wx * sp - c.vel.x) * k; c.vel.z += (wz * sp - c.vel.z) * k;
  const before = p.clone();
  groundPhysics(c, dt, c.vel.x, c.vel.z, jump);
  // stuck handling
  if ((wx || wz) && before.distanceTo(p) < sp * dt * 0.3) {
    b.stuckT += dt;
    if (b.stuckT > 0.35 && c.onGround) c.vel.y = JUMP, c.onGround = false;
    if (b.stuckT > 1.0) {
      const d = V3(wx, 0, wz).normalize(), o = p.clone(); o.y += 1.2;
      const hit = rayCast(o, d, 2, c, true);
      if (hit.solid && (hit.solid.build || hit.solid.kind === 'tree') && !tgt) { const s0 = c.sel; c.sel = 0; c.yaw = Math.atan2(d.x, d.z); swingPickaxe(c); c.sel = s0; }
      else { const a = rand(0.8, 2.2) * (Math.random() < 0.5 ? -1 : 1); b.detour.set(Math.cos(a) * d.x - Math.sin(a) * d.z, 0, Math.sin(a) * d.x + Math.cos(a) * d.z); b.detourT = rand(0.8, 1.6); b.stuckT = 0; }
    }
  } else b.stuckT = Math.max(0, b.stuckT - dt);
  if (c.using) updateUse(c, dt);
  autoPickup(c, 1.8);
}

// ===== Character animation (player and bots) =====
function animateChar(c, dt) {
  const m = c.mesh, g = m.g; if (!c.alive) return;
  g.position.copy(c.pos); g.rotation.order = 'YXZ'; g.rotation.y = c.yaw;
  updateHeld(c);
  const it = curItem(c), sp = Math.hypot(c.vel.x, c.vel.z);
  if (c.mode === 'fall') {
    g.rotation.x = 1.1; m.legL.rotation.set(0.3, 0, 0.2); m.legR.rotation.set(0.3, 0, -0.2);
    m.armL.rotation.set(0, 0, -1.3); m.armR.rotation.set(0, 0, 1.3); m.hold.visible = false; return;
  }
  if (c.mode === 'glide') {
    g.rotation.x = 0.15; m.armL.rotation.set(Math.PI, 0, 0.2); m.armR.rotation.set(Math.PI, 0, -0.2);
    m.legL.rotation.set(0.2, 0, 0); m.legR.rotation.set(0.1, 0, 0); m.hold.visible = false; return;
  }
  g.rotation.x = 0; m.hold.visible = true;
  if (c.onGround && sp > 0.5) c.walk += dt * sp * 1.6; else c.walk *= 0.9;
  const s = Math.sin(c.walk) * Math.min(1, sp / 6) * 0.8;
  m.legL.rotation.set(s, 0, 0); m.legR.rotation.set(-s, 0, 0);
  if (!c.onGround) { m.legL.rotation.x = -0.5; m.legR.rotation.x = 0.3; }
  c.swing = Math.max(0, c.swing - dt * 3.5);
  if (!it) {
    const sw = c.swing > 0 ? Math.sin(c.swing * Math.PI) * 1.8 : 0;
    m.armR.rotation.set(-0.6 - sw + (c.swing > 0.5 ? 0 : 0), 0, 0); m.armL.rotation.set(-s * 0.8, 0, 0);
  } else if (it.k === 'w') {
    const aim = -Math.PI / 2 - c.pitch * 0.85;
    m.armR.rotation.set(aim, 0, 0); m.armL.rotation.set(aim + 0.1, 0, 0.45);
    if (c.reloadT > 0) m.armL.rotation.x = -0.4;
  } else { m.armR.rotation.set(c.using ? -1.6 : -0.7, 0, 0); m.armL.rotation.set(c.using ? -1.4 : -s * 0.8, 0, 0.3); }
  m.hold.position.z += (0.04 - m.hold.position.z) * Math.min(1, dt * 12);
}
