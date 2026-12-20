'use strict';
// Stormfall · HUD, minimap, kill feed, menus, game flow and main loop

// ===== HUD =====
const MATCOL = { wood: '#c58a4a', stone: '#c96f5a', metal: '#a7b0ba' };
let hudSig = '', gainT = {}, hitT = 0, dmgT = 0, bannerT = 0;
const dnums = [];
function banner(title, sub, dur = 2.2) {
  const b = $('banner'); if (!title && !sub) { b.style.opacity = 0; return; }
  b.innerHTML = (title ? title : '') + (sub ? `<small>${sub}</small>` : ''); b.style.opacity = 1; bannerT = dur;
}
function hitMarker(head) { const h = $('hit'); const quiet = hitT > 0.14; h.className = head ? 'head' : ''; hitT = 0.18; if (!quiet) sfx(head ? 'head' : 'hit', 0.7); }
onDmgNum = (t, dmg, head, sh) => {
  const prev = dnums.find(d => d.t === t && d.life > 0.8);
  if (prev) { prev.n += dmg; prev.el.textContent = prev.n; if (head) prev.el.className = 'dn h'; return; }
  const el = document.createElement('div'); el.className = 'dn' + (head ? ' h' : sh ? ' s' : ''); el.textContent = dmg;
  $('dnums').appendChild(el);
  dnums.push({ t, n: dmg, el, p: t.pos.clone().add(V3(rand(-0.5, 0.5), 2.1, rand(-0.5, 0.5))), life: 0.9 });
};
onPlayerHurt = src => {
  dmgT = 0.35; sfx('hurt', 0.6);
  if (!src || !P) return;
  const dx = src.x - P.pos.x, dz = src.z - P.pos.z;
  const fc = dx * Math.sin(P.yaw) + dz * Math.cos(P.yaw), rc = -dx * Math.cos(P.yaw) + dz * Math.sin(P.yaw);
  const el = document.createElement('div'); el.className = 'dir'; el.style.transform = `rotate(${Math.atan2(rc, fc)}rad)`; el.style.opacity = 1;
  $('dirs').appendChild(el); requestAnimationFrame(() => { el.style.opacity = 0; }); setTimeout(() => el.remove(), 900);
};
onGain = (m, g) => { gainT[m] = { g, t: 0.7 }; };
const esc = s => String(s).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
function feed(html) {
  const f = $('feed'), d = document.createElement('div'); d.innerHTML = html; f.appendChild(d);
  while (f.children.length > 5) f.firstChild.remove();
  setTimeout(() => d.remove(), 6500);
}
const nm = c => c && c.isPlayer ? '<b>You</b>' : esc(c ? c.name : '');
onElim = (t, k, w) => {
  if (w === 'storm') feed(`${nm(t)} ${t.isPlayer ? 'were' : 'was'} lost in the storm`);
  else if (w === 'fall') feed(`${nm(t)} took too much fall damage`);
  else feed(`${nm(k)} eliminated ${nm(t)} <span style="opacity:.7">· ${esc(w)}</span>`);
  if (k && k.isPlayer && t !== k) { banner('', `ELIMINATED ${esc(t.name)}`, 1.6); sfx('elim'); }
  if (t.isPlayer) { P.place = aliveCount() + 1; setTimeout(() => endGame(false, k, w), 1600); }
  else if (P && P.alive && aliveCount() === 1) setTimeout(() => endGame(true), 900);
};
function slotHtml(i) {
  const it = i === 0 ? null : P.inv[i - 1], sel = P.sel === i && !build;
  if (i === 0) return `<div class="slot${sel ? ' sel' : ''}" style="background:rgba(60,140,220,.45)"><span class="k">F</span><span class="n">Pickaxe</span></div>`;
  if (!it) return `<div class="slot${sel ? ' sel' : ''}"><span class="k">${i}</span></div>`;
  const col = it.k === 'w' ? RCOL[it.r] : CONS[it.type].col;
  const q = it.k === 'w' ? it.mag : it.n;
  return `<div class="slot${sel ? ' sel' : ''}" style="background:linear-gradient(180deg,${col}55,${col}cc)"><span class="k">${i}</span><span class="q">${q}</span><span class="n">${it.k === 'w' ? WEP[it.type].name : CONS[it.type].name}</span></div>`;
}
function updateHUD(dt) {
  if (!P) return;
  const sigParts = [P.sel, build, buildMat, ...P.inv.map(it => it ? (it.k === 'w' ? it.type + it.r + ':' + it.mag : it.type + it.n) : '-'), MATS.map(m => P.mats[m]).join(','), Object.keys(gainT).join()];
  const sig = sigParts.join('|');
  if (sig !== hudSig) {
    hudSig = sig;
    $('bar').innerHTML = [0, 1, 2, 3, 4, 5].map(slotHtml).join('');
    $('mats').innerHTML = MATS.map((m, i) => `<div class="${build && buildMat === i ? 'on' : ''}"><s style="background:${MATCOL[m]}"></s>${P.mats[m]}${gainT[m] ? ` <span style="color:#9f9">+${gainT[m].g}</span>` : ''}</div>`).join('');
    $('build').innerHTML = [['wall', 'Q', 'Wall'], ['floor', 'X', 'Floor'], ['ramp', 'C', 'Ramp']].map(([t, k, n]) => `<div class="${build === t ? 'on' : ''}">${n}<kbd>${k}</kbd></div>`).join('') + `<div>${MATNAME[MATS[buildMat]]}<kbd>Right click</kbd></div>`;
  }
  for (const m in gainT) { gainT[m].t -= dt; if (gainT[m].t <= 0) delete gainT[m]; }
  $('build').classList.toggle('hide', !build);
  $('hpb').querySelector('i').style.width = Math.max(0, P.hp) + '%'; $('hpb').querySelector('span').textContent = Math.ceil(Math.max(0, P.hp));
  $('shb').querySelector('i').style.width = P.shield + '%'; $('shb').querySelector('span').textContent = Math.ceil(P.shield);
  const it = curItem(P);
  $('ammoTxt').textContent = it && it.k === 'w' && !build ? (P.reloadT > 0 ? 'Reloading…' : `${it.mag} / ${P.ammo[WEP[it.type].ammo]}`) : '';
  $('alive').textContent = 'Alive ' + aliveCount(); $('kills').textContent = 'Kills ' + P.kills;
  const mm = Math.max(0, Math.ceil(storm.t)), tt = `${Math.floor(mm / 60)}:${String(mm % 60).padStart(2, '0')}`;
  $('stormT').innerHTML = storm.state === 'final' ? '<b>Final circle</b>' : storm.state === 'wait' ? `Storm shrinks in <b>${tt}</b>` : `<b>Storm shrinking</b> ${tt}`;
  // prompts
  let pr = '';
  if (P.alive) {
    if (P.mode === 'bus') pr = ship.canJump ? '<kbd>Space</kbd>Jump out' : 'Waiting to reach the island…';
    else if (P.mode === 'fall') pr = '<kbd>Space</kbd>Open glider';
    else if (P.mode === 'ground') {
      const n = nearestInteract();
      if (n && n.chest) pr = '<kbd>E</kbd>Open chest';
      else if (n && n.loot) { const li = n.loot.item; pr = `<kbd>E</kbd>Pick up <span style="color:${li.k === 'w' ? RCOL[li.r] : '#fff'}">${itemName(li)}</span>${li.k === 'c' ? ' ×' + li.n : ''}`; }
    }
  }
  $('prompt').innerHTML = pr; $('prompt').classList.toggle('hide', !pr);
  const u = P.using; $('use').classList.toggle('hide', !u);
  if (u) { $('use').querySelector('i').style.width = (u.t / u.T * 100) + '%'; $('use').querySelector('span').textContent = CONS[u.item.type].name; }
  // aim target info
  let tg = '';
  if (P.mode === 'ground' && P.alive) {
    const d = fwd(P.yaw, P.pitch), o = camera.position.clone(), hit = rayCast(o, d, 14 + camDist, P);
    if (hit.solid && hit.solid.build) tg = `${MATNAME[hit.solid.mat]} ${hit.solid.kind} · ${Math.ceil(hit.solid.hp)} / ${hit.solid.maxHp}`;
    else if (hit.char) tg = esc(hit.char.name);
  }
  $('tgt').innerHTML = tg;
  const sc = scoped();
  $('scope').style.opacity = sc ? 1 : 0;
  $('xh').style.opacity = sc || P.mode !== 'ground' || !P.alive ? 0 : 1;
  const sp = it && it.k === 'w' ? (mouseR ? WEP[it.type].aim : WEP[it.type].spread) : 0.02;
  const gap = 4 + sp * 160; ['a', 'b', 'c', 'd'].forEach(k => { const e = $('xh').querySelector('.' + k); if (k === 'a') e.style.top = (12 - gap) + 'px'; if (k === 'b') e.style.bottom = (12 - gap) + 'px'; if (k === 'c') e.style.left = (12 - gap) + 'px'; if (k === 'd') e.style.right = (12 - gap) + 'px'; });
  $('stormfx').style.opacity = P.alive && P.mode !== 'bus' && !inZone(P.pos) ? 1 : 0;
  hitT -= dt; $('hit').style.opacity = hitT > 0 ? 1 : 0;
  dmgT -= dt; $('dmgfx').style.opacity = dmgT > 0 ? 1 : 0;
  if (bannerT > 0) { bannerT -= dt; if (bannerT <= 0) $('banner').style.opacity = 0; }
  const w = innerWidth, h = innerHeight;
  for (let i = dnums.length - 1; i >= 0; i--) {
    const d = dnums[i]; d.life -= dt; d.p.y += dt * 1.2;
    const v = d.p.clone().project(camera);
    if (d.life <= 0 || v.z > 1) { if (d.life <= 0) { d.el.remove(); dnums.splice(i, 1); } else d.el.style.display = 'none'; continue; }
    d.el.style.display = ''; d.el.style.left = ((v.x + 1) / 2 * w) + 'px'; d.el.style.top = ((1 - v.y) / 2 * h) + 'px'; d.el.style.opacity = Math.min(1, d.life * 2.5);
  }
  drawMap($('mm'), false);
  $('big').classList.toggle('hide', !game.mapOpen); if (game.mapOpen) drawMap($('big'), true);
}
function drawMap(cv, full) {
  const g = cv.getContext('2d'), S = cv.width, E = MAP + 20, k = S / (2 * E);
  const X = x => (x + E) * k, Z = z => (z + E) * k;
  g.fillStyle = '#2a8bd8'; g.fillRect(0, 0, S, S);
  g.fillStyle = '#ecd99b'; g.fillRect(X(-MAP - 17), Z(-MAP - 17), (2 * MAP + 34) * k, (2 * MAP + 34) * k);
  g.fillStyle = '#5fae46'; g.fillRect(X(-MAP), Z(-MAP), 2 * MAP * k, 2 * MAP * k);
  g.fillStyle = '#3fa7ee'; g.beginPath(); g.arc(X(LAKE.x), Z(LAKE.z), LAKE.r * k, 0, 7); g.fill();
  g.fillStyle = '#8a6a4a'; for (const r of houseRects) g.fillRect(X(r[0]), Z(r[1]), (r[2] - r[0]) * k, (r[3] - r[1]) * k);
  // storm
  g.save(); g.fillStyle = 'rgba(140,60,255,.45)'; g.beginPath(); g.rect(0, 0, S, S); g.arc(X(storm.cx), Z(storm.cz), Math.max(0.1, storm.r * k), 0, Math.PI * 2, true); g.fill('evenodd'); g.restore();
  if (storm.phase < PHASES.length) { g.strokeStyle = '#fff'; g.lineWidth = Math.max(1.5, S / 200); g.beginPath(); g.arc(X(storm.nx), Z(storm.nz), Math.max(0.1, storm.nr * k), 0, 7); g.stroke(); }
  g.strokeStyle = 'rgba(160,80,255,.9)'; g.lineWidth = 2; g.beginPath(); g.arc(X(storm.cx), Z(storm.cz), Math.max(0.1, storm.r * k), 0, 7); g.stroke();
  if (ship.active || (P && P.mode === 'bus')) {
    g.setLineDash([6, 6]); g.strokeStyle = '#fff'; g.lineWidth = 2; g.beginPath(); g.moveTo(X(ship.from.x), Z(ship.from.z)); g.lineTo(X(ship.to.x), Z(ship.to.z)); g.stroke(); g.setLineDash([]);
    const sp = ship.mesh.position; g.fillStyle = '#2ec4b6'; g.beginPath(); g.arc(X(sp.x), Z(sp.z), S / 60, 0, 7); g.fill();
  }
  g.font = `600 ${full ? 15 : 13}px Rubik, sans-serif`; g.textAlign = 'center';
  for (const p of POIS) { g.fillStyle = 'rgba(0,0,0,.55)'; g.fillText(p.name, X(p.x) + 1, Z(p.z) + 1); g.fillStyle = '#fff'; g.fillText(p.name, X(p.x), Z(p.z)); }
  if (P && P.mode !== 'bus') {
    const px = X(P.pos.x), pz = Z(P.pos.z), a = Math.atan2(Math.sin(P.yaw), Math.cos(P.yaw));
    g.save(); g.translate(px, pz); g.rotate(-a); const s = S / 32;
    g.fillStyle = '#ffd23f'; g.strokeStyle = '#000'; g.lineWidth = 2; g.beginPath(); g.moveTo(0, s); g.lineTo(s * 0.7, -s * 0.7); g.lineTo(0, -s * 0.3); g.lineTo(-s * 0.7, -s * 0.7); g.closePath(); g.fill(); g.stroke(); g.restore();
  }
}

