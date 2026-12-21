// MagiKill: Ancient Ruins & 3 Interactive Puzzles of Zieghart (Built from Real Drive GLBs)
//   1. Sunken Sun-Dial Ruins (-250, 290)  -> Astral Brazier Sequence (shortest -> tallest, I or shoot)
//   2. Weeping Archway Ruins (265, 275)   -> Arcane Crystal Vault (shoot 3 elevated crystals to open stone gate)
//   3. Hall of Fallen Pillars (0, 360)    -> Pressure Seal Floor Plates (step 4 illuminated plates in order)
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
    public int SolvedCount => brazierSolved ? 1 : 0;
    public const int TotalPuzzles = 1;
    public bool BrazierSolved => brazierSolved;
    public bool VaultSolved => vaultSolved;
    public bool PlateSolved => plateSolved;

    // Puzzle 1: Astral Brazier Sequence (-250, 290)
    private readonly Vector3[] brazierPos = new Vector3[4];
    private readonly StandardMaterial3D[] brazierMat = new StandardMaterial3D[4];
    private readonly OmniLight3D[] brazierLight = new OmniLight3D[4];
    private int brazierStep;
    private bool brazierSolved, keyIWasDown;
    private Vector3 sundialCenter;
    private StandardMaterial3D? sundialCore;

    // Puzzle 2: Arcane Crystal Vault (265, 275)
    private readonly StandardMaterial3D[] crystalMat = new StandardMaterial3D[3];
    private readonly OmniLight3D[] crystalLight = new OmniLight3D[3];
    private readonly bool[] crystalLit = new bool[3];
    private float crystalTimer;
    private bool vaultSolved;
    private StaticBody3D? vaultGate;
    private float vaultGateBaseY;
    private Vector3 vaultCenter;

    // Puzzle 3: Pressure Seal Floor Plates (0, 360)
    private readonly Vector3[] platePos = new Vector3[4];
    private readonly StandardMaterial3D[] plateMat = new StandardMaterial3D[4];
    private int plateStep;
    private bool plateSolved;
    private float plateCooldown;
    private Vector3 hallCenter;
    private StandardMaterial3D? obeliskGlow;

    public void BuildFocused(Node3D parent, Vector3 center)
    {
        BuildSunDialRuins(parent, center);
    }

    public void Build(Node3D parent)
    {
        BuildSunDialRuins(parent, PlainsGenerator.Land(-250, 290));
        BuildWeepingArchwayRuins(parent, PlainsGenerator.Land(265, 275));
        BuildFallenPillarsRuins(parent, PlainsGenerator.Land(0, 360));
        BuildRoadsideRuins(parent);
    }

    // =========================================================================
    // RUIN 1 & PUZZLE 1: SUNKEN SUN-DIAL RUINS (-250, 290)
    // =========================================================================
    private void BuildSunDialRuins(Node3D parent, Vector3 center)
    {
        sundialCenter = center;
        var root = Pivot(parent, center);
        var ancient = Mat("3c3a36", .06f, .92f);

        ZieghartBuilder.Walkable(root, b.CobblePbr, Y(.08f), V(28f, .45f, 28f));

        // Ring of real mossy castle ruins, archways, gnarled dead trees & vines
        for (int i = 0; i < 4; i++)
        {
            float a = i * Pi * .5f + .4f;
            b.PlaceGlb(root, i % 2 == 0 ? "castle_ruins" : "moss_archway", V(Cos(a) * 14.5f, .1f, Sin(a) * 14.5f), -a + Pi * .5f, 1.05f, ColMode.Trimesh);
        }
        b.PlaceGlb(root, "moss_dead_tree", V(-17f, 0, -14f), .6f, 1.15f, ColMode.Trunk);
        b.PlaceGlb(root, "dead_tree", V(18f, 0, -12f), 2.4f, 1.1f, ColMode.Trunk);
        b.PlaceGlb(root, "giant_rocks", V(-20f, -.2f, 12f), .8f, 1.05f, ColMode.Box);

        // Central Relic Pedestal
        ZieghartBuilder.Wall(root, b.RockPbr, Y(.85f), V(2.2f, 1.5f, 2.2f));
        sundialCore = Glow("556677", 1.5f);
        Oval(root, sundialCore, Y(2.25f), V(.45f, .65f, .45f));

        // 4 Ascending-Height Rune Obelisk Braziers (order clue: shortest -> tallest!)
        float[] heights = [1.1f, 1.75f, 2.4f, 3.05f];
        float[] angles = [.4f, 2.0f, 3.7f, 5.2f];
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            var local = V(Cos(angles[i]) * 6.8f, 0, Sin(angles[i]) * 6.8f);
            brazierPos[i] = center + local;
            float bh = heights[i];

            var target = Add(root, new PuzzleTarget { Position = local + Y(bh * .5f), CollisionLayer = DamageSystem.Scenery });
            target.OnStruck = () => HitBrazier(idx);
            Box(target, ancient, Vector3.Zero, V(1.05f, bh, 1.05f));
            Collider(target, new BoxShape3D { Size = V(1.1f, bh + .6f, 1.1f) });

            brazierMat[i] = Glow("38434e", 1.0f);
            Oval(root, brazierMat[i], local + Y(bh + .35f), V(.34f, .42f, .34f));
            brazierLight[i] = Add(root, new OmniLight3D { Position = local + Y(bh + .9f), LightColor = new("ffcb52"), LightEnergy = 0, OmniRange = 10 });
        }
        b.AddOvergrowthCluster(center, 18f, 32);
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
                g.Fx.Lightning(sundialCenter + Y(18f), sundialCenter + Y(2.2f), .08f);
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
    // RUIN 2 & PUZZLE 2: WEEPING ARCHWAY RUINS (265, 275) — SHOOT 3 CRYSTALS
    // =========================================================================
    private void BuildWeepingArchwayRuins(Node3D parent, Vector3 center)
    {
        vaultCenter = center;
        var root = Pivot(parent, center);

        // Sealed Vault Chamber framed by real castle_ruins & PBR stone
        ZieghartBuilder.Walkable(root, b.CobblePbr, V(0, .15f, -9f), V(16f, .5f, 14f));
        b.PlaceGlb(root, "castle_ruins", V(0, .1f, -15f), 0, 1.35f, ColMode.Box);
        ZieghartBuilder.Wall(root, b.RockPbr, V(-7.2f, 3.2f, -9f), V(1.4f, 6.4f, 12.5f));
        ZieghartBuilder.Wall(root, b.RockPbr, V(7.2f, 3.2f, -9f), V(1.4f, 6.4f, 12.5f));
        ZieghartBuilder.Wall(root, b.RockPbr, V(0, 6.6f, -9f), V(15.5f, .9f, 13.0f));
        ZieghartBuilder.Wall(root, b.RockPbr, V(-5.1f, 3.2f, -2.6f), V(3.8f, 6.4f, 1.3f));
        ZieghartBuilder.Wall(root, b.RockPbr, V(5.1f, 3.2f, -2.6f), V(3.8f, 6.4f, 1.3f));
        b.PlaceGlb(root, "moss_archway", V(0, .1f, -2.3f), 0, 1.1f, ColMode.None);

        // Sliding Heavy Stone Vault Gate (solid CollisionLayer=2 until all 3 crystals are shot!)
        vaultGateBaseY = 2.8f;
        vaultGate = ZieghartBuilder.Wall(root, Mat("252930", .15f, .82f), V(0, vaultGateBaseY, -2.6f), V(6.0f, 5.6f, .95f));
        Box(vaultGate, Glow("6ee7ff", 2.4f), V(0, 0, .50f), V(1.8f, 2.4f, .06f));

        // Ancient Zieghart Armory Shrine behind the gate
        ZieghartBuilder.Wall(root, b.RockPbr, V(0, .8f, -10.5f), V(3.0f, 1.2f, 1.8f));
        Box(root, Glow("ffce27", 3.8f), V(0, 2.2f, -10.5f), V(.14f, 1.8f, .06f));
        Box(root, Glow("ffce27", 3.8f), V(0, 1.7f, -10.5f), V(.65f, .10f, .10f));
        Add(root, new OmniLight3D { Position = V(0, 3.6f, -9.8f), LightColor = new("ffd76a"), LightEnergy = 4.6f, OmniRange = 13 });

        // 3 Real Mossbound Archways holding Elevated Shootable Runic Crystals!
        (Vector3 p, float yaw, float h)[] arches = [
            (V(-12.5f, 0, 6.5f), .55f, 7.6f),
            (V(0, 0, 13.5f), 0, 8.2f),
            (V(12.5f, 0, 6.5f), -.55f, 7.6f)
        ];
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            var (ap, yaw, h) = arches[i];
            b.PlaceGlb(root, "moss_archway", ap, yaw, i == 1 ? 1.08f : 1.0f, ColMode.Trimesh);

            var crystal = Add(root, new PuzzleTarget { Position = ap + Y(h), CollisionLayer = DamageSystem.Scenery });
            crystal.OnStruck = () => HitCrystal(idx, center + ap + Y(h));
            crystalMat[i] = Glow("55c8ff", 3.0f);
            Oval(crystal, crystalMat[i], Vector3.Zero, V(.62f, 1.05f, .62f));
            Collider(crystal, new SphereShape3D { Radius = 1.15f });
            crystalLight[i] = Add(root, new OmniLight3D { Position = ap + Y(h), LightColor = new("6ee7ff"), LightEnergy = 3.0f, OmniRange = 11 });
        }
        b.PlaceGlb(root, "moss_dead_tree", V(-18f, 0, -6f), 1.2f, 1.05f, ColMode.Trunk);
        b.PlaceGlb(root, "dead_tree", V(19f, 0, -5f), 2.8f, 1.05f, ColMode.Trunk);
        b.AddOvergrowthCluster(center, 18f, 30);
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
        g.Fx.Lightning(worldPos, vaultCenter + V(0, 3.0f, -2.6f), .045f);
        g.Sound.Play(Cue.Expose, 1.05f);

        int count = crystalLit.Count(x => x);
        if (count >= 3)
        {
            vaultSolved = true;
            g.Fx.Quake(vaultCenter + V(0, .5f, -2.6f));
            g.Sound.Play(Cue.Thunder, 1.2f);
            g.Player.HealInjuries();
            g.Message($"ARCANE VAULT UNSEALED ({SolvedCount}/{TotalPuzzles})  ·  Gate Opening", 2.8f);
        }
        else g.Message($"ARCANE CRYSTALS CHARGED  {count} / 3  (Shoot all 3 before decay)", 1.5f);
    }

    // =========================================================================
    // RUIN 3 & PUZZLE 3: HALL OF FALLEN PILLARS (0, 360) — FLOOR SEAL PLATES
    // =========================================================================
    private void BuildFallenPillarsRuins(Node3D parent, Vector3 center)
    {
        hallCenter = center;
        var root = Pivot(parent, center);

        ZieghartBuilder.Walkable(root, b.CobblePbr, Y(.08f), V(28f, .45f, 34f));
        // Real mossy ruins, archways, gravestones & curved stair framing the ancient Zieghart memorial hall
        b.PlaceGlb(root, "moss_archway", V(0, .1f, 16f), 0, 1.35f, ColMode.Trimesh);
        b.PlaceGlb(root, "castle_ruins", V(-15f, .1f, -6f), .5f, 1.15f, ColMode.Trimesh);
        b.PlaceGlb(root, "castle_ruins", V(15f, .1f, -6f), -.5f, 1.15f, ColMode.Trimesh);
        b.PlaceGlb(root, "mossy_wall", V(-13f, .1f, 7f), Pi * .5f, 1.25f, ColMode.Box);
        b.PlaceGlb(root, "mossy_wall", V(13f, .1f, 7f), -Pi * .5f, 1.25f, ColMode.Box);
        for (int k = -2; k <= 2; k += 2)
            b.PlaceGlb(root, "gravestones", V(k * 5.2f, .15f, -15.5f), 0, 1.1f, ColMode.Box);
        b.PlaceGlb(root, "moss_dead_tree", V(-19f, 0, 12f), .9f, 1.2f, ColMode.Trunk);
        b.PlaceGlb(root, "moss_dead_tree", V(19f, 0, 12f), 2.3f, 1.15f, ColMode.Trunk);

        // North Memorial Obelisk of Zieghart
        ZieghartBuilder.Wall(root, b.RockPbr, V(0, 4.4f, -13.5f), V(2.4f, 8.8f, 2.4f));
        obeliskGlow = Glow("38434e", 1.2f);
        Box(root, obeliskGlow, V(0, 4.8f, -12.25f), V(.48f, 5.4f, .08f));

        // 4 Illuminated Floor Seal Pressure Plates (step in order: glowing gold plate is next!)
        Vector3[] offsets = [V(-5.6f, 0, 9.0f), V(5.6f, 0, 4.5f), V(-5.6f, 0, -1.5f), V(5.6f, 0, -7.0f)];
        for (int i = 0; i < 4; i++)
        {
            platePos[i] = center + offsets[i];
            plateMat[i] = Glow(i == 0 ? "ffcf48" : "2c3540", i == 0 ? 3.2f : .8f);
            ZieghartBuilder.Walkable(root, b.RockPbr, offsets[i] + Y(.28f), V(2.7f, .24f, 2.7f));
            Box(root, plateMat[i], offsets[i] + Y(.42f), V(1.9f, .06f, 1.9f));
        }
        b.AddOvergrowthCluster(center, 18f, 30);
    }

    // Distant roadside ruins & mossy archways scattered across the country of Zieghart
    private void BuildRoadsideRuins(Node3D parent)
    {
        (float x, float z, float yaw, string model)[] sites = [
            (-145, -88, .48f, "moss_archway"), (-235, -135, .35f, "castle_ruins"),
            (145, -85, -.45f, "moss_archway"), (235, -132, -.32f, "castle_ruins"),
            (-115, 130, .62f, "castle_ruins"), (-185, 210, .42f, "moss_archway"),
            (120, 125, -.58f, "castle_ruins"), (195, 200, -.40f, "moss_archway"),
            (0, 165, 0, "moss_archway"), (0, 260, 0, "stone_walkway"),
            (-260, -72, .15f, "stone_walkway"), (260, -68, -.15f, "stone_walkway")
        ];
        foreach (var (x, z, yaw, model) in sites)
        {
            var pos = PlainsGenerator.Land(x, z);
            b.PlaceGlb(parent, model, pos, yaw, 1.15f, model == "castle_ruins" ? ColMode.Box : ColMode.Trimesh, walkable: model == "stone_walkway");
            b.AddOvergrowthCluster(pos, 7f, 10);
        }
    }

    public void Tick(float dt)
    {
        var p = g.Player;
        if (p == null || p.Hp <= 0 || g.Paused) return;

        bool iDown = Input.IsKeyPressed(Key.I);
        bool iPressed = iDown && !keyIWasDown;
        keyIWasDown = iDown;
        if (!brazierSolved && Flat(p.Position - sundialCenter).Length() < 17f)
        {
            for (int i = 0; i < 4; i++)
            {
                if (Flat(p.Position - brazierPos[i]).Length() < 2.8f)
                {
                    if (g.Toast == "") g.Message("I  or  Shoot  ·  Ignite Astral Brazier", .8f);
                    if (iPressed) HitBrazier(i);
                }
            }
        }

        if (!vaultSolved && crystalTimer > 0)
        {
            if ((crystalTimer -= dt) <= 0)
            {
                for (int i = 0; i < 3; i++)
                {
                    crystalLit[i] = false;
                    crystalMat[i].AlbedoColor = crystalMat[i].Emission = new Color("55c8ff");
                    crystalMat[i].EmissionEnergyMultiplier = 3.0f;
                    crystalLight[i].LightColor = new Color("6ee7ff");
                    crystalLight[i].LightEnergy = 3.0f;
                }
                if (Flat(p.Position - vaultCenter).Length() < 36f) g.Message("CRYSTALS FADED  ·  Shoot all 3 within 18s", 1.8f);
            }
        }
        if (vaultSolved && vaultGate != null && GodotObject.IsInstanceValid(vaultGate))
        {
            var gp = vaultGate.Position;
            if (gp.Y > vaultGateBaseY - 5.5f)
                vaultGate.Position = V(gp.X, MoveToward(gp.Y, vaultGateBaseY - 5.5f, dt * 1.9f), gp.Z);
        }
        if (!vaultSolved && Flat(p.Position - vaultCenter).Length() < 22f && g.Toast == "")
            g.Message("SHOOT THE 3 ELEVATED CRYSTALS  ·  Unseal Zieghart Vault", 1.2f);

        if (!plateSolved && plateMat[0] != null)
        {
            plateCooldown = Max(0, plateCooldown - dt);
            if (plateCooldown <= 0 && Flat(p.Position - hallCenter).Length() < 18f)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (Flat(p.Position - platePos[i]).Length() > 1.55f) continue;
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
                            g.Fx.Lightning(hallCenter + V(0, 24, -13.5f), hallCenter + V(0, 1, -13.5f), .09f);
                            g.Fx.Burst(hallCenter + V(0, 3, -13.5f), "ffce27", 9.0f);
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
