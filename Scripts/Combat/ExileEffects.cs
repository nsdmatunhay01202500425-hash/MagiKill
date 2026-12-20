public sealed partial class VfxManager
{
    private readonly List<(float delay,Action eventFn)> later=[];
    private sealed class WaveArt(Node3D n,Vector3 axis,float power,float size,string color)
    {
        public Node3D Node=n; public Vector3 Axis=axis;public float Time,Power=power,Size=size;
        public string Tint=color;public HashSet<EnemyKnight> Passed=[];
    }
    private readonly List<WaveArt> borrowed=[];
    public void After(float delay,Action fn)=>later.Add((delay,fn));
    public void PlayerWave(Vector3 p,Vector3 axis,string color,float power,float size)
    {
        var n=Pivot(g,p);n.Quaternion=new Quaternion(Vector3.Forward,axis.Normalized());
        if(size<.5f)
        {
            Tube(n,ColorMat(color),V(0,0,.51f),V(0,0,-.23f),.032f);
            Tube(n,ColorMat("ff8597"),V(0,0,-.13f),V(0,0,-.43f),.086f,.002f);
        }
        else
        {
            Vector3 Arc(int j)=>V(j*size/12,.15f*Sin(j*.14f),size*.003f*j*j);
            for(int j=-12;j<12;j++)Tube(n,ColorMat(color),Arc(j),Arc(j+1),.014f+.065f*(1-Abs(j)/12f),.033f,6);
        }
        borrowed.Add(new(n,axis.Normalized(),power,size,color));
    }
    private void ExtraTick(float dt)
    {
        for(int i=later.Count-1;i>=0;i--)
        {
            var (delay,fn)=later[i];
            if(delay>dt)later[i]=(delay-dt,fn);
            else{later.RemoveAt(i);fn();}
        }
        for(int i=borrowed.Count-1;i>=0;i--)
        {
            var w=borrowed[i];var p=w.Node.Position;
            var ray=DamageSystem.Ray(g,p,p+w.Axis*dt*24,3);var q=ray.Point;
            w.Node.Position=q;w.Time+=dt;
            bool stop=ray.Body!=null || w.Time>1.7f;
            if(Intercept(p,q,out _))stop=true;
            else foreach(var e in g.Enemies)
            {
                if(!e.Alive || w.Passed.Contains(e))continue;
                var delta=Geometry3D.GetClosestPointToSegment(e.Chest,p,q)-e.Chest;
                if(delta.Length()>w.Size+.44f || Abs(delta.Y)>1.16f || DamageSystem.Ray(g,p,e.Chest,2).Body!=null)continue;
                w.Passed.Add(e);e.PlayerHit(new(w.Power,DamageType.AuraSlash,e.Chest,w.Axis),projectile:true);
                Sparks(e.Chest,w.Tint,10);if(w.Size<.5f){stop=true;break;}
            }
            if(ray.Body is DestructibleStructure prop)prop.Damage(new(w.Power,DamageType.AuraSlash,q,w.Axis));
            for(int j=0;j<4;j++)particles.Emit(q+w.Node.GlobalBasis.X*R(-w.Size,w.Size),-w.Axis*2+Jitter(),w.Tint,.052f,.24f,0,1,1);
            if(stop){w.Node.QueueFree();borrowed.RemoveAt(i);}
        }
    }
    public bool Interception(Vector3 center,bool destroy)
    {
        bool Hit(Node3D node)
        {
            if(center.DistanceTo(node.Position)>15 || DamageSystem.Ray(g,center,node.Position,2).Body!=null)return false;
            if(destroy){Line(center,node.Position,"fff8b8",.022f,.14f);Sparks(node.Position,"8bffff",25);node.QueueFree();g.Sound.Play(Cue.Arc);}
            return true;
        }
        for(int i=0;i<shots.Count;i++)if(shots[i].Hostile && Hit(shots[i].Node)){if(destroy)shots.RemoveAt(i);return true;}
        for(int i=0;i<missiles.Count;i++)if(Hit(missiles[i].node)){if(destroy)missiles.RemoveAt(i);return true;}
        for(int i=0;i<sky.Count;i++)if(sky[i].Type!=0 && Hit(sky[i].Body)){if(destroy)sky.RemoveAt(i);return true;}
        for(int i=0;i<sweeps.Count;i++)if(Hit(sweeps[i].Blade)){if(destroy)sweeps.RemoveAt(i);return true;}
        return false;
    }
    public void DelayedCut(Vector3 origin,Vector3 forward)
    {
        After(.27f,()=>{
            var a=forward.Cross(Vector3.Up);
            var p=origin+forward*1.72f;
            Slash(p-a,p+a,origin,true,"c4efff");
            foreach(var e in g.Enemies.Where(e=>e.Alive && e.Chest.DistanceTo(p)<2.14f &&
                DamageSystem.Ray(g,origin,e.Chest,2).Body==null))e.Hurt(new(36,DamageType.AuraSlash,e.Chest,forward));
        });
    }
    public Node3D HandSeal(Node3D parent)
    {
        var n=Pivot(parent,default);var a=Glow("6dfff4",1.87f);
        for(int i=0;i<24;i++)
        {
            Vector3 At(int x,float r)=>V(Cos(x*Tau/24),Sin(x*Tau/24),0)*r;
            Tube(n,a,At(i,.66f),At(i+1,.66f),.012f);
            Tube(n,a,At(i,.49f),At(i+5,.49f),.008f);
        }
        var mat=Mat("44bfa8");mat.Transparency=BaseMaterial3D.TransparencyEnum.Alpha;
        mat.AlbedoColor=new Color("7ceae634");Oval(n,mat,default,V(.66f,.66f,.043f));return n;
    }
    public void Sand(Vector3 p,Vector3 dir)
    {
        for(int i=0;i<78;i++)particles.Emit(p,dir*R(4,11)+Jitter()*2.1f,"ccaf79",R(.018f,.085f),.53f,6,1.2f,2,true,.73f);
        Mist(p+dir*1.3f);
    }
    public void VoidPulse(Vector3 p,bool flash)
    {
        if(flash){Wave(p,Vector3.Up,"ffffff",7);Flash(p,"fffafa",5,.24f);}
        for(int i=0;i<5;i++)
        {
            var d=Jitter();particles.Emit(p+d*1.74f,-d*3,i%2==0?"151521":"ffffff",.09f,.63f,0,.12f,2,i%2==0,.84f);
        }
    }
    public void Double(KnightRig rig)=>Echo(rig,"ffcf45");
    public void HostileBolt(Vector3 p,Vector3 target)=>Projectile(p,(target-p).Normalized(),18,true);
    public void SparkStream(Vector3 a,Vector3 b,string color)
    {
        Line(a,b,color,.017f,.072f);
        particles.Emit(a.Lerp(b,R(0,1)),Jitter(),color,.048f,.29f,-.3f,1,1);
    }
}
