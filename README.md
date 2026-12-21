# MagiKill • Arena

A single-player, offline combat game for Godot **4.5.1 .NET** and the **.NET 8 SDK**. Arena includes eight character types built on the seven roster rigs, the two player weapons, three environment models, four effect textures and the original manifest.

## Start on Windows

1. Extract the entire ZIP into a new folder. Keep the assets and Scripts folders beside project.godot.
2. Double-click **Play-Arena.cmd** for a single opponent or **Play.cmd** for the field. It builds the C# project with the GodotSharp packages on your computer, then opens the game in a 1280 × 720 window. It expects Godot under the standard folder used for this project, shown below.
3. In the arena, use the arrows and press **Enter**. On the field, press **Tab** to lock onto Varkhen, **H** for controls or **Esc** to pause and release the pointer.

The expected file is `%USERPROFILE%\Godot\Godot_v4.5.1-stable_mono_win64\Godot_v4.5.1-stable_mono_win64.exe`. Keep the adjacent GodotSharp folder. If the executable is elsewhere, open PowerShell in the extracted folder and use the command below with its actual path.

```powershell
.\play.ps1 -Godot "C:\path\to\Godot_v4.5.1-stable_mono_win64.exe"
```

## Sparring ground

For the quickest test, open **Play-Arena.cmd**. Press **Enter** to face Varkhen’s seven-hit sword combo at two metres. Tap right mouse just before each strike. Hold it through the next string to compare blocks with deflections. Press **F10** twice to watch at quarter speed.

**F6** opens setup from the arena. From the field it starts a fresh arena session and ends your current fight. Use **↑ ↓** to pick a setting and **← →** to change it. **Enter** summons the selected rival and resets the scene. **Esc** returns to the current opponent and keeps changes to speed, overlays, aggression and mortality. Use **Return to the plains** to start the field again.

| Control | While sparring |
|---|---|
| F2 | Toggle aggression. Passive opponents finish their current move and can still defend themselves. |
| F3 | Show body capsules, player blade, recent melee attack sector, clip position, distance, remaining deflect time and eligible defense chances. |
| F4 | Refill stamina, mana, aura, blinks and ammunition. Reset technique and reaction timers. HP stays where it is. |
| F5 | Reset the drill, including scenery and HP. |
| F7 | Queue the chosen move once. If a fighter has fallen or Adaptive AI is selected, start the duel over. |
| F9 | Toggle free camera. Use the mouse to look, WASD to fly, Q and E for height, Shift for speed. Time continues. |
| F10 | Cycle 1×, ½×, ¼× and ⅒× speed. |
| F8 | Open the separate animation viewer. Use Space to pause and comma or period to step through frames. |

Select **Adaptive AI** at the start of the attack list to spar against the rival’s normal decision making. Direct drills include individual attacks and multi-stage skills. Select Raining Spears for the complete golden spear sequence, or Summon Spear From Space for the other spear style. King’s Demon fights alone in this mode. Army-dependent skills and resurrection are available in the fifth field encounter.

The blue and red capsules show collision bodies. Red arcs mark the reach and facing check of recent melee strikes for 0.23 seconds. A ring shows a radial hit. Height, obstruction and timing still matter. The overlay does not draw a predicted path for every projectile. The displayed lean chance applies to eligible attacks after a failed parry. Fireball catches and blinks share one decision.

## New combat controls

| Action | How to use it |
|---|---|
| Clash | Start a sword cut as an enemy weapon arrives. During an overlapping strike at close range, both fighters recoil, neither loses HP and the opponent takes 19 posture damage. |
| Guard break | Press **K** in sword mode for a kick. Use it after a clash or against an active parry or ward. Costs 14 stamina and shares the journal kick’s cooldown. |
| Street follow-up | Equip Shoulder Check or Low Sweep from **J**. Press left mouse during the second half of either move or the kick to queue Reverse Fang. It costs another 14 stamina. |
| Perfect dodge | Roll with **Space** or **Shift**. Catch the hit in the first 0.12 seconds of invulnerability and queue left mouse for a quick sword counter. |
| Air recovery | When Grim Knight launches you, press **Space** during the airborne opening. Spend 15 stamina to break out and roll sideways. Hold **A** to go left. |
| Waystones | Follow the gold bearing on the plains. Press **I** by a stone to remember a scene from the exile’s childhood. A first visit replenishes mana and stamina. Find all three to reduce street technique costs by 20%, rounded to whole stamina. |

