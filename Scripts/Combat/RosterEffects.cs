public sealed partial class VfxManager
{
    private readonly ImageTexture fireCircle = Assets.Texture("magic_circle_fire"), lightningCircle = Assets.Texture("magic_circle_lightning");
    private readonly List<(Node3D node, Vector3 velocity, float damage, float time)> missiles = [];
    public int BloodLaunches, RifleShots, MagicRounds;
    public void Burst(Vector3 p, string color, float size)
    {
        Sparks(p, color, 30); Wave(p, Vector3.Up, color, size); Mist(p);
    }
    public void Cone(Vector3 origin, Vector3 dir)
    {
        for (int i = 1; i <= 5; i++) Wave(origin + dir * i * .66f, dir, "ffae19", .78f * i);
        MartialImpact(origin, dir);
    }
    public void Emerald(KnightRig rig)
    {
        foreach (var key in new[] { "GreenAuraAnchor", "ClawAnchor_L", "ClawAnchor_R", "TailTipAnchor" })
        {
            var p = rig.At(key);
            particles.Emit(p + Jitter() * .11f, Y(1.22f) + Jitter() * .51f, "19ff6e", .025f, .48f, -1, 1, 2, stretch: .82f);
            particles.Emit(p, Y(.97f) + Jitter() * .27f, "0a8a3c", .18f, .34f, -1, .72f, 2, opacity: .66f, stretch: 1.4f);
        }
    }
    public void Shadow(KnightRig rig, Vector3 from, Vector3 to, bool green)
    {
        string color = green ? "19ff6e" : "ff2a3c";
        Echo(rig, color); Flash(to + Y(1), color, 3, .24f);
        for (int i = 0; i < 30; i++)
        {
            var p = from.Lerp(to, i / 30f) + Y(R(.12f, 1.8f));
            particles.Emit(p, (to - from).Normalized() * 3 + Jitter(), color, .026f, .22f, .1f, 1, 3, stretch: 1.4f);
            particles.Emit((i % 2 == 0 ? from : to) + Y(R(0, 1.4f)), Jitter() + Y(.69f), green ? "052818" : "5e0914", .48f, .55f, -.8f, 2, 2, true, .8f);
        }
    }
    public void NecroRise(Vector3 from, Vector3 p)
    {
        Line(from, p, "a80f1e", .05f, .42f);
        seals.Add(new(g, sealShader, SealKind.Rune, p + Y(.12f), Vector3.Up, 3.3f, .33f, .92f, "a80f1e", "ff2a3c"));
        Sparks(p, "ff2a3c", 48);
        for (int i = 0; i < 42; i++) particles.Emit(p + Facing(i) * R(.1f, .88f), Y(R(.74f, 2.6f)), "a80f1e", .41f, 1.31f, -.8f, .63f, 2, true, .82f);
    }
    public Node3D BloodSeed()
    {
        var node = Pivot(g, default);
        Oval(node, ColorMat("a80f1e"), default, Vector3.One);
        Tube(node, ColorMat("ff2a3c"), Y(.77f), Y(1.6f), 1.24f, .005f, 5);
        return node;
    }
    public void FormArrow(Node3D node, Vector3 p, Vector3 target, float t)
    {
        node.Position = p; node.Quaternion = new Quaternion(Vector3.Up, (target - p).Normalized());
        float r = Lerp(.19f, .045f, t); node.Scale = V(r, Lerp(.11f, .52f, t), r);
        node.GetChild<Node3D>(1).Scale = Vector3.One * Max(.001f, t * t);
        particles.Emit(p + Jitter() * .15f, Y(.63f), "ff2a3c", .025f, .38f, 0, 2, 2);
    }
    public void BloodShot(Vector3 p, Vector3 target, Node3D? arrow = null,EnemyKnight? caster=null)
    {
        var n = arrow ?? Oval(g, ColorMat("a80f1e"), p, Vector3.One * .18f);
        n.Position=p;
        Flash(p, "ff2a3c", 2, .26f); BloodLaunches++;
        if(arrow==null)
        {
            shots.Add(new Orb(n,(target-p).Normalized()*14,17,true){Eligible=true,Sender=caster,Color="a80f1e"});return;
        }
        missiles.Add((n, (target - p).Normalized() * (arrow == null ? 14 : 23), arrow == null ? 17 : 6, 3.2f));
    }
    public void Rifle(Vector3 p, Vector3 target, bool magic,EnemyKnight? caster=null)
    {
        var dir = (target - p).Normalized(); RifleShots++;
        var result = DamageSystem.Ray(g, p, p + dir * 55, 19);
        if (magic)
        {
            MagicRounds++;
            seals.Add(new(g, sealShader, SealKind.Rune, p + dir * .06f, dir, .59f, .05f, .23f, "ff2a3c", "b572ff"));
        }
        if(magic)
        {
            var orb=Oval(g,ColorMat("ff2447"),p,Vector3.One*.103f);
            shots.Add(new Orb(orb,dir*32,14,true){Eligible=true,Sender=caster,Color="ff2447"});
            g.Sound.Play(Cue.Shot,.52f);return;
        }
        string color = "ffc166";
        Line(p, result.Point, color, magic ? .019f : .008f, .1f); Flash(p, color, 2, .12f);
        Sparks(result.Point, color, 6); g.Sound.Play(Cue.Shot, .52f);
        if (result.Body == g.Player) g.Player.ArcaneDamage(magic ? 14 : 8, dir);
    }
    private void BloodTick(float dt)
    {
        for (int i = missiles.Count - 1; i >= 0; i--)
        {
            var (node, v, damage, time) = missiles[i]; var p = node.Position;
            var hit = DamageSystem.Ray(g, p, p + v * dt, 19);
            if(Intercept(p,hit.Point,out _))
            {node.QueueFree();missiles.RemoveAt(i);continue;}
            node.Position = hit.Point;
            particles.Emit(p, Jitter() * .58f, "a80f1e", .21f, .4f, -.3f, 1, 2, true, .8f);
            particles.Emit(p, Jitter(), "ff2a3c", .032f, .31f, 2, 2, 2, stretch: .45f);
            if (hit.Body == null && time > dt) { missiles[i] = (node, v, damage, time - dt); continue; }
            if (hit.Body == g.Player) g.Player.ArcaneDamage(damage, v);
            Sparks(hit.Point, "ff2a3c"); node.QueueFree(); missiles.RemoveAt(i);
        }
    }
}
