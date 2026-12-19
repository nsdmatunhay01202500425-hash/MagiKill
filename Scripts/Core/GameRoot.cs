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
    private MotionReel? reel;
    private EncounterReel? encounters;
    private EffectCheck? effects;
    private readonly ConfigFile settings = new();
    private const string FileName = "user://settings.cfg";
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        if (OS.GetCmdlineUserArgs().Contains("--encounters")) { encounters = new(this); return; }
        if (OS.GetCmdlineUserArgs().Contains("--motion-reel")) { reel = new(this); return; }
        if (FileAccess.FileExists(FileName)) settings.Load(FileName);
        MouseSpeed = Clamp(settings.GetValue("input", "sensitivity", MouseSpeed).AsSingle(), .0005f, .009f);
        Gi = settings.GetValue("graphics", "sdfgi", false).AsBool();
        Art = new(); Fx = new(this); Sound = Add(this, new ProceduralAudio());
        new PlainsGenerator(this).Generate();
        Player = new(); Player.Spawn(this);
        void Spawn(Role role, float x, float z) => new EnemyKnight().Spawn(this, PlainsGenerator.Land(x, z), role);
        Spawn(Role.Varkhen, 0, -2); Spawn(Role.Revenant, 14, -10);
        Spawn(Role.Demon, -15, -32); Spawn(Role.Scourger, 22, -31);
        Spawn(Role.Marksman, -12, -28);
        Spawn(Role.Soldier, -11, -22); Spawn(Role.Soldier, -15, -24);
        Spawn(Role.Soldier, -19, -27); Spawn(Role.Soldier, -18, -21);
        Spawn(Role.Crimson, -16, 0);
        if (OS.GetCmdlineUserArgs().Contains("--inspect-models"))
        {
            var cast = new CharacterBody3D[] { Player, Enemies[0], Enemies[1], Enemies[2], Enemies[4], Enemies[5], Enemies[3] };
            foreach (var e in Enemies) e.Hide();
            for (int i = 0; i < cast.Length; i++) { cast[i].Show(); cast[i].Position = PlainsGenerator.Land((i - 3) * 2, 9); cast[i].Rotation = Y(Pi); }
            Add(this, new OmniLight3D { Position = V(0, 4, 12), LightColor = new("ffdfbd"), OmniRange = 13, LightEnergy = 6 });
            Player.Camera.Position = V(0, 1.79f, 16.7f); Player.Camera.LookAt(V(0, 1.49f, 9));
            Paused = true; return;
        }
        Add(Add(this, new CanvasLayer()), new HudOverlay { Game = this });
        Input.MouseMode = Input.MouseModeEnum.Captured;
        if (OS.GetCmdlineUserArgs().Contains("--smoke-test")) smoke = new(this);
        if (OS.GetCmdlineUserArgs().Contains("--effect-check")) effects = new(this);
        GD.Print($"MagiKill ready | {Props.Count} destructibles | {Enemies.Count} enemies");
    }
    public void Freeze(float duration) => stop = Max(stop, duration);
    public void Message(string value, float time = 1.2f) { Toast = value; toastTime = time; }
    public override void _Input(InputEvent e)
    {
        if (encounters != null) { if (e is InputEventKey { Pressed:true, Keycode:Key.Escape }) GetTree().Quit(); return; }
        if (reel != null && e is InputEventKey { Pressed: true, Keycode: Key.Escape }) GetTree().Quit();
        if (Player == null) return;
        if (e is InputEventKey { Pressed: true, Echo: false } k)
        {
            if (k.Keycode == Key.Escape)
            {
                if (!Paused) Player.Read(new InputEventMouseButton { ButtonIndex=MouseButton.Right, Pressed=false });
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
        if (encounters != null) { encounters.Tick((float)delta); return; }
        if (reel != null) { reel.Tick((float)delta); return; }
        if (Paused) return;
        if (effects != null) { effects.Step(); return; }
        float dt = (float)delta;
        if ((stop -= dt) > 0) return;
        if (smoke != null) { smoke.Step(); return; }
        if ((toastTime -= dt) <= 0) Toast = "";
        if (Player.Hp > 0)
        {
            Player.Tick(dt);
            foreach (var e in Enemies) e.Tick(dt);
        }
        else Player.Fall(dt);
        Fx.Tick(dt);
        foreach (var b in Props) b.Tick(dt);
        if (!Won && Enemies.All(e => !e.Alive) && Player.Hp > 0) { Won = true; Message("THE WATCH HAS FALLEN", 4); }
    }
}
