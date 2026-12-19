# MagiKill • Runes

A single-player, offline combat game for Godot **4.5.1 .NET** and the **.NET 8 SDK**. Runes includes eight character types built on the seven roster rigs, the two player weapons, three environment models, four effect textures and the original manifest.

## Start on Windows

1. Extract the entire ZIP into a new folder. Keep the assets and Scripts folders beside project.godot.
2. Double-click **Play.cmd**. It builds the C# project with the GodotSharp packages on your computer, then opens the game in a 1280 × 720 window. It expects Godot under the standard folder used for this project, shown below.
3. Click the game window. Press **Tab** to lock onto Varkhen, **H** for controls or **Esc** to pause and release the pointer.

The expected file is `%USERPROFILE%\Godot\Godot_v4.5.1-stable_mono_win64\Godot_v4.5.1-stable_mono_win64.exe`. Keep the adjacent GodotSharp folder. If the executable is elsewhere, open PowerShell in the extracted folder and use the command below with its actual path.

```powershell
.\play.ps1 -Godot "C:\path\to\Godot_v4.5.1-stable_mono_win64.exe"
```

## Sword combat

Double-click **Show-Runes.cmd** to see the new spear pickup and a half-speed comparison of blocks and timed deflects. Use **Show-Thunder.cmd** for a staged preview of the three boss fights. Press Esc to exit. For live combat, launch **Play.cmd**.

Tap **right mouse** during the last 0.19 seconds before each melee hit. A perfect deflect preserves HP and posture, strains the attacker, and stops the action for 0.05 seconds. Each press catches one hit. Release and tap again for the next beat. Watch the hand and blade on impact. A deflect sweeps the strike to one side with an orange trail. Frontal deflects alternate left and right. Side strikes are redirected according to the incoming angle. Holding guard blocks subsequent frontal hits for 15% chip damage. The sword recoils under a light hit and glances sideways under a heavier one. The posture label shows GUARD before contact, then BLOCK or DEFLECT when the hit resolves. Guard also works against the crimson crescent, the golden spear throw and every lightning thrust, including flank attacks. Roll or blink clear of the other area spells.

Your amber gauge starts at 100. A blocked hit costs 1.4 times its damage in posture, with a minimum of 9. At zero, your guard breaks for 1.1 seconds. After one second without a hit, posture recovers at up to 16 per second, or 34 when guarding. Low health slows recovery. Taking 10 HP of unguarded damage in a rolling two-second window still causes the original one-second stagger.

Block or deflect more than half of a melee combination, or break the enemy’s posture, to expose their chest for two seconds. Face the red marker within 3.35 m and **left-click**. A deathblow kills a soldier, marksman or Crimson Magus. It removes 60% of maximum health from a boss. The marker disappears and posture resets if you miss the opening.

An enemy free to react can slip sideways. The chance starts at 40%, rises by one percentage point per 10% health lost and reaches 50% in the last tenth. Slips have a 0.88-second cooldown. Special projectile dodges and active parries resolve before the slip check. Scourger cannot slip another projectile during the cooldown after seven blinks.

## Encounters

**Show-Encounters.cmd** plays a short staged demo. It includes a scripted bite escape, a marksman blink, the Crimson Magus, the spear retrieval, the greatsword slam and Varkhen’s Eclipse combo. **Show-Eclipse.cmd** skips straight to the revised attacks and the single-letter escape demo. Press Esc to leave the demo.

**Bite escape.** A soldier can lunge up to 5.35 m while your poise is broken. If it catches you, press the single letter shown on screen. The next W, A, S or D appears after each answer. Green and red ticks show your previous results. Get eight of the ten random prompts right within six seconds. A wrong key from that set uses a prompt. Holding a key does not repeat it. Success staggers your attacker. Failure or timeout costs 5% of maximum HP. Only one soldier can grab you at a time, and other attacks cannot deal damage during the hold.

**Crimson Magus.** Head left from spawn. Look for the red hood and gold crown. During a ten-second flight the mage can chain one to four short dashes when crowded or blocked. Dodge the fireball blast and the broad wind slice. Wait for the three-second red shield to fade before attacking. The mage lands for five seconds between flights.

**Grim Knight’s spear rain.** Vertical runes open behind Grim Knight. The spears slide out horizontally before turning toward their targets. Dodge three volleys of three. A golden rune releases the last spear beside his right arm. It hangs there for one second as he reaches out. He catches the shaft, raises it above his shoulder and throws it at you. His six-second Lightning God state starts at release. He teleports to the impact, takes the spear and attacks from multiple angles. Each flash warns of a thrust 0.21 seconds later. A lightning string contains five attacks. His gauntlets and spear can deflect 43% of incoming hits for 90% damage reduction.

