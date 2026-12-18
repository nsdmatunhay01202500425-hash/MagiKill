public partial class DestructibleTree : DestructibleStructure
{
    private Node3D crown = null!, roots = null!;
    private float R => Size.X / 2;
    protected override void Geometry()
    {
        Collider(this, new CylinderShape3D { Height = Size.Y, Radius = R });
        Tube(Model, Surface!, Y(-Size.Y / 2), Y(Size.Y / 2), R, R * .65f);
        crown = Pivot(Model, Y(Size.Y / 2));
        Fork(Vector3.Zero, V(.22f, 1, -.1f), 2.1f, R * .68f, 4);
        for (int i = 0; i < 4; i++)
            Fork(Y(-.28f), Facing(i * 1.63f) + Y(G.Rng.RandfRange(.28f, .95f)), 1.73f, R * .37f, 3);
        // Merge branch surfaces per tree so the whole crown draws and falls together.
        var merged = new SurfaceTool();
        merged.Begin(Mesh.PrimitiveType.Triangles);
        foreach (MeshInstance3D limb in crown.GetChildren())
        {
            merged.AppendFrom(limb.Mesh, 0, limb.Transform);
            limb.Free();
        }
        ShowMesh(crown, merged.Commit(), Surface!, default);
        roots = Pivot(Model, default);
        for (int i = 0; i < 6; i++)
        {
            var foot = Y(-Size.Y / 2);
            Tube(roots, Surface!, foot + Y(.54f), foot + Facing(i * 1.05f) * .94f - Y(.07f), R * .56f, .045f, 7);
        }
    }
    private void Fork(Vector3 a, Vector3 dir, float len, float r, int depth)
    {
        var mid = a + dir.Normalized() * len * .52f;
        var end = mid + (dir + Facing(G.Rng.Randf() * Tau) * .47f).Normalized() * len * .5f;
        Tube(crown, Surface!, a, mid, r, r * .84f, 7);
        Tube(crown, Surface!, mid, end, r * .85f, r * .6f, 7);
        if (depth <= 0) return;
        for (int k = 0; k < 2; k++)
        {
            var v = dir.Normalized() * .68f + Facing(G.Rng.Randf() * Pi + k * Pi) * .78f + Y(.22f);
            Fork(end, v, len * G.Rng.RandfRange(.61f, .84f), r * (k == 0 ? .65f : .45f), depth - 1);
        }
    }
    protected override void SplitModel(RigidBody3D top, StaticBody3D stump, float low, float high)
    {
        float cutR = R * (1 - .35f * low / Size.Y);
        Tube(stump, Surface!, Y(-low / 2), Y(low / 2), R, cutR);
        Tube(top, Surface!, Y(-high / 2), Y(high / 2), cutR, R * .65f);
        for (int i = 0; i < 3; i++)
        {
            float r = cutR * (.93f - .21f * i), offset = .004f * (i + 1);
            var mat = i == 1 ? G.Art.Leather : G.Art.Heart;
            Tube(stump, mat, Y(low / 2), Y(low / 2 + offset), r);
            Tube(top, mat, Y(-high / 2 - offset), Y(-high / 2), r);
        }
        roots.Reparent(stump);
        crown.Reparent(top);
    }
}
