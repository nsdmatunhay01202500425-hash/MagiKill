// World-space CPU simulation, two batched GPU draws for all translucent particles.
public sealed class ParticleField
{
    private struct Particle
    {
        public Vector3 P, V;
        public Color Color;
        public float Radius, Age, Life, Gravity, Drag, Curl, Stretch, Phase;
        public bool Smoke, Bounce;
    }
    private const int Capacity = 1500;
    private readonly Particle[] particles = new Particle[Capacity];
    public int Count { get; private set; }
    private readonly MultiMesh fog, light;
    private readonly GameRoot g;
    private readonly RandomNumberGenerator phases=new(){Seed=4301};
    public ParticleField(GameRoot game)
    {
        g = game;
        fog = Batch(true); light = Batch(false);
    }
    private MultiMesh Batch(bool smoke)
    {
        var batch = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            UseCustomData = true,
            Mesh = new QuadMesh { Size = Vector2.One * 2 },
            InstanceCount = Capacity,
            VisibleInstanceCount = 0,
            CustomAabb = new Aabb(V(-75, -15, -75), V(150, 100, 150))
        };
        var shader = new Shader { Code = """
            shader_type spatial;
            render_mode unshaded, cull_disabled, depth_draw_never, BLEND;
            uniform sampler2D ember : filter_linear_mipmap;
            uniform sampler2D wisp : filter_linear_mipmap;
            varying float ribbon;
            varying vec4 tint;
            varying vec2 state;
            void vertex(){ribbon=INSTANCE_CUSTOM.z;tint=COLOR;state=INSTANCE_CUSTOM.xy;}
            float hash(vec2 p){return fract(sin(dot(p,vec2(47.3,187.1)))*10473.13);}
            float noise(vec2 p){
                vec2 i=floor(p),f=fract(p); f=f*f*(3.-2.*f);
                return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),
                    mix(hash(i+vec2(0,1)),hash(i+vec2(1)),f.x),f.y);
            }
            void fragment(){
                vec2 p=UV*2.-1.;
                float r=dot(p,p);
                if(r>=1.) discard;
                if(MIST){
                    vec2 q=p*2.7+vec2(state.y,state.x*1.6);
                    float billow=.6*noise(q)+.27*noise(q*2.12)+.13*noise(q*4.7);
                    ALBEDO=tint.rgb;
                    ALPHA=tint.a*smoothstep(.01,.86,(1.-r)*billow)*1.1;
                }else{
                    float heat=exp(-r*10.);
                    ALBEDO=tint.rgb*(1.5+4.*heat)+vec3(.12*heat*heat);
                    float sprite=mix(texture(ember,UV).a,texture(wisp,UV).a,ribbon);
                    ALPHA=tint.a*(.34*heat+.84*sprite)*(1.-r);
                }
            }
            """.Replace("BLEND", smoke ? "blend_mix" : "blend_add").Replace("MIST", smoke ? "true" : "false") };
        var mat = new ShaderMaterial { Shader = shader };
        if (!smoke) { mat.SetShaderParameter("ember", Assets.Texture("aura_ember_particle")); mat.SetShaderParameter("wisp", Assets.Texture("aura_wisp_ribbon")); }
        Add(g, new MultiMeshInstance3D
        {
            Multimesh = batch,
            MaterialOverride = mat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        return batch;
    }
    public void Emit(Vector3 p, Vector3 velocity, string hex, float radius, float life,
        float gravity = 0, float drag = 1, float curl = 0, bool smoke = false, float opacity = 1, float stretch = 0, bool bounce = false)
    {
        if (Count == Capacity) return;
        var color = new Color(hex).SrgbToLinear(); color.A = opacity;
        particles[Count++] = new()
        {
            P = p,
            V = velocity,
            Color = color,
            Radius = radius,
            Life = life,
            Gravity = gravity,
            Drag = drag,
            Curl = curl,
            Smoke = smoke,
            Stretch = stretch,
            Bounce = bounce,
            Phase = phases.Randf() * Tau
        };
    }
    public void Tick(float dt)
    {
        int a = 0, b = 0;
        var view = g.GetViewport().GetCamera3D().GlobalBasis;
        for (int i = Count - 1; i >= 0; i--)
        {
            ref var p = ref particles[i];
            if ((p.Age += dt) >= p.Life) { p = particles[--Count]; continue; }
            float t = p.Age / p.Life, phase = p.Phase + p.Age * 6;
            p.V = (p.V + dt * (V(Cos(phase + p.P.Z), .23f * Sin(phase), Sin(phase - p.P.X)) * p.Curl - Y(p.Gravity))) * Exp(-dt * p.Drag);
            p.P += p.V * dt;
            if (p.Bounce && p.V.Y < 0)
            {
                float ground = PlainsGenerator.Ground(p.P.X, p.P.Z) + .035f;
                if (p.P.Y < ground) { p.P.Y = ground; p.V = V(p.V.X, -.5f * p.V.Y, p.V.Z) * .73f; }
            }
            float r = p.Radius * (p.Smoke ? .55f + t : 1 - .61f * t);
            float angle = p.Smoke ? phase * .16f : Atan2(-p.V.Dot(view.X), p.V.Dot(view.Y));
            var basis = view * new Basis(Vector3.Back, angle) * Basis.FromScale(V(r, r * (1 + p.Stretch * p.V.Length()), r));
            var mm = p.Smoke ? fog : light; int index = p.Smoke ? a++ : b++;
            mm.SetInstanceTransform(index, new(basis, p.P));
            float alpha = p.Color.A * (1 - SmoothStep(.23f, 1, t)) * (p.Smoke ? SmoothStep(0, .15f, t) : 1);
            mm.SetInstanceColor(index, new Color(p.Color, alpha));
            mm.SetInstanceCustomData(index, new Color(t, p.Phase, p.Radius > .08f && p.Stretch > 0 ? 1 : 0, 1));
        }
        fog.VisibleInstanceCount = a; light.VisibleInstanceCount = b;
    }
}
