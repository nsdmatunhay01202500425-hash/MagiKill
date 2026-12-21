// MagiKill: Kingdom of Zieghart — Open World Orchestrator (1.2km x 1.2km)
// Distant regions separated by dark woods, giant crags, and cobblestone roads:
//   - Ashen Plains (0, 9)                 - Cult Sanctuary (-8, -58)
//   - Oakhaven Village (-340, -190)       - Zieghart Great Ricefields (-370, 35)
//   - Citadel of Zieghart (0, -420)       - Ashenhollow Ruined Village (340, -180)
//   - Sun-Dial Ruins (-250, 290)          - Weeping Archway Ruins (265, 275)
//   - Hall of Fallen Pillars (0, 360)
public sealed class AwakeningWorld
{
    public readonly (string Name, Vector3 Pos)[] Sanctums = [
        ("Ashen Plains",                 PlainsGenerator.Land(0, 9)),
        ("Oakhaven Village",             PlainsGenerator.Land(-305, -162)),
        ("Zieghart Ricefields",          PlainsGenerator.Land(-308, 35)),
        ("Citadel of Zieghart",          PlainsGenerator.Land(0, -334)),
        ("Ashenhollow (Ruined Village)", PlainsGenerator.Land(302, -155)),
        ("Sun-Dial Ruins",               PlainsGenerator.Land(-234, 272)),
        ("Weeping Archway Ruins",        PlainsGenerator.Land(250, 260)),
        ("Hall of Fallen Pillars",       PlainsGenerator.Land(0, 336)),
    ];
    public string WeatherLabel { get; private set; } = "OVERCAST";
    public bool Storming { get; private set; }
    public bool MapOpen;
    public int SolvedPuzzles => puzzles?.SolvedCount ?? 0;
    public int TotalPuzzles => ZieghartPuzzles.TotalPuzzles;
    public bool PuzzleSolved(int idx) => idx switch { 0 => puzzles.BrazierSolved, 1 => puzzles.VaultSolved, _ => puzzles.PlateSolved };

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
        fortress = new ZieghartFortress(builder);
        puzzles = new ZieghartPuzzles(g, builder);

        // 1. Intact Medieval Village (-340, -190) + Big Ricefield (-370, 35)
        builder.BuildVillage(worldRoot, V(-340, 0, -190), V(-370, 0, 35), ruined: false);

        // 2. Slaughtered & Abandoned Village (340, -180) + Withered Overgrown Paddies (365, 35)
        builder.BuildVillage(worldRoot, V(340, 0, -180), V(365, 0, 35), ruined: true);

        // 3. Colossal Country Capital Fortress on the Northern Ridge: Citadel of Zieghart (0, -420)
        fortress.Build(worldRoot);

        // 4. Ancient Ruins & 3 Playable Puzzles far across Southern Zieghart
        puzzles.Build(worldRoot);

        // 5. Dark Souls Wilderness between distant regions (gnarled woods, crags, war remnants)
        builder.BuildWilderness(worldRoot);

        // 6. Long Cobblestone Roads linking the Kingdom of Zieghart
        builder.AddRoad(V(0, 0, -28), V(0, 0, -340), 4.6f);          // Plains -> Citadel of Zieghart
        builder.AddRoad(V(-28, 0, -22), V(-300, 0, -168), 3.6f);     // Plains -> Oakhaven Village
        builder.AddRoad(V(28, 0, -22), V(298, 0, -160), 3.6f);       // Plains -> Ashenhollow Ruined Village
        builder.AddRoad(V(-340, 0, -148), V(-360, 0, -15), 3.2f);    // Oakhaven -> Zieghart Ricefields
        builder.AddRoad(V(340, 0, -138), V(360, 0, -15), 3.2f);      // Ashenhollow -> Withered Paddies
        builder.AddRoad(V(0, 0, 32), V(0, 0, 340), 3.4f);            // Plains -> Hall of Fallen Pillars
        builder.AddRoad(V(-28, 0, 28), V(-234, 0, 272), 3.0f);       // Plains -> Sun-Dial Ruins
        builder.AddRoad(V(28, 0, 28), V(250, 0, 260), 3.0f);         // Plains -> Weeping Archway Ruins

