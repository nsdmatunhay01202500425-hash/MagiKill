public sealed partial class VfxManager
{
    private readonly Queue<Node3D> imprints=[];
    internal int ScarCount=>imprints.Count;
    private readonly StandardMaterial3D crust=new(){
        VertexColorUseAsAlbedo=true,CullMode=BaseMaterial3D.CullModeEnum.Disabled,Roughness=1
    };
    // Conform a raised, broken lip and a charred centre to the existing terrain.
    // The depression is visual so the walking/collision surface remains continuous.
    internal void Scar(Vector3 at,float radius,bool crush=false)
    {
        if(Abs(at.Y-PlainsGenerator.Ground(at.X,at.Z))>2.9f)return;
        if(crush)ShockProps(at,radius*1.42f);
        var surface=new SurfaceTool();surface.Begin(Mesh.PrimitiveType.Triangles);
        const int count=32;
        var rings=new Vector3[5,count];
        float[] scale=[0,.43f,.69f,.8f,1];
        Color[] color=[new("1d1618"),new("261f1e"),new("483b32"),new("72604b"),new("392f26")];
        for(int j=0;j<count;j++)
        {
            var ray=Facing(j*Tau/count)*radius*R(.81f,1.1f);
            for(int k=0;k<5;k++)
            {
                var p=at+ray*scale[k];
                p.Y=PlainsGenerator.Ground(p.X,p.Z)+.018f+(k==3?radius*R(.035f,.105f):k==2?.032f:0);
                rings[k,j]=p;
            }
        }
        void Vertex(int k,int j)
        {
            surface.SetColor(color[k]);surface.AddVertex(rings[k,j%count]);
        }
        for(int j=0;j<count;j++)for(int k=1;k<5;k++)
        {
            Vertex(k-1,j);Vertex(k,j);Vertex(k,j+1);
            if(k==1)continue;
            Vertex(k-1,j);Vertex(k,j+1);Vertex(k-1,j+1);
        }
        surface.GenerateNormals();
        var scar=ShowMesh(g,surface.Commit(),crust,default);
        scar.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        imprints.Enqueue(scar);if(imprints.Count>32)imprints.Dequeue().QueueFree();
    }
    internal void ShockProps(Vector3 p,float radius)
    {
        foreach(var item in g.Props)
        {
            if(!item.Alive)continue;
            var near=item.Closest(p);
            if(near.DistanceTo(p)<radius)item.Damage(new(107,DamageType.Physical,near,(near-p+Y(.31f)).Normalized()));
        }
    }
    internal void WallCrash(KinematicCollision3D hit,Vector3 velocity,Vector3 chest)
    {
        var pos=hit.GetPosition();
        if(hit.GetCollider() is DestructibleStructure prop)
            prop.Damage(new(velocity.Length()*15,DamageType.Physical,pos,velocity.Normalized()));
        Mist(pos);Sparks(chest,"d4a37c",18);g.Player.Shake(.067f);g.Sound.Play(Cue.Impact);
    }
}
public sealed partial class BodyMotion
{
    private ShaderMaterial? stains;
    private float blood,wear;
    internal void Weather(float injury,float grime)
    {
        if(stains==null)
        {
            stains=new ShaderMaterial{ Shader=new Shader{Code="""
                shader_type spatial;
                render_mode blend_mix,depth_draw_never;
                uniform float wounds;
                uniform float soil;
                float hash(vec2 v){return fract(sin(dot(v,vec2(127.1,311.7)))*43758.545);}
                float cloud(vec2 p){
                    vec2 s=floor(p);
                    vec2 f=fract(p);
                    f=f*f*(3.-2.*f);
                    return mix(mix(hash(s),hash(s+vec2(1,0)),f.x),
                               mix(hash(s+vec2(0,1)),hash(s+vec2(1,1)),f.x),f.y);
                }
                void fragment(){
                    vec2 uv=UV*37.;
                    float n=cloud(uv)*.52+cloud(uv*3.)*.31+cloud(uv*12.)*.17;
                    float b=smoothstep(.83-.29*wounds,.91-.28*wounds,n)*wounds;
                    float mud=soil*smoothstep(.53,.8,cloud(uv*.46)+cloud(uv*8.)*.21);
                    ALBEDO=mix(vec3(.19,.127,.075),vec3(.255,.008,.003),smoothstep(.01,.35,b));
                    ROUGHNESS=.96-.55*b;
                    ALPHA=clamp(.57*mud+.84*b,0.,.86);
                }
                """}};
            foreach(var mesh in model.Parts.Where(m=>m.Skin!=null))
            {
                if(mesh.MaterialOverlay!=null)stains.NextPass=mesh.MaterialOverlay;
                mesh.MaterialOverlay=stains;
            }
        }
        blood=Clamp(blood+injury,0,1);wear=Clamp(wear+grime,0,1);
        stains.SetShaderParameter("wounds",blood);stains.SetShaderParameter("soil",wear);
    }
}
internal static class Impacts
{
    // Sliding across a slope should carry the rest of a shove into a wall
    // instead of consuming the entire frame on the first ground triangle.
    internal static KinematicCollision3D? Sweep(CharacterBody3D actor,Vector3 step)
    {
        for(int i=0;i<4 && step.LengthSquared()>.000001f;i++)
        {
            var impact=actor.MoveAndCollide(step);
            if(impact==null || Abs(impact.GetNormal().Y)<.65f)return impact;
            step=impact.GetRemainder().Slide(impact.GetNormal())+impact.GetNormal()*.002f;
        }
        return null;
    }
}
