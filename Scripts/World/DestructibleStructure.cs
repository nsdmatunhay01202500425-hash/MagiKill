public partial class DestructibleStructure : StaticBody3D, IDestructible
{
    protected GameRoot G = null!;
    public float StructuralHP { get; private set; }
    public MaterialType MaterialType { get; private set; }
    public float Flammability => Wooden ? 1 : 0;
    public bool Wooden => MaterialType == MaterialType.Wood;
    public bool Alive => StructuralHP > 0;
    public bool Burning { get; private set; }
    public Vector3 Size;
    protected ShaderMaterial? Surface;
    protected Node3D Model = null!;
    public Node3D Visual => Model;
    public ShaderMaterial WoodFinish => Surface!;
    private float maxHp, fireAge, emit, progress;
    private bool spread, cracked;
    public readonly List<DestructibleStructure> Supports = [];
    protected virtual bool Upright => Wooden && Size.Y > Size.X && Size.Y > Size.Z;

    public void Build(GameRoot g, Vector3 at, Vector3 size, bool wood, float yaw = 0)
    {
        G = g; Size = size; Position = at; Rotation = Y(yaw);
        MaterialType = wood ? MaterialType.Wood : MaterialType.Stone;
        StructuralHP = maxHp = this is DestructibleTree ? 130 : wood ? 68 : 90;
        CollisionLayer = DamageSystem.Scenery; CollisionMask = 0;
        Add(g, this); g.Props.Add(this);
        Model = Pivot(this, Vector3.Zero);
        if (wood) Surface = g.Art.Wood();
        Geometry();
    }
    protected virtual void Geometry()
    {
        Collider(this, new BoxShape3D { Size = Size });
        if (Wooden) Box(Model, Surface!, Vector3.Zero, Size);
        else ShowMesh(Model, Ashlar(Size, G.Rng), G.Art.Stone, Vector3.Zero);
    }
    public Vector3 Closest(Vector3 p) => ToGlobal(ToLocal(p).Clamp(-Size / 2, Size / 2));
    public void Damage(Hit h)
    {
        if (!Alive) return;
        bool slice = Upright && h.Type == DamageType.AuraSlash && h.Damage >= 45;
        if (Wooden && h.Type == DamageType.Fire) Burning = true;
        float amount = Burning && h.Type == DamageType.Fire ? h.Damage * .28f : h.Damage;
        StructuralHP -= amount;
        if (slice || !Alive)
        {
            float plane = this is DestructibleTree tree ? Position.Y - Size.Y / 2 + tree.Hint : h.Point.Y;
            Collapse(h.Direction, slice ? plane : null); return;
        }
        if (!Wooden && !cracked)
        {
            cracked = true;
            Vector3 edge = ToLocal(Closest(h.Point));
            edge.Z = Sign(edge.Z == 0 ? 1 : edge.Z) * (Size.Z / 2 + .004f);
            for (int i = 0; i < 4; i++)
            {
                var next = edge + V(i % 2 == 0 ? .08f : -.06f, .06f, 0);
                Tube(Model, G.Art.Black, edge, next, .012f, .006f, 4); edge = next;
            }
        }
        G.Fx.Chips(Closest(h.Point), Wooden);
    }
    public void Tick(float dt)
    {
        if (!Alive) return;
        if (Supports.Count > 0 && !Supports.Any(s => s.Alive)) { Collapse(V(.17f, 0, -.3f), null); return; }
        if (!Burning) return;
        fireAge += dt; emit -= dt; StructuralHP -= maxHp * dt / 6;
        progress = Min(1, fireAge / 4);
        Surface!.SetShaderParameter("burn_progress", progress);
        Surface.SetShaderParameter("heat", 1f);
        if (emit <= 0)
        {
            emit = Lerp(.24f, .102f, progress);
            var p = Position + Y(G.Rng.RandfRange(-.37f, .3f) * Size.Y);
            G.Fx.Flame(p, Min(Size.Y, 2) * (.41f + progress));
            if (progress > .55f) G.Fx.Mist(p + Y(.64f), true);
            if (G.Rng.Randf() < .19f) G.Sound.Play(Cue.Crackle, Clamp(6 / Max(1, p.DistanceTo(G.Player.Position)), 0, 1));
        }
        if (!spread && fireAge > 1.45f)
        {
            spread = true;
            foreach (var b in G.Props)
            {
                if (!b.Alive || b.Burning || b.Flammability <= 0) continue;
                var near = Closest(b.Position);
                if (near.DistanceTo(b.Closest(near)) < 1.85f) b.Burning = true;
            }
        }
        if (!Alive) Collapse(Vector3.Right, null);
    }
    protected virtual void SplitModel(RigidBody3D top, StaticBody3D stump, float low, float high)
    {
        Box(stump, Surface!, default, V(Size.X, low, Size.Z));
        Box(top, Surface!, default, V(Size.X, high, Size.Z));
    }
    private void Collapse(Vector3 direction, float? cut)
    {
        StructuralHP = 0; CollisionLayer = 0; Visible = false;
        if (Burning) { Surface!.SetShaderParameter("burn_progress", 1f); Surface.SetShaderParameter("heat", 0f); }
        float low = cut.HasValue ? Clamp(cut.Value - Position.Y + Size.Y / 2, .16f, Size.Y - .15f) : 0;
        float high = Size.Y - low;
        var body = Add(G, new RigidBody3D { ProcessMode = ProcessModeEnum.Pausable, Position = Position + Y(low / 2), Rotation = Rotation, Mass = Wooden ? 8 : 17, CollisionLayer = 8, CollisionMask = 11, ContinuousCd = true });
        Collider(body, new BoxShape3D { Size = V(Size.X, high, Size.Z) });
        if (low > 0)
        {
            var stump = Add(G, new StaticBody3D { CollisionLayer = 2, Position = Position - Y(high / 2), Rotation = Rotation });
            Collider(stump, new BoxShape3D { Size = V(Size.X, low, Size.Z) });
            SplitModel(body, stump, low, high);
        }
        else Model.Reparent(body);
        var dir = Flat(direction).Normalized();
        if (dir.IsZeroApprox()) dir = Vector3.Right;
        body.LinearVelocity = dir * (cut.HasValue ? 1.4f : 3.2f) + Y(1.35f);
        body.AngularVelocity = Vector3.Up.Cross(dir) * (Upright ? 1.55f : 4.2f);
        G.Fx.Chips(Position + Y(low - Size.Y / 2 + .03f), Wooden, 14, direction);
        G.Sound.Play(Cue.Rubble, .5f);
        G.Remains.Add(body);
    }
}
