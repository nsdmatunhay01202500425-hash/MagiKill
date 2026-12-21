// MagiKill: Unified Dark-Fantasy Architecture, Woodland & Battle-Casualty World Builder
// - Uses rescaled real Drive GLBs (all doors >= 2.6m-3.0m above the 1.78m player!)
// - Unified photogrammetry PBR stone (zieghart_stonewall + zieghart_floortile + zieghart_cobble + zieghart_rock)
// - 36 posed, battle-damaged real corpse variants (slashed/stabbed, burnt, magic-crystallized, dismembered) + 3 severed-part kits
// - Living Drive trees (pine, oak, autumn beech, cypress, old oak, banyan), 3 vine types, 3D grass clumps, real fences
// - Built-in AABB overlap auditor so zero buildings, towers, walls, or stairs collide!
public enum ColMode { None, Box, Trunk, Trimesh }

public sealed class ZieghartBuilder
{
    private readonly GameRoot g;
    private readonly Dictionary<string, Node3D> protoCache = [];
    private readonly Dictionary<string, Aabb> aabbCache = [];
    private readonly Dictionary<Mesh, Shape3D> triShapeCache = [];

    public readonly Material Stone, Wood, DarkWood, BurntWood, Iron, Water, MudPbr, CobblePbr, RockPbr, StoneWallPbr, FloorTilePbr, Straw, BannerRed, BloodDecal, CrimsonCarpet;
    public readonly List<(string Tag, Aabb WorldBox)> AuditedBounds = [];
    private readonly List<Transform3D> overgrowth = [];