// ===== Game flow =====
let store = { sens: 1, wins: 0, best: 0, games: 0, low: false };
try { Object.assign(store, JSON.parse(localStorage.getItem('stormfall_v1') || '{}')); } catch (e) {}
const save = () => { try { localStorage.setItem('stormfall_v1', JSON.stringify(store)); } catch (e) {} };
function boot(d) {
  if (d && d.store) Object.assign(store, d.store);
  sens = store.sens; $('sens').value = sens; applyGfx();
  showRecord();
}
function showRecord() { $('record').textContent = store.games ? `Matches ${store.games} · Wins ${store.wins} · Best finish #${store.best}` : 'Tip: build a ramp and walls the moment someone shoots at you.'; }
boot({});
function applyGfx() {
  renderer.shadowMap.enabled = !store.low; sun.castShadow = !store.low;
  renderer.setPixelRatio(store.low ? 1 : Math.min(devicePixelRatio || 1, 1.5)); resize();
  scene.traverse(o => { if (o.material) o.material.needsUpdate = true; });
  $('gfx').textContent = 'Graphics: ' + (store.low ? 'Fast' : 'High');
}
$('gfx').onclick = () => { store.low = !store.low; save(); applyGfx(); };
$('sens').addEventListener('input', e => { sens = store.sens = +e.target.value; save(); });

