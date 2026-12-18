using System.IO;
public enum Role { Assassin, Varkhen, Revenant }

// Source meshes face +Z. The runtime rig faces -Z and uses height fractions for joints.
public sealed class CharacterModel
{
    private readonly Role role;
    public static float Height(Role role) => role switch { Role.Assassin => 1.78f, Role.Varkhen => 2.05f, _ => 1.95f };
    private static readonly string[] folders = ["male-assasin", "varkhen-the-obsidian-oathbreaker", "grim-knight-the-noble-revenant"];
    private readonly Skeleton3D bones;
    public readonly Node3D Body, Grip, Left, Foot, Point;
    public readonly List<MeshInstance3D> Parts = [];
    public float Floor { get; private set; } = float.PositiveInfinity;
    public float Top { get; private set; } = float.NegativeInfinity;
    public bool Textured { get; private set; } = true;
    private bool Knight => role == Role.Varkhen;
    private bool Mage => role == Role.Revenant;
    private Vector3 Palm => Knight ? V(.157f, .49f, -.064f) : Mage ? V(.143f, .454f, -.063f) : V(.174f, .485f, -.046f);
    private Vector3 Shoulder => Knight ? V(.126f, .731f, 0) : Mage ? V(.131f, .757f, .014f) : V(.129f, .766f, 0);
    private Vector3 Elbow => Knight ? V(.143f, .603f, .015f) : Mage ? V(.159f, .621f, .009f) : V(.171f, .63f, .012f);
    private static Vector3 Mirror(Vector3 p, float sign) => V(p.X * sign, p.Y, p.Z);

    public static CharacterModel? Load(Node3D root, Role role)
    {
        var dir = ProjectSettings.GlobalizePath("res://assets/models");
        if (!Directory.Exists(dir)) return null;
        string[] formats = [".glb", ".gltf", ".fbx"];
        string Key(string s) => new(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
        string name = Key(folders[(int)role]);
        var file = Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories)
            .Where(f => !f.Contains("__MACOSX") && formats.Contains(Path.GetExtension(f).ToLowerInvariant()) &&
                (Key(Path.GetRelativePath(dir, f)).Contains(name) || Key(Path.GetFileNameWithoutExtension(f)).StartsWith(name[..6])))
            .OrderBy(f => Array.IndexOf(formats, Path.GetExtension(f).ToLowerInvariant())).ThenBy(f => f).FirstOrDefault();
        if (file == null) return null;
        bool fbx = Path.GetExtension(file).Equals(".fbx", StringComparison.OrdinalIgnoreCase);
        using GltfDocument doc = fbx ? new FbxDocument() : new GltfDocument();
        using GltfState state = fbx ? new FbxState() : new GltfState();
        if (doc.AppendFromFile(file.Replace('\\', '/'), state) != Error.Ok) return null;
        var source = doc.GenerateScene(state) as Node3D;
        if (source == null) return null;
        try
        {
            var meshes = source.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()
                .Prepend(source as MeshInstance3D).OfType<MeshInstance3D>().Where(m => m.Mesh != null).ToArray();
            if (meshes.Length == 0) return null;
            return new CharacterModel(root, role, meshes);
        }
        finally { source.Free(); }
    }
    private CharacterModel(Node3D root, Role kind, MeshInstance3D[] meshes)
    {
        role = kind;
        Body = Pivot(root, default); Body.Name = role.ToString(); Body.Scale = Vector3.One * Height(role);
        bones = Add(Body, new Skeleton3D());
        var skin = new Skin();
        foreach (var name in new[] { "Root", "Torso", "UpperR", "ForearmR", "UpperL", "ForearmL", "LegR", "LegL", "Blade" })
        {
            int index = bones.AddBone(name); skin.AddBind(index, Transform3D.Identity);
        }
        Grip = Pivot(Body, Palm); Grip.Name = "RightHandAnchor";
        Left = Pivot(Body, Mirror(Palm, -1)); Foot = Pivot(Body, default); Point = Pivot(Body, default);
        Transform3D Local(Node3D n)
        {
            var tr = n.Transform;
            for (var p = n.GetParent() as Node3D; p != null; p = p.GetParent() as Node3D) tr = p.Transform * tr;
            return tr;
        }
        var bounds = meshes.Select(m => Local(m) * m.GetAabb()).Aggregate((a, b) => a.Merge(b));
        var face = new Basis(Vector3.Up, Pi + (Knight ? .733f : 0));
        // Align the hips rather than the tip of the sword or the trailing cape.
        var offset = Knight ? V(.02f, 0, -.067f) : Mage ? V(0, 0, .084f) : Vector3.Zero;
        foreach (var source in meshes)
        {
            var dest = new ArrayMesh();
            var local = Local(source);
            var normalBasis = (face * local.Basis).Inverse().Transposed();
            for (int i = 0; i < source.Mesh.GetSurfaceCount(); i++)
            {
                using var a = source.Mesh.SurfaceGetArrays(i);
                var verts = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var normals = a[(int)Mesh.ArrayType.Normal].AsVector3Array();
                var tan = a[(int)Mesh.ArrayType.Tangent].AsFloat32Array();
                var indices = new int[verts.Length * 4]; var weights = new float[indices.Length];
                for (int n = 0; n < verts.Length; n++)
                {
                    var p = face * ((local * verts[n] - Y(bounds.Position.Y)) / bounds.Size.Y) + offset;
                    verts[n] = p; Floor = Min(Floor, p.Y * Height(role)); Top = Max(Top, p.Y * Height(role));
                    if (n < normals.Length) normals[n] = (normalBasis * normals[n]).Normalized();
                    int k = 4 * n;
                    if (k < tan.Length)
                    {
                        var t = (normalBasis * V(tan[k], tan[k + 1], tan[k + 2])).Normalized();
                        tan[k] = t.X; tan[k + 1] = t.Y; tan[k + 2] = t.Z;
                    }
                }
                var regions = role == Role.Assassin ? ArmIslands(verts, a[(int)Mesh.ArrayType.Index].AsInt32Array()) : null;
                for (int n = 0; n < verts.Length; n++)
                {
                    Weigh(verts[n], 4 * n, indices, weights, regions?[n]);
                }
                if (Knight || Mage)
                {
                    // Some armor surfaces are fused to the hip guard in the scans.
                    // Split only triangles joining independently moving regions.
                    int[] faces = a[(int)Mesh.ArrayType.Index].AsInt32Array();
                    int next = 0;
                    for (int f = 0; f < faces.Length; f += 3)
                    {
                        int x = faces[f], y = faces[f + 1], z = faces[f + 2];
                        int Group(int n)
                        {
                            if (verts[n].Y > .67f) return 0;
                            int b = indices[n * 4];
                            return b switch { 8 or 2 or 3 => 1, 4 or 5 => 2, _ => 0 };
                        }
                        if (Min(verts[x].Y, Min(verts[y].Y, verts[z].Y)) < .658f && (Group(x) != Group(y) || Group(y) != Group(z))) continue;
                        faces[next++] = x; faces[next++] = y; faces[next++] = z;
                    }
                    if (next > 0) a[(int)Mesh.ArrayType.Index] = faces.AsSpan(0, next).ToArray();
                }
                a[(int)Mesh.ArrayType.Vertex] = verts;
                if (normals.Length > 0) a[(int)Mesh.ArrayType.Normal] = normals;
                if (tan.Length > 0) a[(int)Mesh.ArrayType.Tangent] = tan;
                a[(int)Mesh.ArrayType.Bones] = indices; a[(int)Mesh.ArrayType.Weights] = weights;
                dest.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
                var material = source.GetActiveMaterial(i);
                if (material is StandardMaterial3D m)
                {
                    m.DisableReceiveShadows = false;
                    Textured &= m.AlbedoTexture != null && m.AlbedoTexture.GetWidth() > 1 && (Knight || (m.NormalTexture != null && m.RoughnessTexture != null));
                }
                else Textured = false;
                dest.SurfaceSetMaterial(i, material);
            }
            Parts.Add(Add(bones, new MeshInstance3D
            {
                Mesh = dest,
                Skin = skin,
                Skeleton = new NodePath(".."),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.On,
                ExtraCullMargin = 1.6f
            }));
        }
        GD.Print($"MODEL {kind} | {Top:F3}m | feet {Floor:F4} | maps {Textured} | {Path.GetFileName(folders[(int)kind])}");
    }

