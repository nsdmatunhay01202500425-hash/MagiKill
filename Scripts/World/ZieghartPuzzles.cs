// MagiKill: Ancient Ruins & Interactive Puzzles of Zieghart
//   1. Sunken Sun-Dial Ruins (-85, 85)    -> Astral Brazier Sequence (shortest -> tallest, I or shoot)
//   2. Weeping Archway Ruins (95, 80)     -> Arcane Crystal Vault (shoot 3 elevated crystals to open stone gate)
//   3. Hall of Fallen Pillars (0, 128)    -> Pressure Seal Floor Plates (step 4 illuminated plates in order)
public partial class PuzzleTarget : StaticBody3D, IDestructible
{
    public Action? OnStruck;
    public float StructuralHP => 999f;
    public MaterialType MaterialType => MaterialType.Stone;
    public float Flammability => 0f;
    public void Damage(Hit hit) => OnStruck?.Invoke();
}

public sealed class ZieghartPuzzles(GameRoot g, ZieghartBuilder b)
{
    public int SolvedCount => (brazierSolved ? 1 : 0) + (vaultSolved ? 1 : 0) + (plateSolved ? 1 : 0);
    public const int TotalPuzzles = 3;

    // Puzzle 1: Astral Brazier Sequence (Sun-Dial Ruins at -85, 85)
    private readonly Vector3[] brazierPos = new Vector3[4];
    private readonly StandardMaterial3D[] brazierMat = new StandardMaterial3D[4];
    private readonly OmniLight3D[] brazierLight = new OmniLight3D[4];
    private int brazierStep;
    private bool brazierSolved, keyIWasDown;
    private Vector3 sundialCenter;
    private StandardMaterial3D? sundialCore;

    // Puzzle 2: Arcane Crystal Vault (Weeping Archway Ruins at 95, 80)
    private readonly StandardMaterial3D[] crystalMat = new StandardMaterial3D[3];
    private readonly OmniLight3D[] crystalLight = new OmniLight3D[3];
    private readonly bool[] crystalLit = new bool[3];
    private float crystalTimer;
    private bool vaultSolved;
    private StaticBody3D? vaultGate;
    private float vaultGateBaseY;
    private Vector3 vaultCenter;

    // Puzzle 3: Pressure Seal Floor Plates (Hall of Fallen Pillars at 0, 128)
    private readonly Vector3[] platePos = new Vector3[4];
    private readonly StandardMaterial3D[] plateMat = new StandardMaterial3D[4];
    private int plateStep;
    private bool plateSolved;
    private float plateCooldown;
    private Vector3 hallCenter;
    private StandardMaterial3D? obeliskGlow;

    public void Build(Node3D parent)
    {
        BuildSunDialRuins(parent, PlainsGenerator.Land(-85, 85));
        BuildWeepingArchwayRuins(parent, PlainsGenerator.Land(95, 80));
        BuildFallenPillarsRuins(parent, PlainsGenerator.Land(0, 128));
        BuildRoadsideRuins(parent);
    }