let everLocked = false;
function lockFailed() { if (!everLocked) { noLock = true; if (game.state === 'paused') resumeGame(); } }
function lock() {
  if (noLock) return;
  try { const r = canvas.requestPointerLock(); if (r && r.catch) r.catch(lockFailed); } catch (e) { lockFailed(); }
}
document.addEventListener('pointerlockchange', () => {
  locked = document.pointerLockElement === canvas;
  if (locked) { everLocked = true; if (game.state === 'paused') { $('pause').classList.add('hide'); game.state = 'play'; last = performance.now(); } }
  else if (game.state === 'play') pauseGame();
});
document.addEventListener('pointerlockerror', lockFailed);
addEventListener('keydown', e => { if (e.code === 'Escape' && noLock) { if (game.state === 'play') pauseGame(); else if (game.state === 'paused') resumeGame(); } });
function pauseGame() { game.state = 'paused'; mouseL = mouseR = false; $('pause').classList.remove('hide'); }
function resumeGame() { if (noLock) { $('pause').classList.add('hide'); game.state = 'play'; last = performance.now(); } else lock(); }
$('resume').onclick = resumeGame;
$('pause').addEventListener('click', e => { if (e.target === $('pause')) resumeGame(); });
$('quit').onclick = () => { $('pause').classList.add('hide'); endGame(false, null, 'quit'); };
canvas.addEventListener('click', () => { if (game.state === 'play' && !locked) lock(); });
$('fs').onclick = () => { try { const r = document.documentElement.requestFullscreen(); if (r && r.catch) r.catch(() => {}); } catch (e) {} };

