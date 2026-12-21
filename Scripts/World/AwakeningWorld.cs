// MagiKill: Kingdom of Zieghart — Open World Orchestrator
// Coordinates Oakhaven Village, Ashenhollow (Slaughtered/Abandoned Village),
// Big Terraced Ricefields, Massive Citadel of Zieghart Fortress, 3 Puzzle Ruins,
// Hidden Martial Arts Master, Sanctum Fast Travel (F11), and Dynamic Weather.
public sealed class AwakeningWorld
{
    public readonly (string Name, Vector3 Pos)[] Sanctums = [
        ("Ashen Plains",                 PlainsGenerator.Land(0, 9)),
        ("Oakhaven Village",             PlainsGenerator.Land(-118, -56)),
        ("Zieghart Ricefields",          PlainsGenerator.Land(-100, 12)),
        ("Citadel of Zieghart",          PlainsGenerator.Land(0, -106)),
        ("Ashenhollow (Ruined Village)", PlainsGenerator.Land(108, -56)),
        ("Sun-Dial Ruins",               PlainsGenerator.Land(-72, 76)),
        ("Weeping Archway Ruins",        PlainsGenerator.Land(84, 72)),
        ("Hall of Fallen Pillars",       PlainsGenerator.Land(0, 110)),
    ];
    public string WeatherLabel { get; private set; } = "OVERCAST";
    public bool Storming { get; private set; }
    public int SolvedPuzzles => puzzles?.SolvedCount ?? 0;
    public int TotalPuzzles => ZieghartPuzzles.TotalPuzzles;

    private readonly GameRoot g;
    private readonly ZieghartBuilder builder;
    private readonly ZieghartFortress fortress;
    private readonly ZieghartPuzzles puzzles;
    private int currentSanctum;
    private float weatherClock, lightningWait = 6.5f;
    private OmniLight3D? flashLight;
    private GpuParticles3D? rain;
    private DirectionalLight3D? sun;
    private Node3D? masterNpc;

    public AwakeningWorld(GameRoot root)
    {
        g = root;
        sun = g.FindChildren("*", "DirectionalLight3D", true, false).OfType<DirectionalLight3D>().FirstOrDefault();
        var worldRoot = Pivot(g, Vector3.Zero);
        worldRoot.Name = "KingdomOfZieghart";

        builder = new ZieghartBuilder(g);
        fortress = new ZieghartFortress(g, builder);
        puzzles = new ZieghartPuzzles(g, builder);

        // 1. Intact Medieval Village (15 houses, blacksmith, horse stables, market & big ricefield)
        builder.BuildVillage(worldRoot, V(-135, 0, -75), ruined: false);

        // 2. Slaughtered & Abandoned Village (14 ruined burnt/mossy/overgrown houses, smithy, stables, market & withered paddies)
        builder.BuildVillage(worldRoot, V(125, 0, -75), ruined: true);

        // 3. Massive Capital Fortress: Citadel of Zieghart (110m x 92m, 28m Spires)
        fortress.Build(worldRoot);

        // 4. Ancient Ruins & 3 Interactive Puzzles
        puzzles.Build(worldRoot);

        // 5. Cobblestone Roads connecting the Kingdom of Zieghart
        builder.AddRoad(V(0, 0, -20), V(0, 0, -112), 4.2f);          // Plains -> Citadel Gate
        builder.AddRoad(V(-22, 0, -18), V(-100, 0, -64), 3.4f);      // Plains -> Oakhaven Village
        builder.AddRoad(V(22, 0, -18), V(90, 0, -64), 3.4f);         // Plains -> Ashenhollow Ruined Village
        builder.AddRoad(V(-135, 0, -45), V(-135, 0, -18), 3.0f);     // Oakhaven -> Ricefields
        builder.AddRoad(V(0, 0, 28), V(0, 0, 110), 3.2f);            // Plains -> Hall of Fallen Pillars
        builder.AddRoad(V(-24, 0, 24), V(-72, 0, 74), 2.8f);         // Plains -> Sun-Dial Ruins
        builder.AddRoad(V(24, 0, 24), V(82, 0, 68), 2.8f);           // Plains -> Weeping Archway Ruins

        // 6. Cult Sanctuary Shrine & Hidden Martial Arts Master
        BuildCultSanctuary(worldRoot);
        BuildSanctumBonfires(worldRoot);
        BuildHiddenMaster(worldRoot);
        builder.FinalizeBatches(worldRoot);
        BuildRainSystem();
    }

