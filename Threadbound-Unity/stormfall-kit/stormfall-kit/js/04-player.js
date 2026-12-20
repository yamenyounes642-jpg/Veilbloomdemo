'use strict';
// Stormfall · Player: input, shooting, pickaxe, building, healing, camera

// ===== Player, input, camera, shooting, building =====
let P = null;
const keys = {};
let mouseL = false, mouseR = false, locked = false, noLock = false, sens = 1;
const game = { state: 'title', time: 0, mapOpen: false };
let build = null, buildMat = 0, placeCd = 0, ghostTarget = null;
const f3 = V3(), r3 = V3(), tmpV = V3();
let camDist = 3.6, shake = 0;

function fwd(yaw, pitch, out = V3()) { return out.set(Math.sin(yaw) * Math.cos(pitch), Math.sin(pitch), Math.cos(yaw) * Math.cos(pitch)); }
function coneDir(d, spread) {
  if (spread <= 0) return d.clone();
  const a = Math.random() * Math.PI * 2, r = Math.sqrt(Math.random()) * spread;
  const up = Math.abs(d.y) > 0.95 ? V3(1, 0, 0) : V3(0, 1, 0);
  const u = V3().crossVectors(d, up).normalize(), v = V3().crossVectors(u, d).normalize();
  return d.clone().addScaledVector(u, Math.cos(a) * r).addScaledVector(v, Math.sin(a) * r).normalize();
}
const playing = () => game.state === 'play' && P;

// ----- input -----
addEventListener('keydown', e => {
  if (e.repeat && e.code !== 'Space') return;
  keys[e.code] = true;
  if (!playing()) return;
  const c = e.code;
  if (c.startsWith('Digit')) { const n = +c.slice(5); if (n >= 1 && n <= 5) selectSlot(n); }
  else if (c === 'KeyF') selectSlot(0);
  else if (c === 'KeyQ') setBuild('wall'); else if (c === 'KeyX') setBuild('floor'); else if (c === 'KeyC') setBuild('ramp');
  else if (c === 'KeyB') setBuild(build ? null : 'wall');
  else if (c === 'KeyE') interact();
  else if (c === 'KeyR') { if (build) { buildMat = (buildMat + 1) % 3; } else startReload(P); }
  else if (c === 'KeyG') dropCurrent();
  else if (c === 'KeyM') game.mapOpen = !game.mapOpen;
  else if (c === 'Space') spaceAction();
  if (['Space', 'Tab'].includes(c)) e.preventDefault();
});
addEventListener('keyup', e => { keys[e.code] = false; });
addEventListener('blur', () => { for (const k in keys) keys[k] = false; mouseL = mouseR = false; });
canvas.addEventListener('contextmenu', e => e.preventDefault());
addEventListener('mousedown', e => {
  if (!playing()) return;
  if (!locked && !noLock) return;
  if (e.button === 0) { mouseL = true; if (!build) primary(); }
  if (e.button === 2) { if (build) buildMat = (buildMat + 1) % 3; else mouseR = true; }
});
addEventListener('mouseup', e => { if (e.button === 0) mouseL = false; if (e.button === 2) mouseR = false; });
addEventListener('mousemove', e => {
  if (!playing() || (!locked && !noLock)) return;
  const k = 0.0022 * sens * (scoped() ? 0.3 : mouseR ? 0.7 : 1);
  P.yaw -= e.movementX * k; P.pitch = clamp(P.pitch - e.movementY * k, -1.45, 1.45);
});
addEventListener('wheel', e => { if (!playing() || build) return; selectSlot((P.sel + (e.deltaY > 0 ? 1 : 5)) % 6); }, { passive: true });

function scoped() { const it = P && curItem(P); return mouseR && it && it.k === 'w' && WEP[it.type].scope && P.mode === 'ground' && !build; }
function selectSlot(n) {
  if (P.mode !== 'ground') return;
  build = null; P.using = null; P.reloadT = 0;
  if (P.sel !== n) { P.sel = n; P.fireCd = Math.max(P.fireCd, 0.25); sfx('click'); }
}
function setBuild(t) { if (P.mode !== 'ground') return; build = build === t ? null : t; P.using = null; P.reloadT = 0; mouseR = false; }
function spaceAction() {
  if (P.mode === 'bus' && ship.canJump) { P.mode = 'fall'; P.pos.copy(ship.mesh.position).add(V3(0, -3, 0)); P.mesh.g.visible = true; sfx('glide'); banner('', ''); }
  else if (P.mode === 'fall' && P.pos.y - groundAt(P.pos.x, P.pos.z, P.pos.y) < 110) { P.mode = 'glide'; P.mesh.glider.visible = true; sfx('glide'); }
}

