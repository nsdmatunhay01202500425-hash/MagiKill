# Arena • 312 clips

The seven files contain 312 animation clips, including all 54 original clip names. The Crimson Magus uses the assassin rig with a separate material, a crown attached to the head and the existing poise animation as its stagger reaction. Its spell and air movement clips are in the assassin GLB.

## Arena animation notes

ShoulderDrive and LowSweep use new hip, leg, chest and arm curves. In combat, ReverseFang and Desperate rotate the blade about WeaponSocket_R as the forearm turns. The gameplay controller adds sliding support-hand targets, foot anchors, guard tracking and directional recoil. Use F9 in the arena to see these layers. F8 shows the underlying library.

## Reversal animation notes

The walking and running poses use the existing capture-based gait with edited shoulder, elbow, wrist and torso tracks. The guard opens over 0.18 seconds, then cycles through 2.4 seconds of blade movement and weight transfer. Directional blocks and deflects add separate recoil and recovery curves. The guard reaction clips share a lower-body stepping layer during movement.

The throw clips use planted-foot targets, staggered ankle pivots and a delayed shoulder turn. The ball follows the animated left palm. Varkhen releases at 0.60 seconds and recovers by 0.82. Grim Knight releases at 0.43 seconds and recovers by 0.57, with faster playback during Lightning God. Player release times are 0.57, 0.52, 0.46 and 0.405 seconds by proficiency. The input window is independent of clip speed. See tools/return_motion.py for the curve authoring and Scripts/Combat/ReturnFire.cs for contact and launch events.

## Exile animation notes

The player and Crimson Magus share a 52-joint skeleton. Each hand has three joints for each of five digits. The glove curves close around the hilt. The supporting arm has a separate reach target. The pistol pose varies the trigger finger. The original roster has no new face rig.

The 41 additional clips are authored edits of existing motion. Runtime layers add target tracking, hit response, weapon orientation, foot placement and a damped cloak or tail response. At a directional transition, the locomotion system compares both foot positions against 20 samples of the next gait, favouring nearby phases. The in-game viewer shows the underlying clips and selected attachments. It omits gameplay paths, terrain adjustment, AI timing, hit logic and full effects. Combat skills reuse some clips with different timing and effects.

## Flow animation notes

The Stone Sword has a fixed 113° wrist offset, relative to WeaponSocket_R. The animation builder projects the grip centre into the reachable space for both arms. During crossfades, the runtime moves the supporting palm back to its seat, 9.9 cm toward the pommel. The weapon mesh and its strike markers share the same transform.

The aerial attacks use local thigh, knee and ankle rotations with an individual takeoff, tuck and extension interval. The cape follows the torso with a delay. SkyReaver adds a separate 0.154 s backwards impulse to each release, with nominal travel of 0.26, 0.30, 0.34 and 0.444 m before collisions. Cast times are unchanged.

PinnedGuard supplies breathing and leg motion. Directional reactions are layered onto the spine, shoulders, neck and limbs without translating the entire body sideways. KickFree uses the existing 0.62 s escape window. Weapon hand placement and the mount use articulated hand bones. The player rig includes separate fingers. Scourger uses the original claw rig.

## Relics timing

| Clip | Playback and event |
| --- | --- |
| StoneLift, StoneWheel, StoneFall | 0.56, 0.67 and 0.79 seconds before body reinforcement. Sample the blade across successive poses. |
| SpearRush, SpearOrbit, SpearVault | 1.38× speed. Rush at 0.61, orbit at 0.39 and 0.91, vault at 0.74 in clip time. |
| SpearTrinity, SpearFlurry | 1.43× during spatial mode. |
| VaultBreaker, WolfReturn | 1× speed. Land a leaping cut at 0.94 or follow the roll with a sweep at 0.45. |
| SkyReaver | Release at 0.48, 0.81, 1.14 and 1.47 seconds. Each wave aims at the current player position. |
| EvadeRoll, Backspring | All seven rigs. The controller drives collision movement and full turn around the tucked torso. Roll evasion lasts from 0.07 to 0.45. |
| PinnedGuard, MountStrike | Use a looping defensive pose and synchronize the attack with the 3.7-second input sequence. |