**Grim Knight’s greatsword.** He reaches into a rift during his jump, pulls out the blade, raises it over his shoulders, then drives it into the ground. Roll through the landing shockwave. When you stay close, he follows with a sweep, reverse slash and lunging stab. He can dodge 40% of lead shots and 20% of elemental shots while free to evade.

**Varkhen.** Watch the crimson sword for a traveling crescent and seven sweeps in two seconds. The flurry resolves the posture break on the final sweep. Guard four or more hits to earn the opening. Each eligible incoming hit has an 80% chance to meet an alternating blade parry that reduces damage by 90%. He can still blink sideways in black-violet mist against threatening shots.

**The Scourger.** A green dash opens with a staff sweep. Expect a second sweep, thrust and crushing blow. A back-jump warns of a flying tackle. Roll, or blink as a gunner. If pinned, press the shown WASD key before each impact. The first directional answer counts. Each wrong or missed prompt costs 5 HP. Nine attacks take 3.7 seconds. Survive to roll free. Five or more correct answers stagger Scourger and deal 51 posture damage.

**Undead.** The marksman escapes up to three times at close range, then relies on his bayonet. After nine seconds without an escape, his charges reset. Soldiers run into range and use three fast sword cuts. The second cut can break your poise if the first also landed.

## Watch the movement

Double-click **Show-Motion.cmd** for a looping studio view of all seven characters. Press **Esc** to close it. The reel opens with the magic barrage at its original clip speed, then slows the other Grim Knight clips to 80% and the remaining cast to 95%. The barrage shows the alternating glove effects. Use **Play.cmd** for the normal game.

Grim Knight steps into a jab, drives through a rear cross and turns into a lead hook. Watch his front foot and the hand returning to guard between hits. His magic barrage alternates hands for seven rapid punches and ends with a heavy cross. Deflect the sequence or roll out of reach. To fight him, go right past the first barricade.

The Assassin now opens with a forehand, follows with a backhand and finishes with a descending cut. Tap again during the latter part of the current swing to queue the next one. Press R for a heavy cleave. Right-click during the first third of a cut to cancel into guard.

Varkhen now shifts backward, raises the sword, steps through the strike, then stays low while recovering. His slam hits at 0.95 seconds in a 1.85-second clip. Aura advances the animation faster, including its hit event.

## Cross the plains

Ten enemies start on the field. Varkhen guards the road. The Grim Knight is across the right-hand barricade. Move farther right beyond the tower to find the Scourger. King's Demon is deep to the left with a marksman and four soldiers. The HUD guides you toward the nearest living enemy when you have no lock and the nearest target is over 12 m away.

- Varkhen cycles through a delayed cleave, double sweep, Eclipse combo, slam and lunge. Watch the red shockwaves on his overhead slam.
- The Grim Knight mixes ranged spells, teleport punches, kick and fist combinations and a summoned spear. Watch for the purple spatial rift.
- King's Demon checks the five undead slots every 15 seconds. If one is empty, she can raise one casualty on her next summon. Interrupt her cast or defeat her first. The remaining army stays on the field.
- The marksman fires a magic round every third shot and stabs at close range. The soldier and Scourger can deflect a sword strike. Each threatening shot can trigger one Scourger blink. After seven successful dodges, he needs seven seconds to recharge. A seven-second gap between dodges also resets a partial chain.

Clear all enemies to win. Continue exploring after victory or use **F5** to reset.

## Controls

| Key | Action |
| --- | --- |
| WASD / mouse | Move / look |
| Tab or middle mouse | Lock or unlock |
| Space or Shift | Roll for 23 stamina, invulnerable from 0.08 to 0.46 seconds |
| 1 / 2 | Swordsman / Arcane Gunner |
| Sword left / right click | Combo or deathblow / deflect or hold guard |
| R with sword | Heavy cleave |
| E | Toggle blade infusion and slice trunks or tower posts |
| C | Spend 30 Aura to reinforce movement, attack speed and recovery for 7 seconds |
| Gun left / right mouse | Fire / hold to aim |
| 3 / 4 / 5 | Select lead / fireball / lightning for reloading |
| R with revolver | Start or stop reloading. Change selection while loading to mix rounds |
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
