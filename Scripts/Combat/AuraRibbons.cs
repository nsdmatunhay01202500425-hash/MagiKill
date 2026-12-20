public sealed partial class VfxManager
{
    private readonly Shader ventShader=new(){Code="""
        shader_type spatial;
        render_mode unshaded,blend_add,cull_disabled,depth_draw_never;
        uniform float life;
        uniform vec4 tone : source_color;
        void fragment(){
            float x=UV.x;
            float y=abs(UV.y*2.-1.);
            float line=exp(-y*4.);
            float head=smoothstep(life-.58,life+.01,x)*(1.-smoothstep(life+.06,life+.36,x));
            ALBEDO=tone.rgb*(1.7+line*3.);
            ALPHA=(1.-y*y)*(.47+line)*(.18+head)*(1.-smoothstep(.53,1.,life));
        }
        """};
    private void Vent(Vector3 origin,Vector3 across,Vector3 normal,string tone,float sign,float energy)
    {
        // One mesh per side of the clash. A travelling pulse exposes the curled strands.
        var strip=new ImmediateMesh();
        var mat=new ShaderMaterial{ Shader=ventShader };
        mat.SetShaderParameter("tone",new Color(tone));
        var node=ShowMesh(g,strip,mat,origin);
        node.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        for(int j=0;j<3;j++)
        {
            strip.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
            float angle=R(-.6f,.6f)+j*2.09f;
            for(int i=0;i<=18;i++)
            {
                float u=i/18f;
                float twist=angle+u*5.63f;
                var p=across*(sign*u*(1.58f-.24f*j))+
                    Y(u*(.85f-.39f*j)+u*.33f*Sin(twist)+u*u*.32f)+normal*(u*.32f*Cos(twist));
                var edge=(Y(1)+normal*.45f*Sin(twist))*(.054f+.069f*Sin(u*Pi))*(1-u*u);
                strip.SurfaceSetUV(new(u,0));strip.SurfaceAddVertex((p-edge)*energy);
                strip.SurfaceSetUV(new(u,1));strip.SurfaceAddVertex((p+edge)*energy);
            }
            strip.SurfaceEnd();
        }
        var tween=node.CreateTween();
        tween.TweenMethod(Callable.From<float>(age=>mat.SetShaderParameter("life",age)),0f,1f,.39f);
        tween.TweenCallback(Callable.From(node.QueueFree));
    }
}
