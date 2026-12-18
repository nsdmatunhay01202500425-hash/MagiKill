# MagiKill Full Roster — Rigged Characters, Weapons, Props & VFX Bundle

All `.glb` files are **self-contained glTF 2.0 binary models** with embedded PBR textures, validated weights, grounded feet at **`Y = 0`**, **`1 unit = 1 meter`**, and **`+Y` Up / `+Z` Forward** (rotate root `180°` around `Y` if your controller moves along `-Z`).

---

## 1. Playable Character & Boss/Enemy Roster (`models/`)

### 1. Player — Male Assassin (`models/player_assassin_rigged.glb`, `1.78 m`, 22 bones)
- **Sockets:** `WeaponSocket_R` (attach `arcane_revolver.glb` or `medieval_longsword.glb`), `WeaponSocket_L`, `AuraAnchor`
- **7 Animations:** `Idle`, `Run`, `DodgeRoll`, `AimRevolver`, `ShootRecoil`, `SwordSlash`, `Parry`

### 2. Aura Knight Boss — Varkhen (`models/varkhen_aura_knight_rigged.glb`, `2.15 m`, 22 bones)
- **Sockets:** `AuraAnchor`, `BladeBase`, `BladeTip` *(Obsidian greatsword is baked & rigidly weighted to `Hand_R`)*
- **8 Animations (4 attack patterns):** `Idle`, `Walk`, `Attack1_HeavySlash`, `Attack2_DoubleSweep`, `Attack3_OverheadSlam`, `Attack4_ThrustLunge`, `AuraCharge`, `Stagger`

### 3. Martial-Arts Mage Boss — Grim Knight (`models/grim_knight_mage_rigged.glb`, `2.00 m`, 22 bones)
- **Sockets:** `FistAnchor_L`, `FistAnchor_R`, `SpearSocket_R`, `SpatialRiftAnchor`, `HandSignAnchor`
- **10 Animations:** `Idle`, `Run`, `MartialCombo`, `TeleportPunch` (`0.22s` vanish → `0.54s` impact), `EnhancedMagicPunch` (`0.46s` charge → `0.58s` blast), `SummonSpearFromSpace` (`0.44s` reach rift → `0.85s` guard), `SpearThrustCombo`, `HandSignCast`, `SpinKickCombo`, `Stagger`

### 4. Necromancer Boss — King's Demon (`models/kings_demon_necromancer_rigged.glb`, `2.40 m`, 17 bones)
- **Sockets:** `CastAnchor_L`, `CastAnchor_R`, `BloodOrbAnchor`, `SummonAnchor`
- **7 Smooth 30-FPS Animations:**
  - `Idle` (`2.40s` loop)
  - `Run` (`0.90s` loop — retreating/kiting hover glide)
  - `SummonUndead` (`1.40s` — arms raised skyward → summon trigger at `0.65s`)
  - `CastRedOrb` (`0.95s` — dark-red magic orb launch at `0.48s`)
  - `CastBloodArrows` (`1.35s` — summon floating blood pools `0.0–0.66s` that sharpen into blood arrows → fire at `0.82s`)
  - `BlinkEscape` (`0.75s` — crimson escape blink vanish at `0.24s`)
  - `Stagger` (`1.00s`)

### 5. Summoned Minion — Undead Marksman (`models/undead_marksman_rigged.glb`, `1.85 m`, 89 bones)
- **Sockets:** `WeaponSocket_R`, `MuzzleAnchor`, `BayonetTip`
- **6 Smooth 30-FPS Animations:**
  - `Idle` (`2.20s` loop)
  - `Walk` (`1.00s` loop)
  - `AimFire` (`0.60s` — shouldered aim for bullets / occasional magic shot)
  - `ShootRecoil` (`0.45s` — kickback)
  - `BayonetStab` (`0.98s` — close-range melee bayonet thrust at `0.44s`)
  - `Stagger` (`1.00s`)

### 6. Summoned Minion — Cursed Undead Soldier (`models/cursed_soldier_rigged.glb`, `1.85 m`, 80 bones)
- **Sockets:** `WeaponSocket_R`, `ParryAnchor`
- **7 Animations (original `Slash` + 2 fighting patterns + `Parry`):**
  - `Slash` *(original pro animation)*
  - `Idle` (`2.20s` loop)
  - `Walk` (`1.00s` loop)
  - `Attack1_SlashCombo` (`1.25s` — 2-hit diagonal slash `0.46s` → reverse cut `0.94s`)
  - `Attack2_LungingCleave` (`1.15s` — overhead lunging cleave `0.58s`)
  - `Parry` (`0.55s` — active cross-body blade parry deflecting player strikes `0.10s–0.34s`)
  - `Stagger` (`1.05s`)

### 7. Green-Aura Beast — The Scourger (`models/scourger_beast_rigged.glb`, `2.40 m`, 160 bones)
- **Sockets:** `GreenAuraAnchor`, `ClawAnchor_L`, `ClawAnchor_R`, `TailTipAnchor`
- **9 Animations (4 original pro animations + 3rd pattern + Green Aura + 7-Blink Dodge + Parry):**
  - `Idle`, `Walk` *(original pro animations)*
  - `Plunge Attack` *(Pattern 1 — original pro beast plunge)*
  - `Rear Attack` *(Pattern 2 — original pro beast tail/rear strike)*
  - `Attack3_WhirlwindCleave` (`0.95s` — Pattern 3: 360° high-speed spinning claw + wing + scythe-tail cleave)
  - `GreenAuraSurge` (`1.05s` — wings flared & jaw roaring as hyper-speed Green Aura activates!)
  - `RapidBlinkDodge` (`0.38s` — rapid blink coil for chaining up to **7 consecutive blinks** to dodge projectiles!)
  - `Parry` (`0.52s` — clawed forearm + wing deflection guard against player attacks)
  - `Stagger` (`1.05s`)

---

## 2. Player Weapons & Destructible Environment Props (`models/`)
- `models/arcane_revolver.glb` (`Cylinder`, `Hammer`, `MuzzlePoint`)
- `models/medieval_longsword.glb` (`BladeAuraMesh`, `BladeBase`, `BladeTip`)
- `models/dark_oak_tree.glb`, `models/stone_ruin_wall.glb` (`StoneBlock_00..20`), `models/watchtower.glb` (`StoneBase_00..17`, `Pillar_FL/FR/BL/BR`)

## 3. Transparent VFX Textures (`textures/`)
- `textures/magic_circle_lightning.png` (`1024×1024 RGBA`)
- `textures/magic_circle_fire.png` (`1024×1024 RGBA`)
- `textures/aura_ember_particle.png` (`256×256 RGBA`)
- `textures/aura_wisp_ribbon.png` (`512×512 RGBA`)
