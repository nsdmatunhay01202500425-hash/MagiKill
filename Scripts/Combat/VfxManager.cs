public sealed partial class VfxManager
{
    private readonly GameRoot g;
    private readonly ParticleField particles;
    private readonly Shader sealShader = ArcaneSeal.MakeShader();
    private readonly List<ArcaneSeal> seals = [];
    private readonly List<Orb> shots = [];
    private readonly List<Pending> pending = [];
    private readonly List<Fragment> debris = [];
    private readonly Dictionary<string, Material> colors = [];
    private readonly Mesh chipMesh = new BoxMesh(), stoneMesh = new SphereMesh { Height = 1, Radius = .5f, RadialSegments = 6, Rings = 3 };
    private readonly RandomNumberGenerator random = new() { Seed = 6371 };
    private sealed class Orb(Node3D node, Vector3 velocity, float power, bool hostile)
    {
        public readonly Node3D Node = node;
        public Vector3 Velocity = velocity;
        public readonly float Initial=velocity.Length();
        public bool Eligible,Held,Warned,Area,Planted;
        public readonly Vector3 OriginalScale=node.Scale;
        public int Turns;
        public EnemyKnight? Holder,Sender;
        public Vector3 Contact,LastPoint;
        public string Color="ff6817",Tint="ffb338";
        public readonly float Power = power;
        public bool Hostile = hostile;
        public readonly HashSet<EnemyKnight> Checked = [];
        public float Life = 3;
    }
    private sealed record Pending(ArcaneSeal Seal, Spell Spell, Vector3 Origin, Vector3 Direction, KnightRig? Rig, bool Compressed = false);
    private sealed class Fragment(Node3D node, Vector3 velocity, Vector3 angular, float life)
    {
        public readonly Node3D Node = node;
        public Vector3 Speed = velocity, Spin = angular;
        public float Life = life;
    }
    public readonly SpearModels Weapons;
    public VfxManager(GameRoot game)
    {
        g = game; particles = new(g); Weapons=new(game);
    }
    public int SpellCircles { get; private set; }
    public int SpellsLaunched { get; private set; }
    public int MageShots { get; private set; }
    public int LiveParticles => particles.Count;
    public Vector3 LastShotCenter { get; private set; }
    public Vector3 LastSealCenter { get; private set; }
    private float R(float a, float b) => random.RandfRange(a, b);
    private Vector3 Jitter() => V(R(-1, 1), R(-1, 1), R(-1, 1));
    private Material ColorMat(string c)
    {
        if (!colors.TryGetValue(c, out var m)) colors[c] = m = Glow(c, 4);
        return m;
    }
    private int lightCount;
    public void Flash(Vector3 p, string hex, float energy, float duration, float range = 5)
    {
        if (lightCount >= 18) return;
        lightCount++;
        var n = Add(g, new OmniLight3D { Position = p, LightColor = new(hex), LightEnergy = energy, OmniRange = range });
        var t = n.CreateTween(); t.TweenProperty(n, "light_energy", 0, duration);
        t.TweenCallback(Callable.From(() => { lightCount--; n.QueueFree(); }));
    }
    public void Sparks(Vector3 p, string hex, int count = 12)
    {
        for (int i = 0; i < count; i++)
            particles.Emit(p, Jitter() * R(1, 5) + Y(1.5f), hex, R(.012f, .032f), R(.18f, .65f), 8, 1.35f, .4f, stretch: .73f, bounce: true);
        Flash(p, hex, 1.6f, .14f);
    }
    public void Chips(Vector3 p, bool wood, int count = 5, Vector3 direction = default)
    {
        var dir = Flat(direction).Normalized();
        for (int i = 0; i < count && debris.Count < 112; i++)
        {
            var vel = dir * R(1, 4) + Jitter() * V(2, wood ? .7f : 2, 2) + Y(R(.3f, 2.1f));
            var node = ShowMesh(g, wood ? chipMesh : stoneMesh, wood ? g.Art.Heart : g.Art.Stone, p);
            node.Scale = wood ? V(.02f, .018f, R(.062f, .19f)) : Vector3.One * R(.045f, .126f);
            node.Quaternion = new Quaternion(Vector3.Back, vel.Normalized());
            debris.Add(new(node, vel, Jitter() * 14, R(.42f, 1.2f)));
        }
        for (int i = 0; i < count; i++)
        {
            particles.Emit(p + Jitter() * .18f, dir * .6f + Jitter() * 1.7f + Y(.63f), wood ? "b99a6c" : "77787a",
                wood ? .21f : .59f, R(.47f, 1.63f), -.16f, 1.52f, 1.4f, true, .53f);
            if (wood) particles.Emit(p, Jitter() * V(3, .44f, 3), "d9ae71", .012f, .73f, 1.5f, 1.8f, .4f, opacity: .5f);
        }
    }
    public void Mist(Vector3 p, bool dark = false)
    {
        for (int i = 0; i < 16; i++) particles.Emit(p + Jitter() * .26f, Jitter() * 1.25f + Y(.54f),
            dark ? "171320" : "8c7861", R(.24f, .62f), R(.41f, .97f), -.31f, 1.57f, 2.6f, true, .67f);
    }
    public void Flame(Vector3 p, float scale)
    {
        float s = Clamp(scale, .64f, 1.6f);
        for (int i = 0; i < 6; i++)
        {
            var origin = p + Jitter() * .23f;
            var v = Y(R(.8f, 1.8f)) + Jitter() * .37f;
            particles.Emit(origin, v, "ffd580", .136f * s, .28f, -1.2f, .65f, 1.6f, stretch: .45f);
            particles.Emit(origin + Y(.07f), v, "ff4512", .22f * s, .58f, -.54f, .6f, 2.9f, opacity: .69f, stretch: .59f);
            particles.Emit(origin, v + Jitter() * .71f, "ff3511", R(.01f, .032f), R(.63f, 1.51f), -.62f, .6f, 2.4f, stretch: .67f);
        }
        particles.Emit(p + Y(.45f), Y(1.11f) + Jitter() * .31f, "25232a", .73f, 1.69f, -.36f, .42f, 1.65f, true, .77f);
        Flash(p, "ff6b24", R(.9f, 2.5f), .26f, 3);
    }
    public void Explosion(Vector3 p)
    {
        Sparks(p, "ff7a18", 52); Mist(p, true);
        for (int i = 0; i < 26; i++) particles.Emit(p, Jitter() * 6, i % 2 == 0 ? "ff4815" : "ffbd5f", R(.45f, 1.14f), .52f, -2, 1.5f, 1.32f);
        Wave(p, Vector3.Up, "ff8838", 6.5f);
        Flash(p, "ff7224", 10, .47f, 10); g.Sound.Play(Cue.Fire);
    }
    public void Line(Vector3 a, Vector3 b, string color, float width, float life)
    {
        if (a.DistanceSquaredTo(b) < .00001f) return;
        var n = Tube(g, ColorMat(color), a, b, width, width * .65f, 5);
        n.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        var tween = n.CreateTween(); tween.TweenProperty(n, "scale", V(.01f, 1, .01f), life);
        tween.TweenCallback(Callable.From(n.QueueFree));
    }
    private void Bolt(Vector3 p, Vector3 end, float width)
    {
        int steps = Clamp((int)(p.DistanceTo(end) * 2), 5, 42);
        var last = p;
        for (int i = 1; i <= steps; i++)
        {
            var next = i == steps ? end : p.Lerp(end, (float)i / steps) + Jitter() * .24f;
            Line(last, next, "6ee7ff", width, .21f);
            Line(last, next, "ffffff", width * .56f, .25f);
            if (i % 4 == 1) Line(next, next + Jitter() * .84f, "579eff", width * .44f, .17f);
            last = next;
        }
    }
    private void Wave(Vector3 center, Vector3 normal, string color, float size)
    {
        seals.Add(new(g, sealShader, SealKind.Wave, center, normal, size, .25f, .09f, color, "ffffff"));
    }
    public ArcaneSeal Sign(Vector3 center, Vector3 normal)
    {
        var seal = new ArcaneSeal(g, sealShader, SealKind.Rune, center, normal, 1.6f, .30f, .52f, "ffae19", "ffe997");
        seals.Add(seal); return seal;
    }
    public ArcaneSeal Rift(Vector3 p, Vector3 dir)
    {
        var gate = new ArcaneSeal(g, sealShader, SealKind.Rune, p, dir, 1.75f, .38f, .57f, "ffae19", "ffe997");
        seals.Add(gate); Flash(p, "ffae19", 3.8f, .61f);
        for (int i = 0; i < 36; i++)
        {
            var v = Vector3.Up * Sin(Tau * i / 36) + dir.Cross(Vector3.Up) * Cos(Tau * i / 36);
            particles.Emit(p + v * .78f, -v * 1.4f, "ffae19", .092f, .66f, 0, .73f, 1, opacity: .79f, stretch: 1.73f);
        }
        return gate;
    }
    public void Cast(Vector3 p, Vector3 dir)
    {
        MageShots++; Sparks(p, "ffae19", 24); Wave(p, dir, "ffe997", 2.5f);
        Projectile(p, dir, 17, true); g.Sound.Play(Cue.Thunder, .51f);
    }
    private void Projectile(Vector3 from, Vector3 dir, float power, bool hostile, bool compressed = false)
    {
        var n = Pivot(g, from);
        float size = compressed ? .62f : 1f;
        if(hostile)Oval(n,ColorMat("ffae19"),default,Vector3.One*.139f*size);
        else
        {
            Oval(n,ColorMat("ffe5a0"),default,Vector3.One*.074f*size);
            var flame=new ShaderMaterial{Shader=new Shader{Code="""
                shader_type spatial;
                render_mode blend_add, unshaded, depth_draw_never;
                void fragment(){
                    float d=max(0.0,dot(NORMAL,VIEW));
                    float curl=sin(12.0*UV.x+TIME*13.0+4.0*cos(7.0*UV.y+TIME*9.0));
                    float f=smoothstep(.04,.83,d+.12*curl);
                    ALBEDO=mix(vec3(1.8,.035,.002),vec3(3.0,1.15,.09),f*f);
                    ALPHA=.15+.76*f;
                }
                """}};
            Oval(n,flame,default,Vector3.One*.183f*size);
        }
        Add(n, new OmniLight3D { LightColor = new(hostile ? "ffae19" : "ff6d25"), LightEnergy = compressed ? 4.2f : 3, OmniRange = 4 });
        shots.Add(new(n, dir * (hostile ? 13 : compressed ? 37.5f : 25), power, hostile){Eligible=!hostile});
    }
    public void Shoot(Vector3 from, Vector3 dir, Spell spell, KnightRig? rig = null, bool compressed = false)
    {
        g.Sound.Play(Cue.Click, .65f);
        if (spell.Type == DamageType.Physical)
        {
            foreach (var e in g.Enemies) e.Evade(from, dir, 83);
            var (body, p) = DamageSystem.Ray(g.Player, from, from + dir * 83);
            if(Intercept(from,p,out var stop))
            {
                Line(from,stop,"ffd891",.011f,.07f);Flash(from,"ffc574",3,.11f);
                g.Sound.Play(Cue.Shot);return;
            }
            Line(from, p, "ffd891", .011f, .07f); Flash(from, "ffc574", 3, .11f);
            if (body != null) Sparks(p, "ffc48e", 6);
            g.Sound.Play(Cue.Shot);
            DamageSystem.Apply(body, new(spell.Power, spell.Type, p, dir)); return;
        }
        bool fire = spell.Type == DamageType.Fire;
        string color = fire ? "ff7a1a" : "6ee7ff";
        var seal = new ArcaneSeal(g, sealShader, fire ? SealKind.Fire : SealKind.Lightning, from + dir * .12f, dir, compressed ? .55f : .85f, compressed ? .045f : .08f, .35f,
            color, fire ? "ffd580" : "ffffff", fire ? fireCircle : lightningCircle);
        Flash(seal.Center, color, 2, .14f);
        SpellCircles++; seals.Add(seal); pending.Add(new(seal, spell, from, dir, rig, compressed));
        for (int i = 0; i < 21; i++) particles.Emit(seal.Center, Jitter() * 1.67f, color, .017f, R(.13f, .4f), .6f, 1, 2, stretch: .63f);
    }
    private void Launch(Pending q, Vector3 from)
    {
        var dir = q.Direction;
        LastSealCenter = q.Seal.Center; LastShotCenter = from + dir * .12f; SpellsLaunched++;
        bool fire = q.Spell.Type == DamageType.Fire;
        string color = fire ? "ff7a1a" : "6ee7ff";
        Wave(LastSealCenter, dir, color, 1.96f); Flash(from, color, 4, .17f);
        if (fire)
        {
            Projectile(from, dir, q.Spell.Power, false, q.Compressed); g.Sound.Play(Cue.Fire, .52f); return;
        }
        foreach (var e in g.Enemies) e.Evade(from, dir, 83, true);
        var (body, p) = DamageSystem.Ray(g.Player, from, from + dir * 83);
        if(Intercept(from,p,out var stop))
        { Bolt(from,stop,.034f);g.Sound.Play(Cue.Thunder);return; }
        Bolt(from, p, .034f); Bolt(p, p + Y(23), .081f); Bolt(p, p + V(.85f, 5.7f, -.3f), .027f);
        Bolt(p, p + V(-1.16f, 4.2f, .11f), .019f); Sparks(from, "88bdff", 9);
        Flash(p - dir * .53f, "81bcff", 17, .31f, 12); Sparks(p, "aaddff", 25); g.Sound.Play(Cue.Thunder);
        foreach (var b in g.Props)
            if (b.Alive && b != body && b.Closest(p).DistanceTo(p) < 1.05f) b.Damage(new(q.Spell.Power, DamageType.Lightning, p, dir));
        DamageSystem.Apply(body, new(q.Spell.Power, DamageType.Lightning, p, dir));
    }
    public void Tick(float dt)
    {
        CatchIncoming=FinalExchange=false;
        ExtraTick(dt); BloodTick(dt);
        SkyTick(dt); SweepTick(dt);
        for (int i = seals.Count - 1; i >= 0; i--) if (!seals[i].Tick(dt)) seals.RemoveAt(i);
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            var q = pending[i]; var from = q.Origin;
            if (q.Rig != null && q.Rig.Gun.Visible && q.Rig.Muzzle.DistanceTo(from) < .64f &&
                DamageSystem.Ray(g.Player, g.Player.Chest, q.Rig.Muzzle, 3).Body == null) from = q.Rig.Muzzle;
            q.Seal.Face(from + q.Direction * .12f, q.Direction);
            if (q.Seal.Age < (q.Compressed ? .045f : .08f)) continue;
            Launch(q, from); pending.RemoveAt(i);
        }
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            var s = shots[i]; var p = s.Node.Position;
            if(s.Held){Hold(s);continue;}
            if (!s.Hostile)
                foreach (var e in g.Enemies)
                {
                    // Only one dodge roll per actor for this fireball, including a failed roll.
                    if (e.Kind!=Role.Scourger || p.DistanceTo(e.Chest)>4 || !s.Checked.Add(e)) continue;
                    e.Evade(p, s.Velocity.Normalized(), 4, true);
                }
            var result = DamageSystem.Ray(g, p, p + s.Velocity * dt, s.Hostile ? 19u : 7u);
            if(!s.Hostile && Intercept(p,result.Point,out var stop))
            {
                Sparks(stop,"ff9634",16);s.Node.QueueFree();shots.RemoveAt(i);continue;
            }
            if(Respond(s,p,result.Point,result.Body))continue;
            // Blink may have moved the target during this step.
            if(result.Body is EnemyKnight foe && Duelist(foe))result=DamageSystem.Ray(g,p,p+s.Velocity*dt,7);
            s.Node.Position = result.Point;EchoTrail(s,result.Point);
            var spin = Facing(s.Life * 34);
            particles.Emit(p, spin * 2, s.Eligible?s.Color:"ffae19", .36f, .25f, 0, 3, 2);
            particles.Emit(p, Jitter() * 2, s.Hostile ? "fff8be" : "ffc567", .044f, .37f, 1, 2, 3, stretch: .45f);
            if (!s.Hostile) particles.Emit(p, Y(.61f), "463533", .35f, .41f, -1, 1, 2, true, .6f);
            if (result.Body != null || (s.Life -= dt) <= 0)
            {
                if (s.Hostile)
                {
                    if (result.Body == g.Player || s.Area && g.Player.Chest.DistanceTo(result.Point)<2.5f &&
                        DamageSystem.Ray(g,result.Point,g.Player.Chest,2).Body==null)
                        g.Player.ArcaneDamage(s.Power, s.Velocity);
                    if(s.Area || s.Turns>0 && s.Color=="ff6817")
                    {
                        Explosion(result.Point);
                        foreach(var block in g.Props)
                            if(block.Alive && block.Closest(result.Point).DistanceTo(result.Point)<2.5f)
                                block.Damage(new(63,DamageType.Fire,result.Point,(block.Position-result.Point).Normalized()));
                    }
                    MartialImpact(result.Point, s.Velocity.Normalized());
                }
                else if(s.Turns>=4)
                {
                    FinalBursts++;Burst(result.Point,s.Color,5);Wave(result.Point,Vector3.Up,"ffdb78",6);
                    DamageSystem.Blast(g,result.Point,s.Power,5.2f,true,result.Body);
                }
                else if(s.Color=="ff6817")DamageSystem.Blast(g,result.Point,s.Power,4,false,s.Turns>0?result.Body:null);
                else DamageSystem.Apply(result.Body,new(s.Power,DamageType.Physical,result.Point,s.Velocity.Normalized()));
                s.Node.QueueFree(); shots.RemoveAt(i);
            }
        }
        for (int i = debris.Count - 1; i >= 0; i--)
        {
            var f = debris[i];
            if ((f.Life -= dt) <= 0) { f.Node.QueueFree(); debris.RemoveAt(i); continue; }
            f.Speed = (f.Speed - Y(dt * 10)) * Exp(-.75f * dt);
            f.Node.Position += f.Speed * dt; f.Node.Rotation += f.Spin * dt;
            var pos = f.Node.Position; float h = PlainsGenerator.Ground(pos.X, pos.Z);
            if (pos.Y < h && f.Speed.Y < 0) { f.Speed = V(f.Speed.X, -f.Speed.Y * .55f, f.Speed.Z) * .64f; f.Spin *= .53f; }
            if (f.Life < .18f) f.Node.Scale *= Exp(-dt * 16);
        }
        particles.Tick(dt);
    }
}
