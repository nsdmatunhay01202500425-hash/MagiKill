public sealed class VfxManager(GameRoot g)
{
    private sealed class Fleck(Node3D n, Vector3 vel, float life, float fall)
    {
        public Node3D Node = n;
        public Vector3 Speed = vel, Scale = n.Scale;
        public float Time = life, Duration = life, Gravity = fall;
    }
    private sealed class Orb(Node3D model, Vector3 velocity, float damage)
    {
        public Node3D Node = model;
        public Vector3 Velocity = velocity;
        public float Power = damage, Life = 3;
    }
    private readonly List<Fleck> active = [];
    private readonly List<Orb> shots = [];
    private readonly Dictionary<string, Material> colors = [];
    private readonly Mesh sphere = new SphereMesh { Radius = 1, Height = 2, RadialSegments = 8, Rings = 4 };
    private readonly Mesh cube = new BoxMesh();
    private float R(float a, float b) => g.Rng.RandfRange(a, b);
    private Vector3 Jitter() => V(R(-1, 1), R(-1, 1), R(-1, 1));
    private Material ColorMat(string c)
    {
        if (!colors.TryGetValue(c, out var m)) colors[c] = m = Glow(c, 4);
        return m;
    }
    private void FleckAt(Vector3 p, Material mat, Vector3 velocity, float life, Vector3 size, float gravity, bool round = false)
    {
        if (active.Count > 560) return;
        var n = ShowMesh(g, round ? sphere : cube, mat, p);
        n.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        n.Quaternion = new Quaternion(Vector3.Up, velocity.Normalized());
        n.Scale = size; active.Add(new(n, velocity, life, gravity));
    }
    public void Flash(Vector3 p, string hex, float energy, float duration, float range = 5)
    {
        var n = Add(g, new OmniLight3D { Position = p, LightColor = new(hex), LightEnergy = energy, OmniRange = range });
        var t = n.CreateTween(); t.TweenProperty(n, "light_energy", 0, duration); t.TweenCallback(Callable.From(n.QueueFree));
    }
    public void Sparks(Vector3 p, string hex, int count = 12)
    {
        for (int i = 0; i < count; i++)
            FleckAt(p, ColorMat(hex), Jitter() * R(1, 5) + Y(1.5f), R(.14f, .57f), V(.019f, R(.07f, .26f), .019f), 8);
        Flash(p, hex, 2, .17f);
    }
    public void Chips(Vector3 p, bool wood, int count = 5)
    {
        for (int i = 0; i < count; i++)
            FleckAt(p, wood ? g.Art.Heart : g.Art.Stone, Jitter() * 3 + Y(2), R(.24f, .72f), wood ? V(.045f, .24f, .033f) : Vector3.One * R(.04f, .14f), 10);
    }
    public void Mist(Vector3 p, bool dark = false)
    {
        for (int i = 0; i < 17; i++)
            FleckAt(p + Jitter() * .35f, dark ? g.Art.Black : g.Art.Grass, Jitter() * 1.33f + Y(1), R(.27f, .73f), Vector3.One * R(.078f, dark ? .39f : .16f), -.7f, true);
        if (dark) Sparks(p, "99b7ff", 16);
    }
    public void Flame(Vector3 p, float scale)
    {
        for (int i = 0; i < 5; i++)
            FleckAt(p + Jitter() * .31f, ColorMat(i % 2 == 0 ? "ff5010" : "ffab2c"), Y(R(1, 2.3f)) + Jitter() * .45f, R(.23f, .47f), V(.078f, .26f, .075f) * scale, -1, true);
        FleckAt(p + Y(.5f), g.Art.Black, Y(1.33f) + Jitter() * .37f, .88f, V(.23f, .22f, .26f), -.4f, true);
        Flash(p, "ff6b24", R(.9f, 2.5f), .26f, 3);
    }
    public void Explosion(Vector3 p)
    {
        Sparks(p, "ff7a18", 52); Mist(p, true);
        for (int i = 0; i < 24; i++) FleckAt(p, ColorMat(i % 2 == 0 ? "ff4e18" : "ffaf44"), Jitter() * 6, .46f, Vector3.One * R(.17f, .68f), -2, true);
        Flash(p, "ff7224", 10, .47f, 10); g.Sound.Play(Cue.Fire);
    }
    public void Line(Vector3 a, Vector3 b, string hex, float width, float life)
    {
        if (a.DistanceSquaredTo(b) < .00001f) return;
        var n = Tube(g, ColorMat(hex), a, b, width, width * .65f, 5);
        n.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        active.Add(new(n, default, life, 0));
    }
    private void Bolt(Vector3 p, Vector3 end, float width)
    {
        int steps = Clamp((int)(p.DistanceTo(end) * 2), 5, 60);
        var last = p;
        for (int i = 1; i <= steps; i++)
        {
            var next = i == steps ? end : p.Lerp(end, (float)i / steps) + Jitter() * .24f;
            Line(last, next, "a5dfff", width, .21f);
            if (i % 4 == 1) Line(next, next + Jitter() * .84f, "579eff", width * .44f, .17f);
            last = next;
        }
    }
    public void Shoot(Vector3 from, Vector3 dir, Spell spell)
    {
        g.Sound.Play(Cue.Click, .65f);
        if (spell.Type == DamageType.Fire)
        {
            var n = Pivot(g, from);
            Oval(n, ColorMat("ff842b"), default, Vector3.One * .19f);
            Add(n, new OmniLight3D { LightColor = new("ff6d25"), LightEnergy = 3, OmniRange = 4 });
            shots.Add(new(n, dir * 25, spell.Power)); g.Sound.Play(Cue.Fire, .52f); return;
        }
        var (body, p) = DamageSystem.Ray(g.Player, from, from + dir * 83);
        if (spell.Type == DamageType.Lightning)
        {
            Bolt(from, p, .043f); Bolt(p, p + Y(23), .087f);
            Bolt(p, p + V(.85f, 5.7f, -.3f), .027f);
            Bolt(p, p + V(-1.16f, 4.2f, .11f), .019f);
            Sparks(from, "88bdff", 9);
            Flash(p - dir * .53f, "81bcff", 17, .31f, 12); Sparks(p, "aaddff", 25); g.Sound.Play(Cue.Thunder);
            foreach (var b in g.Props)
                if (b.Alive && b != body && b.Closest(p).DistanceTo(p) < 1.05f) b.Damage(new(spell.Power, spell.Type, p, dir));
        }
        else
        {
            Line(from, p, "ffd891", .011f, .07f);
            Flash(from, "ffc574", 3, .11f); if (body != null) Sparks(p, "ffc48e", 6); g.Sound.Play(Cue.Shot);
        }
        DamageSystem.Apply(body, new(spell.Power, spell.Type, p, dir));
    }
    public void Tick(float dt)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            var s = shots[i]; var p = s.Node.Position;
            var result = DamageSystem.Ray(g, p, p + s.Velocity * dt);
            s.Node.Position = result.Point;
            FleckAt(p, ColorMat("ff6712"), Jitter(), .25f, Vector3.One * .13f, 0, true);
            if (result.Body != null || (s.Life -= dt) <= 0)
            {
                DamageSystem.Blast(g, result.Point, s.Power);
                s.Node.QueueFree(); shots.RemoveAt(i);
            }
        }
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var f = active[i];
            if ((f.Time -= dt) <= 0) { f.Node.QueueFree(); active.RemoveAt(i); continue; }
            f.Speed -= Y(f.Gravity * dt); f.Node.Position += f.Speed * dt;
            float size = Min(1, f.Time / f.Duration * 1.4f);
            f.Node.Scale = f.Scale * V(size, f.Speed.IsZeroApprox() ? 1 : size, size);
        }
    }
}
