public enum SealKind { Fire, Lightning, Rune, Wave }
public sealed class ArcaneSeal
{
    private readonly MeshInstance3D plane;
    private readonly ShaderMaterial material;
    private readonly float grow, fade, width;
    public float Age { get; private set; }
    public bool Cancelled { get; private set; }
    public Vector3 Center { get; private set; }
    internal Vector3 Normal=>plane.Basis.Z.Normalized();
    private readonly bool wave;
    public ArcaneSeal(Node3D world, Shader shader, SealKind kind, Vector3 center, Vector3 normal, float diameter, float buildup, float tail, string outer, string inner, Texture2D? texture = null)
    {
        wave = kind == SealKind.Wave; width = diameter; grow = buildup; fade = tail;
        material = new() { Shader = shader };
        material.SetShaderParameter("outer_color", new Color(outer));
        material.SetShaderParameter("inner_color", new Color(inner));
        material.SetShaderParameter("wave", wave);
        if (texture != null) { material.SetShaderParameter("sigil", texture); material.SetShaderParameter("textured", true); }
        plane = ShowMesh(world, new QuadMesh { Size = Vector2.One }, material, center);
        plane.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        Face(center, normal); Tick(0);
    }
    public void Face(Vector3 p, Vector3 normal)
    {
        Center = p; if (Cancelled) return; plane.Position = p;
        plane.Quaternion = new Quaternion(Vector3.Back, normal.Normalized());
    }
    public void Cancel() => Cancelled = true;
    public bool Tick(float dt)
    {
        Age += dt;
        if (Cancelled || Age >= grow + fade) { Cancelled = true; plane.QueueFree(); return false; }
        float t = Clamp(Age / grow, 0, 1);
        plane.Scale = Vector3.One * Lerp(.05f, width, 1 - Pow(1 - t, 2));
        material.SetShaderParameter("age", Age);
        material.SetShaderParameter("opacity", 1 - SmoothStep(wave ? 0 : grow, grow + fade, Age));
        return true;
    }
    public static Shader MakeShader() => new() { Code = """
        shader_type spatial;
        render_mode unshaded, blend_add, cull_disabled, depth_draw_never;
        uniform vec4 outer_color : source_color;
        uniform vec4 inner_color : source_color;
        uniform float age;
        uniform float opacity;
        uniform bool wave;
        uniform bool textured;
        uniform sampler2D sigil : source_color, filter_linear_mipmap;
        float stroke(float d, float w,float aa){return 1.-smoothstep(w,w+aa,abs(d));}
        float segment(vec2 p, vec2 a, vec2 b){
            vec2 v=b-a;
            return length(p-a-v*clamp(dot(p-a,v)/dot(v,v),0.,1.));
        }
        float glyph(vec2 p,float count,float angle,float radius,float aa){
            float arc=6.2831853/count;
            float q=atan(p.y,p.x)+angle;
            float sector=floor(q/arc+.5);
            float a=q-arc*sector;
            vec2 z=vec2(sin(a)*length(p),cos(a)*length(p)-radius);
            float dir=mod(sector,2.)<1.?-1.:1.;
            float d=segment(z,vec2(-.04,-.055),vec2(.04,.055));
            d=min(d,segment(z,vec2(.04,-.055*dir),vec2(-.04,.018*dir)));
            d=min(d,segment(z,vec2(.0,-.018),vec2(.057,-.018)));
            return stroke(d,.005,aa);
        }
        void fragment(){
            vec2 p=UV*2.-1.;
            float r=length(p);
            float aa=clamp(fwidth(r)*.8,.002,.036);
            float a=atan(p.y,p.x);
            float line=stroke(r-.935,.006,aa);
            float bloom=exp(-abs(r-.935)*30.);
            float core=0.;
            if(!wave){
                line+=stroke(r-.746,.006,aa)+stroke(r-.71,.002,aa);
                line+=glyph(p,26.,age*2.6,.837,aa);
                core=glyph(p,13.,-age*3.3,.435,aa)+stroke(r-.53,.004,aa)+stroke(r-.34,.004,aa);
                float star=r*cos(mod(a+age*1.7,2.094395)-1.047198);
                float cross_star=r*cos(mod(a+age*1.7+1.047198,2.094395)-1.047198);
                core+=stroke(star-.341,.004,aa)+stroke(cross_star-.341,.004,aa);
                line+=stroke(r-.168,.007,aa)+stroke(r-.21,.002,aa);
                bloom+=exp(-abs(r-.746)*28.)+exp(-abs(r-.34)*22.);
            }
            ALBEDO=(outer_color.rgb*(line*2.7+bloom*.7)+inner_color.rgb*core*2.65);
            ALPHA=opacity*(wave?.49:.89);
            if(textured){
                float theta=age*2.45;
                vec2 uv=mat2(vec2(cos(theta),sin(theta)),vec2(-sin(theta),cos(theta)))*p*.5+.5;
                vec4 stamp=texture(sigil,uv);
                ALBEDO=stamp.rgb*2.7+ALBEDO*.23;
                ALPHA=opacity*max(stamp.a*step(r,1.),.27*min(1.,line+core));
            }
        }
        """ };
}
