public partial class EnemyKnight
{
    private Node3D? staff;
    private Vector3 dashAxis,oldPoint;
    private bool tacklePassed;
    private float tackleWait,pace;
    private string lastHunt="";
    private Vector3 Hunt(float d,Vector3 dir,bool clear)
    {
        if (!clear) return dir.Rotated(Vector3.Up,1.06f)*4.7f;
        if (pace>0) return dir.Cross(Vector3.Up)*3.9f*(pattern%2==0?1:-1);
        if (d>10 || (Chain>0 && blinkIdle<1 && d>5)) return dir*(Infused?8.7f:4.3f);
        var options=new List<string>{"DashStaff","Feint"};
        if (d<=6.8f)options.Add("Plunge Attack");
        if (d<=4.9f && tackleWait<=0) options.Add("SkyTackle");
        if (d<=3.35f) options.AddRange(["StaffCombo","Rear Attack","Attack3_WhirlwindCleave"]);
        options.Remove(lastHunt);
        string move=options[game.Rng.RandiRange(0,options.Count-1)];
        if (lastHunt=="DashStaff" && d<3.3f && game.Rng.Randf()<.68f) move="StaffCombo";
        lastHunt=move; pattern++;
        if(move=="Feint")pace=game.Rng.RandfRange(.61f,1.04f);
        if(move=="SkyTackle")tackleWait=11;
        Begin(move); return default;
    }
    private Vector3 BeastMove(string move,float before,float dt)
    {
        bool At(float t)=>before<t && Elapsed>=t;
        Vector3 Rush(float speed)
        {
            if(At(.13f) || At(.43f))game.Fx.Sparks(Chest,"19ff6e",13);
            game.Fx.Emerald(Rig);
            return dashAxis*Min(speed,Max(0,(ToHero.Dot(dashAxis)-1.18f)/dt));
        }
        switch(move)
        {
            case "Feint": return Front*(Elapsed<.13f?4.6f:-2.6f);
            case "DashStaff":
                if(At(.1f)) { dashAxis=Front;game.Fx.Shadow(Rig,Position,Position+Front*Min(8,ToHero.Length()),true); }
                if(Elapsed is >=.1f and <.41f)return Rush(32);
                if(At(.41f))Hit(3.35f,12,Rig.At("ClawAnchor_R"));
                break;
            case "StaffCombo":
                if(At(.215f)||At(.512f)||At(.825f))
                    Hit(3.46f,Elapsed>.8f?11:6,Rig.At("ClawAnchor_R"),light:Elapsed<.8f);
                return Front*Min(1.8f,Max(0,(ToHero.Length()-1.33f)/dt));
            case "SkyTackle":
                if(Elapsed<.38f)return -Front*11.2f;
                if(At(.43f))
                {
                    tacklePassed=false; dashAxis=ToHero.Normalized(); Rotation=Y(Heading(dashAxis));
                    game.Fx.Shadow(Rig,Position,Hero.Position,true);
                    game.Sound.Play(Cue.Swing);
                }
                if(Elapsed is >=.43f and <.858f)
                {
                    if(!tacklePassed && ToHero.Length()<=1.57f && Clear)
                    {
                        tacklePassed=true;
                        if(Hero.Mount(this)) { Begin("MountStrike"); Ride(); return default; }
                    }
                    return dashAxis*26;
                }
                break;
        }
        return default;
    }
    private void StaffPose()
    {
        bool mount=Action=="MountStrike";
        if(Rig.Model.Sockets.TryGetValue("Object_142",out var axe))
            axe.Visible=!mount && Action is not ("DashStaff" or "StaffCombo");
        if(!mount && Action is not ("DashStaff" or "StaffCombo"))
        { staff?.Hide();return; }
        if(staff==null)
        {
            staff=Pivot(Rig.Root,default);
            Tube(staff,Mat("132923",.76f),Y(-1.04f),Y(1.81f),.051f);
            for(int i=-1;i<=1;i+=2)
            {
                float h=i==1?1.74f:-.99f;
                Tube(staff,Glow("0a8a3c",2),Y(h-.16f),Y(h+.16f),.084f);
                Tube(staff,Glow("19ff6e",3),Y(h),Y(h+.43f*i),.122f,.004f,5);
            }
        }
        var grip=Rig.At("ClawAnchor_R");
        var side=Front.Cross(Vector3.Up);
        float t=Elapsed;
        float angle=2.06f-4.12f*SmoothStep(.077f,.35f,Action=="DashStaff"?t-.195f:t);
        var dir=Front.Rotated(Vector3.Up,angle);
        if(Action=="StaffCombo" && t>.35f)
            dir=Front.Rotated(Vector3.Up,-2.06f*(1-SmoothStep(.35f,.486f,t)))+Y(-.07f+1.5f*SmoothStep(.53f,.69f,t)-2.34f*SmoothStep(.69f,.84f,t));
        if(mount)
        {
            float down=SmoothStep(.17f,.397f,Hero.StrikePhase);
            var end=Hero.Position+Y(.25f)+Front*.48f+side*(Hero.Answered%2==0?.11f:-.11f);
            dir=(Front*.35f+Y(1)).Lerp((end-grip).Normalized(),down);
            staff.Scale=V(1,Lerp(1,grip.DistanceTo(end)/2.17f,down),1);
        }
        else staff.Scale=Vector3.One;
        staff.GlobalPosition=grip;
        var scale=staff.Scale;
        staff.GlobalBasis=new Basis(new Quaternion(Vector3.Up,dir.Normalized()));
        staff.Scale=scale;
        var tip=staff.ToGlobal(Y(2.17f));
        if(staff.Visible && oldPoint.DistanceTo(tip)<3)game.Fx.Slash(oldPoint,tip,grip,true,"19ff6e");
        oldPoint=tip; staff.Show();
    }
    private int lastBeat=-1;
    private void Ride()
    {
        if(Hero.Grappler!=this) { Dismount(false); return; }
        Velocity=default;
        Rig.Root.GlobalPosition=Hero.Position-Front*.18f+Y(.075f);
        if(lastBeat!=Hero.Answered)
        {
            lastBeat=Hero.Answered;
            Rig.Model.Play("MountStrike",0,1,true);
        }
        Rig.Model.Player.Seek(Hero.StrikePhase,true);
        Rig.Model.Sync(); StaffPose();
    }
    internal void Dismount(bool success)
    {
        Rig.Root.Transform=Transform3D.Identity; staff?.Hide();
        if(Rig.Model.Sockets.TryGetValue("Object_142",out var axe))axe.Show();
        lastBeat=-1;
        if(!Alive)return;
        var goal=Warp.Destination(this,capsule,Position-Front*(success?2.96f:1.12f));
        Position=goal; Velocity=default;
        Stagger(success?1.38f:.55f);
        if(success) Strain(51);
    }
}

