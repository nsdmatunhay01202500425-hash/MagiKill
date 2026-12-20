public sealed partial class VfxManager
{
    public void SweepRelease(Vector3 edge,Vector3 chest,Vector3 forward,int beat)
    {
        var side=forward.Cross(Vector3.Up)*(beat%2==0?1:-1);
        Flash(edge,"ff183b",beat==3?5:3,.17f,4);
        for(int i=0;i<24+beat*3;i++)
        {
            var p=i%3==0?edge:chest+Jitter()*.24f;
            var drift=-forward*R(2.5f,6+beat)+side*R(-2,3)+Jitter();
            particles.Emit(p,drift,i%4==0?"ff9367":"ff122e",R(.014f,.043f),R(.15f,.46f),2.5f,2.1f,1.4f,stretch:1.32f);
        }
    }
    public void SpearFire(Vector3 tip,Vector3 palm)
    {
        var p=tip.Lerp(palm,R(0,.22f));
        particles.Emit(p,Jitter()*.66f+Y(.82f),"2cff83",R(.017f,.058f),.29f,-.24f,2,.5f,stretch:1.36f);
    }
    public void Counter(Vector3 p,Vector3 forward)
    {
        Wave(p,forward,"fff1bd",1.26f);
        Flash(p,"ffc254",3,.13f,3);
        for(int i=0;i<18;i++)
            particles.Emit(p+Jitter()*.13f,forward*R(3,8)+Jitter(),"ffefaa",.023f,.18f,1,2,1,stretch:1.7f);
    }
    public void StoneTrail(Vector3 last,Vector3 tip,Vector3 grip,bool infused,bool heavy,float phase)
    {
        var sweep=tip-last;
        if(sweep.LengthSquared() is <.0001f or >6.25f)return;
        string outer=infused?"ff9429":heavy?"72bde5":"9ebecf";
        string edge=infused?"fff1b2":"d2f4ff";
        Slash(last,tip,grip,heavy||infused,outer);
        float u=Sin(Pi*Clamp((phase-.22f)/.55f,0,1));
        var offset=(tip-grip)*(.035f*u);
        Line(last+offset,tip+offset,edge,(heavy?.016f:.008f)*u+.001f,.068f);
        if(heavy||infused)
            Slash(last.Lerp(grip,.32f),tip.Lerp(grip,.32f),grip,false,edge);
        for(int j=0;j<(heavy?4:2);j++)
            particles.Emit(last.Lerp(tip,R(0,1)).Lerp(grip,R(0,.25f)),sweep.Normalized()*R(.6f,2)+Jitter(),
                edge,R(.009f,.022f),R(.1f,.29f),3,3,1,stretch:.77f);
    }
    public void CutContact(Vector3 p,Vector3 forward,bool aura,bool heavy)
    {
        var side=forward.Cross(Vector3.Up);
        string tint=aura?"ffae32":"92d9ff";
        for(int i=0;i<(heavy?34:17);i++)
        {
            var v=side*R(-7,7)+Y(R(-2,4))-forward*R(.3f,3);
            particles.Emit(p+Jitter()*.05f,v,i%3==0?"fff8d5":tint,R(.011f,.036f),
                R(.18f,.49f),10,2,.67f,stretch:1.15f,bounce:true);
        }
        Flash(p,tint,heavy?4:2,.14f,3.2f);
        if(heavy){Wave(p,forward,tint,1.75f);Mist(p-Y(.55f));}
    }
    public int WardBlocks {get;private set;}
    private bool Intercept(Vector3 from,Vector3 to,out Vector3 hit)
    {
        hit=to;
        foreach(var enemy in g.Enemies)if(enemy.Reflect(from,to)){hit=enemy.Chest;return true;}
        bool stopped=false;
        foreach(var e in g.Enemies)
            if(e.WardCast(from,hit,out var point)){hit=point;stopped=true;}
        if(!stopped)return false;
        WardBlocks++;
        var normal=(from-to).Normalized();
        Sparks(hit,"ff6783",19);Wave(hit,normal,"ff3764",1.48f);
        Flash(hit,"ff2459",4,.19f,3);g.Sound.Play(Cue.Parry,.72f);
        return true;
    }
}
