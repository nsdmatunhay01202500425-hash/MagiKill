public sealed class PlainsGenerator(GameRoot g)
{
    private ProceduralTextures Art => g.Art;
    private float Rand(float a, float b) => g.Rng.RandfRange(a, b);
    public const float WorldHalf = 240;
    public static float Ground(float x, float z) => .36f * Sin(x * .16f) * Cos(z * .21f) + .39f * Sin(z * .13f) + .16f * Sin((z + x) * .39f);
    public static Vector3 Land(float x, float z) => V(x, Ground(x, z), z);
    private static float Trail(float z) => 1.45f * Sin(z * .31f);
    public void Generate()
    {
        Sky(); Terrain(); Grass();
        new ModularWorld(g).Populate();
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
        bool forward=RenderingServer.GetCurrentRenderingMethod()=="forward_plus";
        if(forward)g.GetViewport().ScreenSpaceAA=Viewport.ScreenSpaceAAEnum.Fxaa;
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
            FogDensity = .0055f,
            FogLightColor = new("74838a"),
            FogSkyAffect = .32f,
            VolumetricFogEnabled = forward,
            VolumetricFogDensity = .0045f,
            VolumetricFogLength = 150,
            VolumetricFogAlbedo = new("939faa"),
            VolumetricFogAmbientInject = .44f,
            GlowEnabled = true,
            GlowIntensity = 1.15f,
            GlowBloom = .04f,
            SsaoEnabled = forward,
            SsaoIntensity = 1.4f,
            SsaoRadius = 1.16f,
            SdfgiEnabled = forward && g.Gi,
            SdfgiCascades = 2
        };
        Add(g, new WorldEnvironment { Environment = env });
        Add(g, new DirectionalLight3D { RotationDegrees = V(-24, -125, 0), LightColor = new("ffe4c1"), LightEnergy = 1.53f, LightAngularDistance = 2.3f, ShadowEnabled = true, DirectionalShadowMaxDistance = 120, ShadowBlur = 1.3f });
        if(forward)Add(g, new FogVolume
        {
            Size = V(460, 2.8f, 460),
            Position = V(0, .25f, -12),
            Material = new FogMaterial { Density = .018f, Albedo = new("8b9296"), EdgeFade = 1.5f, HeightFalloff = .9f }
        });
        for (int i = 0; i < 4; i++)
        {
            var edge = Facing(i * Pi / 2) * WorldHalf;
            var size = i % 2 == 0 ? V(WorldHalf * 2 + 12, 24, 24) : V(24, 24, WorldHalf * 2 + 12);
            if(forward)Add(g, new FogVolume { Position = edge, Size = size, Material = new FogMaterial { Density = .18f, Albedo = new("8b9597"), EdgeFade = 1 } });
            var bound = Add(g, new StaticBody3D { Position = edge, CollisionLayer = 2 });
            Collider(bound, new BoxShape3D { Size = i % 2 == 0 ? V(WorldHalf * 2 + 4, 28, 2) : V(2, 28, WorldHalf * 2 + 4) });
        }
    }
    private void Terrain()
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        Vector2 UV(Vector3 p) => new(p.X / 3, p.Z / 3);
        const int half = 240, step = 3;
        for (int z = -half; z < half; z += step)
            for (int x = -half; x < half; x += step)
            {
                var a = Land(x, z); var b = Land(x + step, z); var c = Land(x + step, z + step); var d = Land(x, z + step);
                Tri(st, a, b, c, UV(a), UV(b), UV(c)); Tri(st, a, c, d, UV(a), UV(c), UV(d));
            }
        var ground = Finish(st);
        var body = Add(g, new StaticBody3D { CollisionLayer = 1 });
        ShowMesh(body, ground, Art.Grass, default); Collider(body, ground.CreateTrimeshShape());
        var rock = Ashlar(V(1, .24f, .8f), g.Rng);
        var stones = new List<Transform3D>();
        for (int i = 0; i < 2400; i++)
        {
            float z = Rand(-115, 75), x = Trail(z) + Rand(-1.58f, 1.58f);
            if (i > 1200) { x = Rand(-215, 215); z = Rand(-215, 195); }
            float s = Rand(.14f, .97f);
            var basis = new Basis(Vector3.Up, Rand(-Pi, Pi)).Scaled(V(s, i > 1200 ? Rand(.4f, 2.7f) : .55f, s));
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
            for (int i = 0; i < 22000; i++)
            {
                float span = i < 8500 ? 28 : i < 15000 ? 75 : 225;
                float x = Rand(-span, span), z = Rand(-span, span);
                if (Abs(x - Trail(z)) < Rand(.85f, 1.8f)) continue;
                // Keep fortress inner courtyard & flooded rice terraces clean of random grass tufts
                if (x is > -56 and < 56 && z is > -212 and < -120) continue;
                if (x is > -186 and < -104 && z is > -20 and < 42) continue;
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
    private void Skyline()
    {
        var ridge = new SurfaceTool(); ridge.Begin(Mesh.PrimitiveType.Triangles);
        var noise = new FastNoiseLite { Frequency = .082f, Seed = 595, FractalOctaves = 5 };
        Vector3 Peak(int index, int ring)
        {
            var p = Facing(index * Tau / 320) * (232 + ring * 10);
            return p + Y(-2.5f + ring * 3.8f + noise.GetNoise2D(p.X * .35f, p.Z * .35f) * ring * 2.6f);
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
            var p = Facing(i * 2.4f) * Rand(245, 290);

            if (i % 5 != 0) continue;
            float h = Rand(16, 32);
            Tube(g, Art.Stone, p - Y(4), p + Y(h), 4.5f, 3.4f, 10);
            for (int k = 0; k < 10; k++) Box(g, Art.Stone, p + Y(h + .7f) + Facing(k * Tau / 10) * 3.2f, V(1.1f, 1.4f, 1.1f));
        }
    }
}
