public partial class EnemyKnight
{
    private Node3D? staff;
    internal Node3D? SpearArt=>staff;
    private Vector3 recallPoint;
    private Vector3 dashAxis,oldPoint;
    private bool tacklePassed;
    private float tackleWait,pace;
    private string lastHunt="";
    private Vector3 Hunt(float d,Vector3 dir,bool clear)
    {
        if (!clear) return dir.Rotated(Vector3.Up,1.06f)*4.7f;
        if (pace>0) return dir.Cross(Vector3.Up)*3.9f*(pattern%2==0?1:-1);
        if (d>10 || (Chain>0 && blinkIdle<1 && d>5)) return dir*(Infused?8.7f:4.3f);
        var options=new List<string>{"DashStaff"};
        if (d<=6.8f)options.Add("Plunge Attack");
        if (d<=4.9f && tackleWait<=0) options.Add("SkyTackle");
        if (d<=3.35f) options.AddRange(["StaffCombo","Rear Attack","Attack3_WhirlwindCleave"]);
        if(options.Count>1)options.Remove(lastHunt);
        string move=options[game.Rng.RandiRange(0,options.Count-1)];
        if (lastHunt=="DashStaff" && d<3.3f && game.Rng.Randf()<.68f) move="StaffCombo";
        lastHunt=move; pattern++;
        if(game.Rng.Randf()<.31f)pace=game.Rng.RandfRange(.61f,1.04f);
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
                    if(!tacklePassed && ToHero.Length()<=1.57f && Abs(Chest.Y-Hero.Chest.Y)<1.54f && Clear)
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
            axe.Hide();
        staff??=Primal.Make(Rig.Root);
        var grip=Rig.At("ClawAnchor_R");
        var side=Front.Cross(Vector3.Up);
        float t=Elapsed;
        float angle=2.06f-4.12f*SmoothStep(.077f,.35f,Action=="DashStaff"?t-.195f:t);
        var dir=Front.Rotated(Vector3.Up,angle);
        if(Action=="StaffCombo" && t>.35f)
            dir=Front.Rotated(Vector3.Up,-2.06f*(1-SmoothStep(.35f,.486f,t)))+Y(-.07f+1.5f*SmoothStep(.53f,.69f,t)-2.34f*SmoothStep(.69f,.84f,t));
        if(!mount && Action is not ("DashStaff" or "StaffCombo"))
        {
            dir=Action switch{
                "Parry"=>side+Y(.28f),
                "Attack3_WhirlwindCleave" or "Cyclone"=>Front.Rotated(Vector3.Up,t*11)+Y(.08f),
                "Plunge Attack" or "PredatorVault"=>Front*.28f-Y(1),
                "Impale" or "WildHunt"=>Front+Y(.06f),
                "Recall"=>Front,
                _=>-Front+side*.34f-Y(.29f)
            };
            if(Action=="Recall" && t is >.43f and <1.35f)
            {
                float u=(t-.43f)/.92f;
                grip=grip.Lerp(recallPoint,Sin(Pi*u));
                dir=Front.Rotated(Vector3.Up,Pi*SmoothStep(.43f,.62f,u));
            }
            if(Action=="Parry")grip+=Front*.27f;
        }
        if(mount)
        {
            float down=SmoothStep(.228f,.4f,Hero.StrikePhase);
            float lane=Hero.CurrentPrompt switch { 'A'=>-.19f,'D'=>.19f,'W'=>.05f,_=>-.04f };
            float height=Hero.CurrentPrompt switch { 'W'=>.56f,'S'=>.41f,_=>.27f };
            var end=Hero.Position+Y(height)+Front*(Hero.CurrentPrompt=='S'?.26f:.51f)+side*lane;
            // Slide the shaft through the grip. The head stays below the fist throughout recovery.
            float lift=SmoothStep(0,.16f,Hero.StrikePhase)*(1-down);
            var target=end+Y((.84f+.09f*(Hero.Answered%3))*lift)-Front*.18f*lift+
                side*((Hero.Answered%2==0?.29f:-.33f)*lift);
            // A sliding grip follows the shaft while its tip stays on the chosen lane.
            // Derive the shaft from the animated claw instead of forcing the weapon pivot into the palm.
            Vector3 hand=grip;
            dir=(target-hand).Normalized();
            if(dir.IsZeroApprox())dir=-Vector3.Up;
            grip=target-dir*2.17f;
            float seat=Clamp(hand.DistanceTo(target)*.46f,.14f,.48f);
            Rig.MotionRig.AimOffhand(hand+dir*seat,true);
        }
        if(Action is "Parry" or "Impale" or "StaffCombo")
            Rig.MotionRig.AimOffhand(grip+dir.Normalized()*(.38f+.112f*Sin(Elapsed*9)),true);
        staff.Scale=Vector3.One;
        staff.GlobalPosition=grip;
        var scale=staff.Scale;
        staff.GlobalBasis=new Basis(new Quaternion(Vector3.Up,dir.Normalized()));
        staff.Scale=scale;
        var tip=staff.ToGlobal(Y(2.17f));
        if(Infused || Action is "DashStaff" or "StaffCombo" or "Recall" or "Cyclone")
            game.Fx.SpearFire(tip,grip);
        if(Action!="" && staff.Visible && oldPoint.DistanceTo(tip)<3)
        {
            if(mount)game.Fx.Line(oldPoint,tip,"36ff8b",.015f,.063f);
            else game.Fx.Slash(oldPoint,tip,grip,true,"19ff6e");
        }
        oldPoint=tip; staff.Visible=staff!=loan;
    }
    private int lastBeat=-1;
    private float shoveTime;
    private Vector3 shoveOrigin;
    private void Shove(float dt)
    {
        if(shoveTime<=0)return;
        float before=.46f-shoveTime;
        shoveTime=Max(0,shoveTime-dt);
        float u=.46f-shoveTime;
        float progress=SmoothStep(.104f,.437f,u);
        if(before<.14f && u>=.14f)
        {
            game.Fx.Sparks(shoveOrigin+Y(.89f),"7befbd",12);
            game.Sound.Play(Cue.Impact,.72f);
        }
        Rig.Root.GlobalPosition=shoveOrigin.Lerp(Position,progress)+Y(.42f*Sin(Pi*progress));
        Rig.Root.Rotation=V(.31f*Sin(Pi*progress),0,-.17f*Sin(Pi*progress));
        if(shoveTime<=0){ Rig.Root.Transform=Transform3D.Identity;game.Fx.Mist(Position); }
    }
    private void Ride()
    {
        if(Hero.Grappler!=this) { Dismount(false); return; }
        Velocity=default;
        float recoil=Sin(Pi*Hero.StrikePhase/PlayerController.Beat);
        float bias=Hero.CurrentPrompt switch { 'A'=>-1,'D'=>1,'W'=>.41f,_=>-.36f };
        float shift=Sin(Tau*(Hero.Answered+Hero.StrikePhase/PlayerController.Beat)/3);
        Rig.Root.GlobalPosition=Hero.Position-Front*(.13f+.08f*recoil)+Y(.047f*recoil);
        Rig.Root.Rotation=V(.045f*(1-recoil),.12f*shift,.12f*bias*recoil);
        if(lastBeat!=Hero.Answered)
        {
            lastBeat=Hero.Answered;
            Rig.Model.Play("MountStrike",0);
        }
        Rig.Model.Player.Advance(1.0/60);
        Rig.Model.Player.Seek(Hero.StrikePhase,true);
        Rig.Model.Sync(); StaffPose();
    }
    internal void Dismount(bool success)
    {
        shoveOrigin=Rig.Root.GlobalPosition;
        Rig.Root.Transform=Transform3D.Identity; staff?.Hide();
        if(Rig.Model.Sockets.TryGetValue("Object_142",out var axe))axe.Hide();
        lastBeat=-1;
        if(!Alive)return;
        var goal=Warp.Destination(this,capsule,Position-Front*(success?2.96f:1.12f));
        Position=goal; Velocity=default;
        Stagger(success?1.38f:.55f);
        if(success)
        {
            Strain(51);shoveTime=.46f;
            Rig.Root.GlobalPosition=shoveOrigin;
        }
    }
}