    public string CurrentRegion(Vector3 p)
    {
        if (p.Z < -114 && Abs(p.X) < 62) return "CITADEL OF ZIEGHART";
        if (p.X < -85 && p.Z < -26) return "OAKHAVEN VILLAGE";
        if (p.X < -95 && p.Z is >= -26 and <= 52) return "ZIEGHART RICEFIELDS";
        if (p.X > 78 && p.Z < -26) return "ASHENHOLLOW (RUINED)";
        if (p.X > 85 && p.Z is >= -26 and <= 52) return "WITHERED PADDIES";
        if (Flat(p - V(-85, 0, 85)).Length() < 26) return "SUN-DIAL RUINS";
        if (Flat(p - V(95, 0, 80)).Length() < 26) return "WEEPING ARCHWAY";
        if (Flat(p - V(0, 0, 128)).Length() < 26) return "HALL OF FALLEN PILLARS";
        if (Flat(p - V(-6, 0, -42)).Length() < 14) return "CULT SANCTUARY";
        return "ASHEN PLAINS  ·  ZIEGHART";
    }

    private void BuildCultSanctuary(Node3D parent)
    {
        var cult = Pivot(parent, PlainsGenerator.Land(-6, -42));
        var dark = Mat("1a1416", .2f, .95f);
        var glowRed = Glow("ff1a2e", 3.6f);
        ZieghartBuilder.Wall(cult, builder.Stone, V(-2.8f, 2.1f, 0), V(1.6f, 4.2f, 3.2f));
        ZieghartBuilder.Wall(cult, builder.Stone, V(2.8f, 2.1f, 0), V(1.6f, 4.2f, 3.2f));
        ZieghartBuilder.Wall(cult, builder.Stone, V(0, 4.4f, 0), V(7.4f, 1.1f, 3.4f));
        ZieghartBuilder.Wall(cult, dark, V(0, 1.9f, .8f), V(4.1f, 3.8f, .4f));
        foreach (int s in new[] { -1, 1 })
        {
            Tube(cult, builder.Stone, V(s * 3.8f, 0, 2.4f), V(s * 3.8f, 1.15f, 2.4f), .24f, .34f, 6);
            Oval(cult, glowRed, V(s * 3.8f, 1.38f, 2.4f), Vector3.One * .24f);
            Add(cult, new OmniLight3D { Position = V(s * 3.8f, 1.8f, 2.4f), LightColor = new("ff2a3c"), LightEnergy = 3.2f, OmniRange = 7 });
        }
    }

    private void BuildSanctumBonfires(Node3D parent)
    {
        var ember = Glow("ff9f2e", 4.2f);
        foreach (var (_, pos) in Sanctums)
        {
            var shrine = Pivot(parent, pos + V(2.4f, 0, 2.0f));
            Tube(shrine, builder.Stone, default, Y(.25f), .68f, .52f, 8);
            Tube(shrine, builder.Iron, V(0, .15f, 0), V(.18f, 1.35f, .06f), .028f, .016f, 5);
            Oval(shrine, ember, Y(.45f), V(.22f, .36f, .22f));
            Add(shrine, new OmniLight3D { Position = Y(.95f), LightColor = new("ffaa44"), LightEnergy = 2.6f, OmniRange = 6.5f });
        }
    }

    private void BuildHiddenMaster(Node3D parent)
    {
        var spot = PlainsGenerator.Land(-10.5f, -40.5f);
        masterNpc = Pivot(parent, spot);
        var robe = Mat("2b2833", .05f, .88f);
        var gold = Glow("e8be66", 2.8f);
        Tube(masterNpc, robe, default, Y(1.42f), .36f, .21f, 8);
        Oval(masterNpc, Mat("151318", 0, .95f), Y(1.68f), V(.18f, .24f, .2f));
        Tube(masterNpc, gold, V(.28f, 0, .16f), V(.28f, 1.85f, .16f), .02f, .015f, 5);
        Add(masterNpc, new OmniLight3D { Position = Y(1.5f), LightColor = new("ffd780"), LightEnergy = 1.6f, OmniRange = 4.2f });
    }

