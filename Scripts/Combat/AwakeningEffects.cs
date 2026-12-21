// MagiKill: Awakening — Consistent VFX matching VfxManager's ParticleField & ArcaneSeal shaders:
//   - AuraFoothold: crisp glowing ArcaneSeal rune ring + rising amber sparks
//   - BloodSplatter: gravity-driven bouncing stretched droplets + dark crimson mist
//   - ScorchMark: soft feathered radial crack shader that cools and fades cleanly
public sealed partial class VfxManager
{
    private readonly Queue<Node3D> scorches = [];
    private static readonly Shader scorchShader = new()
    {
        Code = """
            shader_type spatial;
            render_mode blend_mix, depth_draw_never, cull_disabled;
            uniform vec3 ember_color : source_color = vec3(1.0, 0.72, 0.18);
            uniform float heat : hint_range(0.0, 1.0) = 1.0;
            uniform float fade : hint_range(0.0, 1.0) = 1.0;
            void fragment() {
                vec2 p = UV * 2.0 - 1.0;
                float r = length(p);
                float ang = atan(p.y, p.x);
                float crack = smoothstep(0.08, 0.0, abs(sin(ang * 5.0 + r * 6.5)) * r);
                float body = (1.0 - smoothstep(0.28, 0.96, r)) * fade;
                float rim = (1.0 - smoothstep(0.0, 0.14, abs(r - 0.68))) * heat * fade;
                ALBEDO = mix(vec3(0.04, 0.035, 0.03), ember_color, clamp(crack * heat * 0.9 + rim, 0.0, 1.0));
                EMISSION = ember_color * (crack * heat * 2.2 + rim * 1.4) * fade;
                ALPHA = clamp(body * 0.78 + rim * 0.45, 0.0, 0.86);
            }
            """
    };

    public void AuraFoothold(Vector3 position)
    {
        // Use the game's actual ArcaneSeal rune shader for full visual consistency
        var seal = new ArcaneSeal(g, sealShader, SealKind.Rune, position + Y(.05f), Vector3.Up, 1.45f, .06f, .44f, "efbc66", "ffe997");
        seals.Add(seal);
        Wave(position + Y(.05f), Vector3.Up, "ffd740", 1.9f);
        for (int i = 0; i < 16; i++)
            particles.Emit(position + Jitter() * .35f, Jitter() * 1.4f + Y(R(1.2f, 3.2f)), "ffd740", R(.015f, .032f), R(.24f, .52f), 2.5f, 1.1f, .6f, stretch: .9f);
        Flash(position + Y(.1f), "efbc66", 3.2f, .28f, 4.5f);
    }

    public void BloodSplatter(Vector3 origin, Vector3 direction, int count = 14)
    {
        var dir = Flat(direction);
        if (dir.IsZeroApprox()) dir = Vector3.Forward;
        else dir = dir.Normalized();
        for (int i = 0; i < count; i++)
        {
            var vel = dir * R(2.2f, 6.4f) + Jitter() * 1.9f + Y(R(.6f, 2.8f));
            string hue = i % 3 == 0 ? "c41222" : "6e0912";
            particles.Emit(origin + Jitter() * .08f, vel, hue, R(.018f, .042f), R(.22f, .56f), 9.5f, 1.2f, .7f, stretch: 1.35f, bounce: true);
        }
        // Fine crimson vapor matching Mist()
        for (int i = 0; i < 4; i++)
            particles.Emit(origin, dir * R(.6f, 1.6f) + Jitter() * .8f + Y(.4f), "4d0a10", R(.18f, .34f), R(.32f, .58f), -.2f, 1.8f, 1.6f, true, .42f);
    }

    public void ScorchMark(Vector3 position, string hex, float radius = 1.6f)
    {
        var at = new Vector3(position.X, PlainsGenerator.Ground(position.X, position.Z) + .03f, position.Z);
        var mark = Pivot(g, at);
        var mat = new ShaderMaterial { Shader = scorchShader };
        mat.SetShaderParameter("ember_color", new Color(hex));
        mat.SetShaderParameter("heat", 1.0f);
        mat.SetShaderParameter("fade", 1.0f);
        var quad = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(radius * 2, radius * 2) },
            MaterialOverride = mat,
            RotationDegrees = V(-90, g.Rng.RandfRange(0, 360), 0),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        mark.AddChild(quad);
        scorches.Enqueue(mark);
        while (scorches.Count > 28)
        {
            var old = scorches.Dequeue();
            if (GodotObject.IsInstanceValid(old)) old.QueueFree();
        }
        var tw = mark.CreateTween();
        tw.TweenMethod(Callable.From<float>(h => { if (GodotObject.IsInstanceValid(mat)) mat.SetShaderParameter("heat", h); }), 1.0f, 0.08f, 4.5f);
        tw.TweenInterval(4.0f);
        tw.TweenMethod(Callable.From<float>(f => { if (GodotObject.IsInstanceValid(mat)) mat.SetShaderParameter("fade", f); }), 1.0f, 0.0f, 2.2f);
        tw.TweenCallback(Callable.From(() => { if (GodotObject.IsInstanceValid(mark)) mark.QueueFree(); }));
    }

    public void BladeClashSparks(Vector3 contactPoint, Vector3 forward, Role foeKind)
    {
        Sparks(contactPoint, "ffbe52", 26);
        Leak(contactPoint, forward, foeKind, true, 1.8f);
        Wave(contactPoint, forward, "ffd891", 1.85f);
        Flash(contactPoint, "ffcf70", 5.2f, .16f, 5.5f);
        g.Sound.Play(Cue.Parry, 1.1f);
        g.Freeze(.062f);
    }
}
