public sealed partial class VfxManager
{
    private readonly Shader ghostShader = new() { Code = """
        shader_type spatial;
        render_mode unshaded, blend_mix, depth_draw_never;
        uniform float decay;
        uniform vec4 rim_color : source_color;
        varying vec3 local;
        void vertex(){local=VERTEX;}
        void fragment(){
            vec3 cell=floor(local*92.);
            float ash=fract(sin(dot(cell,vec3(37.6,73.2,14.6)))*43861.48);
            float edge=pow(1.-abs(dot(NORMAL,VIEW)),3.);
            ALBEDO=mix(vec3(.014,.007,.037),rim_color.rgb,edge);
            ALPHA=.77*(1.-decay)*smoothstep(decay-.05,decay+.05,ash);
        }
        """ };
    private void Echo(KnightRig rig, string color = "8656ff")
    {

        var mat = new ShaderMaterial { Shader = ghostShader };
        mat.SetShaderParameter("rim_color", new Color(color));
        var src = rig.Model.Bones;
        var echo = Add(g, new Skeleton3D { Transform = src.GlobalTransform });
        for (int i = 0; i < src.GetBoneCount(); i++)
        {
            echo.AddBone(src.GetBoneName(i));
            echo.SetBoneParent(i, src.GetBoneParent(i));
            echo.SetBoneRest(i, src.GetBoneRest(i));
            echo.SetBonePose(i, src.GetBonePose(i));
        }
        foreach (var part in rig.Model.Parts.Where(m => m.Skin != null))
            Add(echo, new MeshInstance3D
            {
                Mesh = part.Mesh,
                Skin = part.Skin,
                Skeleton = new NodePath(".."),
                MaterialOverride = mat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
        var t = echo.CreateTween();
        t.TweenMethod(Callable.From<float>(value => mat.SetShaderParameter("decay", value)), 0f, 1f, .3f);
        t.TweenCallback(Callable.From(echo.QueueFree));
    }
    public void Teleport(KnightRig rig, Vector3 origin, Vector3 end, bool overcast)
    {
        Echo(rig);
        for (int i = 0; i < 42; i++)
        {
            var d = Facing(i * 2.4f);
            float h = R(.1f, 1.74f);
            particles.Emit(origin + Y(h) + d * .5f, -d * 3 + d.Cross(Vector3.Up) * 1.5f, "151026", R(.35f, .67f), .47f, .36f, 4, 1.75f, true, .93f);
            particles.Emit(origin + Y(h) + d * .23f, Jitter() * (overcast ? 5 : 2), i % 2 == 0 ? "8b54ff" : "72e5ff", .027f, .39f, 2.6f, 2, 2, stretch: .84f);
            particles.Emit(origin.Lerp(end, i / 42f) + Y(R(.72f, 1.11f)), Jitter() * .63f, "2a1c3f", .4f, .41f, -1, 2, 2, true, .79f);
            particles.Emit(end + d * .33f + Y(.13f), d * R(1.4f, 3.8f), "4a425c", R(.28f, .54f), .53f, -.31f, 2, 2, true, .74f);
            particles.Emit(end + Y(.1f) + d * .44f, Y(R(1, 5)) + d, "79cbff", .021f, .68f, 5, 1.7f, 1, stretch: .54f);
        }
        Wave(end + Y(.06f), Vector3.Up, "9b7bff", 2.53f);
        Flash(end + Y(.8f), "866aff", 3.1f, .26f);
        if (overcast) { Sparks(end + Y(1), "bc8aff", 36); Wave(end + Y(.9f), (end - origin).Normalized(), "82faff", 3); }
    }
    public void Aura(KnightRig rig, Vector3 chest, float dt)
    {
        float t = (float)(Time.GetTicksMsec() % 60000) * .004f;
        chest = rig.At("AuraAnchor");
        var p = chest + Facing(t) * .36f + Y(.21f * Sin(t));
        particles.Emit(p, Y(.32f) + Facing(t + Pi * .5f) * 1.25f, "ff971e", .126f, .49f, -.25f, .84f, 1.1f, opacity: .24f, stretch: 1.18f);
        if (R(0, 1) < dt * 31) particles.Emit(chest + Jitter() * .49f, Y(R(.76f, 1.83f)), "ffad38", .019f, .83f, -.35f, .7f, 3.4f, stretch: .64f);
        if (rig.Glowing) particles.Emit(rig.BladeBase.Lerp(rig.Tip, R(.1f, 1)), Y(.77f) + Jitter() * .34f, "ff8731", .023f, .39f, -1, 1, 2.4f, stretch: .58f);
    }
    private readonly Shader ribbonShader = new() { Code = """
        shader_type spatial;
        render_mode unshaded, blend_add, cull_disabled, depth_draw_never;
        uniform vec4 tint : source_color;
        uniform float fade;
        void fragment(){
            float band=pow(UV.y,4.);
            ALBEDO=tint.rgb*(.87+band*1.5)+vec3(.46)*smoothstep(.967,1.,UV.y);
            ALPHA=(.024+.79*band)*fade;
        }
        """ };
    public void Slash(Vector3 last, Vector3 tip, Vector3 grip, bool glow, string? tint = null)
    {
        if (last.DistanceTo(tip) > 2.5f || last.DistanceSquaredTo(tip) < .000001f) return;
        var mesh = new ImmediateMesh();
        var mat = new ShaderMaterial { Shader = ribbonShader };
        mat.SetShaderParameter("tint", new Color(tint ?? (glow ? "ff971e" : "92b1cd"))); mat.SetShaderParameter("fade", .8f);
        var n = ShowMesh(g, mesh, mat, default);
        n.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
        for (int i = 0; i <= 4; i++)
        {
            float u = i / 4f;
            var p = last.Lerp(tip, u);
            mesh.SurfaceSetUV(new(u, 0)); mesh.SurfaceAddVertex(p.Lerp(grip, tint!=null ? glow ? .43f : .09f : glow ? .65f : .21f));
            mesh.SurfaceSetUV(new(u, 1)); mesh.SurfaceAddVertex(p);
        }
        mesh.SurfaceEnd();
        var t = n.CreateTween(); t.TweenMethod(Callable.From<float>(value => mat.SetShaderParameter("fade", value)), .8f, 0f, glow ? .19f : .1f);
        t.TweenCallback(Callable.From(n.QueueFree));
        if (glow) for (int j = 0; j < 4; j++) particles.Emit(tip + Jitter() * .09f, (tip - last) * 5 + Jitter(), tint ?? "ffb83b", .023f, .34f, 4, 3, 1, stretch: .71f);
    }
    public void Fists(KnightRig rig)
    {
        foreach (var fist in new[] { rig.LeftFist, rig.RightFist })
        {
            var center = rig.Root.ToGlobal(Y(1.38f)); var axis = (center - fist).Normalized();
            var across = axis.Cross(Vector3.Up).Normalized();
            float t = (float)(Time.GetTicksMsec() % 60000) * .016f;
            Vector3 Wrap(float a) => fist + axis * (a * .034f) + .101f * (across * Cos(a + t) + axis.Cross(across) * Sin(a + t));
            var p = Wrap(0);
            for (int i = 1; i <= 8; i++)
            {
                var next = Wrap(i * .75f) + Jitter() * .012f;
                particles.Emit(next, (next - p) * 7, i % 2 == 0 ? "985cff" : "62dfff", .036f, .117f, 0, 4, 1, stretch: .94f);
                if (i % 3 == 0 && R(0, 1) < .39f) Line(p, next, "9a72ff", .009f, .07f);
                p = next;
            }
        }
    }
    public void Barrage(Vector3 fist, Vector3 dir, int hit)
    {
        string color = (hit & 1) == 0 ? "60edff" : "ac62ff";
        var tip = fist + dir * (hit == 7 ? 1.02f : .64f);
        var side = dir.Cross(Vector3.Up);
        // Two short spirals sweep outward from the moving glove.
        for (int strand = 0; strand < 2; strand++)
        {
            var last = fist;
            for (int k = 1; k <= 7; k++)
            {
                float u = k / 7f, angle = strand * Pi + u * 4.8f + hit;
                var next = fist.Lerp(tip, u) + (side * Cos(angle) + Y(Sin(angle))) * (.12f * Sin(Pi * u));
                Line(last, next, strand == 0 ? color : "d9faff", .016f * (1 - .68f * u), .065f);
                last = next;
            }
        }
        Flash(fist, color, 1.38f, .09f, 1.25f);
        Wave(tip, dir, color, hit == 7 ? 2.1f : .82f);
        for (int i = 0; i < 12; i++)
            particles.Emit(fist + .085f * Jitter(), dir * R(5, 10) + Jitter(), color, .039f, .137f, 0, 2, 1, stretch: 1.26f);
    }
    public void MartialImpact(Vector3 p, Vector3 dir)
    {
        Wave(p, dir, "72eeff", 2.24f);
        Flash(p, "934dff", 3.7f, .15f);
        for (int i = 0; i < 29; i++) particles.Emit(p, dir * R(2, 5) + Jitter() * 4, i % 2 == 0 ? "ab70ff" : "60defe", .029f, .33f, 3, 3, 1, stretch: .7f);
    }
    public void Parry(Vector3 p, Vector3 direction)
    {
        Wave(p, direction, "ffefa7", 2.05f);
        Flash(p, "fff1b8", 6, .13f);
        for (int i = 0; i < 57; i++) particles.Emit(p, Jitter() * R(2, 8) + Y(1.7f) + direction * 3.6f, i % 4 == 0 ? "ffed96" : "ff8214",
            R(.014f, .034f), R(.43f, .95f), 13, 1.4f, .2f, stretch: 1.1f, bounce: true);
    }
}