    // The assassin's belt and hands almost touch. Weld UV seams for connectivity
    // only, then identify the two free arm islands below the shoulder line.
    private static bool[]? ArmIslands(Vector3[] v, int[] triangles)
    {
        if (triangles.Length == 0) return null;
        const float cut = .68f;
        var parent = new int[v.Length];
        var weld = new Dictionary<Vector3, int>();
        int Find(int i)
        {
            while (i != parent[i]) { parent[i] = parent[parent[i]]; i = parent[i]; }
            return i;
        }
        for (int i = 0; i < v.Length; i++)
        {
            parent[i] = i;
            if (v[i].Y < cut && !weld.TryAdd(v[i], i)) parent[i] = weld[v[i]];
        }
        void Join(int a, int b)
        {
            if (v[a].Y < cut && v[b].Y < cut) parent[Find(a)] = Find(b);
        }
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
            Join(a, b); Join(b, c); Join(c, a);
        }
        float[] bottom = new float[v.Length]; Array.Fill(bottom, 1f);
        for (int i = 0; i < v.Length; i++) { int j = Find(i); bottom[j] = Min(bottom[j], v[i].Y); }
        bool[] regions = new bool[v.Length]; int found = 0;
        for (int i = 0; i < v.Length; i++)
        {
            if (bottom[Find(i)] is > .41f and < .47f && Abs(v[i].X) > .075f) { regions[i] = true; found++; }
        }
        return found >= v.Length / 50 ? regions : null;
    }
    // Blend at joints, keeping capes separate from forearms and the forged blade rigid.
    private void Weigh(Vector3 p, int k, int[] idx, float[] w, bool? region)
    {
        float x = Abs(p.X), y = p.Y, z = p.Z;
        if (Knight && p.X > .06f && y < .481f && z < -Max(.124f, .302f - y * .54f))
        {
            idx[k] = 8; w[k] = 1; return;
        }
        float torso = SmoothStep(.39f, .68f, y);
        float limb = SmoothStep(Mage ? .091f : .096f, Mage ? .131f : .139f, x) *
            SmoothStep(Mage ? .37f : .401f, Mage ? .438f : .442f, y) * (1 - SmoothStep(.699f, .817f, y));
        if (region.HasValue && y < .68f)
            limb = Lerp(region.Value ? 1f : 0f, limb, SmoothStep(.645f, .68f, y));
        if (Mage || Knight)
        {
            float inside = Lerp(.132f, .089f, SmoothStep(.515f, .693f, y));
            float back = Lerp(-.004f, .055f, SmoothStep(.5f, .655f, y));
            bool plate = x > inside && z < back && y > (Mage ? .421f : .433f);
            if (Knight && p.X > .124f && y > .369f && y < .48f && z < -.049f) plate = true;
            limb = (plate ? 1f : 0f) * (1 - SmoothStep(.672f, .801f, y));
        }
        if (limb > 0)
        {
            float upper = SmoothStep(.58f, .674f, y);
            int arm = p.X > 0 ? 2 : 4;
            idx[k] = arm; w[k] = limb * upper;
            idx[k + 1] = arm + 1; w[k + 1] = limb * (1 - upper);
            idx[k + 2] = 1; w[k + 2] = (1 - limb) * torso;
            w[k + 3] = (1 - limb) * (1 - torso);
            return;
        }
        float leg = (1 - SmoothStep(.29f, .508f, y)) * SmoothStep(.002f, .073f, x);
        if (Mage || Knight) leg *= 1 - SmoothStep(.017f, .083f, z);
        idx[k] = p.X > 0 ? 6 : 7; w[k] = leg;
        idx[k + 1] = 1; w[k + 1] = torso * (1 - leg);
        w[k + 2] = (1 - leg) * (1 - torso);
    }
    private static Transform3D Around(Vector3 p, Vector3 rotation)
    {
        var b = Basis.FromEuler(rotation); return new(b, p - b * p);
    }
    private void Set(int i, Transform3D t)
    {
        bones.SetBonePoseRotation(i, t.Basis.GetRotationQuaternion());
        bones.SetBonePosePosition(i, t.Origin);
    }
    public void Pose(float step, float swing, bool reverse, bool guard, bool gun, float aim, float recoil, float lean, int martial, float sign)
    {
        bool attack = swing >= 0;
        float f = attack ? Sin(Pi * swing) : 0;
        float sweep = attack ? Lerp(-1.34f, 1.34f, SmoothStep(.2f, .79f, swing)) * (reverse ? -1 : 1) : 0;
        float twist = Mage ? (martial == 1 ? -.36f : .36f) * f : sweep * .34f;
        var spine = Around(Y(.46f), V(lean * .57f - .12f * f, twist, .027f * step));
        spine.Origin += V(0, .009f * Abs(step), -.049f * f);
        Set(1, spine);
        for (int i = 0; i < 2; i++)
        {
            int s = i == 0 ? 1 : -1;
            var sh = Mirror(Shoulder, s); var elbow = Mirror(Elbow, s);
            float lift = -step * s * .24f, bend = .045f, yaw = 0;
            if (Mage)
            {
                bool punch = martial == i;
                lift = .17f + (punch ? 1.13f * f : 0) + .62f * sign;
                bend = .79f - (punch ? .72f * f : 0) + .51f * sign;
                yaw = s * (.13f + .38f * sign);
            }
            else if (gun) { lift = i == 0 ? 1.42f + aim + recoil : 1.24f; bend = i == 0 ? .008f : .36f; yaw = i == 0 ? .05f : -.66f; }
            else if (guard) { lift = .72f; bend = .72f; yaw = .27f * s; }
            else if (attack && i == 0) { lift = .93f + .37f * Cos(swing * Pi); bend = .21f; yaw = sweep * .66f; }
            var arm = spine * Around(sh, V(lift, yaw, 0));
            var fore = arm * Around(elbow, V(bend, 0, 0));
            Set(2 + i * 2, arm); Set(3 + i * 2, fore);
            var hand = i == 0 ? Grip : Left;
            hand.Position = fore * Mirror(Palm, s);
            if (i == 0)
            {
                hand.Rotation = gun ? V(aim + recoil, 0, 0) : guard ? V(-.88f, 0, 1.05f) :
                    attack ? V(-1.6f + .41f * Cos(swing * Pi), sweep, 0) : V(-2.09f, -.23f, -.22f);
                var blade = fore * Around(Palm, V(attack ? -.14f : 0, 0, 0));
                Set(8, blade); Point.Position = blade * V(.112f, .006f, -.416f);
            }
            var leg = Around(V(.075f * s, .44f, 0), V(.36f * step * s + (Mage && i == 0 && martial == 2 ? 1.29f * f : 0), 0, 0));
            Set(6 + i, leg);
            if (i == 0) Foot.Position = leg * V(.114f, .05f, -.071f);
        }
    }
}
