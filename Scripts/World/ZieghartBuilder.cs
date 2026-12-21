// MagiKill: Kingdom of Zieghart — GLB Architecture & World Builder
// Uses remodeled, Dark-Souls-graded GLB models & seamless PBR textures from the user's asset drive,
// with cached prototype duplication and exact StaticBody3D (Trimesh / Box / Trunk) collision.
public enum ColMode { None, Box, Trunk, Trimesh }

public sealed class ZieghartBuilder
{
    private readonly GameRoot g;
    private readonly Dictionary<string, Node3D> protoCache = [];
    private readonly Dictionary<string, Aabb> aabbCache = [];
    private readonly Dictionary<Mesh, Shape3D> triShapeCache = [];

    public readonly Material Stone, Wood, DarkWood, BurntWood, Iron, Water, MudPbr, CobblePbr, RockPbr, Straw, BannerRed, BloodDecal, CrimsonCarpet;
    private readonly List<Transform3D> riceStalks = [], overgrowth = [], roadCobbles = [];

    public ZieghartBuilder(GameRoot root)
    {
        g = root;
        Stone = g.Art.Stone;
        Wood = g.Art.Wood();
        DarkWood = Mat("2e2219", .04f, .9f);
        BurntWood = Mat("141110", .02f, .96f);
        Iron = g.Art.Iron;
        Straw = Mat("8f7b44", 0, .95f);
        BannerRed = Mat("5e121a", 0, .88f);
        CrimsonCarpet = Mat("4a0e14", 0, .93f);
        Water = new StandardMaterial3D
        {
            AlbedoColor = new Color(.10f, .18f, .17f, .84f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            Roughness = .12f,
            Metallic = .32f
        };
        CobblePbr = MakePbr("zieghart_cobble", 6f, .78f);
        MudPbr = MakePbr("zieghart_mud", 5f, .86f);
        RockPbr = MakePbr("zieghart_rock", 4f, .84f);
        BloodDecal = MakeBloodMaterial();
    }

    private static StandardMaterial3D MakeBloodMaterial()
    {
        var m = new StandardMaterial3D
        {
            AlbedoColor = new Color(.78f, .72f, .72f, .92f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Disabled,
            Roughness = .28f,
            Metallic = .04f,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled
        };
        var p = ProjectSettings.GlobalizePath("res://assets/textures/zieghart_blood_decal.png");
        if (FileAccess.FileExists(p))
        {
            using var img = Image.LoadFromFile(p);
            if (img != null && !img.IsEmpty())
            {
                img.GenerateMipmaps();
                m.AlbedoTexture = ImageTexture.CreateFromImage(img);
            }
        }
        return m;
    }

    public void PlaceBloodDecal(Node3D parent, Vector3 pos, float yaw = 0, float scale = 1f)
    {
        var quad = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(3.2f * scale, 3.2f * scale), Orientation = PlaneMesh.OrientationEnum.Y },
            MaterialOverride = BloodDecal,
            Position = pos + Y(.035f),
            Rotation = Y(yaw),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        parent.AddChild(quad);
    }

    public void PlaceBrazier(Node3D parent, Vector3 pos, float scale = 1f, bool withLight = true, float lightRange = 16f, float energy = 4.6f)
    {
        PlaceGlb(parent, "castle_brazier_fire", pos, g.Rng.RandfRange(0, Tau), scale, ColMode.Box, sink: .03f);
        if (withLight)
            Add(parent, new OmniLight3D { Position = pos + Y(2.6f * scale), LightColor = new("ff6a2b"), LightEnergy = energy, OmniRange = lightRange });
    }

    // Build a smooth walkable stone staircase (sloped collision ramp + decorative stone treads + side balustrades)
    public void BuildStairRamp(Node3D parent, Material mat, Vector3 start, Vector3 end, float width, bool railings = true)
    {
        var delta = end - start;
        float horiz = Flat(delta).Length();
        float totalLen = delta.Length();
        if (horiz < .1f || totalLen < .1f) return;
        float yaw = Atan2(delta.X, delta.Z);
        float pitch = -Atan2(delta.Y, horiz);
        var mid = (start + end) * .5f;

        var ramp = Pivot(parent, mid);
        ramp.Rotation = V(0, yaw, 0);
        // Smooth walkable sloped slab underneath
        Walkable(ramp, mat, Y(-.22f), V(width, .44f, totalLen + .45f), V(pitch, 0, 0));
        // Side stone parapets / balustrades
        if (railings)
        {
            foreach (int s in new[] { -1, 1 })
                Wall(ramp, RockPbr, V(s * (width * .5f + .22f), .55f, 0), V(.44f, 1.35f, totalLen + .45f), V(pitch, 0, 0));
        }
        // Visual carved stone stair treads along the ramp (no extra physics snagging)
        int treads = Clamp(CeilToInt(Abs(delta.Y) / .28f), 4, 34);
        for (int i = 0; i < treads; i++)
        {
            float t = (i + .5f) / treads;
            var localP = V(0, Lerp(-delta.Y * .5f, delta.Y * .5f, t) - .06f, Lerp(-horiz * .5f, horiz * .5f, t));
            Box(ramp, RockPbr, localP, V(width - .08f, .16f, horiz / treads + .14f));
        }
    }

    private static StandardMaterial3D MakePbr(string prefix, float uvScale, float fallbackRough)
    {
        var m = new StandardMaterial3D { Roughness = fallbackRough, Uv1Scale = Vector3.One * uvScale };
        static ImageTexture? Load(string file)
        {
            var p = ProjectSettings.GlobalizePath($"res://assets/textures/{file}");
            if (!FileAccess.FileExists(p)) return null;
            using var img = Image.LoadFromFile(p);
            if (img == null || img.IsEmpty()) return null;
            img.GenerateMipmaps();
            return ImageTexture.CreateFromImage(img);
        }
        m.AlbedoTexture = Load(prefix + "_albedo.jpg");
        var norm = Load(prefix + "_normal.jpg");
        if (norm != null) { m.NormalEnabled = true; m.NormalTexture = norm; m.NormalScale = .95f; }
        var rough = Load(prefix + "_rough.jpg");
        if (rough != null) { m.RoughnessTexture = rough; m.RoughnessTextureChannel = BaseMaterial3D.TextureChannel.Green; }
        return m;
    }

    public static StaticBody3D Wall(Node3D parent, Material mat, Vector3 pos, Vector3 size, Vector3 rot = default)
    {
        var body = Add(parent, new StaticBody3D { Position = pos, Rotation = rot, CollisionLayer = DamageSystem.Scenery });
        Box(body, mat, Vector3.Zero, size);
        Collider(body, new BoxShape3D { Size = size });
        return body;
    }

    public static StaticBody3D Walkable(Node3D parent, Material mat, Vector3 pos, Vector3 size, Vector3 rot = default)
    {
        var body = Add(parent, new StaticBody3D { Position = pos, Rotation = rot, CollisionLayer = DamageSystem.Soil | DamageSystem.Scenery });
        Box(body, mat, Vector3.Zero, size);
        Collider(body, new BoxShape3D { Size = size });
        return body;
    }

    public static StaticBody3D SolidCylinder(Node3D parent, Material mat, Vector3 pos, float radius, float height)
    {
        var body = Add(parent, new StaticBody3D { Position = pos, CollisionLayer = DamageSystem.Scenery });
        Tube(body, mat, Y(-height * .5f), Y(height * .5f), radius, radius, 10);
        Collider(body, new CylinderShape3D { Radius = radius, Height = height });
        return body;
    }

    private Node3D GetPrototype(string name)
    {
        if (protoCache.TryGetValue(name, out var cached)) return cached;
        var scene = Assets.Load("world/" + name);
        // Compute merged local AABB across all meshes in the GLB once
        bool any = false;
        Aabb total = default;
        void Walk(Node n, Transform3D xform)
        {
            var cur = n is Node3D n3 ? xform * n3.Transform : xform;
            if (n is MeshInstance3D mi && mi.Mesh != null)
            {
                mi.ExtraCullMargin = 2f;
                var b = cur * mi.Mesh.GetAabb();
                total = any ? total.Merge(b) : b;
                any = true;
            }
            foreach (var ch in n.GetChildren()) Walk(ch, cur);
        }
        Walk(scene, Transform3D.Identity);
        aabbCache[name] = any ? total : new Aabb(V(-1, 0, -1), V(2, 2, 2));
        protoCache[name] = scene;
        return scene;
    }

    public void DisposePrototypes()
    {
        foreach (var p in protoCache.Values) p.Free();
        protoCache.Clear();
    }

    // Place a remodeled GLB with exact cached collision (Trimesh for walkable structures, Box for houses, Trunk for trees)
    public Node3D PlaceGlb(Node3D parent, string name, Vector3 pos, float yaw = 0, float scale = 1f, ColMode col = ColMode.Box, bool walkable = false, float sink = .08f)
    {
        var proto = GetPrototype(name);
        var inst = (Node3D)proto.Duplicate(0);
        inst.Position = pos - Y(sink);
        inst.Rotation = Y(yaw);
        inst.Scale = Vector3.One * scale;
        parent.AddChild(inst);

        uint layer = walkable ? (DamageSystem.Soil | DamageSystem.Scenery) : DamageSystem.Scenery;
        var aabb = aabbCache[name];

        if (col == ColMode.Box)
        {
            var body = Add(inst, new StaticBody3D { CollisionLayer = layer });
            var sz = aabb.Size * V(.86f, .92f, .86f);
            Collider(body, new BoxShape3D { Size = sz }, aabb.GetCenter());
        }
        else if (col == ColMode.Trunk)
        {
            var body = Add(inst, new StaticBody3D { CollisionLayer = DamageSystem.Scenery });
            float r = Clamp(Min(aabb.Size.X, aabb.Size.Z) * .13f, .45f, 1.35f);
            float h = Max(2.5f, aabb.Size.Y * .62f);
            Collider(body, new CylinderShape3D { Radius = r, Height = h }, V(aabb.GetCenter().X, h * .5f, aabb.GetCenter().Z));
        }
        else if (col == ColMode.Trimesh)
        {
            var body = Add(inst, new StaticBody3D { CollisionLayer = layer });
            void Attach(Node n, Transform3D xform)
            {
                var cur = n is Node3D n3 ? xform * n3.Transform : xform;
                if (n is MeshInstance3D mi && mi.Mesh != null)
                {
                    if (!triShapeCache.TryGetValue(mi.Mesh, out var shape))
                        triShapeCache[mi.Mesh] = shape = mi.Mesh.CreateTrimeshShape();
                    Add(body, new CollisionShape3D { Shape = shape, Transform = cur });
                }
                foreach (var ch in n.GetChildren()) Attach(ch, cur);
            }
            Attach(inst, Transform3D.Identity);
        }
        return inst;
    }

    // Build a Blacksmith using real GLBs (stone smithy hall + timber roof struts + stone forge + blazing hearth + anvil)
    public void BuildBlacksmith(Node3D parent, Vector3 pos, float yaw, bool ruined)
    {
        var root = Pivot(parent, pos);
        root.Rotation = Y(yaw);
        Walkable(root, CobblePbr, Y(.08f), V(13.5f, .4f, 11f));
        // Rear smithy building from real GLB
        PlaceGlb(root, ruined ? "ruined_house_burnt" : "house_stone", V(-2.2f, .2f, -2.5f), 0, ruined ? .82f : 1.05f, ColMode.Box);
        // Open forge bay timber trusses & mossy stone forge wall
        PlaceGlb(root, "roof_strut", V(3.6f, .2f, -1.6f), Pi * .5f, .95f, ColMode.Box);
        PlaceGlb(root, "roof_strut", V(3.6f, .2f, 2.2f), Pi * .5f, .95f, ColMode.Box);
        PlaceGlb(root, "mossy_wall", V(4.4f, .1f, -3.5f), 0, .75f, ColMode.Box);
        // Blazing coal hearth (or dead charred ash if ruined) + iron anvil + barrel + weapon rack
        Wall(root, Stone, V(3.4f, .85f, -1.5f), V(2.4f, 1.3f, 1.8f));
        if (!ruined)
        {
            Box(root, Glow("ff5e1a", 4.6f), V(3.4f, 1.56f, -1.4f), V(1.3f, .18f, .95f));
            Add(root, new OmniLight3D { Position = V(3.4f, 2.4f, -1.0f), LightColor = new("ff8236"), LightEnergy = 5.2f, OmniRange = 13 });
        }
        else
        {
            Box(root, BurntWood, V(3.4f, 1.56f, -1.4f), V(1.3f, .18f, .95f));
            PlaceGlb(root, "vine_overgrowth", V(3.8f, .2f, -2.8f), .4f, .85f, ColMode.None);
        }
        SolidCylinder(root, ruined ? BurntWood : DarkWood, V(3.4f, .62f, 1.0f), .38f, .86f);
        Wall(root, Iron, V(3.4f, 1.24f, 1.0f), V(.95f, .36f, .44f));
        SolidCylinder(root, ruined ? BurntWood : DarkWood, V(5.0f, .65f, .4f), .42f, .92f);
        Box(root, Water, V(5.0f, 1.08f, .4f), V(.62f, .05f, .62f));
    }

    // Build Horse Stables using real GLBs (timber stable barn + roof struts + 4 partitioned stalls + hay + fenced paddock)
    public void BuildStables(Node3D parent, Vector3 pos, float yaw, bool ruined)
    {
        var root = Pivot(parent, pos);
        root.Rotation = Y(yaw);
        Walkable(root, MudPbr, Y(.05f), V(22f, .35f, 18f));
        // Main stable building & timber roof-strut shelter bays
        PlaceGlb(root, ruined ? "ruined_house_a" : "house_timber", V(-5.6f, .15f, -3.2f), Pi * .5f, 1.05f, ColMode.Box);
        for (int i = 0; i < 4; i++)
            PlaceGlb(root, "roof_strut", V(1.2f + i * 3.1f, .15f, -3.2f), 0, .92f, ColMode.Box);
        // Back wall & 4 stall dividers
        PlaceGlb(root, "mossy_wall", V(5.5f, .1f, -6.2f), 0, 1.15f, ColMode.Box);
        var timber = ruined ? BurntWood : DarkWood;
        for (int i = 0; i < 4; i++)
        {
            float sx = 1.2f + i * 3.1f;
            Wall(root, timber, V(sx, .85f, -3.2f), V(.22f, 1.5f, 5.2f));
            Wall(root, ruined ? BurntWood : Straw, V(sx + 1.4f, .62f, -4.4f), V(1.2f, .82f, .92f), V(0, i * .3f, 0));
        }
        // Water trough & fenced horse paddock corral
        Wall(root, Stone, V(2.0f, .52f, 2.2f), V(2.8f, .62f, .88f));
        Box(root, Water, V(2.0f, .80f, 2.2f), V(2.5f, .05f, .62f));
        Wall(root, timber, V(-9.5f, .72f, 3.2f), V(.24f, 1.2f, 11.0f));
        Wall(root, timber, V(10.5f, .72f, 3.2f), V(.24f, 1.2f, 11.0f));
        Wall(root, timber, V(-4.2f, .72f, 8.6f), V(10.4f, 1.2f, .24f));
        if (!ruined) Wall(root, timber, V(6.2f, .72f, 8.6f), V(8.6f, 1.2f, .24f));
        else PlaceGlb(root, "vine_overgrowth", V(6.0f, .1f, -2.5f), .8f, 1.1f, ColMode.None);
    }

    // Build Village Market Square using real market_stall.glb, PBR cobblestone & central well
    public void BuildMarket(Node3D parent, Vector3 pos, bool ruined)
    {
        var root = Pivot(parent, pos);
        Walkable(root, CobblePbr, Y(.06f), V(32f, .35f, 26f));

        // Central mossy stone well
        SolidCylinder(root, RockPbr, Y(.72f), 1.35f, 1.15f);
        Box(root, Water, Y(1.06f), V(1.7f, .06f, 1.7f));
        PlaceGlb(root, "roof_strut", Y(.2f), 0, .68f, ColMode.None);

        // 8 Real 3D Market Stalls arranged around the square
        (Vector3 p, float r)[] stalls = [
            (V(-10.5f, .18f, -8.5f), .22f), (V(-3.2f, .18f, -9.8f), .04f), (V(3.8f, .18f, -9.8f), -.05f), (V(10.8f, .18f, -8.5f), -.22f),
            (V(-10.5f, .18f, 8.5f), Pi - .22f), (V(-3.2f, .18f, 9.8f), Pi), (V(3.8f, .18f, 9.8f), Pi), (V(10.8f, .18f, 8.5f), Pi + .22f)
        ];
        for (int i = 0; i < stalls.Length; i++)
        {
            if (ruined && i is 2 or 5) continue; // smashed/missing stalls in Ashenhollow
            float jitter = ruined ? g.Rng.RandfRange(-.35f, .35f) : 0;
            PlaceGlb(root, "market_stall", stalls[i].p, stalls[i].r + jitter, .95f, ColMode.Box);
        }

        if (ruined)
        {
            // Zieghart slaughter pyre & barricades in the shattered market square
            PlaceGlb(root, "spike_barricade", V(-5.5f, .18f, 1.2f), .7f, .95f, ColMode.Box);
            PlaceGlb(root, "spike_barricade", V(5.8f, .18f, -1.8f), -.8f, .95f, ColMode.Box);
            Wall(root, BurntWood, V(3.8f, .28f, 2.4f), V(2.4f, .34f, 2.4f), V(0, .4f, 0));
            Box(root, Glow("c83416", 2.6f), V(3.8f, .48f, 2.4f), V(.9f, .12f, .9f));
            Add(root, new OmniLight3D { Position = V(3.8f, 1.5f, 2.4f), LightColor = new("ff5428"), LightEnergy = 2.6f, OmniRange = 10 });
            AddOvergrowthCluster(pos, 14f, 24);
        }
    }

    // Build Big Terraced Ricefield (~110m x 80m) with PBR mud dikes, real stone arch bridges, water & batched rice stalks
    public void BuildRicefield(Node3D parent, Vector3 center, bool abandoned)
    {
        var root = Pivot(parent, center);
        int cols = 5, rows = 4;
        float cellW = 21.5f, cellD = 19.5f;
        float totalW = cols * cellW, totalD = rows * cellD;
        float baseY = center.Y;

        // Outer walkable PBR mud bund dikes
        Walkable(root, MudPbr, V(0, .35f, -totalD * .5f), V(totalW + 2.8f, 1.2f, 2.2f));
        Walkable(root, MudPbr, V(0, .35f, totalD * .5f), V(totalW + 2.8f, 1.2f, 2.2f));
        Walkable(root, MudPbr, V(-totalW * .5f, .35f, 0), V(2.2f, 1.2f, totalD + 2.8f));
        Walkable(root, MudPbr, V(totalW * .5f, .35f, 0), V(2.2f, 1.2f, totalD + 2.8f));

        for (int r = 0; r < rows; r++)
        {
            float z0 = -totalD * .5f + (r + .5f) * cellD;
            float tierY = .16f * (rows - 1 - r);
            if (r > 0)
                Walkable(root, MudPbr, V(0, .32f + tierY, -totalD * .5f + r * cellD), V(totalW, 1.05f, 1.65f));

            for (int c = 0; c < cols; c++)
            {
                float x0 = -totalW * .5f + (c + .5f) * cellW;
                if (r == 0 && c > 0)
                    Walkable(root, MudPbr, V(-totalW * .5f + c * cellW, .32f, 0), V(1.65f, 1.05f, totalD));

                Walkable(root, MudPbr, V(x0, tierY - .15f, z0), V(cellW - 1.6f, .45f, cellD - 1.6f));
                if (!abandoned)
                    Box(root, Water, V(x0, tierY + .18f, z0), V(cellW - 1.7f, .05f, cellD - 1.7f));

                float margin = 1.9f;
                int nx = abandoned ? 7 : 12, nz = abandoned ? 7 : 11;
                for (int ix = 0; ix < nx; ix++)
                    for (int iz = 0; iz < nz; iz++)
                    {
                        float rx = x0 - (cellW * .5f - margin) + (cellW - margin * 2) * ix / (nx - 1f) + g.Rng.RandfRange(-.28f, .28f);
                        float rz = z0 - (cellD * .5f - margin) + (cellD - margin * 2) * iz / (nz - 1f) + g.Rng.RandfRange(-.28f, .28f);
                        float sc = g.Rng.RandfRange(.78f, 1.28f);
                        var worldPt = V(center.X + rx, baseY + tierY + .08f, center.Z + rz);
                        var xform = new Transform3D(new Basis(Vector3.Up, g.Rng.RandfRange(0, Tau)).Scaled(Vector3.One * sc), worldPt);
                        if (abandoned) overgrowth.Add(xform);
                        else riceStalks.Add(xform);
                    }
            }
        }

        // Real Mossy Stone Arch Bridges crossing the ricefield canals (with Trimesh walkable collision!)
        PlaceGlb(root, "stone_bridge", V(0, -.4f, -18f), Pi * .5f, .78f, ColMode.Trimesh, walkable: true);
        PlaceGlb(root, "stone_bridge", V(0, -.4f, 18f), Pi * .5f, .78f, ColMode.Trimesh, walkable: true);

        // Rice-mill storehouse on the east bank using real GLB
        PlaceGlb(root, abandoned ? "ruined_house_a" : "house_timber", V(totalW * .5f + 7.5f, .1f, -8f), -Pi * .5f, 1.05f, ColMode.Box);
        if (abandoned)
        {
            PlaceGlb(root, "moss_dead_tree", V(-totalW * .35f, .1f, 0), .5f, .95f, ColMode.Trunk);
            PlaceGlb(root, "dead_tree", V(totalW * .32f, .1f, 14f), 2.1f, .9f, ColMode.Trunk);
        }
    }

    // Build a complete Zieghart Village using real 3D GLBs (15 intact houses OR 14 ruined/burnt houses + blacksmith + stables + market + big ricefield)
    public void BuildVillage(Node3D parent, Vector3 center, Vector3 riceCenter, bool ruined)
    {
        var village = Pivot(parent, Vector3.Zero);

        // 1. Market Square at village heart
        BuildMarket(village, PlainsGenerator.Land(center.X, center.Z), ruined);

        // 2. Blacksmith on north-west of market
        BuildBlacksmith(village, PlainsGenerator.Land(center.X - 27, center.Z - 20), .28f, ruined);

        // 3. Horse Stables on north-east of market
        BuildStables(village, PlainsGenerator.Land(center.X + 29, center.Z - 22), -.22f, ruined);

        // 4. 15 real medieval houses (intact) or 14 destroyed/burnt/mossy ruined houses (abandoned)
        string[] intactPool = ["house_medieval", "house_cottage", "house_stone", "house_timber", "tavern"];
        string[] ruinedPool = ["ruined_house_a", "ruined_house_burnt", "castle_ruins", "house_cottage"];
        (float dx, float dz, float yaw)[] plots = [
            // North crescent
            (-44, -42, .15f), (-26, -45, -.08f), (-8, -44, .06f), (10, -45, -.1f), (28, -44, .12f), (45, -38, -.28f),
            // West street
            (-48, -18, Pi * .5f - .1f), (-50, 2, Pi * .5f), (-46, 22, Pi * .5f + .14f), (-30, 34, Pi - .15f),
            // East street
            (48, -14, -Pi * .5f + .12f), (50, 8, -Pi * .5f), (44, 26, -Pi * .5f - .18f),
            // South lane
            (-12, 34, Pi + .06f), (12, 35, Pi - .08f)
        ];
        int houseCount = ruined ? 14 : plots.Length;
        for (int i = 0; i < houseCount; i++)
        {
            var (dx, dz, yaw) = plots[i];
            var p = PlainsGenerator.Land(center.X + dx, center.Z + dz);
            string model = ruined ? ruinedPool[i % ruinedPool.Length] : intactPool[i % intactPool.Length];
            float sc = model == "tavern" ? 1.02f : g.Rng.RandfRange(.94f, 1.12f);
            PlaceGlb(village, model, p, yaw, sc, ColMode.Box);

            if (ruined)
            {
                // Moss, vines & dead trees reclaiming the slaughtered village
                PlaceGlb(village, "vine_overgrowth", p + Facing(yaw) * 4.2f, yaw + .6f, g.Rng.RandfRange(.85f, 1.25f), ColMode.None);
                if (i % 3 == 0) PlaceGlb(village, "moss_dead_tree", p + V(6.5f, 0, 4.5f), i * 1.1f, .85f, ColMode.Trunk);
                AddOvergrowthCluster(p, 6.0f, 9);
            }
            else if (i % 4 == 0)
            {
                PlaceGlb(village, "tangled_oak", p + V(-7.2f, 0, -5.2f), i * 1.3f, .82f, ColMode.Trunk);
            }
        }

        // Village entrance mossbound archway & perimeter walls
        PlaceGlb(village, "moss_archway", PlainsGenerator.Land(center.X + (ruined ? -38 : 38), center.Z + 18), ruined ? Pi * .5f : -Pi * .5f, 1.05f, ColMode.Trimesh);

        // Abandoned village gets a mass-slaughter graveyard & war barricades
        if (ruined)
        {
            var graveSite = PlainsGenerator.Land(center.X + 4, center.Z + 52);
            for (int k = 0; k < 8; k++)
                PlaceGlb(village, "gravestones", graveSite + V((k % 4 - 1.5f) * 4.4f, 0, (k / 4) * 4.2f), g.Rng.RandfRange(-.25f, .25f), 1.05f, ColMode.Box);
            PlaceGlb(village, "dead_tree", graveSite + V(-9f, 0, 2f), .4f, 1.05f, ColMode.Trunk);
            PlaceGlb(village, "dead_tree", graveSite + V(9f, 0, 3f), 2.2f, .95f, ColMode.Trunk);
        }

        // Cobblestone streets inside the village
        AddRoad(V(center.X - 42, 0, center.Z + 22), V(center.X + 42, 0, center.Z + 22), 3.8f);
        AddRoad(V(center.X - 42, 0, center.Z - 32), V(center.X + 42, 0, center.Z - 32), 3.6f);
        AddRoad(V(center.X, 0, center.Z + 38), V(center.X, 0, center.Z - 42), 3.8f);

        // Big Ricefield south of the village
        BuildRicefield(village, PlainsGenerator.Land(riceCenter.X, riceCenter.Z), ruined);
    }

    // Scatter Dark Souls wilderness between the far-apart Zieghart regions (dead woods, giant crags, roadside ruins & war relics)
    public void BuildWilderness(Node3D parent)
    {
        var wild = Pivot(parent, Vector3.Zero);
        // Dark forests & deadwood groves between regions (strictly outside [-62, 62] smoke-test zone and outside settlements)
        string[] trees = ["tangled_oak", "dead_tree", "moss_dead_tree"];
        for (int i = 0; i < 85; i++)
        {
            float x = g.Rng.RandfRange(-510, 510), z = g.Rng.RandfRange(-510, 510);
            if (Sqrt(x * x + z * z) < 72f) continue;                                  // Keep Ashen Plains arena clear
            if (Abs(x) < 130 && z < -275) continue;                                   // Keep Castle of Zieghart & siege bridge clear
            if (Flat(V(x, 0, z) - V(-340, 0, -190)).Length() < 78f) continue;         // Oakhaven clear
            if (Flat(V(x, 0, z) - V(-370, 0, 35)).Length() < 78f) continue;           // Ricefields clear
            if (Flat(V(x, 0, z) - V(340, 0, -180)).Length() < 78f) continue;          // Ashenhollow clear
            if (Flat(V(x, 0, z) - V(365, 0, 35)).Length() < 74f) continue;            // Withered paddies clear
            if (Flat(V(x, 0, z) - V(-250, 0, 290)).Length() < 35f) continue;          // Sun-Dial Ruins clear
            if (Flat(V(x, 0, z) - V(265, 0, 275)).Length() < 35f) continue;           // Weeping Archway clear
            if (Flat(V(x, 0, z) - V(0, 0, 360)).Length() < 38f) continue;             // Fallen Pillars clear

            string pick = x > 80 || z < -220 ? trees[i % 2 == 0 ? 1 : 2] : trees[i % 3];
            PlaceGlb(wild, pick, PlainsGenerator.Land(x, z), g.Rng.RandfRange(0, Tau), g.Rng.RandfRange(.85f, 1.38f), ColMode.Trunk);
        }

        // Dramatic Dark Souls rocky crags flanking the valleys & fortress ridge
        (float x, float z, float sc)[] crags = [
            (-165, -295, 1.35f), (165, -295, 1.45f), (-195, -420, 1.6f), (195, -420, 1.55f),
            (-185, -55, 1.15f), (195, -45, 1.25f), (-145, 175, 1.3f), (155, 165, 1.25f),
            (-455, -95, 1.5f), (455, -85, 1.5f), (-310, 210, 1.3f), (320, 195, 1.35f),
            (-120, 345, 1.4f), (125, 345, 1.4f), (0, -525, 1.85f)
        ];
        foreach (var (x, z, sc) in crags)
            PlaceGlb(wild, "giant_rocks", PlainsGenerator.Land(x, z), g.Rng.RandfRange(0, Tau), sc, ColMode.Box, sink: .45f);

        // Zieghart battle remnants along the long Northern War Road toward the Citadel
        for (int i = 0; i < 6; i++)
        {
            float z = -115 - i * 34;
            float side = i % 2 == 0 ? -14f : 14f;
            PlaceGlb(wild, "spike_barricade", PlainsGenerator.Land(side, z), side > 0 ? -.4f : .4f, 1.0f, ColMode.Box);
            if (i % 2 == 0) PlaceGlb(wild, "gravestones", PlainsGenerator.Land(-side * 1.15f, z - 8), .2f, 1.0f, ColMode.Box);
            if (i == 2 || i == 4) PlaceGlb(wild, "moss_archway", PlainsGenerator.Land(0, z - 12), 0, 1.35f, ColMode.Trimesh);
        }
    }

    public void AddRoad(Vector3 from, Vector3 to, float width = 3.6f)
    {
        float dist = Flat(to - from).Length();
        int steps = Max(2, CeilToInt(dist / 3.4f));
        var side = Flat(to - from).Normalized().Cross(Vector3.Up);
        for (int i = 0; i <= steps; i++)
        {
            var p = from.Lerp(to, i / (float)steps);
            for (int k = -1; k <= 1; k++)
            {
                var q = p + side * (k * width * .34f + g.Rng.RandfRange(-.35f, .35f));
                float s = g.Rng.RandfRange(.75f, 1.45f);
                roadCobbles.Add(new(new Basis(Vector3.Up, g.Rng.RandfRange(0, Tau)).Scaled(V(s, .16f, s * .85f)), PlainsGenerator.Land(q.X, q.Z) + Y(.02f)));
            }
        }
    }

    public void AddOvergrowthCluster(Vector3 around, float radius, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float a = g.Rng.RandfRange(0, Tau);
            float r = g.Rng.RandfRange(.5f, radius);
            float x = around.X + Cos(a) * r, z = around.Z + Sin(a) * r;
            float sc = g.Rng.RandfRange(.75f, 1.75f);
            overgrowth.Add(new(new Basis(Vector3.Up, g.Rng.RandfRange(0, Tau)).Scaled(Vector3.One * sc), PlainsGenerator.Land(x, z) - Y(.03f)));
        }
    }

