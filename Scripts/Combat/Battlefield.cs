public sealed partial class VfxManager
{
    public void Cage(Vector3 p,EnemyKnight caster)
    {
        for(int j=0;j<13;j++) {
            int i=j;After(.27f*i,()=>{
                if(!caster.Alive)return;
                for(int k=0;k<8;k++){
                    var a=p+Facing(k*Tau/8)*3.47f;
                    Line(a,a+Y(3.46f),"ffd349",.029f,.31f);
                    if((k+i)%3==0)Lightning(a,a+Y(3.46f),.017f);
                }
                if(Abs(Flat(g.Player.Position-p).Length()-3.47f)<.58f && g.Player.Position.Y<p.Y+3.46f)
                    g.Player.Receive(caster,7,ranged:true);
            });
        }
    }
    public void Vortex(Vector3 p,Vector3 dir,EnemyKnight owner)
    {
        for(int i=0;i<19;i++)
        {
            int index=i;
            After(.079f*i,()=>{
                var a=p+dir*index*.73f;
                if(!owner.Alive || DamageSystem.Ray(g,p+Y(1),a+Y(1),2).Body!=null)return;
                for(int j=0;j<5;j++)Wave(a+Y(j*.48f),Vector3.Up,"16ef89",1+j*.65f);
                if(Flat(g.Player.Position-a).Length()<1.6f && index%3==0)g.Player.Receive(owner,11,ranged:true);
            });
        }
    }
    public void BoneHand(Vector3 p)
    {
        var palm=Pivot(g,p-Y(2.4f));var bone=Mat("d6c9ac",.1f);
        Oval(palm,bone,Y(.48f),V(.78f,.74f,.28f));
        for(int k=-2;k<=2;k++)
        {
            var a=V(.29f*k,.94f,0);
            var b=V(.39f*k,2.16f-Abs(k)*.19f,.2f);var c=b+V(-.061f*k,.14f,.54f);
            Tube(palm,bone,a,b,.108f,.081f);Oval(palm,bone,b,Vector3.One*.135f);Tube(palm,bone,b,c,.104f,.04f);
        }
        var tween=palm.CreateTween();tween.TweenProperty(palm,"position",p,.22);tween.TweenInterval(.79);
        tween.TweenProperty(palm,"position",p-Y(2.6f),.67);tween.TweenCallback(Callable.From(palm.QueueFree));
    }
    public void Disperse(Vector3 p)
    {
        foreach(var w in borrowed.Where(w=>p.DistanceTo(w.Node.Position)<8).ToArray())
        {Sparks(w.Node.Position,"a8ffc6",8);w.Node.QueueFree();borrowed.Remove(w);}
        foreach(var s in shots.Where(s=>!s.Hostile && p.DistanceTo(s.Node.Position)<8).ToArray())
        {Sparks(s.Node.Position,"a8ffc6",8);s.Node.QueueFree();shots.Remove(s);}
    }
}
public partial class PlayerController
{
    private float snared,held;
    private EnemyKnight? captor;
    private Vector3 knocked;
    internal void Snare(float time)=>snared=time;
    internal void LaunchUp(){Velocity=Y(8.6f);snared=.65f;airWindow=.63f;recovered=false;}
    internal void Seize(EnemyKnight e,float seconds){captor=e;held=seconds;snared=seconds;EndArt();}
    internal void Hurl(Vector3 dir,float speed,float damage)
    {
        captor=null;held=0;knocked=dir.Normalized()*speed;
        if(damage>0)ArcaneDamage(damage,dir);
        Shake(.078f);
    }
    private void Forces(float dt)
    {
        snared-=dt;held-=dt;
        if(captor!=null && captor.Alive && held>0 && captor.Action=="ExecutionGrip")
        {
            var p=captor.Position+Facing(captor.Rotation.Y)*.91f+Y(.32f);
            MoveAndCollide((p-Position)*.41f);stun=.15f;reaction="BraceBite";
        }
        else captor=null;
        if(knocked.LengthSquared()>.03f)
        {
            var hit=Impacts.Sweep(this,knocked*dt);
            if(hit!=null && Abs(hit.GetNormal().Y)<.68f)
            {
                if(knocked.Length()>5){BreakPosture(.9f);game.Fx.WallCrash(hit,knocked,Chest);}
                knocked=default;
            }
            knocked*=Exp(-4*dt);
        }
    }
}
public partial class GameRoot
{
    private ColorRect? veil;
    private float quietFor;
    private float oldVolume;
    private bool quieted;
    internal bool ActiveSession=>smoke==null&&reel==null&&encounters==null&&effects==null&&
        !OS.GetCmdlineUserArgs().Any(x=>x is "--wave-test" or "--arts-check" or "--smoke-test" or "--encounters" or "--motion-reel");
    internal void ShowVeil()
    {
        if(veil==null)
        {
            var layer=Add(this,new CanvasLayer{Layer=0});
            veil=Add(layer,new ColorRect{MouseFilter=Control.MouseFilterEnum.Ignore});
            veil.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            veil.Material=new ShaderMaterial{Shader=new Shader{Code="""
                shader_type canvas_item;
                uniform sampler2D frame : hint_screen_texture, repeat_disable, filter_linear;
                void fragment(){
                    vec2 p=SCREEN_UV-.5;
                    vec2 drift=.003*p*sin(length(p)*55.-TIME*8.);
                    vec3 c=texture(frame,SCREEN_UV+drift).rgb;
                    float l=dot(c,vec3(.299,.587,.114));
                    COLOR=vec4(mix(c,vec3(l)*1.18,.83)*(1.-.53*smoothstep(.32,.68,length(p))),1.);
                }
                """}};
        }
        veil.Show();
        if(ActiveSession&&!quieted){oldVolume=AudioServer.GetBusVolumeDb(0);AudioServer.SetBusVolumeDb(0,-55);quietFor=.31f;quieted=true;}
    }
    private void RestoreAudio(){if(quieted){AudioServer.SetBusVolumeDb(0,oldVolume);quieted=false;}}
    internal void ClearVeil(){veil?.Hide();RestoreAudio();}
    public override void _ExitTree(){RestoreAudio();Engine.TimeScale=1;}
}
