public static class Kit
{
    public static Vector3 V(float x, float y, float z) => new(x, y, z);
    public static Vector3 Y(float y) => new(0, y, 0);
    public static Vector3 Flat(Vector3 v) => new(v.X, 0, v.Z);
    public static float Heading(Vector3 v) => Atan2(-v.X, -v.Z);
    public static Vector3 Facing(float yaw) => Vector3.Forward.Rotated(Vector3.Up, yaw);
    public static T Add<T>(Node parent, T child) where T : Node { parent.AddChild(child); return child; }
    public static Node3D Pivot(Node parent, Vector3 at) => Add(parent, new Node3D { Position = at });
    public static StandardMaterial3D Mat(string hex, float metal = 0, float rough = .82f) => new() { AlbedoColor = new Color(hex), Metallic = metal, Roughness = rough };
    public static StandardMaterial3D Glow(string hex, float energy = 3) => new() { AlbedoColor = new Color(hex), EmissionEnabled = true, Emission = new Color(hex), EmissionEnergyMultiplier = energy, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
    public static MeshInstance3D ShowMesh(Node parent, Mesh mesh, Material mat, Vector3 p) => Add(parent, new MeshInstance3D { Mesh = mesh, MaterialOverride = mat, Position = p });
    public static MeshInstance3D Box(Node parent, Material mat, Vector3 p, Vector3 size) => ShowMesh(parent, new BoxMesh { Size = size }, mat, p);
    public static MeshInstance3D Oval(Node parent, Material mat, Vector3 p, Vector3 radii)
    {
        var n = ShowMesh(parent, new SphereMesh { Radius = 1, Height = 2, RadialSegments = 16, Rings = 9 }, mat, p);
        n.Scale = radii; return n;
    }
    public static MeshInstance3D Tube(Node parent, Material mat, Vector3 a, Vector3 b, float r, float top = -1, int sides = 12)
    {
        var n = ShowMesh(parent, new CylinderMesh { BottomRadius = r, TopRadius = top < 0 ? r : top, Height = a.DistanceTo(b), RadialSegments = sides, Rings = 1 }, mat, (a + b) / 2);
        n.Quaternion = new Quaternion(Vector3.Up, (b - a).Normalized()); return n;
    }
    public static CollisionShape3D Collider(CollisionObject3D body, Shape3D shape, Vector3 at = default) => Add(body, new CollisionShape3D { Shape = shape, Position = at });
    public static void Tri(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, Vector2 u, Vector2 v, Vector2 w)
    {
        st.SetUV(u); st.AddVertex(a); st.SetUV(v); st.AddVertex(b); st.SetUV(w); st.AddVertex(c);
    }
    public static ArrayMesh Finish(SurfaceTool st)
    {
        st.GenerateNormals(); st.GenerateTangents(); st.Index(); return st.Commit();
    }

    // Inset corners and chipped shoulders on a block of masonry.
    public static Mesh Ashlar(Vector3 size, RandomNumberGenerator rng)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        var rings = new Vector3[4, 8];
        for (int j = 0; j < 4; j++)
        {
            float bevel = j == 0 || j == 3 ? .034f : 0;
            float x = size.X / 2 - bevel, z = size.Z / 2 - bevel;
            float y = (j < 2 ? -1 : 1) * (size.Y / 2 - (j == 1 || j == 2 ? .045f : 0));
            Vector2[] corners = [new(-x + .05f, -z), new(x - .05f, -z), new(x, -z + .05f), new(x, z - .05f), new(x - .05f, z), new(-x + .05f, z), new(-x, z - .05f), new(-x, -z + .05f)];
            for (int i = 0; i < 8; i++) rings[j, i] = V(corners[i].X, y + rng.RandfRange(-.014f, .014f), corners[i].Y);
        }
        for (int i = 0; i < 8; i++)
        {
            int k = (i + 1) % 8;
            for (int j = 0; j < 3; j++)
            {
                var a = rings[j, i]; var b = rings[j, k]; var c = rings[j + 1, k]; var d = rings[j + 1, i];
                float len = a.DistanceTo(b);
                Tri(st, a, b, c, new(0, a.Y), new(len, b.Y), new(len, c.Y));
                Tri(st, a, c, d, new(0, a.Y), new(len, c.Y), new(0, d.Y));
            }
            foreach (int j in new[] { 0, 3 })
            {
                var a = rings[j, j == 0 ? k : i]; var b = rings[j, j == 0 ? i : k];
                Tri(st, Y(j == 0 ? -size.Y / 2 : size.Y / 2), a, b, Vector2.Zero, new(a.X, a.Z), new(b.X, b.Z));
            }
        }
        return Finish(st);
    }
}