    public void FinalizeBatches(Node3D parent)
    {
        if (riceStalks.Count > 0)
        {
            var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
            for (int i = 0; i < 12; i++)
            {
                var d = Facing(i * Tau / 12f);
                var a = d * .09f;
                var b = a + d.Cross(Vector3.Up) * .042f;
                var tip = a + Y(g.Rng.RandfRange(.72f, 1.05f)) + d * .24f;
                Tri(st, a, b, tip, new(0, 1), new(1, 1), new(.5f, 0));
            }
            var riceMat = Mat("5c7532", 0, .86f);
            riceMat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
            EmitBatch(parent, Finish(st), riceMat, riceStalks);
        }

        if (overgrowth.Count > 0)
        {
            var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
            for (int i = 0; i < 14; i++)
            {
                var d = Facing(i * 2.399f);
                var a = d * .13f;
                var b = a + d.Cross(Vector3.Up) * .24f;
                var tip = a + Y(g.Rng.RandfRange(.52f, 1.05f)) + d * .46f;
                Tri(st, a, b, tip, new(0, 1), new(1, 1), new(.5f, 0));
            }
            var weedMat = Mat("25391c", 0, .94f);
            weedMat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
            EmitBatch(parent, Finish(st), weedMat, overgrowth);
        }

        if (roadCobbles.Count > 0)
            EmitBatch(parent, new BoxMesh { Size = V(1, .2f, 1) }, CobblePbr, roadCobbles);
    }

    private static void EmitBatch(Node3D parent, Mesh mesh, Material mat, List<Transform3D> list)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = list.Count };
        for (int i = 0; i < list.Count; i++) mm.SetInstanceTransform(i, list[i]);
        Add(parent, new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
}
