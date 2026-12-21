public sealed partial class VfxManager
{
    private float stormClock;
    public void Slip(KnightRig rig,Vector3 p,Vector3 side)
    {
        Echo(rig,"9cc3da");
        for(int i=0;i<5;i++)
        {
            var q=p+Jitter()*.31f;
            Line(q-side*.21f,q+side*R(.22f,.64f),"acc9df",.004f,.106f);
        }
    }
    public void Execution(Vector3 p,Vector3 forward)
    {
        var cut=forward.Cross(Vector3.Up)*1.49f+Y(.96f);
        Line(p-cut,p+cut,"ff0025",.081f,.22f);
        Line(p-cut*.83f,p+cut*.96f,"ffddd6",.016f,.16f);
        Flash(p,"ff002e",13,.4f);
        Wave(p,forward,"ff1436",3.1f); Sparks(p,"ff955b",34);
        for(int i=0;i<70;i++)
            particles.Emit(p,cut*R(-2.2f,4)+Jitter()*2,"aa021c",R(.023f,.087f),.56f,8,2,1,true,.96f,1.7f);
    }
    public void Crimson(KnightRig rig,Vector3 p,bool boost)
    {
        for(int i=0;i<(boost?5:3);i++)
        {
            var axis=Facing(stormClock*6+i*2.1f);
            var q=i==0?rig.BladeBase.Lerp(rig.Tip,R(.1f,1)):p+axis*.45f+Y(R(-1,.61f));
            var curl=axis.Cross(Vector3.Up)*1.36f+Y(R(1,2.6f));
            particles.Emit(q,curl,"ff1a2e",R(.018f,.042f),.57f,-1,.8f,2,stretch:.86f);
            if(i<2)
            {
                particles.Emit(q,curl*.66f,"8a0814",.224f,.43f,-.6f,2,2,true,.6f);
                particles.Emit(q,curl*.87f,"ff1a2e",.093f,.32f,-1,1,1,opacity:.45f,stretch:1.22f);
            }
        }
    }
    public int Quakes, WavesCast, GoldenFlashes;
    public void Quake(Vector3 p)
    {
        Quakes++;Scar(p,2.15f,true);
        g.Player.Shake(.19f*Clamp(1-g.Player.Position.DistanceTo(p)/17,0,1));
        for(int k=0;k<4;k++)
            seals.Add(new(g,sealShader,SealKind.Wave,p+Y(.08f+k*.038f),Vector3.Up,11-k*1.7f,.29f+k*.085f,.12f,k==1?"ffae84":"ff1536","ff3a42"));
        for(int i=0;i<16;i++)
        {
            var d=Facing(Tau*i/16);
            var a=p+Y(.1f)+d*.34f;
            for(int j=0;j<4;j++)
            {
                var end=a+d*R(.34f,1.21f)+d.Cross(Vector3.Up)*R(-.29f,.29f);
                Line(a,end,"ff2840",.024f-j*.005f,.59f);
                particles.Emit(end,d*R(1,4)+Y(R(.53f,3.6f)),"846e65",.43f,.78f,2,1,2,true,.7f);
                particles.Emit(end,d*4+Y(R(1,5)),"ff2135",.038f,.63f,8,1,1,stretch:1.4f);
                a=end;
            }
        }
        Flash(p+Y(.73f),"ff1028",13,.36f,8); g.Sound.Play(Cue.Thunder);
    }
    public void Lightning(Vector3 a,Vector3 b,float size=.019f)
    {
        var p=a;
        int n=Clamp(CeilToInt(a.DistanceTo(b)*4),4,21);
        for(int i=1;i<=n;i++)
        {
            var q=i==n?b:a.Lerp(b,(float)i/n)+Jitter()*.144f;
            Line(p,q,size>=.019f?"fffada":i%3==0?"fff3b0":"ffbc1c",size,.112f);
            if(i%4==1) Line(q,q+Jitter()*.4f,"ffd740",size*.46f,.095f);
            p=q;
        }
    }
    public void GodAura(KnightRig rig,Vector3 p,bool discharge)
    {
        for(int i=0;i<4;i++)
            particles.Emit(p+Jitter()*.83f,Y(R(1,4))+Jitter(),"ffd740",.036f,.46f,-1,2,1,stretch:1.15f);
        if(discharge)
        {
            Lightning(p+Y(1)+Jitter()*.42f,p-Y(1)+Jitter()*.54f);
            Lightning(rig.RightFist,p+Jitter()*.89f);
            Lightning(rig.LeftFist,p+Y(1.16f),.024f);
        }
    }
    public void BoltStep(KnightRig rig,Vector3 start,Vector3 end)
    {
        Echo(rig,"ffbd29");Lightning(start+Y(1.14f),end+Y(1.1f),.027f);
        Flash(end+Y(1.24f),"ffd764",4,.16f);
        Sparks(end+Y(.24f),"ffc530",14);g.Sound.Play(Cue.Arc);
    }
    public void GoldenStep(KnightRig rig,Vector3 end)
    {
        GoldenFlashes++;
        Echo(rig,"ffd740");
        Lightning(rig.Root.GlobalPosition+Y(1.2f),end+Y(1.2f),.045f);
        Flash(end+Y(1.52f),"fff3b0",10,.21f);
        Sparks(end+Y(1.42f),"ffd740",23);
        Wave(end+Y(.12f),Vector3.Up,"ffd740",2.8f);
        g.Sound.Play(Cue.Blink,.67f);
    }
    private record Sweep(EnemyKnight Owner,Node3D Blade,Vector3 Axis,int Beat,float Descent)
    {
        public float Age;
    }
    private readonly List<Sweep> sweeps=[];
    public void Crescent(EnemyKnight owner,Vector3 axis,int beat=-1)
    {
        WavesCast++;
        var root=Pivot(g,owner.Chest-Y(.21f)); root.Rotation=Y(Heading(axis));
        var red=Glow("ff0d29",3); var hot=Glow("ff7572",4);
        Vector3 Edge(int i)=>V(i*.285f,.1f*Sin(i*.2f),i*i*.009f);
        for(int i=-14;i<14;i++)
        {
            float W(int n)=>.006f+.116f*(1-Abs(n)/14f);
            Tube(root,red,Edge(i),Edge(i+1),W(i),W(i+1),6);
            Tube(root,hot,Edge(i)-Vector3.Back*W(i),Edge(i+1)-Vector3.Back*W(i+1),W(i)*.31f,W(i+1)*.31f,5);
        }
        Add(root,new OmniLight3D{LightEnergy=5,OmniRange=5,LightColor=new("ff1a2e")});
        float descent=beat<0?0:(g.Player.Chest.Y-root.Position.Y)/Max(1,Flat(g.Player.Position-root.Position).Length());
        if(beat>=0)root.RotateObjectLocal(Vector3.Back,beat%2==0?.36f:-.36f);
        if(beat>=0) root.Scale=Vector3.One*.69f;
        sweeps.Add(new(owner,root,axis,beat,descent));g.Sound.Play(Cue.Swing,1.6f);
    }
    private void SweepTick(float dt)
    {
        stormClock+=dt;
        for(int i=sweeps.Count-1;i>=0;i--)
        {
            var s=sweeps[i]; var b=s.Blade;
            var from=b.Position; s.Age+=dt;
            b.Position+=s.Axis*(23*dt);
            var floor=DamageSystem.Ray(g,b.Position+Y(2),b.Position-Y(4),1);
            if(s.Beat>=0)
            {
                b.Position+=Y(s.Descent*23*dt);
                b.Scale=Vector3.One*(.69f+.31f*SmoothStep(0,.115f,s.Age));
                for(int j=-5;j<=5;j++)
                {
                    float x=j*.69f;
                    var ember=b.ToGlobal(V(x,.063f*Sin(j*1.34f+s.Age*24),x*x*.111f));
                    particles.Emit(ember,-s.Axis*R(2,7)+Jitter(),j%2==0?"ff872c":"ff1e31",
                        R(.018f,.066f),R(.103f,.264f),1,2,1,stretch:1.4f);
                }
            }
            else if(floor.Body!=null)b.Position=floor.Point+Y(1.06f);
            var q=b.ToLocal(g.Player.Chest);
            for(int k=-3;k<=3;k++)
                particles.Emit(b.ToGlobal(V(k,0,.11f*k*k)),Jitter()*1.6f,"ff1a2e",.082f,.23f,-1,1,1,stretch:1.3f);
            bool wall=DamageSystem.Ray(g,from,b.Position,2).Body!=null;
            bool hit=!wall && Abs(q.X)<4.2f && Abs(q.Y)<1.2f && Abs(q.Z-.111f*q.X*q.X)<.4f+dt*12 &&
                DamageSystem.Ray(g,b.Position,g.Player.Chest,2).Body==null;
            if(hit)g.Player.Receive(s.Owner,s.Beat<0?19:8,ranged:true);
            if(s.Beat>=0 && floor.Body!=null && b.Position.Y<=floor.Point.Y+.14f)
            { Mist(floor.Point);wall=true; }
            if(!hit && !wall && s.Age<1.42f)continue;
            b.QueueFree(); sweeps.RemoveAt(i);
        }
    }
}
