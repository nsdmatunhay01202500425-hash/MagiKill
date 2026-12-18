public sealed class BlinkPool(float baseCost)
{
    public const float Recharge = 2.5f, ChainBuffer = .12f;
    private readonly float[] cooldown = new float[3];
    private float idle;
    public float Delay { get; private set; }
    public int Overcasts { get; private set; }
    public int Charges => (cooldown[0] == 0 ? 1 : 0) + (cooldown[1] == 0 ? 1 : 0) + (cooldown[2] == 0 ? 1 : 0);
    public bool Overcasting => Charges == 0;
    public float Cost => baseCost + (Overcasting ? 10 * (Overcasts + 1) : 0);
    public float Fill(int index) => 1 - cooldown[index] / Recharge;
    public void Tick(float dt)
    {
        for (int i = 0; i < 3; i++) cooldown[i] = Max(0, cooldown[i] - dt);
        Delay = Max(0, Delay - dt);
        idle += dt;
        if (idle >= 1.5f) Overcasts = 0;
    }
    // The caller checks the landing before committing a charge.
    public void Spend()
    {
        int index = Array.IndexOf(cooldown, 0f);
        if (index < 0) Overcasts++; else { cooldown[index] = Recharge; Overcasts = 0; }
        Delay = ChainBuffer; idle = 0;
    }
}

public static class Warp
{
    public static Vector3 Destination(CharacterBody3D actor, CapsuleShape3D capsule, Vector3 goal)
    {
        var origin = actor.Position; var delta = Flat(goal - origin).LimitLength(14);
        var point = origin;
        // A flank can cross the target. Solid scenery still blocks the whole path.
        uint mask = DamageSystem.Scenery | DamageSystem.Knight;
        var query = new PhysicsShapeQueryParameters3D
        {
            Shape = capsule,
            CollisionMask = mask,
            Exclude = [actor.GetRid()],
            Margin = .025f
        };
        var space = actor.GetWorld3D().DirectSpaceState;
        int steps = CeilToInt(delta.Length() / .4f);
        for (int i = 1; i <= steps; i++)
        {
            var next = origin + delta * (i / (float)steps);
            var floor = DamageSystem.Ray(actor, next + Y(4), next - Y(4), DamageSystem.Soil);
            if (floor.Body == null) break;
            next = floor.Point + Y(.035f);
            query.Transform = new(Basis.Identity, point + Y(capsule.Height * .5f)); query.Motion = next - point;
            var fraction = space.CastMotion(query)[0];
            query.Motion = Vector3.Zero; query.Transform = new(Basis.Identity, next + Y(capsule.Height * .5f));
            if (fraction < 1 || space.IntersectShape(query, 1).Count != 0) break;
            point = next;
        }
        if (actor is EnemyKnight)
        {
            query.CollisionMask = DamageSystem.Hero;
            query.Motion = Vector3.Zero;
            query.Transform = new(Basis.Identity, point + Y(capsule.Height * .5f));
            if (space.IntersectShape(query, 1).Count > 0) return origin;
        }
        return point;
    }
}