In normal mode the stones persist in Godot’s `user://exile-stones.cfg`. Practice progress lasts until the field reloads. Practice and arena sessions keep the player alive at 1 HP and start with all 12 stolen arts mastered. Mortality in the arena can be toggled independently of mastery.

### Combat behavior and motion

Enemies remember up to five visible actions over 5.5 seconds. Three repetitions can trigger a response once the opponent’s tactical cooldown permits it. Varkhen pressures retreats. Grim Knight counters repeated shooting, guard and rolls. Scourger circles toward the flanks. The magus uses a ward against repeated gunfire, the marksman changes position and leads magical shots, and wounded soldiers accelerate. King’s Demon can consume an undead ally when wounded.

The sword hand stays on the grip through follow-ups. The support hand slides during cuts and thrusts. Grounded fighters brace a low boot through turns or attacks and release it as the heel rises or the step extends. The camera widens for larger rivals, follows heavy strokes and moves closer during executions.

Heavy blows can drive enemies through a weakened structure. Impacts leave up to 32 persistent, terrain-following scars with raised rims per scene. These are visual effects. The ground collision surface remains unchanged. Armor accumulates stains, and each successive projectile return adds a stronger trail and release flash.

## Reversal

**Play.cmd** launches practice mode. Check for the practice indicator under your gauges. HP stops at 1. Hits can stagger you, break your guard, trigger a bite or knock you down. Press **J**, then **Left** to reach Stolen. All 12 techniques are mastered for this session. Press **F**, **G**, **V** or **B** to assign the highlighted technique. Press **Enter** to cycle through pairings. Dual wielding is available with **T**. **U** still requires 30 HP or less and works once per life.

**Play-Normal.cmd** restores mortal combat and loads your earned techniques. Practice reads your existing journal and keeps changes to mastery, pairings and shortcuts in memory. It leaves the saved journal unchanged. If launching Godot directly, append `-- --normal` to start normal mode.

**Show-Reversals.cmd** runs a staged five-shot demonstration. The film slows the action, forces successful boss catches and scripts the player's inputs so you can study the timing.

### Returning a shot

Lock onto Varkhen and switch to the revolver with **2**. In a fresh cylinder, the first shot is lead and the second is fire. Watch his left hand. When he catches the fireball, wait for the flash before his throw. Tap **C** as the returning fireball approaches. You can also return it with the sword equipped. One press opens a 0.18-second catch window and a successful return consumes 5 MP. A mistimed tap has a 0.45-second recovery. Holding C in sword mode for half a second triggers Body Aura. A successful catch consumes the press, so release C and tap again for the next shot.

The player can also turn back the Crimson Magus’s fireballs, the necromancer’s red orbs and the marksman’s magical rounds. Lead, lightning, blood arrows, spear rain and wind blades are excluded. The sword’s existing Aura Reversal is a separate skill used after a melee deflect.

A return multiplies the projectile’s speed by 1.5, capped at 2.5 times its original speed. The original damage value follows the projectile. A full exchange runs through 1.5×, 2.25×, 2.5× and a final 2.5× shot that bursts on impact. The last incoming throw briefly slows time. A successful boss catch starts a three-second cooldown for unrelated shots. The same projectile can still be contested on its way back. Throw animations change at 10, 25 and 50 successful returns. In normal play the count persists in `user://return-practice.cfg`.

### Defense chances

