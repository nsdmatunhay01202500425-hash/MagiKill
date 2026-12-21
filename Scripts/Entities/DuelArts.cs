public partial class EnemyKnight
{
    private float evadeRest, summonRest;
    private Vector3 escapeAxis;
    private int footChoice, lanceBeat;
    private bool counterRollPending;
    internal bool SpatialMode => Kind==Role.Revenant && SpearTime>0 && GodTime<=0;
    internal bool Elusive => Action=="EvadeRoll" && Elapsed is >=.07f and <.45f;
    internal static bool ExtraSummon(float d,float roll)=>d is >=2.7f and <9 && roll<.32f;
    private bool TryFootwork(float d)
    {
        if(Action!="" || evadeRest>0 || Shielded || Flight>0 || GodTime>0 || BladeTime>0 ||
            SpearTime>0 || !Clear || d>4.65f || Hero.Grappler!=null)return false;
        bool pressure=d<1.25f && recovery>0;
        if(!pressure && !(Hero.IncomingSlash && d<3.18f) && !(Hero.Aiming && Hero.Target==this))return false;
        evadeRest=.64f;
        float odds=Kind switch {Role.Varkhen=>.15f,Role.Revenant=>.20f,_=>pressure?.48f:.34f};
        if(game.Rng.Randf()>=odds)return false;
        return StepAway(pressure || game.Rng.Randf()<.43f);
    }
    internal bool StepAway(bool back,bool counter=false)
    {
        var face=ToHero.Normalized();
        var side=face.Cross(Vector3.Up)*(footChoice++%2==0?1:-1);
        float length=back?2.73f:2.54f;
        foreach(float s in new[]{1f,-1f})
        {
            var axis=(side*s*(back?.22f:1)+face*(back?-1:counter?.37f:-.19f)).Normalized();
            var end=Warp.Destination(this,capsule,Position+axis*length);
            if(Flat(end-Position).Dot(axis)<length*.8f)continue;
            escapeAxis=axis;evadeRest=2.55f;
            Begin(back?"Backspring":"EvadeRoll");
            counterRollPending=counter;
            game.Fx.Footfall(Position,axis*6);
            game.Sound.Play(back?Cue.Slip:Cue.Roll);
            return true;
        }
        return false;
    }
    private Vector3 ArtMovement(string move,float before,float dt)
    {
        bool At(float t)=>before<t && Elapsed>=t;
        float Push(float start,float end,float distance)=>
            distance*(SmoothStep(start,end,Elapsed)-SmoothStep(start,end,before))/dt;
        float Limit(float speed,float stand=1.3f)=>Min(speed,Max(0,(ToHero.Length()-stand)/dt));
        switch(move)
        {
            case "EvadeRoll":
                // Lead with the shoulder, carry the low tuck through the back, then plant the exit foot.
                float u=.18f*SmoothStep(.018f,.218f,Elapsed)+.65f*SmoothStep(.147f,.47f,Elapsed)+
                    .17f*SmoothStep(.409f,.633f,Elapsed);
                var local=GlobalBasis.Inverse()*escapeAxis;
                var rollAxis=Vector3.Up.Cross(local).Normalized();
                float fold=SmoothStep(.01f,.18f,Elapsed)*(1-SmoothStep(.42f,.646f,Elapsed));
                var q=new Basis(rollAxis,u*Tau)*new Basis(local,.31f*Sin(Tau*u));
                var pivot=Y(capsule.Height*(.46f-.112f*fold));
                Rig.Root.Transform=new Transform3D(q,pivot-q*pivot+local*.095f*Sin(Tau*u)-Y(.11f*fold));
                if(At(.275f))game.Fx.Footfall(Position,escapeAxis*9);
                if(At(.54f))game.Fx.Footfall(Position,escapeAxis*7);
                return escapeAxis*Push(.04f,.57f,2.54f);
            case "Backspring":
                if(At(.49f))game.Fx.Mist(Position);
                return escapeAxis*Push(.055f,.5f,2.73f);
            case "VaultBreaker":
                if(At(.16f))game.Fx.Mist(Position);
                if(At(.94f))
                {
                    game.Fx.Quake(Position+Front*.89f);Hit(3.47f,24,Rig.Tip);
                }
                return Front*Limit(Push(.17f,.88f,6.2f),1.65f);
            case "SkyReaver":
                if(At(.17f))game.Fx.Mist(Position);
                float recoil=Push(.18f,.457f,.52f);
                for(int i=0;i<4 && Action==move;i++)
                {
                    float cast=.48f+i*.33f;
                    recoil+=Push(cast,cast+.154f,.26f+.04f*i+(i==3?.064f:0));
                    if(At(cast))
                    {
                        game.Fx.Crescent(this,ToHero.Normalized(),i);
                        game.Fx.SweepRelease(Rig.Tip,Chest,Front,i);Strikes++;
                    }
                }
                if(At(1.83f))game.Fx.Burst(Position,"ff1a2e",2.84f);
                return -Front*recoil;
            case "WolfReturn":
                if(At(.45f))Hit(3.64f,16,Rig.Tip,true);
                return Front*Limit(Push(.12f,.44f,2.85f));
            case "SpearRush":
                if(At(.21f))game.Fx.Rune(Rig.RightFist,Front,.96f,.27f,"ffb120");
                if(At(.61f))Hit(3.92f,17,Palm.Origin+Palm.Basis.Y*2.18f);
                return Front*Limit(Push(.28f,.61f,6.8f),1.74f);
            case "SpearOrbit":
                if(At(.39f)||At(.91f))Hit(3.82f,10,Palm.Origin+Palm.Basis.Y*2.18f,true);
                var f=ToHero.Normalized();
                Rotation=Y(Heading(f));
                return f.Cross(Vector3.Up)*Push(.06f,1.19f,2.61f)+f*Limit(1.7f,2);
            case "SpearVault":
                if(At(.74f))
                {
                    var p=Position+Front*1.55f;
                    game.Fx.Burst(p,"ffb431",3.25f);game.Fx.Lightning(Rig.RightFist,p);
                    Hit(3.65f,18,p);
                }
                return Front*Limit(Push(.12f,.73f,3.73f),1.57f);
        }
        return default;
    }
}