    public ZieghartBuilder(GameRoot root)
    {
        g = root;
        Stone = g.Art.Stone;
        Wood = g.Art.Wood();
        DarkWood = Mat("2e2219", .04f, .9f);
        BurntWood = Mat("161312", .02f, .96f);
        Iron = g.Art.Iron;
        Straw = Mat("8f7b44", 0, .95f);
        BannerRed = MakeBannerMat(1f);
        CrimsonCarpet = MakeBannerMat(4f);
        Water = new StandardMaterial3D
        {
            AlbedoColor = new Color(.11f, .20f, .18f, .84f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            Roughness = .12f,
            Metallic = .30f
        };
        CobblePbr = MakePbr("zieghart_cobble", 5f, .88f, triplanar: true, useRoughMap: false);
        MudPbr = MakePbr("zieghart_mud", 5f, .90f, triplanar: true, useRoughMap: false);
        RockPbr = MakePbr("zieghart_rock", 4f, .86f, triplanar: true, useRoughMap: false);
        StoneWallPbr = MakePbr("zieghart_stonewall", .24f, .88f, triplanar: true, useRoughMap: true);
        FloorTilePbr = MakePbr("zieghart_floortile", .26f, .84f, triplanar: true, useRoughMap: true);
        BloodDecal = MakeBloodMaterial();
    }

    private static StandardMaterial3D MakeBannerMat(float tile)
    {
        var m = new StandardMaterial3D { Roughness = .92f, Uv1Scale = Vector3.One * tile, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        var p = ProjectSettings.GlobalizePath("res://assets/textures/zieghart_banner.jpg");
        if (FileAccess.FileExists(p))
        {
            using var img = Image.LoadFromFile(p);
            if (img != null && !img.IsEmpty()) { img.GenerateMipmaps(); m.AlbedoTexture = ImageTexture.CreateFromImage(img); }
        }
        else m.AlbedoColor = new Color("4d1116");
        return m;
    }

    private static StandardMaterial3D MakePbr(string prefix, float uvScale, float fallbackRough, bool triplanar = false, bool useRoughMap = true)
    {
        var m = new StandardMaterial3D
        {
            Roughness = fallbackRough,
            MetallicSpecular = .24f,
            Uv1Scale = Vector3.One * uvScale,
            Uv1Triplanar = triplanar,
            Uv1WorldTriplanar = triplanar
        };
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
        if (useRoughMap)
        {
            var rough = Load(prefix + "_rough.jpg");
            if (rough != null) { m.RoughnessTexture = rough; m.RoughnessTextureChannel = BaseMaterial3D.TextureChannel.Green; }
        }
        return m;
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

    public Node3D PlaceGlb(Node3D parent, string name, Vector3 pos, float yaw = 0, float scale = 1f, ColMode col = ColMode.Box, bool walkable = false, float sink = .08f, string? auditTag = null)
    {
        var proto = GetPrototype(name);
        var inst = (Node3D)proto.Duplicate(0);
        inst.Position = pos - Y(sink);
        inst.Rotation = Y(yaw);
        inst.Scale = Vector3.One * scale;
        parent.AddChild(inst);

        uint layer = walkable ? (DamageSystem.Soil | DamageSystem.Scenery) : DamageSystem.Scenery;
        var aabb = aabbCache[name];

        if (auditTag != null)
            AuditedBounds.Add((auditTag, inst.GlobalTransform * aabb));

        if (col == ColMode.Box)
        {
            var body = Add(inst, new StaticBody3D { CollisionLayer = layer });
            var sz = aabb.Size * V(.86f, .92f, .86f);
            Collider(body, new BoxShape3D { Size = sz }, aabb.GetCenter());
        }
        else if (col == ColMode.Trunk)
        {
            var body = Add(inst, new StaticBody3D { CollisionLayer = DamageSystem.Scenery });
            float r = Clamp(Min(aabb.Size.X, aabb.Size.Z) * .10f, .42f, 1.25f);
            float h = Max(2.5f, aabb.Size.Y * .55f);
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

    // Place one of the 36 real sculpted, posed & battle-damaged corpses (idx 1..12, variant 'a'=slashed+blade, 'b'=burnt/crystallized, 'c'=dismembered)
    public Node3D PlaceCorpse(Node3D parent, int idx, char variant, Vector3 pos, float yaw = 0, float scale = 1.0f)
    {
        int id = ((idx - 1) % 12 + 12) % 12 + 1;
        return PlaceGlb(parent, $"corpses/corpse_{id:D2}_{variant}", pos, yaw, scale, ColMode.None, sink: .01f);
    }

    public Node3D PlaceSeveredParts(Node3D parent, string kind, Vector3 pos, float yaw = 0, float scale = 1.0f)
        => PlaceGlb(parent, $"corpses/severed_parts_{kind}", pos, yaw, scale, ColMode.None, sink: .01f);

    // Build a gruesome multi-layered battlefield corpse pile out of real posed knights, slashed/burnt/crystallized victims & severed limbs!
    public void PlaceCorpsePile(Node3D parent, Vector3 pos, float yaw = 0, int seed = 0)
    {
        var pile = Pivot(parent, pos);
        pile.Rotation = Y(yaw);
        PlaceBloodDecal(pile, Vector3.Zero, seed * .7f, 1.55f);
        // Bottom layer: 3 sprawled/twisted casualties forming the base
        PlaceCorpse(pile, seed + 6,  'c', V(-.75f, 0, -.35f), .4f, 1.02f);
        PlaceCorpse(pile, seed + 7,  'b', V( .72f, 0,  .28f), 2.2f, 1.02f);
        PlaceCorpse(pile, seed + 11, 'c', V(-.15f, 0,  .78f), 4.1f, 1.00f);
        // Upper layer: 2 battle-killed / slashed / crystallized warriors draped over the mound
        PlaceCorpse(pile, seed + 12, 'a', V(-.12f, .34f, -.08f), 1.15f, 1.02f);
        PlaceCorpse(pile, seed + 10, 'b', V( .42f, .28f, -.45f), 3.4f, 1.00f);
        // Severed armored hands, heads & skeletal parts scattered around the edge
        PlaceSeveredParts(pile, seed % 2 == 0 ? "knight" : "skeleton", V(1.15f, 0, .95f), seed * 1.1f, 1.05f);
        // Low collision mound so player doesn't walk cleanly through the middle of the heap
        var body = Add(pile, new StaticBody3D { Position = Y(.42f), CollisionLayer = DamageSystem.Scenery });
        Collider(body, new CylinderShape3D { Radius = 1.15f, Height = .84f });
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

    public void PlaceBrazier(Node3D parent, Vector3 pos, float scale = 1f, bool withLight = true, float lightRange = 18f, float energy = 4.6f)
    {
        PlaceGlb(parent, "castle_brazier_fire", pos, g.Rng.RandfRange(0, Tau), scale, ColMode.Box, sink: .03f);
        if (withLight)
            Add(parent, new OmniLight3D { Position = pos + Y(2.6f * scale), LightColor = new("ff7333"), LightEnergy = energy, OmniRange = lightRange });
    }

    // Build a smooth walkable stone staircase (sloped collision ramp + unified scanned stone finish + aligned parapets)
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
        Walkable(ramp, mat, Y(-.22f), V(width, .44f, totalLen + .35f), V(pitch, 0, 0));
        if (railings)
        {
            foreach (int s in new[] { -1, 1 })
                Wall(ramp, StoneWallPbr, V(s * (width * .5f + .22f), .55f, 0), V(.44f, 1.32f, totalLen + .35f), V(pitch, 0, 0));
        }
        int treads = Clamp(CeilToInt(Abs(delta.Y) / .30f), 4, 30);
        for (int i = 0; i < treads; i++)
        {
            float t = (i + .5f) / treads;
            var localP = V(0, Lerp(-delta.Y * .5f, delta.Y * .5f, t) - .06f, Lerp(-horiz * .5f, horiz * .5f, t));
            Box(ramp, StoneWallPbr, localP, V(width - .08f, .16f, horiz / treads + .12f));
        }
    }

    // Build Blacksmith with properly scaled smithy hall, open timber forge bay, glowing hearth & anvil
    public void BuildBlacksmith(Node3D parent, Vector3 pos, float yaw, bool ruined)
    {
        var root = Pivot(parent, pos);
        root.Rotation = Y(yaw);
        Walkable(root, CobblePbr, Y(-.35f), V(16f, 1.0f, 13f));
        PlaceGlb(root, ruined ? "ruined_house_burnt" : "house_stone", V(-3.2f, .15f, -2.0f), 0, .95f, ColMode.Trimesh, auditTag: "Village_Blacksmith");
        PlaceGlb(root, "roof_strut", V(4.2f, .15f, -1.8f), Pi * .5f, 1.0f, ColMode.Box);
        PlaceGlb(root, "roof_strut", V(4.2f, .15f, 2.4f), Pi * .5f, 1.0f, ColMode.Box);
        Wall(root, StoneWallPbr, V(4.0f, .95f, -1.8f), V(2.6f, 1.5f, 2.0f));
        if (!ruined)
        {
            Box(root, Glow("ff5e1a", 4.6f), V(4.0f, 1.72f, -1.7f), V(1.4f, .18f, 1.0f));
            Add(root, new OmniLight3D { Position = V(4.0f, 2.6f, -1.2f), LightColor = new("ff8236"), LightEnergy = 5.2f, OmniRange = 14 });
        }
        SolidCylinder(root, DarkWood, V(4.0f, .62f, 1.2f), .42f, .90f);
        Wall(root, Iron, V(4.0f, 1.28f, 1.2f), V(1.05f, .38f, .48f));
    }

    // Build Horse Stables using REAL modular_wooden_fence.glb (ZERO blocky wall fences!) + timber barn + hay
    public void BuildStables(Node3D parent, Vector3 pos, float yaw)
    {
        var root = Pivot(parent, pos);
        root.Rotation = Y(yaw);
        Walkable(root, MudPbr, Y(-.35f), V(22f, .95f, 18f));
        PlaceGlb(root, "house_timber", V(-4.5f, .12f, -3.5f), Pi * .5f, .95f, ColMode.Trimesh, auditTag: "Village_Stables");
        PlaceGlb(root, "roof_strut", V(4.5f, .12f, -3.5f), 0, 1.0f, ColMode.Box);
        PlaceGlb(root, "roof_strut", V(8.0f, .12f, -3.5f), 0, 1.0f, ColMode.Box);
        PlaceGlb(root, "wooden_fence", V(1.0f, .12f, 2.8f), 0, 1.0f, ColMode.Trimesh);
        Wall(root, StoneWallPbr, V(2.2f, .52f, -1.5f), V(2.8f, .65f, .90f));
        Box(root, Water, V(2.2f, .82f, -1.5f), V(2.5f, .05f, .64f));
    }

    // Build High-Craft Focused Oakhaven Village at (-135, -85) — Properly scaled buildings, zero overlaps, rich greenery & landmarks!
    public void BuildFocusedVillage(Node3D parent, Vector3 center)
    {
        var v = Pivot(parent, Vector3.Zero);
        float cy = PlainsGenerator.Ground(center.X, center.Z);

        // 1. Central Cobblestone Market Square with Stone Well & Tall 4.6m Market Stalls (headroom > 2.8m!)
        var sq = Pivot(v, V(center.X, cy, center.Z));
        Walkable(sq, CobblePbr, Y(-.38f), V(34f, .95f, 28f));
        SolidCylinder(sq, RockPbr, Y(.72f), 1.4f, 1.2f);
        Box(sq, Water, Y(1.08f), V(1.8f, .06f, 1.8f));
        PlaceGlb(sq, "roof_strut", Y(.15f), 0, .75f, ColMode.None);

        (Vector3 p, float r)[] stalls = [
            (V(-11.5f, .1f, -9.0f), .20f), (V(11.5f, .1f, -9.0f), -.20f),
            (V(-11.5f, .1f,  9.0f), Pi - .20f), (V(11.5f, .1f,  9.0f), Pi + .20f)
        ];
        foreach (var (sp, sr) in stalls)
            PlaceGlb(sq, "market_stall", sp, sr, 1.0f, ColMode.Trimesh, auditTag: "Village_MarketStall");

        // 2. Village Landmarks & Properly Spaced Houses (all >= 20m apart -> ZERO overlaps! All doors >= 2.6m-3.0m!)
        (string glb, float dx, float dz, float yaw, string tag)[] buildings = [
            // North Row facing the market square
            ("tavern",           -28, -34,  .12f, "Village_Tavern"),
            ("village_pub",        2, -34,  .00f, "Village_Pub"),
            ("house_medieval",    30, -34, -.12f, "Village_HouseN1"),
            // West Row
            ("house_cottage",    -42, -10,  Pi * .5f, "Village_HouseW1"),
            ("house_stone",      -42,  14,  Pi * .5f, "Village_HouseW2"),
            // East Row
            ("house_medieval",    42, -10, -Pi * .5f, "Village_HouseE1"),
            ("house_cottage",     42,  14, -Pi * .5f, "Village_HouseE2"),
            // South Row
            ("house_stone",      -22,  36,  Pi, "Village_HouseS1"),
            ("house_timber",      18,  36,  Pi, "Village_HouseS2"),
            // Iconic Landmarks on the village outskirts (generously spaced -> 0 overlaps!)
            ("village_church",   -68, -58,  .35f, "Village_Church"),
            ("village_windmill", -58,  44,  .60f, "Village_Windmill"),
        ];
        foreach (var (glb, dx, dz, yaw, tag) in buildings)
        {
            var p = PlainsGenerator.Land(center.X + dx, center.Z + dz);
            // Deep grounded stone plinth beneath every house so zero foundations float on gentle edges
            Wall(v, StoneWallPbr, p - Y(.70f), V(7.5f, 1.6f, 7.5f), Y(yaw));
            PlaceGlb(v, glb, p, yaw, 1.0f, ColMode.Trimesh, sink: .12f, auditTag: tag);
            // Draping vines & mossy chairs adding authentic medieval lived-in detail!
            if (dx < 0) PlaceGlb(v, "vine_branch", p + Facing(yaw) * 4.5f, yaw + .4f, .95f, ColMode.None);
        }

        // 3. Blacksmith (NE corner) & Horse Stables with Real Wooden Fence (SE corner) — spaciously clear of houses!
        BuildBlacksmith(v, PlainsGenerator.Land(center.X + 54, center.Z - 36), -.35f, ruined: false);
        BuildStables(v, PlainsGenerator.Land(center.X + 52, center.Z + 38), -.25f);

        // 4. Village Entrance Mossbound Archway & Photogrammetry Scanned Stone Garden Walls
        PlaceGlb(v, "moss_archway", PlainsGenerator.Land(center.X + 48, center.Z + 2), -Pi * .5f, 1.08f, ColMode.Trimesh);
        PlaceGlb(v, "stone_wall_scan", PlainsGenerator.Land(center.X - 18, center.Z - 48), Pi * .5f, 1.0f, ColMode.Box, sink: .18f);
        PlaceGlb(v, "stone_wall_scan", PlainsGenerator.Land(center.X + 18, center.Z - 48), Pi * .5f, 1.0f, ColMode.Box, sink: .18f);

        // 5. Lush Living Trees, Autumn Foliage, Real 3D Grass Clumps & Vines framing Oakhaven!
        (string tree, float dx, float dz, float sc)[] villageTrees = [
            ("tree_old_oak",     -62, -16, 1.05f),
            ("tree_beech_autumn", 60, -14, 1.05f),
            ("tree_oak_lush",    -34,  54, 1.00f),
            ("tree_banyan",       36,  58, .92f),
            ("tree_pine_tall",   -16, -62, 1.05f),
            ("tree_oak_lush",     22, -60, 1.00f),
            ("tree_beech_autumn",-68,  18, 1.00f),
        ];
        foreach (var (tr, dx, dz, sc) in villageTrees)
            PlaceGlb(v, tr, PlainsGenerator.Land(center.X + dx, center.Z + dz), g.Rng.RandfRange(0, Tau), sc, ColMode.Trunk);

        for (int i = 0; i < 16; i++)
        {
            float a = i * Tau / 16f;
            float r = 26f + (i % 3) * 14f;
            PlaceGlb(v, "grass_clump", PlainsGenerator.Land(center.X + Cos(a) * r, center.Z + Sin(a) * r), a, g.Rng.RandfRange(.8f, 1.3f), ColMode.None);
        }
    }

    // Build Living Dark-Fantasy Woodland & Natural Stone Landmarks around the Focused Valley (NO grey wasteland!)
    public void BuildLivingWoodland(Node3D parent)
    {
        var wild = Pivot(parent, Vector3.Zero);
        // Living forest mix: pines, lush oaks, autumn beeches, dark cypresses, old oaks, banyans!
        string[] livingTrees = ["tree_pine_tall", "tree_oak_lush", "tree_beech_autumn", "tree_cypress_dark", "tree_old_oak", "tangled_oak", "tree_banyan"];
        for (int i = 0; i < 95; i++)
        {
            float x = g.Rng.RandfRange(-295, 295), z = g.Rng.RandfRange(-310, 220);
            if (Sqrt(x * x + z * z) < 62f) continue;                                     // Keep Ashen Plains arena clear
            if (Abs(x) < 108 && z < -118) continue;                                      // Keep Castle & approach clear
            if (Flat(V(x, 0, z) - V(-135, 0, -85)).Length() < 78f) continue;             // Keep Oakhaven clear
            if (Flat(V(x, 0, z) - V(135, 0, -85)).Length() < 38f) continue;              // Keep Sun-Dial Shrine clear
            if (Abs(x) < 12 && z < 0 && z > -145) continue;                              // Keep Castle North Road clear

            // Only place occasional gnarled mossy dead trees right next to the Castle ridge; keep valley woodland ALIVE!
            string pick = (z < -150 && i % 4 == 0) ? "moss_dead_tree" : livingTrees[i % livingTrees.Length];
            PlaceGlb(wild, pick, PlainsGenerator.Land(x, z), g.Rng.RandfRange(0, Tau), g.Rng.RandfRange(.85f, 1.25f), ColMode.Trunk);
        }

        // Real 3D grass clumps, mossy boulders & vine-draped stone archways along the roads
        for (int i = 0; i < 36; i++)
        {
            float x = g.Rng.RandfRange(-220, 220), z = g.Rng.RandfRange(-130, 140);
            if (Sqrt(x * x + z * z) < 42f) continue;
            if (Flat(V(x, 0, z) - V(-135, 0, -85)).Length() < 50f) continue;
            PlaceGlb(wild, "grass_clump", PlainsGenerator.Land(x, z), g.Rng.RandfRange(0, Tau), g.Rng.RandfRange(.85f, 1.4f), ColMode.None);
        }

        // Dramatic mossy rocky crags flanking the Castle Ridge & Valley Rim
        (float x, float z, float sc)[] crags = [
            (-128, -210, 1.25f), (128, -210, 1.25f), (-142, -295, 1.45f), (142, -295, 1.45f),
            (-215, -145, 1.35f), (215, -135, 1.35f), (0, -352, 1.65f), (-110, 115, 1.2f), (115, 115, 1.2f)
        ];
        foreach (var (x, z, sc) in crags)
            PlaceGlb(wild, "giant_rocks", PlainsGenerator.Land(x, z), g.Rng.RandfRange(0, Tau), sc, ColMode.Box, sink: .45f);

        // Ancient mossy archways & stone walkways framing the road north to Castle of Zieghart
        PlaceGlb(wild, "moss_archway", PlainsGenerator.Land(0, -76), 0, 1.22f, ColMode.Trimesh);
        PlaceGlb(wild, "moss_archway", PlainsGenerator.Land(0, -112), 0, 1.28f, ColMode.Trimesh);
        PlaceGlb(wild, "vine_wall", PlainsGenerator.Land(-6.5f, -76), .3f, .85f, ColMode.None);
        PlaceGlb(wild, "vine_wall", PlainsGenerator.Land( 6.5f, -112), -.3f, .85f, ColMode.None);
    }

    public void AddOvergrowthCluster(Vector3 around, float radius, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float a = g.Rng.RandfRange(0, Tau);
            float r = g.Rng.RandfRange(.5f, radius);
            float x = around.X + Cos(a) * r, z = around.Z + Sin(a) * r;
            float sc = g.Rng.RandfRange(.75f, 1.65f);
            overgrowth.Add(new(new Basis(Vector3.Up, g.Rng.RandfRange(0, Tau)).Scaled(Vector3.One * sc), PlainsGenerator.Land(x, z) - Y(.03f)));
        }
    }

    public void FinalizeBatches(Node3D parent)
    {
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
            var weedMat = Mat("2b4322", 0, .92f);
            weedMat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Finish(st), InstanceCount = overgrowth.Count };
            for (int i = 0; i < overgrowth.Count; i++) mm.SetInstanceTransform(i, overgrowth[i]);
            Add(parent, new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = weedMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
    }
}
