public partial class GameRoot : Node3D
{
    public readonly RandomNumberGenerator Rng = new() { Seed = 73124 };
    public readonly List<DestructibleStructure> Props = [];
    public readonly List<EnemyKnight> Enemies = [];
    public readonly List<RigidBody3D> Remains = [];
    public readonly SpellRegistry Spells = new();
    public ProceduralTextures Art = null!;
    public PlayerController Player = null!;
    public ProceduralAudio Sound = null!;
    public VfxManager Fx = null!;
    public bool Gi, Paused, Won;
    public float MouseSpeed = .0027f;
    public string Toast = "";
    private float toastTime, stop;
    private SmokeTest? smoke;
    private EffectCheck? effects;
    private readonly ConfigFile settings = new();
    private const string FileName = "user://settings.cfg";
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        if (FileAccess.FileExists(FileName)) settings.Load(FileName);
        MouseSpeed = Clamp(settings.GetValue("input", "sensitivity", MouseSpeed).AsSingle(), .0005f, .009f);
        Gi = settings.GetValue("graphics", "sdfgi", false).AsBool();
        Art = new(); Fx = new(this); Sound = Add(this, new ProceduralAudio());
        new PlainsGenerator(this).Generate();
        Player = new(); Player.Spawn(this);
        new EnemyKnight().Spawn(this, PlainsGenerator.Land(0, -2), false);
        new EnemyKnight().Spawn(this, PlainsGenerator.Land(9, -7), true);
        if (OS.GetCmdlineUserArgs().Contains("--inspect-models"))
        {
            Player.Camera.Position = V(0, 1.33f, 13.2f);
            Player.Camera.LookAt(V(0, 1.18f, 9));
            Player.Position = PlainsGenerator.Land(-1.75f, 9); Player.Rotation = Y(Pi);
            Enemies[0].Position = PlainsGenerator.Land(0, 9);
            Enemies[1].Position = PlainsGenerator.Land(1.75f, 9);
            Paused = true; return;
        }
        Add(Add(this, new CanvasLayer()), new HudOverlay { Game = this });
        Input.MouseMode = Input.MouseModeEnum.Captured;
        if (OS.GetCmdlineUserArgs().Contains("--smoke-test")) smoke = new(this);
        if (OS.GetCmdlineUserArgs().Contains("--effect-check")) effects = new(this);
        GD.Print($"MagiKill ready | {Props.Count} destructibles | {Enemies.Count} knights");
    }
    public void Freeze(float duration) => stop = Max(stop, duration);
    public void Message(string value, float time = 1.2f) { Toast = value; toastTime = time; }
    public override void _Input(InputEvent e)
    {
        if (Player == null) return;
        if (e is InputEventKey { Pressed: true, Echo: false } k)
        {
            if (k.Keycode == Key.Escape)
            {
                Paused = !Paused; Input.MouseMode = Paused ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
                GetTree().Paused = Paused; return;
            }
            if (k.Keycode == Key.F5 || ((Won || Player.Hp <= 0) && k.Keycode == Key.Enter))
            { GetTree().Paused = false; GetTree().ReloadCurrentScene(); return; }
            if (k.Keycode == Key.H) Player.Hints = !Player.Hints;
            if (k.Keycode is Key.Equal or Key.Minus)
            {
                MouseSpeed = Clamp(MouseSpeed + (k.Keycode == Key.Equal ? .0003f : -.0003f), .0005f, .009f);
                settings.SetValue("input", "sensitivity", MouseSpeed); settings.SetValue("graphics", "sdfgi", Gi);
                settings.Save(FileName); Message($"Mouse sensitivity   {MouseSpeed * 1000:F1}");
            }
        }
        if (!Paused && Player.Hp > 0) Player.Read(e);
    }
    public override void _PhysicsProcess(double delta)
    {
        if (Paused) return;
        if (effects != null) { effects.Step(); return; }
        float dt = (float)delta;
        if ((stop -= dt) > 0) return;
        smoke?.Step();
        if ((toastTime -= dt) <= 0) Toast = "";
        if (Player.Hp > 0)
        {
            Player.Tick(dt);
            foreach (var e in Enemies) e.Tick(dt);
        }
        Fx.Tick(dt);
        foreach (var b in Props) b.Tick(dt);
        if (!Won && Enemies.All(e => !e.Alive) && Player.Hp > 0) { Won = true; Message("THE WATCH HAS FALLEN", 4); }
    }
}