    private void BuildRainSystem()
    {
        flashLight = Add(g, new OmniLight3D { Position = V(0, 26, -12), LightColor = new("c8e2ff"), LightEnergy = 0, OmniRange = 140 });
        var dropMesh = new BoxMesh { Size = V(.015f, .78f, .015f) };
        var mat = new StandardMaterial3D
        {
            AlbedoColor = new Color(.72f, .82f, .95f, .36f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };
        dropMesh.Material = mat;
        rain = new GpuParticles3D
        {
            Amount = 420,
            Lifetime = .95f,
            Emitting = false,
            DrawPass1 = dropMesh,
            ProcessMaterial = new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
                EmissionBoxExtents = V(24, 1, 24),
                Direction = V(.16f, -1, .06f),
                InitialVelocityMin = 24,
                InitialVelocityMax = 30,
                Gravity = V(0, -14, 0),
                Spread = 3
            }
        };
        g.AddChild(rain);
    }

    public void CycleFastTravel()
    {
        currentSanctum = (currentSanctum + 1) % Sanctums.Length;
        var (name, pos) = Sanctums[currentSanctum];
        var p = g.Player;
        p.Position = pos + Y(.18f);
        p.Velocity = Vector3.Zero;
        p.HealInjuries();
        g.Fx.Burst(p.Chest, "ffd780", 4.2f);
        g.Sound.Play(Cue.Blink, .9f);
        g.Message($"SANCTUM   /   {name.ToUpperInvariant()}   (Restored)", 1.9f);
    }

    public void Tick(float dt)
    {
        weatherClock += dt;
        bool nowStorm = (weatherClock % 75f) > 50f;
        if (nowStorm != Storming)
        {
            Storming = nowStorm;
            WeatherLabel = Storming ? "THUNDERSTORM" : "OVERCAST";
            if (rain != null) rain.Emitting = Storming;
            if (sun != null) sun.LightEnergy = Storming ? .88f : 1.53f;
        }
        if (rain != null) rain.GlobalPosition = g.Player.Position + Y(18);
        if (flashLight != null && flashLight.LightEnergy > .01f) flashLight.LightEnergy = MoveToward(flashLight.LightEnergy, 0, dt * 38);

        if (Storming && (lightningWait -= dt) <= 0)
        {
            lightningWait = g.Rng.RandfRange(4.8f, 10.5f);
            var boltAt = g.Player.Position + V(g.Rng.RandfRange(-28, 28), 0, g.Rng.RandfRange(-28, 28));
            boltAt.Y = PlainsGenerator.Ground(boltAt.X, boltAt.Z);
            g.Fx.Lightning(boltAt + Y(28), boltAt, .09f);
            g.Fx.ScorchMark(boltAt, "9edaff", 1.9f);
            if (flashLight != null) { flashLight.GlobalPosition = boltAt + Y(18); flashLight.LightEnergy = 18; }
            g.Sound.Play(Cue.Thunder, .75f);
        }

        // Tick the 3 Zieghart ancient ruin puzzles
        puzzles.Tick(dt);

        // Hidden Martial Arts Master interactive Evolution Trial
        if (masterNpc != null && !g.Paused && g.Player.Hp > 0 && g.Player.Grappler == null && !g.Player.Book.Open &&
            g.Player.Position.DistanceTo(masterNpc.GlobalPosition) < 5.0f)
        {
            if (g.Toast == "") g.Message("I  ·  MASTER'S EVOLUTION TRIAL (Crimson Thunder)", 1.2f);
            if (Input.IsKeyPressed(Key.I) && !g.Player.Book.CrimsonThunderUnlocked)
            {
                g.Player.Book.UnlockCrimsonThunder();
                g.Player.HealInjuries();
                g.Fx.AuraFoothold(masterNpc.GlobalPosition);
                g.Fx.Lightning(g.Player.Chest + Y(9), g.Player.Position, .075f);
                g.Fx.Burst(g.Player.Chest, "ff2a40", 7.0f);
                g.Sound.Play(Cue.Thunder, 1.2f);
                g.Message("EVOLUTION UNLOCKED  /  CRIMSON THUNDER  (Assign in J)", 2.8f);
            }
        }
    }
}
