# THREADBOUND: a small Silksong-style game for Unity 6

This is an original 2D action platformer: an agile hooded weaver with a needle, silk healing,
wall-jumps and a boss fight across 4 levels. Every sprite, sound and bit of music is generated
by code when you press Play, so there are no art files to import.

## Setup on Windows (about 5 minutes)

1. **Unity Hub → Installs**: install **Unity 6** (6000.x LTS) if you don't have it.
2. **Projects → New project** → choose the **Universal 2D** template (sometimes shown as "2D (URP)") → name it `Threadbound` → **Create project**.
3. Unzip this file. Drag the **`Threadbound`** folder into the **Assets** folder in Unity's Project window.
   (Or copy it into `YourProject\Assets\` with File Explorer.)
4. Wait for the scripts to finish compiling (the spinner in the bottom-right). The Console should have no red errors.
5. Keep the default `SampleScene` open and press **Play ▶**. **Click inside the Game view** so it gets your keyboard input.
   Tip: in the Game view, set the size to *Full HD (1920x1080)* and turn on *Play Maximized*.

You don't need to set up a scene. The game builds itself automatically when you press Play.

## Controls

| Action | Keyboard | Gamepad |
|---|---|---|
| Move | A / D or ← → | Left stick / D-pad |
| Jump (hold for higher) | Space / Z / K | A |
| Strike with the needle | J / X (hold W = up, S in midair = down) | X |
| Pogo bounce | S + strike in midair onto an enemy or thorns | |
| Dash (1 in midair) | Shift / C / L | RT / RB |
| Bind (heal 3 masks, needs a full silk spool) | F / V | Y |
| Needle throw (costs 3 silk) | E / U | B / LB |
| Rest at a bench | W / ↑ | Up |
| Drop through a wooden ledge | S + Jump | |
| Pause / return to bench | Esc, then R | Start, then Select |

Hitting enemies fills your **silk spool** (9 pips). When it's full, **Bind** heals 3 masks.

## The 4 levels

1. **Mossgrave Hollow**: tutorial cave with a bench, steps, a thorn pit and your first Mossgrub.
2. **Hanging Gallery**: Duskwing flyers, a Thornguard lancer, and the **Cling Claw** high on the ledges.
   The shaft on the right can only be climbed once you have the claw (wall-jump).
3. **Bellway Rest**: a safe bench room. A hidden **Ancient Mask** (+1 max health) sits above the door. Wall-jump up the gap to reach it.
4. **The Loom**: boss fight against **The Loom Warden**, who uses dash slashes, leaping slams with shockwaves and needle rain.
   Below half health it gets faster and adds aimed needle volleys.

## Build a Windows .exe

**File → Build Profiles → Windows → Build**, then choose an empty folder.

## Tweaking

| What | Where |
|---|---|
| Jump height, run speed, dash, wall-jump | constants at the top of `Scripts/Player.cs` |
| Level layouts (1 character = 1 tile, legend at the top) | `Scripts/RoomData.cs` |
| Boss health and attack timings | `Scripts/Boss.cs` |
| Enemy speed and health | `Scripts/Enemies.cs` |
| Colors of each area | `Biomes` in `Scripts/Art.cs` |
| Turn off auto-start | set `GameBoot.AutoStart = false` in `Scripts/GameBoot.cs` |

## Troubleshooting

- **Red errors that mention `InputSystem`**: go to *Edit → Project Settings → Player → Other Settings → Active Input Handling*, set it to **Both**, then let Unity restart.
- **Keys do nothing**: click inside the Game view first.
- **The game starts in every scene**: that's the auto-start. Turn it off in `GameBoot.cs`.

## Files

`Scripts/`:
- `GameBoot`: auto-start
- `Game`: rooms, doors, benches, death, boss, pause
- `Player`
- `Enemies`
- `Boss`
- `Projectile`
- `Pickup`
- `Room`: tiles and collision
- `Body`: platformer physics
- `CameraRig`
- `Hud`: on-screen UI
- `Art` and `PixelCanvas`: procedural pixel art
- `Sfx`: synthesized sound and music
- `Fx`: particles
- `GameInput`
- `RoomData`: the 4 level maps