function startMatch() {
  audioInit(); canvas.style.cursor = 'none';
  genWorld(); seedFloorLoot();
  for (const c of chars) scene.remove(c.mesh.g); chars.length = 0; bots.length = 0;
  for (const e of $('feed').querySelectorAll('div')) e.remove();
  P = createChar(true, 'You'); P.yaw = rand(0, 6); P.pitch = -0.3;
  spawnBots(24);
  initStorm(); startShip();
  build = null; mouseL = mouseR = false; game.mapOpen = false; game.time = 0; camDist = 3.6; hudSig = '';
  game.state = 'play';
  $('title').classList.add('hide'); $('end').classList.add('hide'); $('hud').classList.remove('hide');
  banner('DROP IN!', 'Press Space to jump out of the sky ship', 3);
  lock();
}
function endGame(win, killer, how) {
  if (game.state === 'end' || game.state === 'title') return;
  const place = win ? 1 : P.place || aliveCount() + 1;
  if (how === 'quit' && P.alive) { P.alive = false; P.mesh.g.visible = false; }
  game.state = 'end'; mouseL = mouseR = false;
  store.games++; if (win) store.wins++; if (!store.best || place < store.best) store.best = place; save();
  if (document.pointerLockElement) document.exitPointerLock();
  $('endT').className = 't' + (win ? ' win' : ''); $('endT').textContent = win ? '#1 VICTORY!' : `#${place}`;
  $('endP').innerHTML = win ? `You outlasted 24 opponents with ${P.kills} elimination${P.kills === 1 ? '' : 's'}. Storm champion!`
    : `${how === 'storm' ? 'Lost in the storm' : how === 'fall' ? 'Fell too far' : how === 'quit' ? 'You left the match' : 'Eliminated by ' + esc(killer ? killer.name : 'someone')} · ${P.kills} elimination${P.kills === 1 ? '' : 's'}`;
  $('end').classList.remove('hide'); $('hud').classList.toggle('hide', !win && how === 'quit');
  if (win) { sfx('win'); burst(P.pos.clone().add(V3(0, 2, 0)), '#ffd23f', 40, 9); }
  showRecord();
}
$('play').onclick = startMatch;
$('again').onclick = startMatch;