// ----- shooting -----
function primary() {
  if (P.mode !== 'ground') return;
  const it = curItem(P);
  if (!it) return swingPickaxe(P);
  if (it.k === 'c') return startUse(P);
  fireWeapon(P);
}
function falloff(W, type, d) {
  if (type === 'shotgun') return d < 7 ? 1 : clamp(1 - (d - 7) / 30, 0.25, 1);
  if (type === 'sniper') return 1;
  return d < 45 ? 1 : clamp(1 - (d - 45) / 250, 0.65, 1);
}
function fireRay(sh, origin, dir, it, visFrom, maxT) {
  const W = WEP[it.type], hit = rayCast(origin, dir, maxT || W.range, sh);
  const end = origin.clone().addScaledVector(dir, hit.t);
  if (camera.position.distanceTo(visFrom) < 160) tracer(visFrom, end, it.type === 'sniper' ? '#ffffff' : '#fff2a8');
  const dist = sh.pos.distanceTo(end);
  if (hit.char) {
    const dmg = Math.round(W.dmg[it.r] * (hit.head ? W.hs : 1) * falloff(W, it.type, dist) * (sh.isPlayer ? 1 : 0.75));
    applyDamage(hit.char, dmg, sh, hit.head, itemName(it), sh.pos);
    if (sh.isPlayer) hitMarker(hit.head);
    burst(end, '#ff5d5d', 3, 3);
  } else if (hit.solid) {
    damageSolid(hit.solid, W.dmg[it.r], sh, false);
    burst(end, hit.solid.mat === 'wood' ? '#a8743f' : hit.solid.mat === 'stone' ? '#b0aaa0' : '#c8d0d8', 3, 3);
  }
  return hit;
}
function muzzle(c) { const m = c.mesh.hold; m.updateMatrixWorld(); return V3(0, 0, 0.9).applyMatrix4(m.matrixWorld); }
function fireWeapon(c) {
  const it = curItem(c); if (!it || it.k !== 'w') return;
  const W = WEP[it.type];
  if (c.reloadT > 0 || c.fireCd > 0) return;
  if (it.mag <= 0) { if (c.ammo[W.ammo] > 0) startReload(c); else if (c.isPlayer) { sfx('click'); c.fireCd = 0.25; } return; }
  it.mag--; c.fireCd = 1 / W.rof;
  const from = muzzle(c);
  if (c.isPlayer) {
    const moving = Math.hypot(c.vel.x, c.vel.z) > 1;
    const spread = (mouseR ? W.aim : W.spread) * (c.onGround ? 1 : 1.7) * (moving ? 1.25 : 1);
    const d = fwd(c.yaw, c.pitch), o = camera.position.clone();
    const head = c.pos.clone(); head.y += 1.6;
    const t0 = Math.max(0, head.clone().sub(o).dot(d) - 0.3); o.addScaledVector(d, t0);
    for (let i = 0; i < W.pellets; i++) fireRay(c, o, coneDir(d, spread), it, from);
    c.pitch = Math.min(1.45, c.pitch + (it.type === 'sniper' ? 0.05 : it.type === 'shotgun' ? 0.04 : 0.008)); shake = it.type === 'smg' ? 0.05 : 0.12;
    sfx(W.snd, 0.8);
  } else sfxAt(W.snd, c.pos, 0.9);
  c.mesh.hold.position.z = 0.04 - 0.08;
  if (it.mag === 0 && c.ammo[W.ammo] > 0) setTimeout(() => startReload(c), 200);
}
function startReload(c) {
  const it = curItem(c); if (!it || it.k !== 'w' || c.reloadT > 0) return;
  const W = WEP[it.type]; if (it.mag >= W.mag || c.ammo[W.ammo] <= 0) return;
  c.reloadT = W.reload; if (c.isPlayer) sfx('reload');
}
function finishReload(c) {
  const it = curItem(c); if (!it || it.k !== 'w') return;
  const W = WEP[it.type], take = Math.min(W.mag - it.mag, c.ammo[W.ammo]); it.mag += take; c.ammo[W.ammo] -= take;
}
function swingPickaxe(c) {
  if (c.fireCd > 0) return; c.fireCd = 0.55; c.swing = 1;
  let o, d;
  if (c.isPlayer) { d = fwd(c.yaw, c.pitch); o = camera.position.clone(); const head = c.pos.clone(); head.y += 1.5; o.addScaledVector(d, Math.max(0, head.clone().sub(o).dot(d))); }
  else { d = fwd(c.yaw, 0); o = c.pos.clone(); o.y += 1.2; }
  const hit = rayCast(o, d, 2.6, c);
  if (hit.char) { applyDamage(hit.char, 20, c, false, 'Pickaxe', c.pos); if (c.isPlayer) hitMarker(false); sfxAt('pick', c.pos); }
  else if (hit.solid) { damageSolid(hit.solid, 50, c, true); sfxAt('pick', c.pos); burst(o.clone().addScaledVector(d, hit.t), hit.solid.mat === 'wood' ? '#a8743f' : '#b9b9b9', 5, 3); }
}
let onGain = () => {};
function damageSolid(s, dmg, by, pick) {
  if (!s.alive) return;
  s.hp -= dmg; s.shake = 0.15;
  if (pick && by && s.harvest) {
    const g = s.kind === 'tree' || s.kind === 'rock' ? 10 : s.kind === 'container' ? 8 : 5;
    by.mats[s.harvest] = Math.min(999, by.mats[s.harvest] + g); if (by.isPlayer) onGain(s.harvest, g);
  }
  if (s.hp <= 0) {
    removeSolid(s);
    const c = V3((s.min[0] + s.max[0]) / 2, (s.min[1] + s.max[1]) / 2, (s.min[2] + s.max[2]) / 2);
    burst(c, s.mat === 'wood' ? '#a8743f' : s.mat === 'stone' ? '#c9a99a' : '#c8d0d8', 12, 5); sfxAt('break', c, 0.8);
  }
}
const building = [];
function updateSolids(dt) {
  for (let i = building.length - 1; i >= 0; i--) {
    const s = building[i];
    if (!s.alive) { building.splice(i, 1); continue; }
    s.buildT -= dt; s.hp = Math.min(s.maxHp, s.hp + s.maxHp * 0.7 / MATBT[s.mat] * dt);
    if (s.buildT <= 0) { s.mesh.material = mats[s.mat]; building.splice(i, 1); }
  }
  for (const s of solids) if (s.shake > 0) {
    s.shake -= dt; const m = s.mesh;
    if (!m.userData.base) m.userData.base = m.position.clone();
    m.position.copy(m.userData.base);
    if (s.shake > 0) m.position.x += Math.sin(s.shake * 90) * 0.06;
  }
}

