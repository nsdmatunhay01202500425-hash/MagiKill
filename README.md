# MagiKill • Footwork Edition

A single-player, offline combat game for Godot **4.5.1 .NET** and the **.NET 8 SDK**. The Footwork Edition includes all seven rigged characters, the two player weapons, three environment models, four effect textures and the original manifest.

## Start on Windows

1. Extract the entire ZIP into a new folder. Keep the assets and Scripts folders beside project.godot.
2. Double-click **Play.cmd**. It builds the C# project with the GodotSharp packages on your computer, then opens the game in a 1280 × 720 window. It expects Godot under the standard folder used for this project, shown below.
3. Click the game window. Press **Tab** to lock onto Varkhen, **H** for controls or **Esc** to pause and release the pointer.

The expected file is `%USERPROFILE%\Godot\Godot_v4.5.1-stable_mono_win64\Godot_v4.5.1-stable_mono_win64.exe`. Keep the adjacent GodotSharp folder. If the executable is elsewhere, open PowerShell in the extracted folder and use the command below with its actual path.

```powershell
.\play.ps1 -Godot "C:\path\to\Godot_v4.5.1-stable_mono_win64.exe"
```

## Watch the movement

Double-click **Show-Motion.cmd** for a looping studio view of all seven characters. Press **Esc** to close it. The reel opens with Grim Knight at 72% speed, then shows the rest of the roster at 90%. Combat particles and hit-stop are disabled in this view. Use **Play.cmd** for the normal game.

Grim Knight steps into a jab, drives through a rear cross and turns into a lead hook. Watch his front foot and the hand returning to guard between hits. His five new combat moves are a body shot, roundhouse, Superman punch, spinning backfist and flying knee. To fight him, go right past the first barricade.

The Assassin now opens with a forehand, follows with a backhand and finishes with a descending cut. Tap again during the latter part of the current swing to queue the next one. Right click performs the heavy cleave. After a successful parry, move close and left click to riposte.

Varkhen now shifts backward, raises the sword, steps through the strike, then stays low while recovering. His slam hits at 0.95 seconds in a 1.85-second clip. Aura advances the animation faster, including its hit event.

## Cross the plains

Nine enemies start on the field. Varkhen guards the road. The Grim Knight is across the right-hand barricade. Move farther right beyond the tower to find the Scourger. King's Demon is deep to the left with a marksman and four soldiers. The HUD guides you toward the nearest living enemy when you have no lock and the nearest target is over 12 m away.

- Varkhen cycles through a delayed cleave, double sweep, slam and lunge. Parry a direct hit, then attack at close range to riposte. Roll through the radial slam.
- The Grim Knight mixes ranged spells, teleport punches, kick and fist combinations and a summoned spear. Watch for the purple spatial rift.
- King's Demon checks the five undead slots every 15 seconds. If one is empty, she can raise one casualty on her next summon. Interrupt her cast or defeat her first. The remaining army stays on the field.
- The marksman fires a magic round every third shot and stabs at close range. The soldier and Scourger can deflect a sword strike. Watch the Scourger's green surge and bait its blink chain before firing again.

Clear all enemies to win. Continue exploring after victory or use **F5** to reset.

## Controls

| Key | Action |
| --- | --- |
| WASD / mouse | Move / look |
| Tab or middle mouse | Lock or unlock |
| Space or Shift | Roll for 23 stamina, invulnerable from 0.08 to 0.46 seconds |
| 1 / 2 | Swordsman / Arcane Gunner |
| Sword left / right click | Combo or riposte / heavy attack |
| F | Parry a frontal melee hit between 0.08 and 0.28 seconds |
| E | Toggle blade infusion and slice trunks or tower posts |
| C | Spend 30 Aura to reinforce movement, attack speed and recovery for 7 seconds |
| Gun left / right mouse | Fire / hold to aim |
| 3 / 4 / 5 | Select lead / fireball / lightning for reloading |
| R | Start or stop reloading. Change selection while loading to mix rounds |
| Z / X | Cycle cartridge selection |
| Q in gunner mode | Blink up to 10 m along movement or camera heading |
| Minus / equals | Adjust mouse sensitivity |
| H / Esc | Show controls / pause |
| Enter after defeat or victory | Restart |

Each of three Blink charges costs 15 MP and returns independently after 2.5 seconds. During the 0.12 second chain delay one input can queue. With no charges, successive blinks cost 25, 35, 45 MP and so on. There is no count limit. A 1.5 second pause resets the surcharge. The starting mana pool is 100 MP. A blocked destination consumes nothing.

The revolver accepts lead, fireball and lightning only. Fireball is the incendiary round. Fire and lightning cost 14 and 22 MP and launch through a muzzle circle after 0.08 seconds. Use fire to spread between timber pieces and lightning or heavy strikes to break masonry. Cutting uses the oak's SlicePlaneHint and a horizontal slice at the impact height on a tower post. The detached section becomes a rigid body.

## Assets and implementation

The seven character GLBs have been reanimated. The other bundled models and textures are unchanged. See [MOTION.md](assets/MOTION.md) for the revised clip list and [RIG_MANIFEST.md](assets/RIG_MANIFEST.md) for the original rig specification. The controller faces −Z and rotates the +Z visual root by 180 degrees. Godot loads the embedded skins, textures and animations at runtime. The marksman's muzzle and bayonet local offsets are calibrated to the actual rifle mesh. DemonSkin adjusts the necromancer's clothing and arm weights in memory. The summoned spear is generated at SpearSocket_R. Impacts without supplied timestamps use clip-specific gameplay timing. Tune costs and damage in balance.cfg.

The downloadable edition includes all seven character GLBs under `assets/models`. In a Git checkout, keep both Scourger archive parts together. The first build joins and extracts them automatically. Use the files in this release together. Substituting the earlier characters removes the added animation tracks. The optional Python tools rebuild the edited character files from the original seven GLBs and the motion capture files listed in the animation inventory. They are unnecessary for play.

## Verification

Run in the project directory. The PowerShell launcher accepts the same optional -Godot path for inspection and tests.

```powershell
.\play.ps1 -Motion
.\play.ps1 -Inspect
.\play.ps1 -Check
```

For Linux with the .NET version of Godot available as godot, use the following.

```bash
bash build-offline.sh
godot --headless --fixed-fps 60 -- --smoke-test
godot --path .
```

The automated suite samples each clip at 60 simulation steps per second, checks bone movement and finite transforms, exercises player input, forces selected encounters and separately tests AI move selection in the physics world. The visual check mode uses staged camera positions and advances multiple gameplay ticks per frame. Use `godot --path . -- --effect-check` with a frame capture tool to inspect those poses. Simulation rate does not measure hardware frame rate.
