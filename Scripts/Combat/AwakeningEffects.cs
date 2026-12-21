// MagiKill: Awakening — Aura Step Foothold, Directional Blood Splatter & Persistent Scorch Marks
public sealed partial class VfxManager
{
    private readonly Queue<Node3D> scorches = [];

    public void AuraFoothold(Vector3 position)
    {
        var ring = Pivot(g, position + Y(.04f));
        var mat = Glow("efbc66", 4.5f);
        for (int i = 0; i < 12; i++)
        {
            float a0 = i * Tau / 12, a1 = (i + 1) * Tau / 12;
            Tube(ring, mat, V(Cos(a0) * .72f, 0, Sin(a0) * .72f), V(Cos(a1) * .72f, 0, Sin(a1) * .72f), .024f, .024f, 4);
        }
        Sparks(position, "ffd740", 14);
        var tw = ring.CreateTween();
        tw.TweenProperty(ring, "scale", Vector3.One * 1.55f, .52f);
        tw.TweenCallback(Callable.From(() => { if (GodotObject.IsInstanceValid(ring)) ring.QueueFree(); }));
    }

    public void BloodSplatter(Vector3 origin, Vector3 direction, int count = 14)
    {
        var dir = Flat(direction);
        if (dir.IsZeroApprox()) dir = Vector3.Forward;
        else dir = dir.Normalized();
        var blood = Mat("7a0912", .18f, .32f);
        for (int i = 0; i < count; i++)
        {
            var drop = Oval(g, blood, origin, V(.032f, .032f, .07f));
            var vel = dir * g.Rng.RandfRange(2.4f, 7.2f) + V(g.Rng.RandfRange(-1.8f, 1.8f), g.Rng.RandfRange(.6f, 3.4f), g.Rng.RandfRange(-1.8f, 1.8f));
            var dest = origin + vel * .45f - Y(1.1f);
            var tw = drop.CreateTween();
            tw.TweenProperty(drop, "global_position", dest, .48f);
            tw.TweenCallback(Callable.From(() => { if (GodotObject.IsInstanceValid(drop)) drop.QueueFree(); }));
        }
        Sparks(origin, "a80f1e", 6);
    }

    public void ScorchMark(Vector3 position, string hex, float radius = 1.6f)
    {
        var at = new Vector3(position.X, PlainsGenerator.Ground(position.X, position.Z) + .025f, position.Z);
        var mark = Pivot(g, at);
        var charMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(.06f, .05f, .05f, .78f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            Roughness = .96f,
            EmissionEnabled = true,
            Emission = new Color(hex),
            EmissionEnergyMultiplier = 1.4f
        };
        var disc = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = .02f, RadialSegments = 16 }, MaterialOverride = charMat };
        mark.AddChild(disc);
        scorches.Enqueue(mark);
        while (scorches.Count > 36)
        {
            var old = scorches.Dequeue();
            if (GodotObject.IsInstanceValid(old)) old.QueueFree();
        }
        After(3.2f, () =>
        {
            if (GodotObject.IsInstanceValid(charMat)) charMat.EmissionEnergyMultiplier = .18f;
        });
    }
}