// ----- building -----
const ghostMat = new THREE.MeshBasicMaterial({ color: '#4fc3ff', transparent: true, opacity: 0.38, depthWrite: false });
const ghostBad = new THREE.MeshBasicMaterial({ color: '#ff4d4d', transparent: true, opacity: 0.35, depthWrite: false });
const ghost = new THREE.Mesh(geo.wallZ, ghostMat); ghost.visible = false; scene.add(ghost);
function rampUnder(c) {
  for (const s of near(c.pos.x, c.pos.z, 1)) if (s.ramp && c.pos.x >= s.min[0] && c.pos.x <= s.max[0] && c.pos.z >= s.min[2] && c.pos.z <= s.max[2]) {
    const sy = s.min[1] + H * clamp(rampT(s, c.pos.x, c.pos.z), 0, 1) + 0.1; if (Math.abs(sy - c.pos.y) < 0.4) return s;
  }
  return null;
}
function buildTarget(c, type, yaw, pitch) {
  const p = c.pos, cx = Math.floor(p.x / G), cz = Math.floor(p.z / G);
  const fx = Math.sin(yaw), fz = Math.cos(yaw);
  const dir = Math.abs(fx) > Math.abs(fz) ? (fx > 0 ? 1 : 3) : (fz > 0 ? 0 : 2);
  if (type === 'wall') {
    let L = Math.max(0, Math.floor((p.y + 0.6) / H)); if (pitch > 0.65) L++;
    if (dir === 0) return { type, a: cx, b: cz + 1, L, o: 'z' };
    if (dir === 2) return { type, a: cx, b: cz, L, o: 'z' };
    if (dir === 1) return { type, a: cx + 1, b: cz, L, o: 'x' };
    return { type, a: cx, b: cz, L, o: 'x' };
  }
  const dx = [0, 1, 0, -1][dir], dz = [1, 0, -1, 0][dir];
  let a = cx + dx, b = cz + dz, L;
  const ru = rampUnder(c);
  if (ru && ru.ramp.dir === dir) L = Math.round(ru.min[1] / H) + 1;
  else L = Math.max(0, Math.round(p.y / H));
  if (pitch < -0.8) { a = cx; b = cz; L = Math.max(0, Math.floor((p.y - 0.2) / H)); }
  else if (pitch > 0.75 && type === 'floor') { a = cx; b = cz; L = Math.floor((p.y + 0.3) / H) + 1; }
  return { type, a, b, L, o: type === 'ramp' ? dir : null };
}
function canPlace(c, t, mat) {
  if (!t || t.L > 14 || c.mats[mat] < 10) return false;
  if (Math.abs(t.a * G) > MAP + 8 || Math.abs(t.b * G) > MAP + 8) return false;
  return !buildMap.has(pieceKey(t.type, t.a, t.b, t.L, t.o));
}
function placePiece(c, t, mat) {
  if (!canPlace(c, t, mat)) return false;
  const s = makePiece(t.type, t.a, t.b, t.L, t.o, mat);
  s.hp = s.maxHp * 0.3; s.buildT = MATBT[mat]; s.mesh.material = mats[mat + '_b']; s.owner = c;
  addSolid(s); building.push(s); c.mats[mat] -= 10;
  sfxAt('build', c.pos, c.isPlayer ? 0.7 : 0.5);
  return true;
}
function updateGhost() {
  if (!build || P.mode !== 'ground' || !P.alive) { ghost.visible = false; ghostTarget = null; return; }
  const t = buildTarget(P, build, P.yaw, P.pitch), pg = pieceGeom(t.type, t.a, t.b, t.L, t.o);
  ghost.geometry = pg.g; placePieceMesh(ghost, t.type, pg, t.o);
  const ok = canPlace(P, t, MATS[buildMat]); ghost.material = ok ? ghostMat : ghostBad; ghost.visible = true; ghostTarget = t;
}