public partial class PlayerController
{
    public const float Beat=3.7f/9;
    public bool Mounted => Grappler?.Kind==Role.Scourger;
    public float StrikePhase=>Clamp(3.7f-TimeLeft-Answered*Beat,0,Beat);
    public bool Responded {get; private set;}
    private Vector4 dodge;
    private bool kickFree;
    private Key response;
    internal bool Mount(EnemyKnight beast)
    {
        if(Grappler!=null || Hp<=0 || Invincible || blinkSafe>0 || !beast.Alive)return false;
        Grappler=beast; TimeLeft=3.7f; Answered=Correct=0; Responded=false; dodge=default;response=Key.None;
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
            game.Fx.Footfall(Position+(-Forward)*.48f,Forward*5);
            Answered++; Responded=false;response=Key.None;
            if(Answered==9 || Hp<=0) { FreeMount(true);return; }
        }
        Velocity=default; travel=default;
        rig.Gun.Hide();rig.Sword.Hide();
        rig.Model.Play("PinnedGuard",dt);
        var side=Forward.Cross(Vector3.Up);
        Vector4 want=response switch {
            Key.W=>new(1,0,0,0), Key.A=>new(0,1,0,0), Key.S=>new(0,0,1,0), Key.D=>new(0,0,0,1),_=>default
        };
        dodge=dodge.Lerp(want,1-Exp(-dt*(Responded?29:15)));
        float beat=StrikePhase/Beat;
        float kick=Answered==8 && Correct>=4 && Matches[8]?.32f*SmoothStep(.55f,1,beat):0;
        rig.Root.Position=Vector3.Forward*1.09f+Y(.205f);
        rig.Root.Rotation=V(Pi/2,0,0);
        rig.MotionRig.Struggle(dodge,Answered+beat,Sin(Pi*beat),kick);
        var look=Position+Y(.91f);
        var cam=look-side*3.33f-Forward*1.88f+Y(.27f);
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
        kickFree=won;
        roll=.62f; rollDir=-Forward; Rotation=Y(Heading(rollDir));
        game.Message(won?"KICK FREE    /    POSTURE HIT":"ROLL FREE",.92f);
    }
}
