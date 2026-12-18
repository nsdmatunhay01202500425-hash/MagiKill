# MagiKill

**The Ashen Watch** is an offline, single-player combat slice for Godot 4.5.1 .NET and C# 12. Defeat the three hollow knights. After victory you can keep experimenting with destruction or reset the field. No accounts, servers, downloaded game assets, plugins or editor setup are required.

## Run offline

Start with the **.NET edition of Godot 4.5.1** (keep the adjacent `GodotSharp` directory) and the **.NET 8 SDK** installed. Use a Forward+ capable graphics driver. Extract the repo and open a terminal in the directory containing `project.godot`. The examples assume the engine executable is on PATH as `godot`.

### Windows PowerShell

```powershell
.\build-offline.ps1
godot --path .
```

For a portable installation, pass the executable directly. Adjust the path to match your installation.

```powershell
$engine = 'C:\Godot\Godot_v4.5.1-stable_mono_win64.exe'
.\build-offline.ps1 -Godot $engine
& $engine --path .
```

### Linux

```bash
bash build-offline.sh
godot --path .
```

If needed, pass the full executable path as the first argument to the script and use that path in place of `godot`.

The first-build scripts copy the engine's bundled NuGet packages into `.godot/offline` and run `dotnet build`. The repository's `NuGet.Config` clears remote feeds. If the entire `.godot` directory is deleted, rerun the script. After editing C# code, run `dotnet build` again. For subsequent play sessions, just run `godot --path .`.

## Controls

| Input | Action |
| --- | --- |
| WASD and mouse | Move relative to the camera and orbit |
| Tab or middle mouse | Lock on to a visible knight or release the target |
| Space or Shift | Directional roll, 23 stamina. The middle of the roll evades attacks |
| 1 / 2 | Switch to Swordsman / Arcane Gunner |
| Swordsman left click | Light strike. Click again during recovery to chain up to three hits. Riposte a staggered knight at close range |
| Swordsman right click | Heavy strike |
| F | Parry a frontal strike. The 0.25 s window opens after 0.04 s |
| E | Toggle blade infusion for reach, damage and timber cuts. Drains 6 Aura per second |
| C | Spend 30 Aura for seven seconds of faster movement, attacks and roll recovery |
| Gunner left click | Fire the chamber at the top of the cylinder |
| Gunner right mouse | Hold to steady the shot and zoom |
| 3 / 4 / 5 | Select lead / fireball / lightning for the next insertion |
| Z / X | Cycle the selected cartridge backward / forward |
| R | Start or stop reloading. Reload replaces chambers clockwise from the firing position. Change selection while loading to mix rounds |
| Q | Blink up to 10 m along movement or camera heading. Costs 26 mana and has a 1.55 s cooldown |
| H | Toggle field guide |
| Esc | Pause, release the cursor or resume |
| Minus / equals | Decrease / increase mouse sensitivity |
| F5 | Reset the field |
| Enter | Restart after victory or defeat |

## First encounter

Follow the broken road and press Tab. Watch the raised blade and the amber warning above the knight. Press F as the blade begins to swing, then left-click at close range while the knight is staggered. The four meters show health, stamina, mana and Aura from top to bottom.

Try E and a slash beside a tree. Switch to the gunner and aim at the palisade on the right. The starting cylinder contains lead, fireball and lightning twice in that order. Fireball costs 14 mana and lightning costs 22 when fired. Lead is free. Select 3 and reload if a spell is too costly. Burning timber can ignite nearby supports. Strike a base stone with lightning to take down the masonry above it.

## Checks

After building, run these in the project directory.

```bash
dotnet build
godot --headless --path . --quit-after 90
godot --headless --path . --fixed-fps 60 -- --smoke-test
```

The last command runs a deterministic test in the live physics world and exits with a nonzero code on assertion failure. Look for `SMOKE PASS: 27 checks`. Coverage includes the whitelist, chamber rotation and loading, roll timing, parry and riposte, class changes, collision-safe blink, melee telegraphs, projectiles, destructible materials, fire propagation and victory. The test directly sets up encounters and some impacts. It does not measure GPU performance or judge input feel.

## Implementation

- `Main.tscn` instantiates only `GameRoot`. All models, materials, shader source, animation poses, colliders, visual effects, HUD drawing and generated sound effects are produced by C# at runtime.
- `Scripts/World` builds the 120 × 120 m field, 14 trees, a ruin, a watchtower and two barricades. Each structural piece records its supports. Cuts use a horizontal strike plane. Rubble and falling timber use GodotPhysics3D. The far ridges and distant towers are scenery.
- `Scripts/Entities` contains the player, articulated rigs and enemy state machine. `Scripts/Combat` handles cartridges, Aura, parries and effects. `Scripts/Core` includes damage, procedural resources and the test driver.
- Edit `balance.cfg` to adjust damage and mana costs. Sensitivity persists in `user://settings.cfg`. To opt into more expensive SDFGI, set `sdfgi=true` in its `[graphics]` section and restart. The default uses Forward+, SSAO, volumetric fog, glow and ACES. The session itself resets on restart.
