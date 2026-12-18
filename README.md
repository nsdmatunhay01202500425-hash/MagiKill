# MagiKill

**The Ashen Watch** is an offline, single-player combat slice for Godot 4.5.1 .NET and C# 12. Play as the assassin. Defeat Varkhen on the road and the Grim Knight beyond the barricade. You can keep experimenting with destruction after victory or reset the field.

## Install the characters and play

Start with Godot **4.5.1 .NET**, the adjacent `GodotSharp` folder, the **.NET 8 SDK** and a Forward+ capable GPU. The character archives stay outside Git. The game reads local files under `assets/models/` and never contacts Drive. Without models it uses procedural stand-ins.

### Windows PowerShell

In the repository folder, choose one first-run command. The launcher looks under `$HOME\Godot` and on PATH. For another installation, append `-Godot 'C:\path\to\Godot_v4.5.1-stable_mono_win64.exe'`.

```powershell
# Download the three verified archives from the project owner's shared folder.
.\play.ps1 -DriveFolder 'PASTE_THE_SHARED_DRIVE_FOLDER_URL_HERE'

# Or use the three original ZIPs already on disk.
.\play.ps1 -Archives "$HOME\Downloads"

# Subsequent launches use the local files.
.\play.ps1
```

The launcher checks each archive's SHA-256 before extraction. If Drive rate-limits you, download the original ZIPs manually and use the second command. To use already extracted models, preserve each package's internal folder structure as shown below. Run `.\play.ps1 -Check` for a headless test.

| Folder under `assets/models/` | Source archive | Role | Height |
| --- | --- | --- | --- |
| `male-assasin/` | `male-assasin.zip` | Assassin, both classes | 1.78 m |
| `varkhen-the-obsidian-oathbreaker/` | `varkhen-the-obsidian-oathbreaker.zip` | Aura swordsman | 2.05 m |
| `grim-knight-the-noble-revenant/` | `grim-knight-the-noble-revenant.zip` | Wandless martial mage | 1.95 m |

Each supplied asset has a static mesh under `source/` with embedded materials. The game detects GLB, glTF with linked files, or FBX under each role folder and builds a procedural skeleton. The poses and bind weights are calibrated to these three GLBs. Other models may need different anchors or facing corrections. Keep any external buffers and textures next to the model in their original relative paths. No editor import step is needed.

### Linux

Extract the three archives into the folders above, then run the following from the project root.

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
| Q | Blink up to 10 m along movement or camera heading. The HUD shows the next cost and available charges |
| H | Toggle field guide |
| Esc | Pause, release the cursor or resume |
| Minus / equals | Decrease / increase mouse sensitivity |
| F5 | Reset the field |
| Enter | Restart after victory or defeat |

## Combat changes

- **Blink** costs 15 mana per charge. The three pips recover independently in 2.5 seconds. Taps within 0.12 seconds queue the next warp. A blocked destination consumes nothing. Without pips, consecutive overcasts cost 25, 35, 45 mana and so on. After a 1.5 second pause the extra cost resets. With 100 mana, a rapid chain typically allows four warps.
- **Spell cartridges** charge a muzzle seal for 0.08 seconds. Lead fires immediately. Orange marks fire, cyan marks lightning. A violet hand seal belongs to the Grim Knight.
- **Varkhen** swings twice and periodically ignites his body and sword. The golden phase increases movement speed, reach and damage. Parry the first swing to interrupt his combo.
- **The Grim Knight** casts at range, flanks through mist and strikes with a punch, palm and kick. Roll through the bolt. Parry melee attacks to earn a riposte.

## First encounter

Follow the broken road and press Tab. Watch the raised blade and the amber warning above the knight. Press F as the blade begins to swing, then left-click at close range while the knight is staggered. The four meters show health, stamina, mana and Aura from top to bottom.

Try E and a slash beside a tree. Switch to the gunner and aim at the palisade on the right. The starting cylinder contains lead, fireball and lightning twice in that order. Fireball costs 14 mana and lightning costs 22 when fired. Lead is free. Select 3 and reload if a spell is too costly. Burning timber can ignite nearby supports. Strike a base stone with lightning to take down the masonry above it.

## Checks

After building, run these in the project directory.

```bash
dotnet build
godot --headless --path . --quit-after 90
godot --headless --path . --fixed-fps 60 -- --smoke-test --require-models
```

For a front view of the models, run `godot --path . -- --inspect-models`. Close that window to leave the inspection. Use `--effect-check` for a brief scripted sequence designed for frame capture.

The last command in the block runs a deterministic test in the live physics world and exits with a nonzero code on assertion failure. Look for `SMOKE PASS: 52 checks`. Coverage includes the whitelist, chamber rotation and loading, roll timing, parry and riposte, class changes, collision-safe blink, melee telegraphs, projectiles, destructible materials, fire propagation and victory. The test directly sets up encounters and some impacts. It does not measure GPU performance or judge input feel.

## Implementation

- `Main.tscn` instantiates only `GameRoot`. C# loads character models, constructs the world, rigs the meshes and generates the combat effects, HUD, physics and sound at runtime.
- `Scripts/World` builds the 120 × 120 m field, 14 trees, a ruin, a watchtower and two barricades. Each structural piece records its supports. Cuts use a horizontal strike plane. Rubble and falling timber use GodotPhysics3D. The far ridges and distant towers are scenery.
- `Scripts/Entities` contains the player, articulated rigs and enemy state machine. `Scripts/Combat` handles cartridges, Aura, parries and effects. `Scripts/Core` includes damage, procedural resources and the test driver.
- Edit `balance.cfg` to adjust damage and mana costs. Sensitivity persists in `user://settings.cfg`. To opt into more expensive SDFGI, set `sdfgi=true` in its `[graphics]` section and restart. The default uses Forward+, SSAO, volumetric fog, glow and ACES. The session itself resets on restart.
