public partial class EnemyKnight
{
    public bool Shielded => wardTime > 0;
    public float Flight { get; private set; }
    public float BladeTime { get; private set; }
    public int AirSteps { get; private set; }
    public int Escapes { get; private set; }
    private int dashQueue, castIndex;
    private float groundWait, wardTime, dashWait, dodgeWait, escapeCharge, biteWait;
    private Vector3 dashVector;
    private Node3D? ward, greatsword;
    private ArcaneSeal? portal;
    private void ClearMagic()
    {
        ward?.QueueFree(); ward=null; wardTime=0;
        greatsword?.QueueFree(); greatsword=null; BladeTime=0;
        portal?.Cancel(); portal=null;
        ReleaseFan(); DismissSpear();
        Flight=0; dashQueue=0;
        if (Hero.Grappler==this) Hero.ReleaseBite(true);
    }
    private void UpdateTimers(float dt)
    {
        pace-=dt; tackleWait-=dt; darkAura-=dt;
        if(GodTime>0)
        {
            GodTime-=dt; arcWait-=dt;
            if(GodTime<.0001f) { GodTime=0; Rig.Halo.LightEnergy=0; DismissSpear(); }
            else
            {
                Rig.Halo.LightEnergy=5.3f+1.8f*Cos(GodTime*34);
                game.Fx.GodAura(Rig,Chest,arcWait<=0);
                if(arcWait<=0)arcWait=.078f;
            }
        }
        if(SpearTime>0)
        {
            if((SpearTime-=dt)<.0001f)
            {
                game.Fx.Sparks(Rig.RightFist,"7eeaff",24);
                DismissSpear();
            }
        }
        else if(lastSpear!=null && (fetchClock+=dt)>10)
        {
            // If geometry makes a thrown spear unreachable, resume the normal rotation.
            DismissSpear();
        }
        dodgeWait-=dt; dashWait-=dt; biteWait-=dt; groundWait-=dt;
        if(escapeCharge>0 && (escapeCharge-=dt)<=0) Escapes=0;
        if(wardTime>0 && (wardTime-=dt)<=0) { ward?.QueueFree(); ward=null; }
        if(BladeTime>0 && (BladeTime-=dt)<=0)
        {
            game.Fx.Sparks(greatsword!.GlobalPosition,"a595ff",18);
            greatsword.QueueFree(); greatsword=null; BladeTime=0;
        }
        if(Flight>0)
        {
            Flight=Max(0,Flight-dt);
            if(Flight<.0001f) { Flight=0; groundWait=5; dashQueue=0; }
        }
    }
    private bool EscapeRifle(Vector3 dir)
    {
        if(Escapes>=3 || escapeWait>0 || !Clear) return false;
        foreach(float angle in new[]{.4f,-.4f,1.1f,-1.1f})
        {
            var end=Warp.Destination(this,capsule,Position-dir.Rotated(Vector3.Up,angle)*5.6f);
            if(Flat(end-Position).Length()<1.8f) continue;
            game.Fx.Shadow(Rig,Position,end,false); Position=end;
            Begin("EscapeStep"); Warps++; Escapes++; escapeWait=.88f; escapeCharge=9;
            return true;
        }
        return false;
    }
    internal static bool DodgeRollSucceeds(bool elemental,float roll) => roll < (elemental ? .20f:.40f);
    private bool Slip(Vector3 dir, bool elemental)
    {
        if(dodgeWait>0 || Action is "ForgeGreatsword" or "RainingSpears" || !DodgeRollSucceeds(elemental,game.Rng.Randf())) return false;
        var side=Flat(dir).Normalized().Cross(Vector3.Up);
        foreach(float sign in new[]{1f,-1f})
        {
            var end=Warp.Destination(this,capsule,Position+side*sign*2.04f);
            if(Flat(end-Position).Length()<1.1f)continue;
            game.Fx.Teleport(Rig,Position,end,false); Position=end;
            Begin("SlipStep"); Warps++;dodgeWait=.26f; return true;
        }
        return false;
    }
    private Vector3 MagePlan(float d, Vector3 dir)
    {
        if(Flight==0 && groundWait<=0 && d<22 && Clear)
        {
            Flight=10; AirSteps=0; dashWait=.54f;
            game.Fx.Rune(Position+Y(.08f),Vector3.Up,3,.45f,"ff2742");
        }
        if(Flight>.28f && dashWait<=0 && (d<8 || !Clear || dashQueue>0))
        {
            if(dashQueue==0) dashQueue=game.Rng.RandiRange(1,4);
            var lateral=dir.Cross(Vector3.Up)*(AirSteps%2==0 ? 1:-1);
            dashVector=(lateral-dir*.54f).Normalized();
            dashQueue--; AirSteps++; dashWait=dashQueue==0 ? 2.7f:.21f;
            Begin("AirDash"); game.Fx.Shadow(Rig,Position,Position+dashVector*4.2f,false);
            return default;
        }
        if(!Clear || d>19) return (Clear ? dir:dir.Rotated(Vector3.Up,.95f))*3.9f;
        if(recovery<=0 && dashQueue==0)
        {
            Begin((castIndex++%5) switch { 0=>"CrimsonWard", 1 or 3=>"CrimsonFire", _=>"WindSlice" });
            return default;
        }
        return d<6 ? -dir*2.58f : dir.Cross(Vector3.Up)*1.28f;
    }
    private void GiveWard()
    {
        ward?.QueueFree();
        var mat=Mat("ff143e",.24f,.18f);
        mat.Transparency=BaseMaterial3D.TransparencyEnum.Alpha;
        mat.AlbedoColor=new Color("eb183b40"); mat.EmissionEnabled=true; mat.Emission=new Color("881833");
        ward=Oval(Rig.Root,mat,Y(.96f),V(.94f,1.18f,.94f));
        game.Fx.Rune(Chest+Front*.78f,Front,1.65f,.45f,"ff235d");
        wardTime=3;
    }
    private float Vertical(float dt)
    {
        float height=0;
        if(Kind==Role.Crimson && Flight>0)
            height=4.15f*SmoothStep(0,.68f,10-Flight)*SmoothStep(0,.58f,Flight);
        if(Action=="ForgeGreatsword")
            height=2.84f*SmoothStep(.17f,.58f,Elapsed)*(1-SmoothStep(1.12f,1.44f,Elapsed));
        if(Action=="ForgeGreatsword" && Elapsed>=1.39f && !IsOnFloor()) return -15;
        if(Action=="SkyTackle")
            height=Elapsed<.42f ? .96f*Sin(Pi*Elapsed/.42f) : .61f*Sin(Pi*Clamp((Elapsed-.42f)/.49f,0,1));
        if(height>.01f)
            return Clamp((PlainsGenerator.Ground(Position.X,Position.Z)+height-Position.Y)/dt,-12,12);
        return IsOnFloor() ? -.45f : Velocity.Y-22*dt;
    }
    private Vector3 VariantMove(string move,float before,float dt,float speed)
    {
        bool At(float key)=>before<key && Elapsed>=key;
        if(move is "SkyTackle" or "Feint" or "StaffCombo" or "DashStaff")return BeastMove(move,before,dt);
        ArmamentEvents(move,before);
        if (Action!=move) return default;
        if (move is "SwordTrinity" or "SpearTrinity" or "SpearFlurry" or "Attack5_Eclipse" or "ForgeGreatsword")
            speed=Min(speed,Max(0,(ToHero.Length()-1.22f)/dt));
        switch(move)
        {
            case "SwiftArts":
                if(At(.23f) || At(.54f) || At(.87f))Hit(2.47f,Elapsed>.73f?9:6,Rig.RightFist);
                if(Action==move)game.Fx.Slash(lastTip,Rig.RightFist+Front*.83f,Rig.RightFist,true);
                lastTip=Rig.RightFist+Front*.83f;
                speed=Min(speed,Max(0,(ToHero.Length()-1.04f)/dt));
                break;
            case "BiteLaunch":
                speed=Min(speed,Max(0,(ToHero.Length()-.81f)/dt));
                if(At(.395f) && ToHero.Length()<1.43f && Clear && Hero.Catch(this))
                { Begin("BiteHold"); return default; }
                break;
            case "BiteHold": return default;
            case "CrimsonWard": if(At(.31f)) GiveWard(); break;
            case "WindSlice":
            case "CrimsonFire":
                if(At(move=="WindSlice"?.39f:.49f))
                {
                    var hand=Rig.RightFist;
                    game.Fx.CrimsonCast(hand,Hero.Chest,move=="WindSlice"); Shots++;
                }
                break;
            case "AirDash": return dashVector*((SmoothStep(0,.19f,Elapsed)-SmoothStep(0,.19f,before))*4.2f/dt);
            case "AstralCleave":
                if(At(.57f) && BladeTime>0) { Hit(4.13f,24,Rig.RightFist+Front*1.97f); game.Fx.Cone(Rig.RightFist,Front); }
                break;
        }
        return Front*speed;
    }
}
