public sealed partial class VfxManager
{
    public int RainLaunched, RainImpacts, FlameCasts, WindCasts;
    private sealed class SkyShot(Node3D body, Vector3 origin, Vector3 end, float duration, int type)
    {
        public readonly Node3D Body = body;
        public readonly Quaternion Initial=body.Quaternion;
        public readonly Vector3 From = origin, Target = end;
        public readonly float Life = duration;
        public readonly int Type = type;
        public EnemyKnight? Retriever;
        public float Age;
    }
    private readonly List<SkyShot> sky = [];
    public ArcaneSeal Rune(Vector3 p, Vector3 normal, float width, float duration, string color)
    {
        var rune = new ArcaneSeal(g, sealShader, SealKind.Rune, p, normal, width, duration, .15f, color, "e5e6ff");
        seals.Add(rune); return rune;
    }
    // The root of a rain spear is the piercing tip. Keep the same mesh after impact.
    public int RainCircles,GoldCircles;
    public ArcaneSeal SkyGate(Vector3 p,Vector3 normal,bool gold)
    {
        RainCircles++; if(gold) GoldCircles++;
        var gate=new ArcaneSeal(g,sealShader,SealKind.Rune,p,normal,gold?2.56f:1.65f,.16f,gold?1.97f:.63f,
            gold?"ffd740":"ffae19",gold?"fff3b0":"ffe997");
        seals.Add(gate);return gate;
    }
    public Node3D RainSpear(Vector3 p,bool tenth)
    {
        var spear=Pivot(g,p);
        Weapons.Instance(spear,tenth);
        return spear;
    }
    public void RainVolley(EnemyKnight owner, Node3D[] fan, Vector3 target, Vector3 facing, int volley)
    {
        int count=volley==3 ? 1 : 3;
        bool gold=volley==3;
        var side=facing.Cross(Vector3.Up).Rotated(Vector3.Up,volley*.89f);
        for(int j=0;j<count;j++)
        {
            int index=volley*3+j;
            var spear=fan[index];
            fan[index]=null!;
            var spot=target+side*(j==0?0:j==1?-2.92f:2.92f);
            // Land just short of the player's feet so the knight can reach the shaft.
            if(volley==3)spot-=facing*.78f;
            var floor=DamageSystem.Ray(g,spot+Y(4),spot-Y(10),1);
            var end=floor.Body==null ? PlainsGenerator.Land(spot.X,spot.Z) : floor.Point;
            spear.Scale=Vector3.One;
            Rune(end+Y(.065f),Vector3.Up,3.75f,gold?.2f:.5f,gold?"ffd740":"ffae19");
            sky.Add(new(spear,spear.Position,end,gold?.116f:.53f,0){Retriever=volley==3?owner:null});
            RainLaunched++;Flash(spear.Position,gold?"ffd740":"ffae19",2,.18f);
        }
    }
    public void LandingWave(Vector3 p)
    {
        Scar(p,2.31f,true);
        for(int j=0;j<3;j++)
            Wave(p+Y(.067f+.06f*j),Vector3.Up,j==1?"ffe997":"ffae19",9.6f-2.2f*j);
        for(int i=0;i<68;i++)
        {
            var dir=Facing(Tau*i/68);
            particles.Emit(p+dir*.55f+Y(.1f),dir*R(5,13)+Y(R(.3f,3.3f)),i%2==0?"ffae19":"ffe997",.051f,.56f,7,1,1,stretch:1.45f);
            if(i%4==0)particles.Emit(p+dir*.9f+Y(.14f),dir*4+Y(1),"645d74",.52f,.81f,.8f,1.2f,2,true,.65f);
        }
        Flash(p+Y(.6f),"ffae19",9,.23f,7);
        g.Sound.Play(Cue.Thunder);
    }
    public void NightBlink(KnightRig rig,Vector3 from,Vector3 to)
    {
        Echo(rig,"9c4dff");
        for(int i=0;i<64;i++)
        {
            float u=i/63f;
            var p=from.Lerp(to,u)+Y(.16f+1.82f*u)+Jitter()*.24f;
            particles.Emit(p,(to-from)*1.3f+Jitter()*1.18f,"a645ff",.046f,.33f,-2,2,1,stretch:1.2f);
            particles.Emit((i%2==0?from:to)+Y(R(.15f,1.97f)),Jitter()*.88f+Y(.51f),
                i%3==0?"471471":"0b0412",.51f,.61f,-.42f,1.6f,2,true,.89f);
        }
        Flash(to+Y(1.23f),"8930ff",6,.31f);
        Wave(from+Y(.08f),Vector3.Up,"803bff",3.2f);
        g.Sound.Play(Cue.Blink);
    }
    public void NightAura(KnightRig rig)
    {
        var p=rig.Root.GlobalPosition+Y(R(.22f,1.92f))+Jitter()*.33f;
        particles.Emit(p,Y(1.37f)+Jitter()*.44f,"1a0329",.285f,.52f,-1,1,2,true,.82f);
        particles.Emit(p,Y(2.1f)+Jitter()*.82f,"912dff",.035f,.35f,-1,1,2,stretch:1.21f);
    }
    public void CrimsonCast(Vector3 from, Vector3 target, bool wind,EnemyKnight? caster=null)
    {
        var dir=(target-from).Normalized();
        var spell=Pivot(g,from);
        spell.Quaternion=new Quaternion(Vector3.Forward,dir);
        if(wind)
        {
            WindCasts++;
            for(int k=-8;k<8;k++)
            {
                Vector3 Arc(int i)=>V(i*.146f,0,.008f*i*i);
                Tube(spell,Glow("87ffe9",2.4f),Arc(k),Arc(k+1),.015f+.04f*(1-Abs(k)/8f),.026f,5);
            }
        }
        else
        {
            FlameCasts++;
            Oval(spell,Glow("ff6817",3),default,Vector3.One*.208f);
            Add(spell,new OmniLight3D { LightColor=new("ff6e21"),LightEnergy=4,OmniRange=4 });
        }
        Wave(from,dir,wind ? "adfff2":"ff3914",1.2f);
        if(wind)sky.Add(new(spell,from,from+dir*56,2.25f,2));
        else shots.Add(new Orb(spell,dir*16,16,true){Eligible=true,Sender=caster,Life=3.5f,Area=true});
    }
    private void SkyTick(float dt)
    {
        for(int i=sky.Count-1;i>=0;i--)
        {
            var s=sky[i]; s.Age+=dt;
            var p=s.Body.Position;
            float u=Min(1,s.Age/s.Life);
            float flight=s.Retriever!=null?u:u*u;
            var next=s.From.Lerp(s.Target,s.Type==0 ? flight:u);
            if(s.Type==0)
            {
                var path=s.Target-s.From;
                if(s.Retriever!=null) Lightning(p,next,.061f);
                var aligned = new Quaternion(s.Initial*Vector3.Up,path.Normalized())*s.Initial;
                s.Body.Quaternion=s.Initial.Slerp(aligned.Normalized(),SmoothStep(0,.28f,u));
            }
            var ray=DamageSystem.Ray(g,p,next,s.Type==0 ? 3u:19u);
            bool cut=false;
            if(s.Type==2)
                for(int k=-2;k<=2 && ray.Body==null;k++)
                {
                    var offset=s.Body.Basis.X*k*.5f;
                    if(DamageSystem.Ray(g,p+offset,next+offset,16).Body==g.Player) { cut=true; break; }
                }
            s.Body.Position=ray.Point;
            particles.Emit(p,Jitter()*.6f,s.Retriever!=null?"ffd740":s.Type==0 ? "ffae19":s.Type==1 ? "ff540b":"81fce1",s.Type==1 ? .23f:.082f,.25f,-.4f,1,1,stretch:1.1f);
            if(u<1 && ray.Body==null && !cut)continue;
            var impact=s.Body.Position;
            if(s.Type==2)
            {
                if(cut || ray.Body==g.Player)g.Player.ArcaneDamage(12,next-p);
                Wave(impact,(next-p).Normalized(),"85ffd8",1.64f);
            }
            else
            {
                bool rain=s.Type==0;
                Scar(impact,s.Retriever!=null?1.56f:rain?.78f:1.12f);
                if(rain)RainImpacts++;
                float range=rain ? 1.94f : 2.5f;
                var delta=g.Player.Chest-impact;
                if(ray.Body==g.Player || (Flat(delta).Length()<range && Abs(delta.Y)<2.6f &&
                    DamageSystem.Ray(g,impact+Y(.15f),g.Player.Chest,2).Body==null))
                    {
                        if(s.Retriever!=null) g.Player.Receive(s.Retriever,17,ranged:true);
                        else g.Player.ArcaneDamage(rain ? 17:16,delta);
                    }
                foreach(var block in g.Props)
                    if(block.Alive && block.Closest(impact).DistanceTo(impact)<range)
                        block.Damage(new(rain ? 115:63,rain ? DamageType.Lightning:DamageType.Fire,impact,(block.Position-impact).Normalized()));
                if(rain)
                {
                    if(s.Retriever!=null) Lightning(impact+Y(5),impact,.065f);
                    else Bolt(impact+Y(3),impact,.027f);
                    Wave(impact+Y(.09f),Vector3.Up,s.Retriever!=null?"ffd740":"ffae19",3.92f);
                    MartialImpact(impact,Vector3.Up); Mist(impact); g.Sound.Play(Cue.Thunder,.38f);
                }
                else Explosion(impact);
            }
            if(s.Retriever is { Alive:true } knight)
            {
                var floor=DamageSystem.Ray(g,impact+Y(.3f),impact-Y(18),1);
                if(floor.Body!=null)impact=floor.Point;
                s.Body.Position=impact-Y(.09f);
                s.Body.Quaternion=new Quaternion(Vector3.Up,V(.08f,-1,.06f).Normalized());
                knight.PlantSpear(s.Body);
            }
            else s.Body.QueueFree();
            sky.RemoveAt(i);
        }
    }
}