    // =========================================================================
    // RUIN 1 & PUZZLE 1: SUNKEN SUN-DIAL RUINS (-85, 85)
    // =========================================================================
    private void BuildSunDialRuins(Node3D parent, Vector3 center)
    {
        sundialCenter = center;
        var root = Pivot(parent, center);
        var ancient = Mat("4d4a44", .06f, .92f);

        // Circular stepped stone courtyard
        ZieghartBuilder.Walkable(root, b.Cobble, Y(.08f), V(24f, .45f, 24f));
        // Outer ring of 6 weathered ruined temple columns + partial arch lintels
        for (int i = 0; i < 6; i++)
        {
            float a = i * Tau / 6f + .25f;
            float h = 5.2f + (i % 3) * 1.4f;
            var cp = V(Cos(a) * 11.2f, h * .5f, Sin(a) * 11.2f);
            ZieghartBuilder.SolidCylinder(root, ancient, cp, .75f, h);
            Box(root, b.Moss, cp + V(0, -h * .25f, .76f), V(.9f, 1.8f, .1f));
            if (i % 2 == 0)
            {
                float a2 = (i + 1) * Tau / 6f + .25f;
                var mid = V((Cos(a) + Cos(a2)) * 5.6f, 5.4f, (Sin(a) + Sin(a2)) * 5.6f);
                ZieghartBuilder.Wall(root, ancient, mid, V(10.5f, 1.1f, 1.3f), Y(-(a + a2) * .5f + Pi * .5f));
            }
        }

        // Central Relic Pedestal
        ZieghartBuilder.Wall(root, ancient, Y(.85f), V(2.2f, 1.5f, 2.2f));
        sundialCore = Glow("556677", 1.5f);
        Oval(root, sundialCore, Y(2.25f), V(.45f, .65f, .45f));

        // 4 Ascending-Height Rune Obelisk Braziers (order clue: shortest -> tallest!)
        float[] heights = [1.1f, 1.75f, 2.4f, 3.05f];
        float[] angles = [.4f, 2.0f, 3.7f, 5.2f];
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            var local = V(Cos(angles[i]) * 6.4f, 0, Sin(angles[i]) * 6.4f);
            brazierPos[i] = center + local;
            float bh = heights[i];

            var target = Add(root, new PuzzleTarget { Position = local + Y(bh * .5f), CollisionLayer = DamageSystem.Scenery });
            target.OnStruck = () => HitBrazier(idx);
            Box(target, ancient, Vector3.Zero, V(1.05f, bh, 1.05f));
            Collider(target, new BoxShape3D { Size = V(1.1f, bh + .6f, 1.1f) });

            brazierMat[i] = Glow("38434e", 1.0f);
            Oval(root, brazierMat[i], local + Y(bh + .35f), V(.34f, .42f, .34f));
            brazierLight[i] = Add(root, new OmniLight3D { Position = local + Y(bh + .9f), LightColor = new("ffcb52"), LightEnergy = 0, OmniRange = 9 });
        }
        b.AddOvergrowthCluster(center, 13f, 24);
    }

    private void HitBrazier(int idx)
    {
        if (brazierSolved) return;
        if (idx == brazierStep)
        {
            brazierMat[idx].AlbedoColor = brazierMat[idx].Emission = new Color("ffcf48");
            brazierMat[idx].EmissionEnergyMultiplier = 4.2f;
            brazierLight[idx].LightEnergy = 4.2f;
            g.Fx.Burst(brazierPos[idx] + Y(2.0f), "ffcf48", 3.5f);
            g.Fx.Lightning(brazierPos[idx] + Y(2.0f), sundialCenter + Y(2.25f), .035f);
            g.Sound.Play(Cue.Expose, .9f + idx * .1f);
            brazierStep++;
            if (brazierStep >= 4)
            {
                brazierSolved = true;
                if (sundialCore != null) { sundialCore.AlbedoColor = sundialCore.Emission = new Color("ffce27"); sundialCore.EmissionEnergyMultiplier = 5.5f; }
                g.Fx.Burst(sundialCenter + Y(2.2f), "ffce27", 9.0f);
                g.Fx.Lightning(sundialCenter + Y(16f), sundialCenter + Y(2.2f), .08f);
                g.Sound.Play(Cue.Thunder, 1.1f);
                g.Player.HealInjuries();
                g.Message($"SUN-DIAL PUZZLE SOLVED ({SolvedCount}/{TotalPuzzles})  ·  Zieghart Relic Restored", 2.8f);
            }
            else g.Message($"ASTRAL BRAZIER  {brazierStep} / 4", 1.1f);
        }
        else
        {
            brazierStep = 0;
            for (int k = 0; k < 4; k++)
            {
                brazierMat[k].AlbedoColor = brazierMat[k].Emission = new Color("38434e");
                brazierMat[k].EmissionEnergyMultiplier = 1.0f;
                brazierLight[k].LightEnergy = 0;
            }
            g.Fx.Sparks(brazierPos[idx] + Y(1.8f), "ff2a3c", 16);
            g.Sound.Play(Cue.Fizzle, .8f);
            g.Message("WRONG SEQUENCE  ·  Hint: Shortest obelisk to tallest", 2.0f);
        }
    }

    // =========================================================================
    // RUIN 2 & PUZZLE 2: WEEPING ARCHWAY RUINS (95, 80) — SHOOT 3 CRYSTALS
    // =========================================================================
    private void BuildWeepingArchwayRuins(Node3D parent, Vector3 center)
    {
        vaultCenter = center;
        var root = Pivot(parent, center);
        var ancient = Mat("474b4e", .08f, .9f);

        // Sealed Stone Vault Chamber on the north side of the ruin
        ZieghartBuilder.Walkable(root, b.Cobble, V(0, .15f, -8f), V(14f, .5f, 12f));
        ZieghartBuilder.Wall(root, ancient, V(0, 3.2f, -13.6f), V(14f, 6.4f, 1.1f));
        ZieghartBuilder.Wall(root, ancient, V(-6.5f, 3.2f, -8f), V(1.1f, 6.4f, 12f));
        ZieghartBuilder.Wall(root, ancient, V(6.5f, 3.2f, -8f), V(1.1f, 6.4f, 12f));
        ZieghartBuilder.Wall(root, ancient, V(0, 6.6f, -8f), V(14.5f, .9f, 12.5f));
        // Vault doorway frame flanking the sliding Stone Gate
        ZieghartBuilder.Wall(root, ancient, V(-4.7f, 3.2f, -2.4f), V(3.6f, 6.4f, 1.1f));
        ZieghartBuilder.Wall(root, ancient, V(4.7f, 3.2f, -2.4f), V(3.6f, 6.4f, 1.1f));

        // Sliding Heavy Stone Vault Gate (solid CollisionLayer=2 until all 3 crystals are shot!)
        vaultGateBaseY = 2.8f;
        vaultGate = ZieghartBuilder.Wall(root, Mat("2d3138", .15f, .82f), V(0, vaultGateBaseY, -2.4f), V(5.8f, 5.6f, .9f));
        Box(vaultGate, Glow("6ee7ff", 2.4f), V(0, 0, .48f), V(1.8f, 2.4f, .06f));

        // Ancient Zieghart Armory Shrine inside the vault (reward behind the gate)
        ZieghartBuilder.Wall(root, ancient, V(0, .8f, -9.5f), V(3.0f, 1.2f, 1.8f));
        Box(root, Glow("ffce27", 3.6f), V(0, 2.2f, -9.5f), V(.14f, 1.8f, .06f));
        Box(root, Glow("ffce27", 3.6f), V(0, 1.7f, -9.5f), V(.65f, .10f, .10f));
        Add(root, new OmniLight3D { Position = V(0, 3.4f, -8.8f), LightColor = new("ffd76a"), LightEnergy = 4.2f, OmniRange = 11 });

        // 3 Ruined Aqueduct Arches holding Elevated Runic Crystal Targets (shoot with Revolver!)
        Vector3[] archPos = [V(-10.5f, 0, 5.5f), V(0, 0, 11.5f), V(10.5f, 0, 5.5f)];
        float[] archH = [5.2f, 6.1f, 5.2f];
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            var ap = archPos[i];
            float h = archH[i];
            ZieghartBuilder.Wall(root, ancient, ap + V(-2.2f, h * .5f, 0), V(1.2f, h, 1.2f));
            ZieghartBuilder.Wall(root, ancient, ap + V(2.2f, h * .5f, 0), V(1.2f, h, 1.2f));
            ZieghartBuilder.Wall(root, ancient, ap + V(0, h + .45f, 0), V(5.8f, .9f, 1.3f));
            Box(root, b.Moss, ap + V(-2.2f, 1.8f, .62f), V(1.1f, 2.2f, .1f));

            // Shootable Arcane Crystal Target perched atop the arch
            var crystal = Add(root, new PuzzleTarget { Position = ap + Y(h + 1.65f), CollisionLayer = DamageSystem.Scenery });
            crystal.OnStruck = () => HitCrystal(idx, center + ap + Y(h + 1.65f));
            crystalMat[i] = Glow("55c8ff", 2.8f);
            Oval(crystal, crystalMat[i], Vector3.Zero, V(.55f, .95f, .55f));
            Collider(crystal, new SphereShape3D { Radius = 1.05f });
            crystalLight[i] = Add(root, new OmniLight3D { Position = ap + Y(h + 1.65f), LightColor = new("6ee7ff"), LightEnergy = 2.6f, OmniRange = 9 });
        }
        b.AddOvergrowthCluster(center, 15f, 24);
    }

    private void HitCrystal(int idx, Vector3 worldPos)
    {
        if (vaultSolved) return;
        crystalLit[idx] = true;
        crystalTimer = 18.0f;
        crystalMat[idx].AlbedoColor = crystalMat[idx].Emission = new Color("ffde59");
        crystalMat[idx].EmissionEnergyMultiplier = 5.2f;
        crystalLight[idx].LightColor = new Color("ffde59");
        crystalLight[idx].LightEnergy = 5.0f;
        g.Fx.Burst(worldPos, "6ee7ff", 4.5f);
        g.Fx.Lightning(worldPos, vaultCenter + V(0, 3.0f, -2.4f), .045f);
        g.Sound.Play(Cue.Expose, 1.05f);

        int count = crystalLit.Count(x => x);
        if (count >= 3)
        {
            vaultSolved = true;
            g.Fx.Quake(vaultCenter + V(0, .5f, -2.4f));
            g.Sound.Play(Cue.Thunder, 1.2f);
            g.Player.HealInjuries();
            g.Message($"ARCANE VAULT UNSEALED ({SolvedCount}/{TotalPuzzles})  ·  Gate Opening", 2.8f);
        }
        else g.Message($"ARCANE CRYSTALS CHARGED  {count} / 3  (Shoot all 3 before decay)", 1.5f);
    }

    // =========================================================================
    // RUIN 3 & PUZZLE 3: HALL OF FALLEN PILLARS (0, 128) — FLOOR SEAL PLATES
    // =========================================================================
    private void BuildFallenPillarsRuins(Node3D parent, Vector3 center)
    {
        hallCenter = center;
        var root = Pivot(parent, center);
        var ancient = Mat("524d47", .05f, .92f);

        ZieghartBuilder.Walkable(root, b.Cobble, Y(.08f), V(26f, .45f, 30f));
        // 12 Broken Colonnade Pillars lining the ancient hall
        for (int r = 0; r < 6; r++)
        {
            float pz = -12f + r * 4.8f;
            foreach (int s in new[] { -1, 1 })
            {
                float h = (r + (s > 0 ? 1 : 0)) % 3 == 0 ? 2.8f : 6.4f;
                ZieghartBuilder.SolidCylinder(root, ancient, V(s * 9.5f, h * .5f, pz), .78f, h);
                if (h < 4f)
                    ZieghartBuilder.SolidCylinder(root, ancient, V(s * 6.8f, .75f, pz + 1.1f), .72f, 3.2f).Rotation = V(0, .4f * s, Pi * .5f);
            }
        }

        // North Memorial Obelisk of Zieghart
        ZieghartBuilder.Wall(root, ancient, V(0, 4.2f, -12.5f), V(2.4f, 8.4f, 2.4f));
        obeliskGlow = Glow("38434e", 1.2f);
        Box(root, obeliskGlow, V(0, 4.6f, -11.25f), V(.48f, 5.2f, .08f));

        // 4 Illuminated Floor Seal Pressure Plates (step in order: glowing gold plate is next!)
        Vector3[] offsets = [V(-5.2f, 0, 8.5f), V(5.2f, 0, 4.5f), V(-5.2f, 0, -1.5f), V(5.2f, 0, -6.5f)];
        for (int i = 0; i < 4; i++)
        {
            platePos[i] = center + offsets[i];
            plateMat[i] = Glow(i == 0 ? "ffcf48" : "2c3540", i == 0 ? 3.2f : .8f);
            ZieghartBuilder.Walkable(root, ancient, offsets[i] + Y(.28f), V(2.6f, .24f, 2.6f));
            Box(root, plateMat[i], offsets[i] + Y(.42f), V(1.8f, .06f, 1.8f));
        }
        b.AddOvergrowthCluster(center, 15f, 26);
    }

    // Scattered mossy roadside ruins & broken aqueduct arches connecting the open world
    private void BuildRoadsideRuins(Node3D parent)
    {
        var ancient = Mat("4c4943", .06f, .92f);
        (float x, float z, float yaw)[] arches = [
            (-58, -32, .45f), (-82, -52, -.2f), (58, -35, -.4f), (82, -55, .3f),
            (-26, -82, .12f), (26, -86, -.15f), (-42, 46, .6f), (45, 48, -.55f),
            (-96, -128, .25f), (94, -125, -.3f), (0, 74, 0)
        ];
        foreach (var (x, z, yaw) in arches)
        {
            var r = Pivot(parent, PlainsGenerator.Land(x, z));
            r.Rotation = Y(yaw);
            ZieghartBuilder.Wall(r, ancient, V(-2.8f, 2.6f, 0), V(1.25f, 5.2f, 1.25f));
            ZieghartBuilder.Wall(r, ancient, V(2.8f, 2.2f, 0), V(1.25f, 4.4f, 1.25f));
            ZieghartBuilder.Wall(r, ancient, V(-.3f, 5.1f, 0), V(6.6f, .95f, 1.35f), V(0, 0, -.08f));
            Box(r, b.Moss, V(-2.8f, 1.5f, .66f), V(1.1f, 1.9f, .1f));
            b.AddOvergrowthCluster(r.Position, 4.5f, 6);
        }
    }

    public void Tick(float dt)
    {
        var p = g.Player;
        if (p == null || p.Hp <= 0 || g.Paused) return;

        // Puzzle 1: Press I near any Sun-Dial brazier (also triggerable by shooting!)
        bool iDown = Input.IsKeyPressed(Key.I);
        bool iPressed = iDown && !keyIWasDown;
        keyIWasDown = iDown;
        if (!brazierSolved && Flat(p.Position - sundialCenter).Length() < 15f)
        {
            for (int i = 0; i < 4; i++)
            {
                if (Flat(p.Position - brazierPos[i]).Length() < 2.6f)
                {
                    if (g.Toast == "") g.Message("I  or  Shoot  ·  Ignite Astral Brazier", .8f);
                    if (iPressed) HitBrazier(i);
                }
            }
        }

        // Puzzle 2: Crystal charge timer + smooth Stone Vault Gate descent
        if (!vaultSolved && crystalTimer > 0)
        {
            if ((crystalTimer -= dt) <= 0)
            {
                for (int i = 0; i < 3; i++)
                {
                    crystalLit[i] = false;
                    crystalMat[i].AlbedoColor = crystalMat[i].Emission = new Color("55c8ff");
                    crystalMat[i].EmissionEnergyMultiplier = 2.8f;
                    crystalLight[i].LightColor = new Color("6ee7ff");
                    crystalLight[i].LightEnergy = 2.6f;
                }
                if (Flat(p.Position - vaultCenter).Length() < 32f) g.Message("CRYSTALS FADED  ·  Shoot all 3 within 18s", 1.8f);
            }
        }
        if (vaultSolved && vaultGate != null && GodotObject.IsInstanceValid(vaultGate))
        {
            var gp = vaultGate.Position;
            if (gp.Y > vaultGateBaseY - 5.4f)
                vaultGate.Position = V(gp.X, MoveToward(gp.Y, vaultGateBaseY - 5.4f, dt * 1.9f), gp.Z);
        }
        if (!vaultSolved && Flat(p.Position - vaultCenter).Length() < 18f && g.Toast == "")
            g.Message("SHOOT THE 3 ELEVATED CRYSTALS  ·  Unseal Zieghart Vault", 1.2f);

        // Puzzle 3: Step on the illuminated Floor Seal Pressure Plates in order
        if (!plateSolved)
        {
            plateCooldown = Max(0, plateCooldown - dt);
            if (plateCooldown <= 0 && Flat(p.Position - hallCenter).Length() < 16f)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (Flat(p.Position - platePos[i]).Length() > 1.45f) continue;
                    if (i == plateStep)
                    {
                        plateMat[i].AlbedoColor = plateMat[i].Emission = new Color("6ee7ff");
                        plateMat[i].EmissionEnergyMultiplier = 4.2f;
                        g.Fx.AuraFoothold(platePos[i]);
                        g.Sound.Play(Cue.Expose, .95f + i * .1f);
                        plateStep++;
                        plateCooldown = .45f;
                        if (plateStep >= 4)
                        {
                            plateSolved = true;
                            if (obeliskGlow != null) { obeliskGlow.AlbedoColor = obeliskGlow.Emission = new Color("ffce27"); obeliskGlow.EmissionEnergyMultiplier = 5.5f; }
                            g.Fx.Lightning(hallCenter + V(0, 22, -12.5f), hallCenter + V(0, 1, -12.5f), .09f);
                            g.Fx.Burst(hallCenter + V(0, 3, -12.5f), "ffce27", 9.0f);
                            g.Sound.Play(Cue.Thunder, 1.2f);
                            p.HealInjuries();
                            p.Blinks.Tick(10);
                            g.Message($"ZIEGHART MEMORIAL AWAKENED ({SolvedCount}/{TotalPuzzles})  ·  \"Zieghart fell in one night\"", 3.4f);
                        }
                        else
                        {
                            plateMat[plateStep].AlbedoColor = plateMat[plateStep].Emission = new Color("ffcf48");
                            plateMat[plateStep].EmissionEnergyMultiplier = 3.6f;
                            g.Message($"FLOOR SEAL  {plateStep} / 4  ·  Follow the golden seal", 1.2f);
                        }
                    }
                    else if (i > plateStep)
                    {
                        plateStep = 0;
                        plateCooldown = .8f;
                        for (int k = 0; k < 4; k++)
                        {
                            plateMat[k].AlbedoColor = plateMat[k].Emission = new Color(k == 0 ? "ffcf48" : "2c3540");
                            plateMat[k].EmissionEnergyMultiplier = k == 0 ? 3.2f : .8f;
                        }
                        g.Sound.Play(Cue.Fizzle, .75f);
                        g.Message("SEAL BROKEN  ·  Step only on the glowing golden plate", 1.6f);
                    }
                }
            }
        }
    }
}