| Eligible reaction | Varkhen | Grim Knight |
| --- | ---: | ---: |
| Melee parry | 55% | 35% |
| Side lean on an eligible unparried melee hit | 50% | 50% |
| Catch a fireball | 40% | 40% |
| Blink away from a fireball | 20% | 25% |
| Evade lead | 20% | 30% |
| Evade lightning | 15% | 20% |
| Reactive roll or backstep | 15% | 20% |

A single random draw chooses a catch, a blink attempt or neither for a fireball. Projectile impacts cannot trigger another duelist parry or lean. Stagger, cooldowns, ongoing actions and obstructions can prevent defenses. Rolls and backsteps require space. Scripted attacks with their own rolls retain them.

## Exile

**Show-Exile.cmd** plays eight scripted shots of the new combat at 63–86% speed. They include a close look at the Stone Sword grip, Scourger’s Primal Spear, Varkhen’s ruptures, Grim Knight’s lightning barrage and the player using stolen techniques. The preview grants skills temporarily and leaves your save untouched.

The cult branded the child untouchable and cast him out. Beggars raised him. He learned by watching the training yard and the mages, then trying what he saw when he needed to survive. His low guard leaves a hand free. A low sweep attacks the legs, a kick creates room and a stolen move gets cleaner with practice.

### First fight

Press **Tab** to lock on. Try **G** to duck and cut upward, then **2** and left click to follow with a shot. Switch back with **1** and cut while airborne for a descending finish. A timed right click with the sword opens a short counter window. **F** boots an enemy away. **V** pushes back a group. **B** empties the loaded chambers in sequence, so use **R** in gun mode to reload afterward.

| Key | Use |
| --- | --- |
| J | Pause and open the journal. Press J or Esc to return. |
| Left and right arrows | Choose Street, Aura, Chamber or Stolen. |
| Up and down arrows | Inspect a move, resource cost, condition and cooldown. |
| F, G, V, B | In the journal, assign an unlocked move. In the field, cast it. Queue another during recovery. |
| Enter | On a mastered move, cycle the secondary effect from another mastered move. Cycle past the last one to unlink. |
| T | After one mastery, wield both weapons. Use X to shoot and Z to reload. Press T again to put the gun away. |
| U | After three masteries, awaken at 30 HP or less, once per life. For eight seconds techniques are cheaper and stronger. Nearby casters lose access to magic for 3.5 seconds. |
| F8 | Pause combat for the animation viewer. Up/down changes actor, left/right changes clip, H focuses hands, drag or scroll to look around. Space pauses, comma and period step through frames, R changes speed, Esc returns. |

### Learning a technique

Watch one of the listed moves twice within 28 metres, facing the teacher or locked on with an unobstructed view. Deflect the teacher or evade while locked on during the 2.4-second observation window. The journal records both requirements independently. Practice the copied move five times through its release. Each successful use lowers its cost and improves timing. Pairing adds a short follow-up effect such as a ward, a flank step or a projectile.

The journal saves observation, mastery, pairings and shortcuts to Godot’s `user://banished-arts-v1.cfg`. Restarting the fight with F5 keeps learned moves. The game uses stamina for the ten street techniques, aura for seven aura techniques, and mana for nine chamber techniques and twelve stolen arts. Chamber Fusion requires consecutive fire and lightning rounds. Execution Round requires a full cylinder. Scavenger’s Execution needs a marked target nearby. It borrows a removable weapon when available and uses the Stone Sword against unarmed opponents or integrated weapon meshes.

### New enemy attacks

| Enemy | Watch for |
| --- | --- |
| Varkhen | Cataclysm erupts in a line. Move across it. Wolf Pursuit has three descending impacts. Blood Moon sends eight crescents outwards. He can grab and throw, delay an aftershock and enter a faster phase at half health. |
| Grim Knight | Thunder Cage punishes crossing its perimeter. Judgement tracks four successive positions. A lightning double delays a strike. Reversal reflects a shot. Heaven Piercer launches and follows. Hundred Fists is a rapid 15-hit barrage with a heavy finish. |
| Scourger | Dodge the outgoing and returning Primal Spear. Watch for a vault, impale, three-part cyclone, circling hunt, projectile-clearing gust and low-health frenzy. |
| King’s Demon | Leave fallen bodies before they erupt. Break sight to interrupt life drain. Watch for possession, bone armor, a sacrificial heal and a hand rising from the ground. |