// ===== Main loop =====
let last = performance.now();
function step(dt) {
  game.time += dt;
  updateShip(dt); updateStorm(dt);
  if (game.state === 'play') updatePlayer(dt);
  for (const b of bots) updateBot(b, dt);
  for (const c of chars) animateChar(c, dt);
  updateSolids(dt); updateLoot(dt); updateFx(dt); updateGhost();
  if (P.alive) updateCamera(dt);
  else { const a = game.time * 0.25; camera.position.set(P.pos.x + Math.cos(a) * 14, P.pos.y + 9, P.pos.z + Math.sin(a) * 14); camera.lookAt(P.pos); }
  const fp = P.mode === 'bus' ? ship.mesh.position : P.pos;
  sun.position.set(fp.x + 60, Math.max(fp.y, 0) + 120, fp.z + 40); sun.target.position.set(fp.x, Math.max(fp.y - 10, 0), fp.z);
  const inStorm = P.alive && P.mode !== 'bus' && !inZone(P.pos);
  scene.fog.color.set(inStorm ? '#7a4fc9' : '#a9dcff'); scene.fog.near = inStorm ? 10 : 120; scene.fog.far = inStorm ? 140 : 420;
  updateHUD(dt);
}
function loop(now) {
  requestAnimationFrame(loop);
  const dt = Math.min(0.05, (now - last) / 1000); last = now;
  if ((game.state === 'play' || game.state === 'end') && P) step(dt);
  else if (game.state === 'title') {
    const a = now / 9000; camera.position.set(Math.cos(a) * 150, 75, Math.sin(a) * 150); camera.lookAt(0, 0, 0);
    if (camera.fov !== 70) { camera.fov = 70; camera.updateProjectionMatrix(); }
    stormTex.offset.x += dt * 0.01; updateLoot(dt);
  }
  renderer.render(scene, camera);
}
genWorld(); seedFloorLoot(); initStorm(); stormWall.visible = true; stormWall.scale.set(storm.r, 1, storm.r); ring.scale.setScalar(storm.nr); ring.position.set(storm.nx, 0.25, storm.nz);
window.SF = { start: startMatch, get P() { return P; }, game, storm, bots, chars, ship, step, solids, loots, chests, keys, mouse: (l, r) => { mouseL = l; mouseR = r; }, setBuild: t => { build = t; }, primary, interact, selectSlot, camera, buildMap, V3, fwd, get noLock() { return noLock; } };
requestAnimationFrame(loop);