        // 7. Cult Sanctuary & Hidden Martial Arts Master + Sanctum Bonfires
        BuildCultSanctuary(worldRoot);
        BuildSanctumBonfires(worldRoot);
        BuildHiddenMaster(worldRoot);
        builder.FinalizeBatches(worldRoot);
        builder.DisposePrototypes();
        BuildRainSystem();
    }

    public string CurrentRegion(Vector3 p)
    {
        if (p.Z < -320 && Abs(p.X) < 105) return "CITADEL OF ZIEGHART";
        if (Flat(p - V(-340, 0, -190)).Length() < 80) return "OAKHAVEN VILLAGE";
        if (Flat(p - V(-370, 0, 35)).Length() < 75) return "ZIEGHART RICEFIELDS";
        if (Flat(p - V(340, 0, -180)).Length() < 80) return "ASHENHOLLOW (RUINED)";
        if (Flat(p - V(365, 0, 35)).Length() < 72) return "WITHERED PADDIES";
        if (Flat(p - V(-250, 0, 290)).Length() < 36) return "SUN-DIAL RUINS";
        if (Flat(p - V(265, 0, 275)).Length() < 36) return "WEEPING ARCHWAY RUINS";
        if (Flat(p - V(0, 0, 360)).Length() < 38) return "HALL OF FALLEN PILLARS";
        if (Flat(p - V(-8, 0, -58)).Length() < 16) return "CULT SANCTUARY";
        return "ASHEN PLAINS  ·  ZIEGHART";
    }

    private void BuildCultSanctuary(Node3D parent)
    {
        var cult = Pivot(parent, PlainsGenerator.Land(-8, -58));
        var glowRed = Glow("ff1a2e", 3.6f);
        builder.PlaceGlb(cult, "moss_archway", Vector3.Zero, 0, 1.15f, ColMode.Trimesh);
        builder.PlaceGlb(cult, "castle_ruins", V(0, 0, -6.5f), 0, .95f, ColMode.Box);
        foreach (int s in new[] { -1, 1 })
        {
            Tube(cult, builder.Stone, V(s * 4.2f, 0, 2.8f), V(s * 4.2f, 1.25f, 2.8f), .26f, .36f, 6);
            Oval(cult, glowRed, V(s * 4.2f, 1.48f, 2.8f), Vector3.One * .26f);
            Add(cult, new OmniLight3D { Position = V(s * 4.2f, 1.9f, 2.8f), LightColor = new("ff2a3c"), LightEnergy = 3.8f, OmniRange = 9 });
        }
    }

    private void BuildSanctumBonfires(Node3D parent)
    {
        var ember = Glow("ff9f2e", 4.5f);
        foreach (var (_, pos) in Sanctums)
        {
            var shrine = Pivot(parent, pos + V(2.4f, 0, 2.0f));
            Tube(shrine, builder.Stone, default, Y(.28f), .72f, .54f, 8);
            Tube(shrine, builder.Iron, V(0, .15f, 0), V(.18f, 1.42f, .06f), .03f, .016f, 5);
            Oval(shrine, ember, Y(.48f), V(.24f, .38f, .24f));
            Add(shrine, new OmniLight3D { Position = Y(1.05f), LightColor = new("ffaa44"), LightEnergy = 3.2f, OmniRange = 8.5f });
        }
    }

    private void BuildHiddenMaster(Node3D parent)
    {
        var spot = PlainsGenerator.Land(-12.5f, -56.0f);
        masterNpc = Pivot(parent, spot);
        var robe = Mat("23202a", .05f, .88f);
        var gold = Glow("e8be66", 2.8f);
        Tube(masterNpc, robe, default, Y(1.42f), .36f, .21f, 8);
        Oval(masterNpc, Mat("151318", 0, .95f), Y(1.68f), V(.18f, .24f, .2f));
        Tube(masterNpc, gold, V(.28f, 0, .16f), V(.28f, 1.85f, .16f), .02f, .015f, 5);
        Add(masterNpc, new OmniLight3D { Position = Y(1.5f), LightColor = new("ffd780"), LightEnergy = 2.0f, OmniRange = 5.5f });
    }

    private void BuildRainSystem()
    {
        flashLight = Add(g, new OmniLight3D { Position = V(0, 26, -12), LightColor = new("c8e2ff"), LightEnergy = 0, OmniRange = 180 });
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
        p.Position = pos + Y(.22f);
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
            if (sun != null) sun.LightEnergy = Storming ? .92f : 1.62f;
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

        puzzles.Tick(dt);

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
