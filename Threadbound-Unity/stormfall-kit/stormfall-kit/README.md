# Stormfall: source kit

Stormfall is an original 3D battle royale that runs in the browser. You drop from a sky ship, loot chests, build walls, floors and ramps, and outlast 24 bots while the storm closes in. It's built with plain JavaScript and three.js, with no build step needed.

## Run it

- **Quick:** double-click `index.html` (or `dist/stormfall.html`). Both work offline.
- **Recommended while editing:** run a tiny local server from this folder so the browser always loads your latest files:
  ```
  python -m http.server 8000
  ```
  Then open http://localhost:8000

## Put it on GameVault (Netlify)

Either option works:
1. Drag this whole folder into Netlify's deploy area, or copy it into your site as a `stormfall/` folder and link to `stormfall/index.html`.
2. Upload just `dist/stormfall.html` (everything is inside that one file).

## What's in the kit

| File | What it does |
|---|---|
| `index.html` | Page layout: canvas, HUD, title, pause and end screens |
| `css/style.css` | All styling for the HUD and menus |
| `js/01-core.js` | Constants, renderer, lights, synthesized sound effects, textures, collision grid, ray casting, particles |
| `js/02-world.js` | Build pieces, island, towns (`POIS`), houses, trees, rocks, containers, chests, character, weapon and ship models |
| `js/03-items.js` | Weapon stats (`WEP`), heals (`CONS`), ammo, ground loot, chests, movement physics, damage and eliminations |
| `js/04-player.js` | Keyboard and mouse, shooting, pickaxe, building and placement, healing, pickups, camera |
| `js/05-bots-storm.js` | Sky ship, storm circles (`PHASES`), bot AI, character animation |
| `js/06-game.js` | HUD, minimap, kill feed, damage numbers, menus, saving stats, main loop |
| `lib/three.min.js` | three.js r149 (MIT license, see `lib/three-LICENSE.txt`) |
| `tools/build_single_file.py` | Rebuilds `dist/stormfall.html` from the source files |
| `dist/stormfall.html` | Ready-made single-file version |

The scripts load in order and share variables, so keep the numbered order in `index.html`.

## Easy tweaks

| Change | Where | What to edit |
|---|---|---|
| Number of bots | `js/06-game.js` → `startMatch()` | `spawnBots(24)` (add names to `BOT_NAMES` in `05-bots-storm.js` if you go above 28) |
| Bot difficulty | `js/05-bots-storm.js` → `botFire()` | `sig` = aim error (bigger = worse aim). `c.fireCd` multiplier = fire rate |
| Bot damage | `js/04-player.js` → `fireRay()` | `(sh.isPlayer ? 1 : 0.75)`: the 0.75 is bot damage |
| Storm timing and damage | `js/05-bots-storm.js` | `PHASES`: `wait`, `shrink` (seconds), `r` (radius), `dmg` (per second) |
| Weapon stats | `js/03-items.js` | `WEP`: damage per rarity, fire rate `rof`, `mag`, `spread`, `reload`, `range` |
| Add a weapon | `js/03-items.js` + `js/02-world.js` | Add an entry to `WEP`, add it to the list in `randomWeapon()`, and add a model case in `makeGunMesh()` |
| Heal amounts | `js/04-player.js` → `updateUse()` | Health and shield values per item |
| Build piece health | `js/01-core.js` | `MATHP` (max HP) and `MATBT` (seconds to fully build) |
| Movement | `js/01-core.js` | `WALK`, `SPRINT`, `JUMP`, `GRAV` |
| Map size | `js/01-core.js` | `MAP` (half-width of the island) |
| Towns | `js/02-world.js` | `POIS`: name, position, number of houses, radius |
| Your outfit colours | `js/02-world.js` → `makeCharMesh()` | The `isPlayer ?` colours for shirt and pants |
| Rarity colours | `js/01-core.js` | `RCOL` |
| Starting materials or items | `js/06-game.js` → `startMatch()` | After `P = createChar(...)`, e.g. `P.mats.wood = 200;` |

## Debug console

Open the browser console (F12) during a match:

```js
SF.P.mats.wood = 999            // free materials
SF.P.shield = 100               // full shield
SF.P.inv[0] = { k: 'w', type: 'sniper', r: 4, mag: 1 }; SF.P.ammo.heavy = 30   // legendary sniper
SF.bots.forEach(b => b.hp = 1)  // one-shot bots
```

## Controls

WASD move · Space jump · Shift sprint · Mouse look · Left click shoot · Right click aim
F pickaxe · 1–5 slots · Q wall · X floor · C ramp · B build mode · Right click (building) material
E open or pick up · R reload · G drop · M map · Esc pause · Arrow keys turn (backup)