## In combat

The opening sequence shows the eight-hit magic barrage. Grim Knight advances on the lead foot during the jab, turns his rear heel through the cross and rotates back across his lead leg into a hook. His right hand stays high through the hook. The controller tests reach and facing on each contact.

| Grim Knight action | Clip time in seconds | Contact |
| --- | --- | --- |
| MagicBarrage | 0.22, 0.33, 0.44, 0.55, 0.66, 0.77, 0.88, 1.10 | Alternating punches and finishing cross |
| SpinKickCombo | 0.26, 0.59 | Low kick and turning high kick |
| MartialCombo | 0.24, 0.51, 0.84 | Left jab, right cross, left hook |
| LiverStrike | 0.42 | Left glove |
| SpinningBackfist | 0.64 | Right glove |
| SupermanPunch | 0.63 | Right glove |
| FlyingKnee | 0.50 | Right knee |
| Roundhouse | 0.56 | Right boot |
| TeleportPunch | 0.54 | Right glove after the warp at 0.22 |
| EnhancedMagicPunch | 0.58 | Right glove and cone |

In combat, Grim Knight’s normal strikes and spear thrust combo play at 1.4396×, teleport and charged punches at 1.3452×, and the barrage at 1.18×. Most other standard attacks play at 1.2×. Divide clip time by playback speed for the elapsed gameplay time before hit-stop.

The controller moves the collision body along the attack path. The GLB supplies local poses. In a standalone model viewer, lunges and jumps will play in place.

## Encounter timing

| Action | Timing in seconds |
| --- | --- |
| SwiftArts | Sword contacts at 0.23, 0.54 and 0.87 |
| BiteLaunch | Check distance and line of sight at 0.395 before starting BiteHold and BraceBite |
| RainingSpears | Vertical gates open behind Grim Knight. Horizontal Gold Spear trios launch at 0.73, 1.37 and 2.01. The Egyptian Spear rests on his right from 2.48 to 3.48. His hand grips the shaft at 3.48, lifts it and throws at 3.99 |
| ForgeGreatsword | Draw from 0.395 to 0.91. The shockwave requires ground contact after 1.39. The weapon lasts five seconds from the draw |
| SwordTrinity and SpearTrinity | Sweep at 0.46, reverse slash at 0.95 and thrust at 1.48 |
| SpearPickup | Take the planted spear at clip time 0.28 at 2.8× speed. The six-second state starts on the throw |
| SpearFlurry | Stabs at 0.22, 0.405, 0.59, 0.775, 0.96, 1.145 and 1.43 |
| Attack5_Eclipse | Sweeps at 0.55 and 1.07, then a spinning finisher at 1.86 |
| UmbralBlink | Dodge on activation, recover over 0.29 |
| AstralCleave | Impact at 0.57 |
| CrimsonWard | Shield from 0.31 for three seconds |
| CrimsonFire and WindSlice | Release at 0.49 and 0.39 respectively |
| AirDash | Travel up to 4.2 m in 0.19 seconds |
| ScarletSeven | 0.23, 0.50, 0.77, 1.04, 1.31, 1.58, 1.85 at 1× |
| CrimsonWave | Release at 0.83 and travel at 23 m/s |
| GoldThrust | Flash on teleport, contact at 0.21 |
| DashStaff | Dash at 0.10, sweep at 0.41 |
| StaffCombo | Sweep at 0.215, stab at 0.512 and hit at 0.825 |
| SkyTackle | Backstep until 0.38, commit to the flight direction at 0.43 |
| MountStrike | Nine beats at 3.7/9 seconds per beat |

## Defensive animation

Right mouse raises the blade. A contact in the first 0.19 s consumes the timed deflect. The available redirects are DeflectLeft, DeflectRight, DeflectHigh, DeflectLow, DeflectPoint and DeflectRip. Holding guard uses BlockHigh, BlockLeft, BlockRight or BlockPoint for those attack lines. Other contacts use BlockRecoil or, from 16 incoming damage, BlockGlance. The response clips finish in the guard pose. A fresh tap can catch the next hit during recovery. Actual contact controls timing, independent of animation playback. The blade follows the WeaponSocket_R orientation through each reaction.

