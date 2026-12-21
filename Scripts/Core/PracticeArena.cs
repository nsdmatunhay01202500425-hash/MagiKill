public partial class GameRoot
{
    internal PracticeArena? Arena;
    private static bool? useArena;
    internal bool InArena=>useArena??OS.GetCmdlineUserArgs().Contains("--arena");
    internal void StartField(bool arena)
    {
        if(arena && !InArena)PracticeArena.Setup();
        useArena=arena;
        GetTree().Paused=false;
        Engine.TimeScale=1;
        Callable.From(()=>GetTree().ReloadCurrentScene()).CallDeferred();
    }
    public override void _Process(double dt)
    {
        if(Arena!=null && !Paused && !Inspecting && !Player.Book.Open)
            Arena.Fly((float)(dt/Engine.TimeScale));
    }
}
public sealed class PracticeArena
{
    private static readonly (Role role,string title,string skills)[] roster=[
        (Role.Varkhen,"Varkhen","ScarletSeven CrimsonWave Attack1_HeavySlash Attack2_DoubleSweep Attack3_OverheadSlam Attack4_ThrustLunge Attack5_Eclipse VaultBreaker SkyReaver WolfReturn AuraCharge"),
        (Role.Revenant,"Grim Knight","MagicBarrage MartialCombo SummonSpearFromSpace RainingSpears ForgeGreatsword TeleportPunch SpinKickCombo HandSignCast EnhancedMagicPunch Roundhouse FlyingKnee SupermanPunch LiverStrike SpinningBackfist"),
        (Role.Scourger,"Scourger","SkyTackle DashStaff StaffCombo Plunge_Attack Rear_Attack Attack3_WhirlwindCleave GreenAuraSurge"),
        (Role.Crimson,"Crimson Magus","CrimsonFire WindSlice CrimsonWard"),
        (Role.Demon,"King’s Demon","CastRedOrb CastBloodArrows Tether Grasp BoneArmor BlinkEscape"),
        (Role.Soldier,"Cursed Soldier","SwiftArts Attack1_SlashCombo Attack2_LungingCleave Slash Parry"),
        (Role.Marksman,"Undead Marksman","AimFire BayonetStab")
    ];
    private static readonly float[] rates=[1,.5f,.25f,.1f];
    private static readonly int[] ranges=[2,4,7,12,18];
    internal static void Setup()=>started=false;
    private static int selected,skill=1,range,rate;
    private static bool aggressive=true,immortal=true,overlay=true,started;
    private readonly GameRoot game;
    private readonly Camera3D fly;
    internal readonly EnemyKnight Rival;
    private float yaw,pitch,next=.78f;
    private bool repeat;
    internal int Row;
    internal bool Menu,Free;
    internal bool Inspect=>overlay;
    internal string Move=>moves[skill];
    internal bool Restricted=>!aggressive||skill!=0;
    internal bool Idle=>!aggressive;
    private string[] moves=[];
    internal string[] Values=>[roster[selected].title,Move==""?"Adaptive AI":Pretty(Move),ranges[range]+" m",
        aggressive?"Active":"Passive",immortal?"Immortal":"Mortal",rates[rate].ToString("0.##")+"×",overlay?"Visible":"Hidden","Summon","Return to the plains"];
    internal static string Pretty(string move)=>System.Text.RegularExpressions.Regex.Replace(move.Replace("_"," "),"([a-z0-9])([A-Z])","$1 $2");
    private void ListMoves()
    {
        var r=roster[selected];
        var list=r.skills.Split(' ').Select(x=>x.Replace("_Attack"," Attack")).ToList();
        if(r.role!=Role.Demon && EnemyKnight.Legends.TryGetValue(r.role,out var legends))list.AddRange(legends);
        moves=["",..list.Distinct()];
    }
    public PracticeArena(GameRoot g)
    {
        game=g;ListMoves();
        Rival=new();Rival.Spawn(g,PlainsGenerator.Land(0,9-ranges[range]),roster[selected].role);
        g.Player.EnablePractice();g.Player.Mortal=!immortal;
        g.Player.Target=Rival;
        fly=Add(g,new Camera3D{Near=.035f,Far=165,Fov=54});
        Engine.TimeScale=rates[rate];
        oldRole=selected;oldSkill=skill;oldRange=range;
        if(!started)Open();
    }
    private void Open()
    {
        Menu=true;game.GetTree().Paused=true;
        game.Player.ClearInput();Input.MouseMode=Input.MouseModeEnum.Visible;
    }
    private void Close()
    {
        Menu=false;game.GetTree().Paused=false;
        Input.MouseMode=Input.MouseModeEnum.Captured;
        game.Player.Mortal=!immortal;Engine.TimeScale=rates[rate];
    }
    private int oldRole,oldSkill,oldRange;
    private void Select(int direction)
    {
        int Cycle(int n,int size)=>(n+size+direction)%size;
        switch(Row)
        {
            case 0:selected=Cycle(selected,roster.Length);skill=1;ListMoves();break;
            case 1:skill=Cycle(skill,moves.Length);break;
            case 2:range=Cycle(range,ranges.Length);break;
            case 3:aggressive=!aggressive;break;
            case 4:immortal=!immortal;break;
            case 5:rate=Cycle(rate,rates.Length);break;
            case 6:overlay=!overlay;break;
        }
    }
    internal bool Handle(InputEvent e)
    {
        if(e is InputEventMouseMotion mouse && Free && !Menu)
        {
            yaw-=mouse.Relative.X*.003f;pitch=Clamp(pitch-mouse.Relative.Y*.003f,-1.52f,1.52f);
            fly.Rotation=V(pitch,yaw,0);
        }
        if(e is not InputEventKey{Pressed:true,Echo:false} key)return Menu||Free;
        var k=key.Keycode;
        if(Menu)
        {
            if(k is Key.Up or Key.Down)Row=(Row+(k==Key.Up?8:1))%9;
            if(k is Key.Left or Key.Right)Select(k==Key.Left?-1:1);
            if(k is Key.Enter or Key.KpEnter)
            {
                if(Row==8){game.StartField(false);return true;}
                if(!started && oldRole==selected && oldRange==range){started=true;Close();}
                else {started=true;game.StartField(true);}
            }
            if(k is Key.Escape or Key.F6)
            {
                selected=oldRole;skill=oldSkill;range=oldRange;ListMoves();started=true;Close();
            }
            return true;
        }
        switch(k)
        {
            case Key.F6:oldRole=selected;oldSkill=skill;oldRange=range;Open();return true;
            case Key.F7:
                if(!Rival.Alive||game.Player.Hp<=0||Move=="")game.StartField(true);
                else { repeat=true;next=0;game.Message("Drill queued"); }
                return true;
            case Key.F4: game.Player.Replenish();Rival.Replenish();game.Message("Cooldowns reset");return true;
            case Key.F9:
                Free=!Free;game.Player.ClearInput();
                if(Free)
                {
                    fly.Transform=game.Player.Camera.Transform;fly.Current=true;
                    yaw=fly.Rotation.Y;pitch=fly.Rotation.X;
                }
                else game.Player.Camera.Current=true;
                return true;
            case Key.F10:rate=(rate+1)%rates.Length;Engine.TimeScale=rates[rate];return true;
            case Key.F3:overlay=!overlay;return true;
            case Key.F2:aggressive=!aggressive;return true;
            case Key.F5:game.StartField(true);return true;
        }
        return Free&&k!=Key.Escape;
    }
    internal void Fly(float dt)
    {
        if(!Free||Menu)return;
        float Axis(Key a,Key b)=>(Input.IsKeyPressed(a)?1:0)-(Input.IsKeyPressed(b)?1:0);
        var aim=V(Axis(Key.D,Key.A),Axis(Key.E,Key.Q),Axis(Key.S,Key.W));
        fly.Position+=fly.Basis*aim.Normalized()*dt*(Input.IsKeyPressed(Key.Shift)?11:3.8f);
    }
    internal void Tick(float dt)
    {
        var e=Rival;
        if(!e.Alive||Move=="")return;
        if(e.Action!=""||e.ArmedSequence||game.Player.Grappler!=null){next=1.15f;return;}
        if(!repeat && (!aggressive || (next-=dt)>0))return;
        next=1.15f;repeat=false;e.Begin(Move);
    }
    internal string Status=>$"{(Free?"FREE CAMERA":aggressive?"ACTIVE":"PASSIVE")}    {rates[rate]:0.##}×    /    {(Move==""?"Adaptive":Pretty(Move))}";
}
public partial class PlayerController
{
    internal bool Mortal;
    internal void ClearInput()
    {
        keys.Clear();left=right=lockPressed=guardHeld=queued=false;Parry.Reset();CancelCatchKey();
    }
    internal void Replenish()
    {
        Array.Clear(Book.Rest);Mana=Stamina=100;Aura.Refill();Blinks.Tick(10);
        Cylinder=new(game.Spells);miss=shot=Exhaustion=regenWait=0;awakened=false;pendingWarp=null;
        AwakeningReset();
    }
}
public partial class EnemyKnight
{
    internal bool ArmedSequence=>lastSpear!=null || BladeTime>0 || GodTime>0;
    internal void Replenish()
    {
        leanWait=guardWait=escapeWait=evadeRest=boostWait=blinkWait=summonRest=catchRest=dodgeWait=tackleWait=biteWait=dashWait=groundWait=0;
        Escapes=Chain=0;nextLegend=escapeCharge=recovery=0;
        ResetPhaseTwo();
    }
}