**Primal Spear credit.** [Primal Spear](https://sketchfab.com/3d-models/primal-spear-44bd2bb12b2a48c281dc72ac4a89d21c) by [Netraraj](https://sketchfab.com/Netraraj). This private ZIP includes the supplied spear at `assets/models/primal_spear.glb`. A built-in spear is available when this optional model is absent. Both versions have the same 3.54 m reach and grip. The optional file stays outside version control.

## Flow

Run **Show-Flow.cmd** to watch seven in-engine demonstrations. Press **Esc** to exit. The camera follows the Stone Sword from guard through a sprint and linked cuts, then shows the aerial draw, spear vault, four crimson releases, shoulder roll, mage flight and pin escape. The first five shots play at 72–83% speed for review. The last two run at combat speed. Inputs in the preview are scripted. Use **Play.cmd** for regular play.

- The player carries the weapon low on the right during a run. In a two-handed stance, the right palm leads near the guard and the other hand sits farther down the hilt. Some turning cuts and thrusts release the support hand. A missed swing follows through farther. On contact, the shoulder yields and hard blocks can move the player back slightly.
- Grim Knight drives a knee upward while drawing the Demon Sword and reverses the lead leg for a spear vault. Varkhen recoils separately from each crimson release. The fourth push is the strongest. The Crimson Magus shifts leg and ankle angles during hovering, casting and dashing.
- An undead soldier varies the pace of pursuit, then shortens the approach into sword range. A rolling enemy folds at the shoulder, rotates over the tucked torso and recovers on the exit step.
- During Scourger’s pin, **W** raises the forearms and tucks the chin, **A** and **D** twist opposite shoulders away, and **S** arches back. Follow the letter displayed on the HUD. Five successful responses earn a kick and recovery. Fewer than five trigger the ordinary escape roll if the player survives.

## Relics

Double-click **Show-Relics.cmd** for the seven-part combat preview. The first shot slows the sword study to 81% speed. The other shots use normal combat timing. **Esc** closes the preview.

Equip the Stone Sword with **1**. Tap left mouse to continue an eight-cut chain. During the last 0.28 seconds of a light cut, you can queue the next cut or press **R** to end the chain. Each light cut costs 11 stamina. Save 27 for the finisher.

| Input | Result |
| --- | --- |
| Left click → R | Stone Lift drives the edge upward and adds 12 posture damage on an unguarded hit. |
| Two clicks → R | Stone Wheel can hit around the player as the blade turns. |
| Three clicks → R | Stone Fall takes a long step and deals 18% more damage than the standing heavy. |
| Perfect deflect → release guard → left click within 0.48 s | A quick counter thrust. An available deathblow takes priority. |
| R from neutral or after the eighth cut | Heavy cleave. |

Watch the color of the sword trail. A blue-white line traces the stone edge. **E** turns it amber and extends the cutting range. The leading boot steps into contact while the back heel follows the swing.

**Spatial spear.** Grim Knight now opens with the spatial summon if you are within 8.3 m. It appears four times in his 17-action rotation. Additional opportunities have a 32% chance at 2.7 to 9 m after a ten-second cooldown. After the first two thrusts, he keeps the Gold Spear for 5.9 seconds. He can rush from range, circle through paired sweeps, vault into a downward thrust and use his close spear combinations. Watch his feet for the charge and dodge across its line. The faster teleport strikes belong to the six-second Lightning God state after Spear Rain.

**Varkhen.** His original attacks remain in the rotation. A lateral roll can lead to a low spinning return or a jumping cleave. When he jumps away with a raised blade, expect four descending crescents spaced 0.33 seconds apart. Tap guard for each wave or move clear of the line.

All enemies can roll or jump back when threatened on the ground and space permits. A successful evasive step starts a 2.55-second cooldown. During Scourger’s pin, watch the staff rise and answer the displayed direction before each impact. The player twists aside while the staff keeps its length and slides through the grip.

The swords retain the supplied meshes and embedded textures under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Runtime adjustments set the grip, size and orientation and add glow to the Demon Sword.

- [Stone Sword](https://sketchfab.com/3d-models/stone-sword-e56ac47793ae466689fa3d612216d2ee) by [Organization](https://sketchfab.com/organizationx)
- [Demon Sword](https://sketchfab.com/3d-models/demon-sword-9b385527820545a39bacf4410297767c) by [kyrylyushkov](https://sketchfab.com/kyrylyushkov)

## Grim Knight’s spears

Double-click **Show-Spears.cmd** to watch the volleys, tenth spear and pickup at 65% speed. **Play.cmd** uses the original combat timing. The first nine projectiles and the separate spatial spear combo use Gold Spear. The tenth uses Egyptian Spear from its rune through its throw, pickup and Lightning God strikes.

Both models are distributed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The GLBs retain their original geometry and embedded metadata. The game adjusts their size, orientation and material glow at runtime.

- [Gold Spear](https://sketchfab.com/3d-models/gold-spear-f67cdd808e224e9b8d682394a5608832) by [GrimDoom](https://sketchfab.com/GrimDoom)
- [Egyptian Spear](https://sketchfab.com/3d-models/egyptian-spear-30c4408fb3094224a38e9c3f528f54ca) by [agrimor](https://sketchfab.com/agrimor)

## Combat Renaissance

Use **Show-Duels.cmd** for a five-part demonstration. The first two exchanges and the sword study run at 67% simulation speed. The rune volley and soldier pursuit run at combat speed. The sword and spear close-ups use a studio camera. The other encounters use gameplay lock-on.

Use **Tab** or the middle mouse button to lock on. The camera tracks a point between the fighters. It draws closer at sword range, shifts across the shoulder to separate their silhouettes, and pulls back for slams, flight, spear rain and teleport attacks. A sphere sweep checks clearance against terrain and scenery.

Grim Knight channels golden electricity through punches, kicks, summoned blades and runes. The six-second transformation adds brighter arcs, afterimages and flanking flashes. Successful parries vent the defender’s amber and the opponent’s elemental color. Each consecutive deflection within 0.61 seconds strengthens the release up to six increments. Blocks make a smaller discharge. These visual changes do not increase damage.

## Sword combat

Double-click **Show-Runes.cmd** to see the new spear pickup and a half-speed comparison of blocks and timed deflects. Use **Show-Thunder.cmd** for a staged preview of the three boss fights. Press Esc to exit. For live combat, launch **Play.cmd**.

Tap **right mouse** during the last 0.19 seconds before each melee hit. A perfect deflect preserves HP and posture, strains the attacker, and stops the action for 0.05 seconds. Each press catches one hit. Release and tap again for the next beat. Watch the hand and blade on impact. Overhead, low, rising and thrusting attacks have dedicated redirects. Sweeps alternate according to the attack beat. Unclassified hits use the approach angle or alternate if centered. Holding guard blocks subsequent frontal hits for 15% chip damage. The sword recoils under a light hit and glances sideways under a heavier one. The posture label shows GUARD before contact, then BLOCK or DEFLECT when the hit resolves. Guard also works against the crimson crescent, the golden spear throw and every lightning thrust, including flank attacks. Roll or blink clear of the other area spells.

Your amber gauge starts at 100. A blocked hit costs 1.4 times its damage in posture, with a minimum of 9. At zero, your guard breaks for 1.1 seconds. After one second without a hit, posture recovers at up to 16 per second, or 34 when guarding. Low health slows recovery. Taking 10 HP of unguarded damage in a rolling two-second window still causes the original one-second stagger.

Block or deflect more than half of a melee combination, or break the enemy’s posture, to expose their chest for two seconds. Face the red marker within 3.35 m and **left-click**. A deathblow kills a soldier, marksman or Crimson Magus. It removes 60% of maximum health from a boss. The marker disappears and posture resets if you miss the opening.

For other enemies, the chance of a reactive side lean starts at 40%, rises by one percentage point per 10% health lost and reaches 50% in the last tenth. Slips have a 0.88-second cooldown. Special projectile dodges and active parries resolve before the slip check. Scourger cannot slip another projectile during the cooldown after seven blinks.

## Encounters

**Show-Encounters.cmd** plays a short staged demo. It includes a scripted bite escape, a marksman blink, the Crimson Magus, the spear retrieval, the greatsword slam and Varkhen’s Eclipse combo. **Show-Eclipse.cmd** skips straight to the revised attacks and the single-letter escape demo. Press Esc to leave the demo.

**Bite escape.** A soldier can lunge up to 5.35 m while your poise is broken. If it catches you, press the single letter shown on screen. The next W, A, S or D appears after each answer. Green and red ticks show your previous results. Get eight of the ten random prompts right within six seconds. A wrong key from that set uses a prompt. Holding a key does not repeat it. Success staggers your attacker. Failure or timeout costs 5% of maximum HP. Only one soldier can grab you at a time, and other attacks cannot deal damage during the hold.

**Crimson Magus.** The third encounter features the Crimson Magus. Look for the red hood and gold crown. During a ten-second flight the mage can chain one to four short dashes when crowded or blocked. Dodge the fireball blast and the broad wind slice. The three-second hand ward tracks your position. The disc intercepts frontal lead, fire, lightning and blood arrows. Aim around the rim, attack from behind or close for a melee strike. The mage lands for five seconds between flights.

**Grim Knight’s spear rain.** Vertical runes open behind Grim Knight. The spears slide out horizontally before turning toward their targets. Dodge three volleys of three. A golden rune releases the Egyptian Spear beside his right arm. It hangs there for one second as he reaches out. He catches the shaft, raises it above his shoulder and throws it at you. His six-second Lightning God state starts at release. He teleports to the impact, takes the spear and attacks from multiple angles. Each flash warns of a thrust 0.21 seconds later. A lightning string contains five attacks. His gauntlets and spear can deflect 43% of incoming hits for 90% damage reduction.

**Grim Knight’s greatsword.** He reaches into a rift during his jump, pulls out the Demon Sword, raises it over his shoulders, then drives it into the ground. Roll through the landing shockwave. When you stay close, he follows with a sweep, reverse slash and lunging stab. He can dodge 30% of lead shots and 20% of lightning shots while free to evade.

**Varkhen.** Watch the crimson sword for a traveling crescent and seven sweeps in two seconds. The flurry resolves the posture break on the final sweep. Guard four or more hits to earn the opening. Each eligible incoming melee hit has a 55% chance to meet an alternating blade parry that reduces damage by 90%. He can still blink sideways in black-violet mist against threatening shots.

**The Scourger.** A green dash opens with a staff sweep. Expect a second sweep, thrust and crushing blow. A back-jump warns of a flying tackle. Roll, or blink as a gunner. If pinned, press the shown WASD key before each impact. The first directional answer counts. Each wrong or missed prompt costs 5 HP. Nine attacks take 3.7 seconds. Survive to escape. Five or more correct answers kick Scourger off balance and deal 51 posture damage.

**Undead.** The marksman escapes up to three times at close range, then relies on his bayonet. After nine seconds without an escape, his charges reset. Soldiers run into range and use three fast sword cuts. The second cut can break your poise if the first also landed.

## Watch the movement

Double-click **Show-Motion.cmd** for a looping studio view of all seven characters. Press **Esc** to close it. The reel opens with the magic barrage at its original clip speed, then slows the other Grim Knight clips to 80% and the remaining cast to 95%. The barrage shows the alternating glove effects. Use **Play.cmd** for the normal game.

Grim Knight steps into a jab, drives through a rear cross and turns into a lead hook. Watch his front foot and the hand returning to guard between hits. His magic barrage alternates hands for seven rapid punches and ends with a heavy cross. Deflect the sequence or roll out of reach. To fight him, go right past the first barricade.

The Assassin chains a forehand, backhand, descending cut, rising cut, advancing thrust, wheel cut, return cut and crown cut. Each costs 11 stamina. The heavy cleave and execution use separate animations. Tap again during the latter part of the current swing to queue the next one. Press R for a heavy cleave. Right-click during the first third of a cut to cancel into guard.

Varkhen now shifts backward, raises the sword, steps through the strike, then stays low while recovering. His slam hits at 0.95 seconds in a 1.85-second clip. Aura advances the animation faster, including its hit event.

## Cross the plains

Fight five encounters in order. Each victory starts a two-second countdown. The next opponent appears near you, with a preference for open ground in your camera’s view. Press **Tab** to lock on again.

1. Varkhen
2. Grim Knight
3. Crimson Magus
4. The Scourger
5. King’s Demon, one undead marksman and four cursed soldiers

The final group fights together. Surviving undead keep fighting after the necromancer dies. Defeat the entire group to win. The HUD tracks encounters and individual defeats. F5 restarts at Varkhen.

- Varkhen cycles through a delayed cleave, double sweep, Eclipse combo, slam and lunge. Watch the red shockwaves on his overhead slam.
- The Grim Knight mixes ranged spells, teleport punches, kick and fist combinations and a summoned spear. Watch for the golden spatial rift.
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
| R with sword | Heavy cleave or combo finisher |
| E | Toggle blade infusion and slice trunks or tower posts |
| Alt + WASD | Walk with a relaxed sword carry |
| Tap C | Timed projectile return with either weapon |
| Hold C for 0.5 s | Spend 30 Aura to reinforce movement, attack speed and recovery for 7 seconds |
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

The seven character GLBs contain 312 animations. Light and heavy cuts sample the moving blade against enemy capsules during the middle of each cut. Props, executions and enemy attack strings retain authored range and timing. Guard effects use the nearest point along the player blade to a weapon segment or attack anchor, so there can be a visual gap at maximum reach. The other bundled models and textures are unchanged. See [MOTION.md](assets/MOTION.md) for the revised clip list and [RIG_MANIFEST.md](assets/RIG_MANIFEST.md) for the original rig specification. The controller faces −Z and rotates the +Z visual root by 180 degrees. Godot loads the embedded skins, textures and animations at runtime. The marksman's muzzle and bayonet local offsets are calibrated to the actual rifle mesh. DemonSkin adjusts the necromancer's clothing and arm weights in memory. The spatial Gold Spear attaches to SpearSocket_R. The Gold and Egyptian spears use a tip pivot and a length of 3.28 m. Impacts without supplied timestamps use clip-specific gameplay timing. The base spells use balance.cfg. The new techniques use Scripts/Combat/ArtBook.cs and Scripts/Entities/Exile.cs.

The downloadable edition includes all seven character GLBs under `assets/models`. In a Git checkout, keep both Scourger archive parts together. The first build joins and extracts them automatically. Use the files in this release together. Substituting the earlier characters removes the added animation tracks. The optional Python tools rebuild the edited character files from the original seven GLBs and the motion capture files listed in the animation inventory. They are unnecessary for play.

## Verification

The return checks use the actual projectile loop with a fixed boss decision for repeatability. They include timing boundaries, mana, immortality, a whole exchange in each weapon mode and the moving guard.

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
godot --headless --fixed-fps 60 -- --wave-test
godot --headless --fixed-fps 60 -- --smoke-test --return-test
godot --headless --fixed-fps 60 -- --smoke-test --arena-checks
godot --headless --fixed-fps 60 -- --arena --arena-test
godot --path .
```

The automated suite samples each clip at 60 simulation steps per second, checks bone movement and finite transforms, exercises player input, forces selected encounters and separately tests AI move selection in the physics world. The visual check mode uses staged camera positions and advances multiple gameplay ticks per frame. Use `godot --path . -- --effect-check` with a frame capture tool to inspect those poses. Simulation rate does not measure hardware frame rate.