## Footwork

The five walking characters use a continuous step cycle across eight directions. A foot planted in the support phase keeps a world position. The other foot lifts and swings toward the next landing. The leg solver uses the local ground height. The Assassin takes a longer running stride. Varkhen has a wider base. Grim Knight advances in a staggered guard and circles during recovery. The marksman backs away and keeps the rifle ready. The soldier lifts one foot higher than the other. King’s Demon has no leg joints and uses a banking glide with skirt movement. The Scourger has a separate creature walk and bounding gait with keyed tail and wing motion.

The studio reel shows particle effects on the barrage. Use Show-Motion.cmd on Windows or run Godot with --path . -- --motion-reel. For combat use Play.cmd.

## Capture credits

The walk, run and boxing reference data come from the [Carnegie Mellon University Graphics Lab Motion Capture Database](https://mocap.cs.cmu.edu/). The database was created with funding from NSF EIA-0196217. The rig files contain retargeted and edited animation. Capture trials 02_01 and 02_03 contribute gait timing and body motion. Trial 13_17 contributes upper-body rotation and wrist trajectories to the first two punches. The hook and special attacks use authored keys and joint targets.

## Animation inventory

### cursed_soldier_rigged.glb

31 clips on 80 bones.

| Clip | Seconds | Edition |
| --- | ---: | --- |
| Slash | 1.667 | Updated |
| Idle | 2.200 | Updated |
| Walk | 1.000 | Updated |
| Attack1_SlashCombo | 1.250 | Updated |
| Attack2_LungingCleave | 1.150 | Updated |
| Parry | 0.550 | Updated |
| Stagger | 1.050 | Updated |
| StrafeLeft | 0.770 | New |
| StrafeRight | 0.770 | New |
| Retreat | 0.780 | New |
| Brake | 0.258 | New |
| HitFront | 0.329 | New |
| HitBack | 0.365 | New |
| HitLeft | 0.338 | New |
| HitRight | 0.338 | New |
| Death | 1.130 | New |
| Run | 0.580 | New |
| SwiftArts | 1.090 | New |
| BiteLaunch | 0.630 | New |
| BiteHold | 0.840 | New |
| Rise | 1.100 | New |
| LeanLeft | 0.340 | New |
| LeanRight | 0.340 | New |
| ForwardLeft | 0.676 | New |
| ForwardRight | 0.676 | New |
| BackLeft | 0.676 | New |
| BackRight | 0.676 | New |
| TurnLeft | 0.392 | New |
| TurnRight | 0.392 | New |
| EvadeRoll | 0.650 | New |
| Backspring | 0.590 | New |

### grim_knight_mage_rigged.glb

56 clips on 22 bones.

| Clip | Seconds | Edition |
| --- | ---: | --- |
| Idle | 2.000 | Updated |
| Run | 0.760 | Updated |
| MartialCombo | 1.240 | Updated |
| TeleportPunch | 1.050 | Updated |
| EnhancedMagicPunch | 1.150 | Updated |
| SummonSpearFromSpace | 1.250 | Updated |
| SpearThrustCombo | 1.100 | Updated |
| HandSignCast | 0.950 | Updated |
| SpinKickCombo | 0.950 | Updated |
| Stagger | 1.000 | Updated |
| StrafeLeft | 0.770 | New |
| StrafeRight | 0.770 | New |
| Retreat | 0.780 | New |
| Brake | 0.264 | New |
| HitFront | 0.337 | New |
| HitBack | 0.373 | New |
| HitLeft | 0.346 | New |
| HitRight | 0.346 | New |
| Death | 1.156 | New |
| RainingSpears | 4.460 | New |
| ForgeGreatsword | 1.960 | New |
| AstralCleave | 0.910 | New |
| SlipStep | 0.320 | New |
| SwordTrinity | 1.880 | New |
| SpearTrinity | 1.880 | New |
| SpearPickup | 0.700 | New |
| SpearFlurry | 1.780 | New |
| LeanLeft | 0.340 | New |
| LeanRight | 0.340 | New |
| CatchLeft | 0.330 | New |
| CatchRight | 0.330 | New |
| GoldThrust | 0.386 | New |
| MagicBarrage | 1.390 | New |
| GuardStep | 0.680 | New |
| LiverStrike | 0.880 | New |
| SpinningBackfist | 1.120 | New |
| SupermanPunch | 1.140 | New |
| FlyingKnee | 0.990 | New |
| Roundhouse | 1.040 | New |
| ForwardLeft | 0.692 | New |
| ForwardRight | 0.692 | New |
| BackLeft | 0.692 | New |
| BackRight | 0.692 | New |
| TurnLeft | 0.400 | New |
| TurnRight | 0.400 | New |
| SpearRush | 1.040 | New |
| SpearOrbit | 1.280 | New |
| SpearVault | 1.100 | New |
| EvadeRoll | 0.650 | New |
| Backspring | 0.590 | New |
| ThunderCage | 1.540 | Exile |
| Judgement | 1.780 | Exile |
| LightningClone | 1.330 | Exile |
| Reversal | 0.570 | Reversal |
| HeavenPiercer | 1.540 | Exile |
| HundredFists | 2.220 | Exile |

### kings_demon_necromancer_rigged.glb

33 clips on 17 bones.

| Clip | Seconds | Edition |
| --- | ---: | --- |
| Idle | 2.400 | Updated |
| Run | 0.900 | Updated |
| SummonUndead | 1.400 | Updated |
| CastRedOrb | 0.950 | Updated |
| CastBloodArrows | 1.350 | Updated |
| BlinkEscape | 0.750 | Updated |
| Stagger | 1.000 | Updated |
| StrafeLeft | 0.770 | New |
| StrafeRight | 0.770 | New |
| Retreat | 0.780 | New |
| Brake | 0.383 | New |
| HitFront | 0.488 | New |
| HitBack | 0.541 | New |
| HitLeft | 0.502 | New |
| HitRight | 0.502 | New |
| Death | 1.676 | New |
| LeanLeft | 0.340 | New |
| LeanRight | 0.340 | New |
| ForwardLeft | 1.003 | New |
| ForwardRight | 1.003 | New |
| BackLeft | 1.003 | New |
| BackRight | 1.003 | New |
| TurnLeft | 0.581 | New |
| TurnRight | 0.581 | New |
| HoverTurn | 0.850 | New |
| EvadeRoll | 0.650 | New |
| Backspring | 0.590 | New |
| CorpseBurst | 1.310 | Exile |
| Tether | 1.800 | Exile |
| Possess | 1.110 | Exile |
| BoneArmor | 1.100 | Exile |
| Sacrifice | 1.450 | Exile |
| Grasp | 1.650 | Exile |

### player_assassin_rigged.glb

82 clips on 52 bones.

| Clip | Seconds | Edition |
| --- | ---: | --- |
| Idle | 2.000 | Updated |
| Run | 0.720 | Reversal |
| DodgeRoll | 0.650 | Updated |
| AimRevolver | 0.400 | Updated |
| ShootRecoil | 0.350 | Updated |
| SwordSlash | 0.650 | Updated |
| Parry | 2.580 | Reversal |
| StrafeLeft | 0.770 | Reversal |
| StrafeRight | 0.770 | Reversal |
| Retreat | 0.780 | Reversal |
| Brake | 0.290 | New |
| HitFront | 0.370 | New |
| HitBack | 0.410 | New |
| HitLeft | 0.380 | New |
| HitRight | 0.380 | New |
| Death | 1.270 | New |
| DeflectLeft | 0.240 | Reversal |
| DeflectRight | 0.240 | Reversal |
| BlockRecoil | 0.245 | Reversal |
| BlockGlance | 0.260 | Reversal |
| Backhand | 0.603 | New |
| ComboFinish | 0.666 | New |
| HeavyCleave | 0.980 | New |
| Riposte | 0.650 | New |
| Reload | 1.480 | New |
| BlinkStep | 0.240 | New |
| BraceBite | 0.840 | New |
| PoiseBreak | 1.000 | New |
| CrimsonHover | 1.360 | New |
| CrimsonFire | 0.850 | New |
| WindSlice | 0.760 | New |
| CrimsonWard | 0.700 | New |
| AirDash | 0.190 | New |
| LeanLeft | 0.340 | New |
| LeanRight | 0.340 | New |
| ForwardLeft | 0.760 | Reversal |
| ForwardRight | 0.760 | Reversal |
| BackLeft | 0.760 | Reversal |
| BackRight | 0.760 | Reversal |
| TurnLeft | 0.440 | New |
| TurnRight | 0.440 | New |
| RisingCut | 0.390 | New |
| StepThrust | 0.360 | New |
| WheelCut | 0.450 | New |
| ReturnCut | 0.340 | New |
| CrownCut | 0.480 | New |
| DeflectHigh | 0.250 | Reversal |
| DeflectLow | 0.240 | Reversal |
| DeflectPoint | 0.220 | Reversal |
| DeflectRip | 0.240 | Reversal |
| BlockHigh | 0.280 | Reversal |
| BlockLeft | 0.240 | Reversal |
| BlockRight | 0.240 | Reversal |
| BlockPoint | 0.230 | Reversal |
| StoneLift | 0.560 | New |
| StoneWheel | 0.670 | New |
| StoneFall | 0.790 | New |
| PinnedGuard | 0.820 | New |
| KickFree | 0.620 | New |
| EvadeRoll | 0.650 | New |
| Backspring | 0.590 | New |
| ShoulderDrive | 0.550 | Arena |
| LowSweep | 0.720 | Arena |
| Pommel | 0.460 | Exile |
| Boot | 0.620 | Exile |
| ReverseFang | 0.590 | Exile |
| LowRat | 0.750 | Exile |
| BrokenTempo | 0.840 | Exile |
| CatchSteel | 0.580 | Exile |
| Desperate | 0.630 | Exile |
| Scavenge | 0.820 | Exile |
| PalmRush | 0.880 | Exile |
| DrawSteel | 0.520 | Exile |
| StreetGuard | 1.680 | Exile |
| CrossDraw | 0.410 | Exile |
| Pounce | 0.940 | Exile |
| SpearForm | 0.810 | Exile |
| ScrambleThrow | 0.830 | Reversal |
| ReturnThrow | 0.730 | Reversal |
| WhipThrow | 0.630 | Reversal |
| PalmThrow | 0.535 | Reversal |
| Walk | 0.940 | Reversal |

### scourger_beast_rigged.glb

40 clips on 160 bones.

| Clip | Seconds | Edition |
| --- | ---: | --- |
| Idle | 3.333 | Updated |
| Walk | 2.750 | Updated |
| Plunge Attack | 3.542 | Updated |
| Rear Attack | 2.292 | Updated |
| Attack3_WhirlwindCleave | 0.950 | Updated |
| GreenAuraSurge | 1.050 | Updated |
| RapidBlinkDodge | 0.380 | Updated |
| Parry | 0.520 | Updated |
| Stagger | 1.050 | Updated |
| StrafeLeft | 0.770 | New |
| StrafeRight | 0.770 | New |
| Retreat | 0.780 | New |
| Brake | 0.325 | New |
| HitFront | 0.414 | New |
| HitBack | 0.459 | New |
| HitLeft | 0.426 | New |
| HitRight | 0.426 | New |
| Death | 1.422 | New |
| LeanLeft | 0.340 | New |
| LeanRight | 0.340 | New |
| Bound | 0.630 | New |
| DashStaff | 0.760 | New |
| StaffCombo | 1.050 | New |
| SkyTackle | 1.110 | New |
| MountStrike | 0.411 | New |
| ForwardLeft | 0.851 | New |
| ForwardRight | 0.851 | New |
| BackLeft | 0.851 | New |
| BackRight | 0.851 | New |
| TurnLeft | 0.493 | New |
| TurnRight | 0.493 | New |
| EvadeRoll | 0.650 | New |
| Backspring | 0.590 | New |
| PredatorVault | 1.230 | Exile |
| Impale | 1.210 | Exile |
| Cyclone | 1.680 | Exile |
| Recall | 1.600 | Exile |
| WildHunt | 1.860 | Exile |
| Frenzy | 1.170 | Exile |
| WingGust | 1.040 | Exile |

### undead_marksman_rigged.glb

27 clips on 89 bones.

| Clip | Seconds | Edition |
| --- | ---: | --- |
| Idle | 2.200 | Updated |
| Walk | 1.000 | Updated |
| AimFire | 0.600 | Updated |
| ShootRecoil | 0.450 | Updated |
| BayonetStab | 0.980 | Updated |
| Stagger | 1.000 | Updated |
| StrafeLeft | 0.770 | New |
| StrafeRight | 0.770 | New |
| Retreat | 0.780 | New |
| Brake | 0.273 | New |
| HitFront | 0.348 | New |
| HitBack | 0.385 | New |
| HitLeft | 0.357 | New |
| HitRight | 0.357 | New |
| Death | 1.194 | New |
| EscapeStep | 0.340 | New |
| Rise | 1.100 | New |
| LeanLeft | 0.340 | New |
| LeanRight | 0.340 | New |
| ForwardLeft | 0.714 | New |
| ForwardRight | 0.714 | New |
| BackLeft | 0.714 | New |
| BackRight | 0.714 | New |
| TurnLeft | 0.414 | New |
| TurnRight | 0.414 | New |
| EvadeRoll | 0.650 | New |
| Backspring | 0.590 | New |

### varkhen_aura_knight_rigged.glb

43 clips on 22 bones.

| Clip | Seconds | Edition |
| --- | ---: | --- |
| Idle | 2.400 | Updated |
| Walk | 1.000 | Updated |
| Attack1_HeavySlash | 1.150 | Updated |
| Attack2_DoubleSweep | 1.450 | Updated |
| Attack3_OverheadSlam | 1.850 | Updated |
| Attack4_ThrustLunge | 1.200 | Updated |
| AuraCharge | 1.000 | Updated |
| Stagger | 1.200 | Updated |
| StrafeLeft | 0.770 | New |
| StrafeRight | 0.770 | New |
| Retreat | 0.780 | New |
| Brake | 0.357 | New |
| HitFront | 0.455 | New |
| HitBack | 0.504 | New |
| HitLeft | 0.467 | New |
| HitRight | 0.467 | New |
| Death | 1.562 | New |
| Attack5_Eclipse | 2.310 | New |
| UmbralBlink | 0.290 | New |
| LeanLeft | 0.340 | New |
| LeanRight | 0.340 | New |
| ScarletSeven | 2.000 | New |
| CrimsonWave | 1.380 | New |
| CrossLeft | 0.330 | New |
| CrossRight | 0.330 | New |
| ForwardLeft | 0.935 | New |
| ForwardRight | 0.935 | New |
| BackLeft | 0.935 | New |
| BackRight | 0.935 | New |
| TurnLeft | 0.541 | New |
| TurnRight | 0.541 | New |
| VaultBreaker | 1.370 | New |
| SkyReaver | 2.000 | New |
| WolfReturn | 0.710 | New |
| EvadeRoll | 0.650 | New |
| Backspring | 0.590 | New |
| Cataclysm | 1.870 | Exile |
| WolfPursuit | 2.280 | Exile |
| BloodMoon | 1.240 | Exile |
| OathWrath | 1.030 | Exile |
| ExecutionGrip | 1.300 | Exile |
| Aftershock | 1.420 | Exile |
| Reversal | 0.820 | Reversal |

## Optional rebuild

Use Python 3.10 or newer, NumPy, SciPy and the seven unrevised GLBs. Put the original capture files 02.asf, 02_01.amc, 02_03.amc, 13.asf and 13_17.amc together in a capture folder. They are available from the CMU database under subjects 02 and 13. Use different input and output folders.

```bash
python tools/bake_motion.py original/models edited/models capture
```

The game and the reel use the finished clips directly. Neither needs Python or the capture files.