public partial class PlayerController
{
    public const float Beat=3.7f/9;
    public bool Mounted => Grappler?.Kind==Role.Scourger;
    public float StrikePhase=>Clamp(3.7f-TimeLeft-Answered*Beat,0,Beat);
    public bool Responded {get; private set;}
    private float jerk;
    internal bool Mount(EnemyKnight beast)
    {
        if(Grappler!=null || Hp<=0 || Invincible || blinkSafe>0 || !beast.Alive)return false;
        Grappler=beast; TimeLeft=3.7f; Answered=Correct=0; Responded=false; jerk=0;
        Broken=attack=stun=roll=0; pendingWarp=null; guardHeld=queued=Aiming=false;
        ClearGuardMotion(); Parry.Reset(); Cylinder.Cancel(); Shake(.119f);
        keys.Clear(); left=right=lockPressed=false;
        Rotation=Y(Heading(beast.Position-Position));
        for(int i=0;i<9;i++)Prompts[i]="WASD"[game.Rng.RandiRange(0,3)];
        Array.Clear(Matches);game.Sound.Play(Cue.Impact);
        return true;
    }
    private void MountedTick(float dt)
    {
        var beast=Grappler!;
        if(!beast.Alive || beast.Action!="MountStrike") { FreeMount(false);return; }
        TimeLeft-=dt;
        if(StrikePhase>=Beat-.0001f)
        {
            beast.Strikes++;
            if(Matches[Answered]) { Correct++; game.Sound.Play(Cue.Slip); }
            else
            {
                Hp=Max(0,Hp-5); Shake(.094f);
                game.Fx.Sparks(Position+Y(.28f),"ff3925",13);
                game.Sound.Play(Cue.Impact);
            }
            game.Fx.Mist(Position);
            Answered++; Responded=false;
            if(Answered==9 || Hp<=0) { FreeMount(true);return; }
        }
        Velocity=default; travel=default;
        rig.Gun.Hide();rig.Sword.Hide();
        rig.Model.Play("BraceBite",dt);
        var side=Forward.Cross(Vector3.Up);
        float duck=Matches[Answered]?SmoothStep(.06f,Beat,StrikePhase)*jerk:0;
        rig.Root.Position=Vector3.Forward*1.1f+Y(.25f)+Vector3.Right*duck*.34f;
        rig.Root.Rotation=V(Pi/2,duck*.19f,duck*.17f);
        var look=Position+Y(.82f);
        var cam=look-side*2.84f-Forward*1.64f-Y(.086f);
        var wall=DamageSystem.Ray(this,look,cam,3);
        Camera.Position=wall.Body==null?cam:wall.Point.Lerp(look,.09f);
        Camera.Fov=53; Camera.LookAt(look);
    }
    private void FreeMount(bool finished)
    {
        var beast=Grappler!; Grappler=null;TimeLeft=0;
        rig.Root.Transform=Transform3D.Identity;
        bool won=finished && Correct>=5 && Hp>0;
        beast.Dismount(won);
        if(!finished || Hp<=0)return;
        roll=.62f; rollDir=-Forward; Rotation=Y(Heading(rollDir));
        game.Message(won?"KICK FREE    /    POSTURE HIT":"ROLL FREE",.92f);
    }
}
