public sealed class PlainsGenerator(GameRoot g)
{
    private ProceduralTextures Art => g.Art;
    private float Rand(float a, float b) => g.Rng.RandfRange(a, b);
    public static float Ground(float x, float z) => .36f * Sin(x * .16f) * Cos(z * .21f) + .39f * Sin(z * .13f) + .16f * Sin((z + x) * .39f);
    public static Vector3 Land(float x, float z) => V(x, Ground(x, z), z);
    private static float Trail(float z) => 1.45f * Sin(z * .31f);
    public void Generate()
    {
        Sky(); Terrain(); Grass();
        foreach (var (x, z) in new (float, float)[] { (-4, 5), (6, 1), (-9, -8), (10, -10), (-16, 12), (17, 9), (-20, -24), (5, -23), (23, -19), (-28, 2), (0, 23), (31, 8), (-12, -31), (14, 28) })
        {
            float h = Rand(3.1f, 4.5f), d = Rand(.61f, .94f);
            new DestructibleTree().Build(g, Land(x, z) + Y(h / 2 - .11f), V(d, h, d), true);
        }
        Wall(-6.8f, -3, [7, 10, 9, 7, 6, 4, 2], -.31f);
        Tower(7, -14);
        Fence(4, 5, .26f); Fence(-5, -13, -.52f);
        Skyline();
    }
    private static ImageTexture Clouds()
    {
        var image = Image.CreateEmpty(1024, 512, false, Image.Format.Rgba8);
        var noise = new FastNoiseLite { Frequency = .023f, FractalOctaves = 6, Seed = 551 };
        for (int j = 0; j < 256; j++) for (int i = 0; i < 1024; i++)
            {
                float a = i * Tau / 1024;
                float n = noise.GetNoise3D(Cos(a) * 189, Sin(a) * 189, j * 3);
                float shade = SmoothStep(-.53f, .59f, n) * .55f;
                image.SetPixel(i, j, new(shade, shade, shade * .98f));
            }
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }
    private void Sky()
    {
        var sky = new ProceduralSkyMaterial
        {
            SkyTopColor = new("1b2938"),
            SkyHorizonColor = new("707c84"),
            SkyCover = Clouds(),
            GroundHorizonColor = new("a6a89f"),
            GroundBottomColor = new("333635"),
            SkyCurve = .41f,
            SunAngleMax = 9,
            SunCurve = .13f
        };
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = new Sky { SkyMaterial = sky },
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new("bac7d5"),
            AmbientLightEnergy = .84f,
            TonemapMode = Godot.Environment.ToneMapper.Aces,
            TonemapExposure = .91f,
            FogEnabled = true,
            FogDensity = .021f,
            FogLightColor = new("74838a"),
            FogSkyAffect = .32f,
            VolumetricFogEnabled = true,
            VolumetricFogDensity = .012f,
            VolumetricFogLength = 62,
            VolumetricFogAlbedo = new("939faa"),
            VolumetricFogAmbientInject = .44f,
            GlowEnabled = true,
            GlowIntensity = 1.15f,
            GlowBloom = .04f,
            SsaoEnabled = true,
            SsaoIntensity = 1.4f,
            SsaoRadius = 1.16f,
            SdfgiEnabled = g.Gi,
            SdfgiCascades = 2
        };
        Add(g, new WorldEnvironment { Environment = env });
        Add(g, new DirectionalLight3D { RotationDegrees = V(-24, -125, 0), LightColor = new("ffe4c1"), LightEnergy = 1.53f, LightAngularDistance = 2.3f, ShadowEnabled = true, DirectionalShadowMaxDistance = 64, ShadowBlur = 1.3f });
        Add(g, new FogVolume
        {
            Size = V(109, 2.5f, 95),
            Position = V(0, .25f, -4),
            Material = new FogMaterial { Density = .033f, Albedo = new("8b9296"), EdgeFade = 1.2f, HeightFalloff = .9f }
        });
        for (int i = 0; i < 4; i++)
        {
            var edge = Facing(i * Pi / 2) * 60;
            var size = i % 2 == 0 ? V(122, 13, 20) : V(20, 13, 122);
            Add(g, new FogVolume { Position = edge, Size = size, Material = new FogMaterial { Density = .21f, Albedo = new("8b9597"), EdgeFade = 1 } });
            var bound = Add(g, new StaticBody3D { Position = edge, CollisionLayer = 2 });
            Collider(bound, new BoxShape3D { Size = i % 2 == 0 ? V(121, 15, 1) : V(1, 15, 121) });
        }
    }
    private void Terrain()
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        Vector2 UV(Vector3 p) => new(p.X / 3, p.Z / 3);
        for (int z = -60; z < 60; z++)
            for (int x = -60; x < 60; x++)
            {
                var a = Land(x, z); var b = Land(x + 1, z); var c = Land(x + 1, z + 1); var d = Land(x, z + 1);
                Tri(st, a, b, c, UV(a), UV(b), UV(c)); Tri(st, a, c, d, UV(a), UV(c), UV(d));
            }
        var ground = Finish(st);
        var body = Add(g, new StaticBody3D { CollisionLayer = 1 });
        ShowMesh(body, ground, Art.Grass, default); Collider(body, ground.CreateTrimeshShape());
        var rock = Ashlar(V(1, .24f, .8f), g.Rng);
        var stones = new List<Transform3D>();
        for (int i = 0; i < 1550; i++)
        {
            float z = Rand(-44, 44), x = Trail(z) + Rand(-1.58f, 1.58f);
            if (i > 970) x = Rand(-40, 40);
            float s = Rand(.14f, .97f);
            var basis = new Basis(Vector3.Up, Rand(-Pi, Pi)).Scaled(V(s, i > 970 ? Rand(.4f, 2.7f) : .55f, s));
            stones.Add(new(basis, Land(x, z) - Y(.046f)));
        }
        Batch(rock, Art.Stone, stones);
    }
    private void Batch(Mesh mesh, Material material, List<Transform3D> transforms)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = transforms.Count };
        for (int i = 0; i < transforms.Count; i++) mm.SetInstanceTransform(i, transforms[i]);
        Add(g, new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
    private void Grass()
    {
        foreach (string tint in new[] { "666249", "90805e", "464938" })
        {
            var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
            for (int i = 0; i < 15; i++)
            {
                var d = Facing(i * 2.4f);
                var a = d * Rand(0, .18f); var b = a + d.Cross(Vector3.Up) * Rand(.009f, .026f);
                var tip = a + Y(Rand(.14f, .43f)) + d * Rand(.07f, .23f);
                Tri(st, a, b, tip, new(0, 1), new(1, 1), new(.5f, 0));
            }
            var mat = Mat(tint, 0, .97f); mat.MetallicSpecular = .14f; mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
            var list = new List<Transform3D>();
            for (int i = 0; i < 14700; i++)
            {
                float span = i < 9500 ? 22 : 54;
                float x = Rand(-span, span), z = Rand(-span, span);
                if (Abs(x - Trail(z)) < Rand(.85f, 1.8f)) continue;
                float scale = Rand(.48f, 1.36f) * (.93f + .41f * Sin(x * 1.4f) * Cos(z * 1.7f));
                list.Add(new(new Basis(Vector3.Up, Rand(0, Tau)).Scaled(Vector3.One * scale), Land(x, z) - Y(.024f)));
            }
            Batch(Finish(st), mat, list);
        }
    }
    private DestructibleStructure Block(Vector3 p, Vector3 size, bool wood, float yaw, params DestructibleStructure[] supports)
    {
        var b = new DestructibleStructure();
        b.Build(g, p, size, wood, yaw);
        b.Supports.AddRange(supports); return b;
    }
    private void Wall(float x, float z, int[] heights, float yaw)
    {
        for (int col = 0; col < heights.Length; col++)
        {
            DestructibleStructure? below = null;
            for (int j = 0; j < heights[col]; j++)
            {
                var at = Land(x, z) + V((col - heights.Length / 2) * .94f + (j % 2) * .14f, .11f + j * .53f, 0).Rotated(Vector3.Up, yaw);
                below = Block(at, V(.939f, .535f, .76f), false, yaw, below == null ? [] : [below]);
            }
        }
    }
    private void Fence(float x, float z, float yaw)
    {
        var posts = new List<DestructibleStructure>();
        for (int i = -3; i <= 3; i++)
        {
            float h = Rand(1.36f, 2.1f);
            var at = Land(x, z) + V(i * .47f, h / 2 - .11f, 0).Rotated(Vector3.Up, yaw);
            var post = Block(at, V(.36f, h, .31f), true, yaw);
            Tube(post.Visual, post.WoodFinish, Y(h / 2), Y(h / 2 + .36f), .21f, 0, 5);
            posts.Add(post);
        }
        foreach (float level in new[] { .38f, 1.05f })
            Block(Land(x, z) + V(0, level, .21f).Rotated(Vector3.Up, yaw), V(3.54f, .18f, .12f), true, yaw, posts.ToArray());
    }
    private void Tower(float x, float z)
    {
        var p = Land(x, z);
        var top = new List<DestructibleStructure>();
        for (int side = 0; side < 4; side++)
            for (int col = -2; col <= 2; col++)
            {
                float yaw = side * Pi / 2;
                DestructibleStructure? prev = null;
                for (int j = 0; j < 9; j++)
                {
                    if (side == 0 && col == 0 && j < 5) continue;
                    if (col == 0 && j == 6) continue;
                    var pos = p + V(col * .91f, .06f + j * .51f, 1.89f).Rotated(Vector3.Up, yaw);
                    var brick = Block(pos, V(.91f, .515f, .54f), false, yaw);
                    if (prev != null) brick.Supports.Add(prev);
                    else if (j > 0) brick.Supports.Add(top[^1]);
                    prev = brick;
                }
                top.Add(prev!);
            }
        var deck = Block(p + Y(4.5f), V(5.4f, .28f, 5.4f), true, 0, top.ToArray());
        var poles = new List<DestructibleStructure>();
        foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 })
                poles.Add(Block(p + V(2 * i, 5.92f, 2 * j), V(.26f, 2.6f, .26f), true, 0, deck));
        for (int i = 0; i < 4; i++)
        {
            float yaw = i * Pi / 2;
            Block(p + V(0, 5.42f, 2.29f).Rotated(Vector3.Up, yaw), V(4.8f, .14f, .13f), true, yaw, deck);
            for (int k = -2; k <= 2; k++)
                Block(p + V(k * .95f, 5, 2.29f).Rotated(Vector3.Up, yaw), V(.12f, .79f, .12f), true, yaw, deck);
        }
        var roof = Block(p + Y(7.27f), V(5.7f, .2f, 5.7f), true, 0, poles.ToArray());
        Tube(roof.Visual, Art.Iron, Y(.1f), Y(2.7f), 4.05f, .12f, 4).RotationDegrees = Y(45);
    }
    private void Skyline()
    {
        var ridge = new SurfaceTool(); ridge.Begin(Mesh.PrimitiveType.Triangles);
        var noise = new FastNoiseLite { Frequency = .082f, Seed = 595, FractalOctaves = 5 };
        Vector3 Peak(int index, int ring)
        {
            var p = Facing(index * Tau / 320) * (56 + ring * 4);
            return p + Y(-1.5f + ring * 1.47f + noise.GetNoise2D(p.X, p.Z) * ring * .99f);
        }
        for (int i = 0; i < 320; i++) for (int j = 0; j < 11; j++)
            {
                var a = Peak(i, j); var b = Peak(i + 1, j); var c = Peak(i + 1, j + 1); var d = Peak(i, j + 1);
                Tri(ridge, a, b, c, new(0, 0), new(1, 0), new(1, 1));
                Tri(ridge, a, c, d, new(0, 0), new(1, 1), new(0, 1));
            }
        var m = Mat("364044"); m.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        ShowMesh(g, Finish(ridge), m, default);
        for (int i = 0; i < 35; i++)
        {
            var p = Facing(i * 2.4f) * Rand(63, 79);

            if (i % 5 != 0) continue;
            float h = Rand(9, 19);
            Tube(g, Art.Stone, p - Y(2), p + Y(h), 3.3f, 2.6f, 10);
            for (int k = 0; k < 10; k++) Box(g, Art.Stone, p + Y(h + .48f) + Facing(k * Tau / 10) * 2.37f, V(.84f, 1, .84f));
        }
    }
}