// ----- items -----
function canUse(c, type) {
  return type === 'bandage' ? c.hp < 75 : type === 'medkit' ? c.hp < 100 : type === 'shieldS' ? c.shield < 50 : c.shield < 100;
}
function startUse(c) {
  const it = curItem(c); if (!it || it.k !== 'c' || c.using) return;
  if (!canUse(c, it.type)) { if (c.isPlayer) banner('', it.type.startsWith('shield') ? 'Shield is already full' : 'Health is already full', 1.2); return; }
  c.using = { item: it, t: 0, T: CONS[it.type].time };
}
function updateUse(c, dt) {
  const u = c.using; if (!u) return;
  if (curItem(c) !== u.item) { c.using = null; return; }
  u.t += dt; if (u.t < u.T) return;
  const it = u.item, t = it.type;
  if (t === 'bandage') c.hp = Math.min(75, c.hp + 15);
  else if (t === 'medkit') c.hp = 100;
  else if (t === 'shieldS') c.shield = Math.min(50, c.shield + 25);
  else c.shield = Math.min(100, c.shield + 50);
  it.n--; c.using = null;
  if (it.n <= 0) c.inv[c.inv.indexOf(it)] = null;
  else if (c.isPlayer && mouseL && canUse(c, t)) startUse(c);
}
function nearestInteract() {
  let best = null, bd = 2.6;
  for (const ch of chests) if (!ch.opened) { const d = ch.pos.distanceTo(P.pos); if (d < bd) { bd = d; best = { chest: ch }; } }
  for (const e of loots) if (e.item) { const d = e.pos.distanceTo(P.pos); if (d < bd - 0.2) { bd = d; best = { loot: e }; } }
  return best;
}
function interact() {
  if (P.mode !== 'ground') return;
  const n = nearestInteract(); if (!n) return;
  if (n.chest) return openChest(n.chest);
  const e = n.loot, it = e.item;
  if (addItem(P, it)) { if (it.n === undefined || it.n > 0 || it.k === 'w') {} removeLoot(e); }
  else {
    const slot = P.sel === 0 ? 1 : P.sel, old = P.inv[slot - 1];
    P.inv[slot - 1] = it; removeLoot(e); if (old) dropLoot({ item: old }, P.pos);
    P.sel = slot;
  }
  if (it.k === 'w' && P.sel === 0) P.sel = P.inv.indexOf(it) + 1;
  sfx('click');
}
function dropCurrent() {
  const it = curItem(P); if (!it) return;
  P.inv[P.sel - 1] = null; P.using = null; P.reloadT = 0;
  const p = P.pos.clone().add(fwd(P.yaw, 0).multiplyScalar(1.2)); dropLoot({ item: it }, p);
}
function autoPickup(c, r) {
  for (let i = loots.length - 1; i >= 0; i--) {
    const e = loots[i]; if (e.item || e.vel.lengthSq() > 0.01) continue;
    if (e.pos.distanceTo(c.pos) > r) continue;
    if (e.ammo) c.ammo[e.ammo] = Math.min(999, c.ammo[e.ammo] + e.n);
    else c.mats[e.mat] = Math.min(999, c.mats[e.mat] + e.n);
    removeLoot(e); if (c.isPlayer) sfx('click', 0.6);
  }
}

