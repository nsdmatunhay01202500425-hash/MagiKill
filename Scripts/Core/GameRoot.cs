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
    internal Encounters? Fights { get; private set; }
    internal AwakeningWorld? WorldAtmosphere { get; private set; }
    private EncounterCheck? encounterCheck;
    private ArenaTour? tour;
    private float preview;
    internal Waystones? Road;
    private SmokeTest? smoke;
    private MotionReel? reel;
    private EncounterReel? encounters;
    private EffectCheck? effects;
    private Inspector? inspector;
    internal bool Inspecting=>inspector!=null;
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
        if(ActiveSession && !InArena)Road=new(this);
        if(!InArena)WorldAtmosphere=new(this);
        if(InArena)Arena=new(this);
        else {
        Spawn(Role.Varkhen, 0, -2); Spawn(Role.Revenant, 14, -10);
        Spawn(Role.Demon, -15, -32); Spawn(Role.Scourger, 22, -31);
        Spawn(Role.Marksman, -12, -28);
        Spawn(Role.Soldier, -11, -22); Spawn(Role.Soldier, -15, -24);
        Spawn(Role.Soldier, -19, -27); Spawn(Role.Soldier, -18, -21);
        Spawn(Role.Crimson, -16, 0);
        }
        if (OS.GetCmdlineUserArgs().Contains("--inspect-models"))
        {
            var cast = new CharacterBody3D[] { Player, Enemies[0], Enemies[1], Enemies[2], Enemies[4], Enemies[5], Enemies[3] };
            foreach (var e in Enemies) e.Hide();
            for (int i = 0; i < cast.Length; i++) { cast[i].Show(); cast[i].Position = PlainsGenerator.Land((i - 3) * 2, 9); cast[i].Rotation = Y(Pi); }
            Add(this, new OmniLight3D { Position = V(0, 4, 12), LightColor = new("ffdfbd"), OmniRange = 13, LightEnergy = 6 });
            Player.Camera.Position = V(0, 1.79f, 16.7f); Player.Camera.LookAt(V(0, 1.49f, 9));
            Paused = true; return;
        }
        if(!InArena && !OS.GetCmdlineUserArgs().Any(arg=>arg is "--smoke-test" or "--effect-check"))
            Fights=new Encounters(this);
        Add(Add(this, new CanvasLayer{Layer=1}), new HudOverlay { Game = this });
        Input.MouseMode = Arena?.Menu==true?Input.MouseModeEnum.Visible:Input.MouseModeEnum.Captured;
        if (OS.GetCmdlineUserArgs().Contains("--wave-test")) encounterCheck=new(this);
        if(InArena && OS.GetCmdlineUserArgs().Contains("--arena-test"))tour=new(this);
        if(InArena && OS.GetCmdlineUserArgs().Contains("--arena-preview")){preview=1.8f;_Input(new InputEventKey{Pressed=true,Keycode=Key.Enter});}
        if (OS.GetCmdlineUserArgs().Contains("--smoke-test")) smoke = new(this);
        if (OS.GetCmdlineUserArgs().Contains("--effect-check")) effects = new(this);
        if(OS.GetCmdlineUserArgs().Contains("--journal"))_Input(new InputEventKey{Pressed=true,Keycode=Key.J});
        if(OS.GetCmdlineUserArgs().Contains("--inspect-arts"))_Input(new InputEventKey{Pressed=true,Keycode=Key.F8});
        GD.Print($"MagiKill ready | {Props.Count} destructibles | {Enemies.Count} enemies");
    }
    // Finish transient animations and drain managed wrappers while Godot is still active.
    internal void CloseReel()
    {
        if (encounters==null && Arena==null) return;
        encounters=null;
        SetProcess(false);
        SetPhysicsProcess(false);
        SetProcessInput(false);
        Sound.Shutdown();
        GetTree().CreateTimer(.42).Timeout+=()=>
        {
            foreach (var child in GetChildren()) child.QueueFree();
            Enemies.Clear(); Fx=null!; Sound=null!; Player=null!;
            GetTree().CreateTimer(.1).Timeout+=()=>
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GetTree().CreateTimer(.115).Timeout+=()=>GetTree().Quit();
            };
        };
    }
    public void Freeze(float duration) => stop = Max(stop, duration);
    public void Message(string value, float time = 1.2f) { Toast = value; toastTime = time; }
    public override void _Notification(int what)
    {
        if(what==NotificationApplicationFocusOut)Player?.CancelCatchKey();
    }
    public override void _Input(InputEvent e)
    {
        if (encounters != null) { if (e is InputEventKey { Pressed:true, Keycode:Key.Escape }) CloseReel(); return; }
        if (reel != null && e is InputEventKey { Pressed: true, Keycode: Key.Escape }) GetTree().Quit();
        if (Player == null) return;
        if(e is InputEventKey{Pressed:true,Keycode:Key.J or Key.Escape or Key.F8})Player.CancelCatchKey();
        if(inspector!=null)
        {
            if(e is InputEventKey{Pressed:true,Echo:false,Keycode:Key.Escape or Key.F8})
            {
                inspector.Close();inspector=null;GetTree().Paused=false;
                Input.MouseMode=Input.MouseModeEnum.Captured;
            }
            else inspector.InputEvent(e);
            return;
        }
        if(Player.Book.Open)
        {
            if(e is InputEventKey{Pressed:true,Echo:false} selection)
            {
                if(selection.Keycode is Key.J or Key.Escape)
                {
                    Player.Book.Open=false;GetTree().Paused=false;
                    Input.MouseMode=Input.MouseModeEnum.Captured;
                }
                else Player.Book.Edit(selection.Keycode);
            }
            return;
        }
        if(!Paused && Arena?.Handle(e)==true)return;
        if(!Paused && Arena==null && ActiveSession && e is InputEventKey{Pressed:true,Echo:false,Keycode:Key.F6})
        {StartField(true);return;}
        if(!Paused && e is InputEventKey{Pressed:true,Echo:false,Keycode:Key.J or Key.F8} menu)
        {
            Player.Read(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=false});
            GetTree().Paused=true;Input.MouseMode=Input.MouseModeEnum.Visible;
            if(menu.Keycode==Key.J)Player.Book.Open=true;else inspector=new(this);
            return;
        }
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
            if (k.Keycode == Key.F11) { WorldAtmosphere?.CycleFastTravel(); return; }
            if (k.Keycode == Key.M && WorldAtmosphere != null) { WorldAtmosphere.MapOpen = !WorldAtmosphere.MapOpen; return; }
            if (k.Keycode == Key.F12)
            {
                var boss = Player.Target ?? Enemies.Where(e => e.Alive && e.Kind is Role.Varkhen or Role.Revenant or Role.Scourger or Role.Demon)
                    .MinBy(e => e.Position.DistanceSquaredTo(Player.Position));
                if (boss != null && boss.ForcePhaseTwo()) Message($"PRACTICE  ·  {boss.PhaseTitle}", 2.0f);
                return;
            }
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
        if(preview>0 && (preview-=(float)delta)<=0){CloseReel();return;}
        if(tour?.Step()==true)return;
        if(inspector!=null){inspector.Tick((float)delta);return;}
        if(inspector==null && encounters==null && reel==null && Player.Book.Open)return;
        if(quieted && (quietFor-=(float)delta)<=0)RestoreAudio();
        if (encounters != null) { encounters.Tick((float)delta); return; }
        if (reel != null) { reel.Tick((float)delta); return; }
        if (Paused || Arena?.Menu==true) return;
        if (effects != null) { effects.Step(); return; }
        float dt = (float)delta;
        if(Fx.FinalExchange)dt*=.66f;else if(Player.Finishing)dt*=.56f;
        if ((stop -= dt) > 0) return;
        if (smoke != null) { smoke.Step(); return; }
        if ((toastTime -= dt) <= 0) Toast = "";
        if (Player.Hp > 0)
        {
            Arena?.Tick(dt);Player.Tick(dt);
            foreach (var e in Enemies) e.Tick(dt);
        }
        else Player.Fall(dt);
        Fx.Tick(dt);
        WorldAtmosphere?.Tick(dt);
        foreach (var b in Props) b.Tick(dt);
        Fights?.Tick(dt);
        encounterCheck?.Step();
    }
}
