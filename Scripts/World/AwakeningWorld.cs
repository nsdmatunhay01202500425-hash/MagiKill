// MagiKill: Awakening — Dynamic Weather & Thunderstorms, Interconnected Landmarks,
// Hidden Martial Arts Master & Resting Sanctum Waystones (F11 fast travel & heal).
public sealed class AwakeningWorld
{
    public readonly (string Name, Vector3 Pos)[] Sanctums = [
        ("Ashen Plains",      PlainsGenerator.Land(0, 9)),
        ("Abandoned Village", PlainsGenerator.Land(-34, -22)),
        ("Knight Fortress",   PlainsGenerator.Land(32, -30)),
        ("Cult Sanctuary",    PlainsGenerator.Land(-6, -42)),
    ];
    public string WeatherLabel { get; private set; } = "OVERCAST";
    public bool Storming { get; private set; }
    private readonly GameRoot g;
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
        BuildLandmarks();
        BuildSanctumBonfires();
        BuildHiddenMaster();
        BuildRainSystem();
    }

    private static void SolidBox(Node3D parent, Material mat, Vector3 size, Vector3 pos, Vector3 rot = default)
    {
        var body = Add(parent, new StaticBody3D { Position = pos, Rotation = rot, CollisionLayer = 2 });
        Box(body, mat, size, Vector3.Zero);
        Collider(body, new BoxShape3D { Size = size }, Vector3.Zero);
    }

    private void BuildLandmarks()
    {
        var stone = g.Art.Stone;
        var wood = g.Art.Wood();

        // 1. Abandoned Medieval Village (-34, -22)
        var village = Pivot(g, PlainsGenerator.Land(-34, -22));
        for (int i = 0; i < 3; i++)
        {
            var hx = (i - 1) * 7.5f;
            var hz = (i % 2) * 5.2f;
            var house = Pivot(village, V(hx, 0, hz));
            house.Rotation = Y((i - 1) * .28f);
            SolidBox(house, wood, V(4.2f, 2.8f, .28f), V(0, 1.4f, -2.0f));
            SolidBox(house, stone, V(.28f, 2.2f, 4.0f), V(-2.0f, 1.1f, 0));
            SolidBox(house, stone, V(.28f, 1.7f, 4.0f), V(2.0f, .85f, 0));
            SolidBox(house, wood, V(4.8f, .16f, 2.9f), V(0, 3.0f, -.8f), V(.36f, 0, 0));
        }

        // 2. Destroyed Knight Fortress (32, -30)
        var fort = Pivot(g, PlainsGenerator.Land(32, -30));
        SolidBox(fort, stone, V(2.6f, 6.2f, 2.6f), V(-4.2f, 3.1f, 0));
        SolidBox(fort, stone, V(2.6f, 5.1f, 2.6f), V(4.2f, 2.55f, 0));
        SolidBox(fort, stone, V(10.6f, 1.2f, 2.2f), V(0, 5.9f, 0), V(0, 0, -.09f));
        for (int i = -2; i <= 2; i++)
            SolidBox(fort, stone, V(.9f, 1.1f, .9f), V(i * 2.1f, 6.9f, 0));

        // 3. Underground Cult Sanctuary Entrance (-6, -42)
        var cult = Pivot(g, PlainsGenerator.Land(-6, -42));
        var dark = Mat("1a1416", .2f, .95f);
        var glowRed = Glow("ff1a2e", 3.6f);
        SolidBox(cult, stone, V(1.6f, 4.2f, 3.2f), V(-2.8f, 2.1f, 0));
        SolidBox(cult, stone, V(1.6f, 4.2f, 3.2f), V(2.8f, 2.1f, 0));
        SolidBox(cult, stone, V(7.4f, 1.1f, 3.4f), V(0, 4.4f, 0));
        SolidBox(cult, dark, V(4.1f, 3.8f, .4f), V(0, 1.9f, .8f));
        // Twin crimson sanctuary braziers
        foreach (int s in new[] { -1, 1 })
        {
            Tube(cult, stone, V(s * 3.8f, 0, 2.4f), V(s * 3.8f, 1.15f, 2.4f), .24f, .34f, 6);
            Oval(cult, glowRed, V(s * 3.8f, 1.38f, 2.4f), Vector3.One * .24f);
            Add(cult, new OmniLight3D { Position = V(s * 3.8f, 1.8f, 2.4f), LightColor = new("ff2a3c"), LightEnergy = 3.2f, OmniRange = 7 });
        }
    }

    private void BuildSanctumBonfires()
    {
        var ember = Glow("ff9f2e", 4.2f);
        foreach (var (_, pos) in Sanctums)
        {
            var shrine = Pivot(g, pos + V(2.4f, 0, 2.0f));
            Tube(shrine, g.Art.Stone, default, Y(.25f), .68f, .52f, 8);
            Tube(shrine, g.Art.Iron, V(0, .15f, 0), V(.18f, 1.35f, .06f), .028f, .016f, 5);
            Oval(shrine, ember, Y(.45f), V(.22f, .36f, .22f));
            Add(shrine, new OmniLight3D { Position = Y(.95f), LightColor = new("ffaa44"), LightEnergy = 2.6f, OmniRange = 6.5f });
        }
    }

    private void BuildHiddenMaster()
    {
        var spot = PlainsGenerator.Land(-10.5f, -40.5f);
        masterNpc = Pivot(g, spot);
        var robe = Mat("2b2833", .05f, .88f);
        var gold = Glow("e8be66", 2.8f);
        Tube(masterNpc, robe, default, Y(1.42f), .36f, .21f, 8);
        Oval(masterNpc, Mat("151318", 0, .95f), Y(1.68f), V(.18f, .24f, .2f));
        Tube(masterNpc, gold, V(.28f, 0, .16f), V(.28f, 1.85f, .16f), .02f, .015f, 5);
        Add(masterNpc, new OmniLight3D { Position = Y(1.5f), LightColor = new("ffd780"), LightEnergy = 1.6f, OmniRange = 4.2f });
    }

    private void BuildRainSystem()
    {
        flashLight = Add(g, new OmniLight3D { Position = V(0, 26, -12), LightColor = new("c8e2ff"), LightEnergy = 0, OmniRange = 95 });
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
        p.Position = pos + Y(.12f);
        p.Velocity = Vector3.Zero;
        p.HealInjuries();
        g.Fx.Burst(p.Chest, "ffd780", 4.2f);
        g.Sound.Play(Cue.Blink, .9f);
        g.Message($"SANCTUM   /   {name.ToUpperInvariant()}   (Restored)", 1.9f);
    }

    public void Tick(float dt)
    {
        weatherClock += dt;
        // Cycle overcast dusk (50s) -> thunderstorm (25s)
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
