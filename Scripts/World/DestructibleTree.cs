// Shared meshes, independent burn uniforms and collision per destructible.
// Clip both copies in original mesh coordinates when a post or tree is cut.
public partial class ModularProp : DestructibleStructure
{
    public string Piece = "";
    public MeshInstance3D Source = null!;
    public Vector3 Offset;
    public bool Post => Piece.StartsWith("Pillar_");
    protected override bool Upright => Post || this is DestructibleTree;
    protected MeshInstance3D Instance(Node3D parent, MeshInstance3D mesh, Vector3 offset)
    {
        var part = Add(parent, new MeshInstance3D { Mesh = mesh.Mesh, Transform = new(mesh.Basis, offset), Name = mesh.Name });
        if (Wooden)
        {
            if (mesh.GetActiveMaterial(0) is StandardMaterial3D mat && mat.AlbedoTexture != null)
            {
                Surface!.SetShaderParameter("base_tex", mat.AlbedoTexture);
                if (mat.NormalTexture != null) Surface.SetShaderParameter("detail", mat.NormalTexture);
            }
            part.MaterialOverride = Surface;
        }
        return part;
    }
    protected override void Geometry()
    {
        if (Piece == "CrossBraces")
        {
            foreach (int s in new[] { -1, 1 })
            {
                Collider(this, new BoxShape3D { Size = V(.12f, Size.Y, Size.Z) }, V(s * 1.55f, 0, 0));
                Collider(this, new BoxShape3D { Size = V(Size.X, Size.Y, .12f) }, V(0, 0, s * 1.55f));
            }
        }
        else Collider(this, new BoxShape3D { Size = Size });
        Instance(Model, Source, Offset);
    }
    protected override void SplitModel(RigidBody3D top, StaticBody3D stump, float low, float high)
    {
        var upper = Model.GetChild<MeshInstance3D>(0);
        var lower = (MeshInstance3D)upper.Duplicate();
        Add(stump, lower); lower.Position += Y(high * .5f);
        var cap = (ShaderMaterial)Surface!.Duplicate();
        float plane = low - Size.Y * .5f - Offset.Y;
        lower.MaterialOverride = cap; cap.SetShaderParameter("cut_y", plane); cap.SetShaderParameter("side", -1f);
        Surface.SetShaderParameter("cut_y", plane); Surface.SetShaderParameter("side", 1f);
        Model.Reparent(top);
        foreach (var (parent, y) in new (Node3D, float)[] { (top, -high * .5f), (stump, low * .5f) })
        {
            if (Post) Box(parent, G.Art.Heart, Y(y), V(Size.X, .012f, Size.Z));
            else Tube(parent, G.Art.Heart, Y(y - .006f), Y(y + .006f), .37f, .37f, 16);
        }
    }
}
public partial class DestructibleTree : ModularProp
{
    public MeshInstance3D Branches = null!, Canopy = null!;
    public float Hint;
    protected override void Geometry()
    {
        base.Geometry();
        foreach (var part in new[] { Branches, Canopy })
            Add(Model, new MeshInstance3D { Mesh = part.Mesh, Position = Offset + part.Position, Basis = part.Basis });
    }
}