// ----- per-frame player update -----
function updatePlayer(dt) {
  const c = P; if (!c.alive) return;
  c.fireCd = Math.max(0, c.fireCd - dt); placeCd -= dt;
  if (c.reloadT > 0) { c.reloadT -= dt; if (c.reloadT <= 0) { c.reloadT = 0; finishReload(c); } }
  const f = V3(Math.sin(c.yaw), 0, Math.cos(c.yaw)), r = V3(-Math.cos(c.yaw), 0, Math.sin(c.yaw));
  const mx = (keys.KeyD ? 1 : 0) - (keys.KeyA ? 1 : 0), mz = (keys.KeyW ? 1 : 0) - (keys.KeyS ? 1 : 0);
  const wish = V3().addScaledVector(f, mz).addScaledVector(r, mx); if (wish.lengthSq() > 1) wish.normalize();
  if (keys.ArrowLeft) c.yaw += dt * 2.2; if (keys.ArrowRight) c.yaw -= dt * 2.2;
  if (keys.ArrowUp) c.pitch = Math.min(1.45, c.pitch + dt * 1.5); if (keys.ArrowDown) c.pitch = Math.max(-1.45, c.pitch - dt * 1.5);
  if (c.mode === 'bus') { c.pos.copy(ship.mesh.position); c.mesh.g.visible = false; return; }
  if (c.mode === 'fall' || c.mode === 'glide') { airPhysics(c, dt, wish.x, wish.z); return; }
  let sp = keys.ShiftLeft && mz > 0 && !mouseR ? SPRINT : WALK;
  if (mouseR) sp *= 0.7; if (c.using) sp *= 0.45; if (scoped()) sp *= 0.6;
  const k = Math.min(1, dt * (c.onGround ? 14 : 3));
  c.vel.x += (wish.x * sp - c.vel.x) * k; c.vel.z += (wish.z * sp - c.vel.z) * k;
  groundPhysics(c, dt, c.vel.x, c.vel.z, keys.Space);
  const it = curItem(c);
  if (mouseL) {
    if (build) { if (placeCd <= 0 && ghostTarget) { if (placePiece(c, ghostTarget, MATS[buildMat])) placeCd = 0.1; } }
    else if (it && it.k === 'w' && WEP[it.type].auto) fireWeapon(c);
    else if (!it) swingPickaxe(c);
  }
  updateUse(c, dt);
  autoPickup(c, 1.8);
}

// ----- camera -----
function updateCamera(dt) {
  if (!P) return;
  const c = P;
  if (c.mode === 'bus') {
    const sp = ship.mesh.position, d = fwd(c.yaw, clamp(c.pitch, -1.2, 0.3));
    camera.position.copy(sp).addScaledVector(d, -34); camera.position.y += 8; camera.lookAt(sp);
    camera.fov = 70; camera.updateProjectionMatrix(); return;
  }
  const target = !c.alive ? 9 : c.mode !== 'ground' ? 7 : scoped() ? 0.01 : mouseR ? 2.3 : 3.6;
  camDist += (target - camDist) * Math.min(1, dt * 10);
  const fov = scoped() ? 18 : mouseR ? 60 : 72;
  if (Math.abs(camera.fov - fov) > 0.1) { camera.fov += (fov - camera.fov) * Math.min(1, dt * 12); camera.updateProjectionMatrix(); }
  const d = fwd(c.yaw, c.pitch, f3), r = r3.set(-Math.cos(c.yaw), 0, Math.sin(c.yaw));
  const pivot = c.pos.clone(); pivot.y += 1.65;
  const sh = scoped() ? 0 : c.mode === 'ground' ? 0.75 : 0;
  pivot.addScaledVector(r, sh);
  let dist = camDist;
  if (dist > 0.2) { const back = d.clone().negate(); const hit = rayCast(pivot, back, dist + 0.3, null, true); if (hit.solid) dist = Math.max(0.3, hit.t - 0.3); }
  camera.position.copy(pivot).addScaledVector(d, -dist);
  if (shake > 0) { camera.position.x += rand(-1, 1) * shake * 0.3; camera.position.y += rand(-1, 1) * shake * 0.3; shake = Math.max(0, shake - dt * 1.5); }
  camera.lookAt(tmpV.copy(camera.position).add(d));
  c.mesh.g.visible = c.alive && !scoped();
}
