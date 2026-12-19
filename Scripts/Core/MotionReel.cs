// Use combat poses, including the barrage effects, without hit-stop.
public sealed class MotionReel
{
    private readonly KnightRig[] cast = new KnightRig[7];
    private readonly Camera3D camera;
    private readonly VfxManager fx;
    private readonly GameRoot g;
    private readonly Label title, caption, number;
    private readonly ColorRect progress;
    private int index;
    private float time;
    private readonly bool capture = OS.GetCmdlineUserArgs().Contains("--capture");
    private readonly bool sample = OS.GetCmdlineUserArgs().Contains("--sample");
    private readonly record struct Shot(Role Who, string Name, string Label, float Yaw, float Height, float Width, params string[] Clips);
    private static readonly Shot[] roster = [
        new(Role.Revenant,"Grim Knight","Magic barrage   /   eight hits",2.20f,1.05f,3.05f,"Idle","MagicBarrage","Idle"),
        new(Role.Revenant,"Grim Knight","Roundhouse   /   spinning double kick",1.93f,1.01f,2.94f,"Idle","Roundhouse","SpinKickCombo","Idle"),
        new(Role.Revenant,"Grim Knight","Jab   /   cross   /   hook   /   body shot",1.99f,1.02f,2.64f,"Idle","MartialCombo","LiverStrike","Idle"),
        new(Role.Revenant,"Grim Knight","Guard step   /   pivot   /   roundhouse",3.04f,1.04f,2.84f,"Route","Roundhouse","Idle"),
        new(Role.Revenant,"Grim Knight","Superman punch   /   flying knee",1.89f,1.14f,3.06f,"Idle","SupermanPunch","FlyingKnee","Idle"),
        new(Role.Revenant,"Grim Knight","Spinning backfist   /   charged punch",2.53f,1.03f,2.78f,"Idle","SpinningBackfist","EnhancedMagicPunch","Idle"),
        new(Role.Assassin,"Assassin","Sprint   /   sidestep   /   cut",2.96f,1.05f,3.13f,"Route","SwordSlash","Idle"),
        new(Role.Varkhen,"Varkhen","Armored stride   /   overhead slam",2.93f,1.47f,4.44f,"Route","Attack3_OverheadSlam","Idle"),
        new(Role.Marksman,"Undead Marksman","Retreat   /   change direction   /   bayonet",2.88f,1.02f,3.06f,"Route","BayonetStab","Idle"),
        new(Role.Soldier,"Cursed Soldier","Uneven pursuit   /   lunging cleave",2.96f,1.05f,3.38f,"Route","Attack2_LungingCleave","Idle"),
        new(Role.Demon,"King’s Demon","Banked glide   /   blood volley",2.80f,1.32f,3.51f,"Route","CastBloodArrows","Idle"),
        new(Role.Scourger,"The Scourger","Rear strike   /   blink   /   pursuit",2.22f,1.54f,4.66f,"Rear Attack","RapidBlinkDodge","Route"),
        new(Role.Scourger,"The Scourger","Bound   /   whirlwind",2.44f,1.61f,4.48f,"Route","Attack3_WhirlwindCleave","Idle")
    ];
    private readonly bool highlights = OS.GetCmdlineUserArgs().Contains("--highlights");
    private readonly Shot[] shots;
    private static float Duration(KnightRig rig, string clip) => clip switch
    {
        "Idle" => .28f, "Route" => 2.18f, _ => rig.Model.Length(clip) / Motion.AttackRate(clip)
    };
    private static Vector3 Route(Role role, float t, float yaw)
    {
        float speed = role switch { Role.Marksman => 1.88f, Role.Assassin => 3.9f, Role.Scourger => 5.4f, _ => 2.06f };
        var first = role == Role.Marksman ? Vector3.Back : Vector3.Forward;
        var second = role == Role.Scourger ? V(.74f, 0, -.67f) : role == Role.Revenant ? Vector3.Right : V(.75f, 0, -.66f);
        var dir = first.Lerp(second, SmoothStep(.8f, 1.12f, t)).Rotated(Vector3.Up, yaw);
        return dir * speed * SmoothStep(0, .14f, t) * (1 - SmoothStep(1.52f, 1.76f, t));
    }
    public MotionReel(GameRoot game)
    {
        g = game; fx = new(g);
        shots = highlights ? [roster[0], roster[1], roster[3], roster[6], roster[7], roster[8], roster[9], roster[11]] : roster;
        camera = Stage(g);
        var layer = Add(g, new CanvasLayer());
        Label TextAt(string text, int size, float x, float y, string color)
        {
            var l = Add(layer, new Label { Text = text, Position = new Vector2(x, y), Modulate = new Color(color) });
            l.AddThemeFontSizeOverride("font_size", size); l.AddThemeConstantOverride("outline_size", 4);
            l.AddThemeColorOverride("font_outline_color", new Color("0c111990")); return l;
        }
        TextAt("M A G I K I L L    /    M O T I O N   S T U D Y", 17, 53, 41, "e1bd85");
        title = TextAt("", 41, 51, 69, "f7f3ea"); caption = TextAt("", 21, 54, 128, "d1dce9");
        number = TextAt("", 22, 1298, 44, "e1bd85");
        Add(layer, new ColorRect { Position = new Vector2(54, 757), Size = new Vector2(1332, 3), Color = new Color("505968") });
        progress = Add(layer, new ColorRect { Position = new Vector2(54, 757), Color = new Color("e6bc77") });
        for (int i = 0; i < cast.Length; i++) { var rig = cast[i] = new KnightRig(g, (Role)i); rig.MotionRig.FlatStage = true; rig.Root.Hide(); }
        Reset();
    }
    public static Camera3D Stage(GameRoot g)
    {
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color("192135"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color("c8dbed"),
            AmbientLightEnergy = .9f,
            TonemapMode = Godot.Environment.ToneMapper.Aces
        };
        Add(g, new WorldEnvironment { Environment = env });
        var stageCamera = Add(g, new Camera3D { Current = true, Fov = 32, Near = .1f });
        Add(g, new DirectionalLight3D { RotationDegrees = V(-48, 33, 0), LightColor = new("ffe1b8"), LightEnergy = 2.5f, ShadowEnabled = true, DirectionalShadowMaxDistance = 13 });
        Add(g, new DirectionalLight3D { RotationDegrees = V(-20, -132, 0), LightColor = new("badaff"), LightEnergy = 2.1f });
        Add(g, new OmniLight3D { Position = V(-2, 3, 2), LightColor = new("fff4d8"), LightEnergy = 4, OmniRange = 8 });
        var stage = new ShaderMaterial { Shader = new Shader { Code = """
            shader_type spatial;
            render_mode cull_disabled;
            varying vec3 p;
            void vertex(){ p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz; }
            void fragment(){
                float d=length(p);
                float ring=1.-smoothstep(.002,.018,abs(d-2.72));
                ring+=.5*(1.-smoothstep(.002,.012,abs(d-2.82)));
                vec2 grid=abs(fract(p.xz+.5)-.5);
                float line=1.-smoothstep(.002,.009,min(grid.x,grid.y));
                ALBEDO=mix(vec3(.095,.124,.157),vec3(.014,.021,.038),smoothstep(0.,6.,d));
                ALBEDO+=vec3(.018)*line*(1.-smoothstep(2.,5.,d))+vec3(.38,.24,.12)*ring;
                SPECULAR=0.;ROUGHNESS=1.;
                ALBEDO*=1.-smoothstep(3.,9.,d);
                EMISSION=vec3(.125,.166,.219)*smoothstep(1.2,6.,d);
                EMISSION*=1.-.52*smoothstep(5.,12.,d);
            }
            """ } };
        // A curved cyclorama keeps a hard horizon out of the silhouette.
        var surface = new SurfaceTool(); surface.Begin(Mesh.PrimitiveType.Triangles);
        Vector3 Sweep(float x, int slice)
        {
            if (slice == 0) return V(x, 0, 30);
            float theta = (slice - 1) * Pi / 40;
            if (slice > 21) return V(x, 36, -6);
            return V(x, 2 * (1 - Cos(theta)), -4 - 2 * Sin(theta));
        }
        for (int i = 0; i < 22; i++)
        {
            var a = Sweep(-110, i); var b = Sweep(110, i); var c = Sweep(110, i + 1); var d = Sweep(-110, i + 1);
            Tri(surface, a, d, c, default, Vector2.Up, Vector2.One); Tri(surface, a, c, b, default, Vector2.One, Vector2.Right);
        }
        ShowMesh(g, Finish(surface), stage, default);
        return stageCamera;
    }
    private void Reset()
    {
        time = 0;
        foreach (var member in cast) member.Root.Hide();
        var shot = shots[index]; var actor = cast[(int)shot.Who];
        title.Text = shot.Name; caption.Text = shot.Label; number.Text = $"{index + 1:00}   /   {shots.Length:00}";
        actor.Root.Show(); actor.Root.Rotation = Y(shot.Yaw);
        actor.Root.Position = actor.Root.Basis.Z * shot.Clips.Sum(c => Motion.Distance(c, Duration(actor, c))) * .5f;
        if (shot.Clips.Contains("RapidBlinkDodge")) actor.Root.Position -= actor.Root.Basis.X * .65f - actor.Root.Basis.Z * .44f;
        if (shot.Clips.Contains("Route"))
        {
            for (int k = 0; k < 132; k++) actor.Root.Position -= Route(shot.Who, k / 60f, shot.Yaw) / 120;
        }
        actor.Model.Play("Idle", .17f, 1, true);
        actor.MotionRig.Finish(0);
        camera.Position = V(0, shot.Height + .54f, shot.Width * 1.74f);
        camera.LookAt(V(0, shot.Height, 0));
    }
    public void Tick(float dt)
    {
        if (sample) dt = .105f;
        else if (!highlights) dt *= index == 0 ? 1 : index < 6 ? .80f : .95f;
        var shot = shots[index]; var rig = cast[(int)shot.Who];
        float total = shot.Clips.Sum(c => Duration(rig, c));
        float remain = dt;
        foreach (var clip in shot.Clips)
        {
            float length = Duration(rig, clip);
            float start = time;
            if (start >= length - .00001f) { time -= length; continue; }
            float step = Min(remain, length - start);
            if (step > .000001f)
            {
                bool melee = clip is "SwordSlash" or "Backhand" or "ComboFinish" or "HeavyCleave";
                float scale = melee ? 1 / length : Motion.AttackRate(clip);
                rig.Root.Position -= rig.Root.Basis.Z * (Motion.Distance(clip, (start + step) * scale) - Motion.Distance(clip, start * scale));
                if (clip == "Route")
                {
                    var velocity = Route(shot.Who, start + step * .5f, shot.Yaw);
                    rig.Root.Position += velocity * step;
                    rig.Root.Rotation = Y(shot.Yaw - .53f * SmoothStep(1.74f, 2.13f, start + step));
                    rig.MotionRig.Travel(rig.Root, velocity, step);
                }
                else if (shot.Who == Role.Assassin)
                    rig.Hero(step, 0, melee ? start / length : -1, length, false, false, 0, 0, clip == "DodgeRoll", clip == "Backhand", 0, 0, attack: clip, rollRate: .62f / .65f);
                else
                {
                    rig.Model.Play(clip, step, scale); rig.MotionRig.Finish(step);
                    if (clip == "RapidBlinkDodge" && start == 0)
                    {
                        var from = rig.Root.Position;
                        rig.Root.Position += rig.Root.Basis.X * 1.3f - rig.Root.Basis.Z * .88f;
                        fx.Shadow(rig, from, rig.Root.Position, true);
                    }
                    if (clip == "MagicBarrage")
                    {
                        fx.Fists(rig);
                        for (int i = 0; i < EnemyKnight.BarrageHits.Length; i++)
                        {
                            float at = EnemyKnight.BarrageHits[i];
                            if (start < at && start + step >= at)
                                fx.Barrage((i & 1) == 0 ? rig.LeftFist : rig.RightFist, -rig.Root.Basis.Z, i);
                        }
                    }
                }
                remain -= step;
            }
            time = 0;
            if (remain < .000001f) break;
        }
        {
            var follow = rig.Root.Position * (shot.Clips.Contains("Route") ? .84f : .68f);
            camera.Position = V(0, shot.Height + .54f, shot.Width * 1.74f) + follow;
            camera.LookAt(V(0, shot.Height, 0) + follow);
        }
        fx.Tick(dt);
        elapsed += dt; time = elapsed;
        progress.Size = new Vector2(1332 * Min(1, time / total), 3);
        if (time < total) return;
        elapsed = 0;
        if (++index >= shots.Length) { if (capture) { g.GetTree().Quit(); index = 0; return; } index = 0; }
        Reset();
    }
    private float elapsed;
}
