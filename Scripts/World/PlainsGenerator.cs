public sealed class PlainsGenerator(GameRoot g)
{
    private ProceduralTextures Art => g.Art;
    private float Rand(float a, float b) => g.Rng.RandfRange(a, b);
    public const float WorldHalf = 340;

    // Preserve exact original Ashen Plains heights inside r <= 52 for combat & smoke-test parity,
    // then blend cleanly into a focused dark-fantasy valley holding Oakhaven Village & the Castle of Zieghart.
    public static float Ground(float x, float z)
    {
        float core = .36f * Sin(x * .16f) * Cos(z * .21f) + .39f * Sin(z * .13f) + .16f * Sin((z + x) * .39f);
        float r = Sqrt(x * x + z * z);
        if (r <= 52f) return core;
        float blend = SmoothStep(52f, 96f, r);
        float macro = 3.6f * Sin(x * .014f) * Cos(z * .013f) + 2.2f * Sin((x - z) * .019f) + 1.1f * Cos((x + z) * .028f);

        float Flatten(float cx, float cz, float rx, float rz, float inner = .72f)
        {
            float dx = (x - cx) / rx, dz = (z - cz) / rz;
            return 1f - SmoothStep(inner, 1.0f, Sqrt(dx * dx + dz * dz));
        }

        float h = core + blend * macro;
        // Elevated northern ridge plateau for Castle of Zieghart (0, -245): inner 74% (102m x 95m) is 100% level at 14.0m!
        h = Lerp(h, 14.0f, Flatten(0, -245, 138, 128, .74f));
        // Smooth stone approach ramp rising from z = -98 up to the Siege Bridge at z = -142
        if (Abs(x) < 34 && z is < -94 and > -152)
        {
            float w = (1f - SmoothStep(15f, 34f, Abs(x))) * SmoothStep(-94f, -142f, z);
            h = Lerp(h, 14.0f * SmoothStep(-96f, -144f, z), w * .92f);
        }
        // Sheltered flat western meadow plateau for Oakhaven Village (-135, -85)
        h = Lerp(h, 1.8f, Flatten(-135, -85, 84, 76, .74f));
        // Eastern hillock shrine for Sun-Dial Relic Ruins (135, -85)
        h = Lerp(h, 2.4f, Flatten(135, -85, 42, 42, .68f));
        return h;
    }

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
                float shade = SmoothStep(-.48f, .56f, n) * .48f;
                image.SetPixel(i, j, new(shade * 1.04f, shade * .98f, shade * .92f));
            }
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    private void Sky()
    {
        // Grim Dark Souls III / Elden Ring overcast autumn dusk sky (rich atmospheric color, NOT dead grey ash!)
        var sky = new ProceduralSkyMaterial
        {
            SkyTopColor = new("162230"),
            SkyHorizonColor = new("6c706a"),
            SkyCover = Clouds(),
            GroundHorizonColor = new("6d6c5e"),
            GroundBottomColor = new("1e231e"),
            SkyCurve = .32f,
            SunAngleMax = 12,
            SunCurve = .14f
        };
        bool forward = RenderingServer.GetCurrentRenderingMethod() == "forward_plus";
        if (forward) g.GetViewport().ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Fxaa;
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = new Sky { SkyMaterial = sky },
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new("97a8b3"),
            AmbientLightEnergy = .84f,
            TonemapMode = Godot.Environment.ToneMapper.Aces,
            TonemapExposure = .94f,
            AdjustmentEnabled = true,
            AdjustmentContrast = 1.06f,
            AdjustmentSaturation = .96f,
            FogEnabled = true,
            FogDensity = .0016f,
            FogLightColor = new("687172"),
            FogSkyAffect = .30f,
            FogHeight = 14f,
            FogHeightDensity = .012f,
            VolumetricFogEnabled = forward,
            VolumetricFogDensity = .0018f,
            VolumetricFogLength = 220,
            VolumetricFogAlbedo = new("828f94"),
            VolumetricFogAmbientInject = .45f,
            GlowEnabled = true,
            GlowIntensity = 1.15f,
            GlowBloom = .05f,
            SsaoEnabled = forward,
            SsaoIntensity = 1.55f,
            SsaoRadius = 1.2f,
            SdfgiEnabled = forward && g.Gi,
            SdfgiCascades = 2
        };
        Add(g, new WorldEnvironment { Environment = env });
        Add(g, new DirectionalLight3D
        {
            RotationDegrees = V(-24, -135, 0),
            LightColor = new("ffdfb3"),
            LightEnergy = 1.78f,
            LightAngularDistance = 2.4f,
            ShadowEnabled = true,
            DirectionalShadowMaxDistance = 175,
            ShadowBlur = 1.3f
        });
        for (int i = 0; i < 4; i++)
        {
            var edge = Facing(i * Pi / 2) * WorldHalf;
            var bound = Add(g, new StaticBody3D { Position = edge, CollisionLayer = 2 });
            Collider(bound, new BoxShape3D { Size = i % 2 == 0 ? V(WorldHalf * 2 + 8, 56, 3) : V(3, 56, WorldHalf * 2 + 8) });
        }
    }

    private static ImageTexture? LoadJpg(string name)
    {
        var path = ProjectSettings.GlobalizePath($"res://assets/textures/{name}.jpg");
        if (!FileAccess.FileExists(path)) return null;
        using var img = Image.LoadFromFile(path);
        if (img == null || img.IsEmpty()) return null;
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }

    private Material BuildTerrainMaterial()
    {
        var mudA = LoadJpg("zieghart_mud_albedo");
        var mudN = LoadJpg("zieghart_mud_normal");
        var mudR = LoadJpg("zieghart_mud_rough");
        var rockA = LoadJpg("zieghart_rock_albedo");
        var rockN = LoadJpg("zieghart_rock_normal");
        var cobA = LoadJpg("zieghart_cobble_albedo");
        if (mudA == null || rockA == null || cobA == null) return Art.Grass;

        var mat = new ShaderMaterial
        {
            Shader = new Shader
            {
                Code = """
                    shader_type spatial;
                    uniform sampler2D mud_albedo : source_color, filter_linear_mipmap, repeat_enable;
                    uniform sampler2D mud_normal : hint_normal, filter_linear_mipmap, repeat_enable;
                    uniform sampler2D mud_rough : filter_linear_mipmap, repeat_enable;
                    uniform sampler2D rock_albedo : source_color, filter_linear_mipmap, repeat_enable;
                    uniform sampler2D rock_normal : hint_normal, filter_linear_mipmap, repeat_enable;
                    uniform sampler2D cobble_albedo : source_color, filter_linear_mipmap, repeat_enable;
                    varying vec3 world_pos;
                    varying vec3 world_nrm;
                    float seg_dist(vec2 p, vec2 a, vec2 b) {
                        vec2 ab = b - a;
                        float t = clamp(dot(p - a, ab) / max(dot(ab, ab), 0.001), 0.0, 1.0);
                        return length(p - (a + ab * t));
                    }
                    void vertex() {
                        world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
                        world_nrm = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
                    }
                    void fragment() {
                        vec2 uv = world_pos.xz * 0.16;
                        vec2 uv_far = world_pos.xz * 0.045;
                        vec3 mud = texture(mud_albedo, uv).rgb * 0.78 + texture(mud_albedo, uv_far).rgb * 0.22;
                        vec3 rock = texture(rock_albedo, uv * 0.75).rgb;
                        vec3 cob = texture(cobble_albedo, uv * 1.15).rgb;
                        float slope = 1.0 - clamp(world_nrm.y, 0.0, 1.0);
                        float rock_w = smoothstep(0.08, 0.24, slope);
                        float cob_w = 0.0;
                        // Smooth cobblestone stone paths linking Ashen Plains -> Oakhaven -> Castle Siege Bridge -> Sun-Dial Shrine
                        float d_castle = seg_dist(world_pos.xz, vec2(0.0, -24.0), vec2(0.0, -142.0));
                        float d_vill   = seg_dist(world_pos.xz, vec2(-20.0, -18.0), vec2(-135.0, -85.0));
                        float d_vc     = seg_dist(world_pos.xz, vec2(-95.0, -110.0), vec2(-8.0, -138.0));
                        float d_shrine = seg_dist(world_pos.xz, vec2(20.0, -18.0), vec2(135.0, -85.0));
                        float path_d = min(min(d_castle, d_vill), min(d_vc, d_shrine));
                        cob_w = max(cob_w, (1.0 - smoothstep(2.6, 5.2, path_d)) * 0.85);
                        if (world_pos.z < -140.0 && abs(world_pos.x) < 98.0) cob_w = max(cob_w, 0.86);
                        if (length(world_pos.xz - vec2(-135.0, -85.0)) < 38.0) cob_w = max(cob_w, 0.65);
                        // Living mossy-olive meadow & ancient forest floor variation (NOT barren grey!)
                        float macro = sin(world_pos.x * 0.031) * cos(world_pos.z * 0.027) * 0.5 + 0.5;
                        vec3 meadow_tint = mix(vec3(0.76, 0.90, 0.66), vec3(0.68, 0.76, 0.58), macro);
                        vec3 col = mix(mud * meadow_tint, cob, cob_w);
                        col = mix(col, rock * 0.90, rock_w);
                        ALBEDO = col;
                        NORMAL_MAP = mix(texture(mud_normal, uv).rgb, texture(rock_normal, uv * 0.75).rgb, rock_w);
                        NORMAL_MAP_DEPTH = 0.95;
                        float r = texture(mud_rough, uv).g;
                        ROUGHNESS = mix(clamp(r * 0.28 + 0.68, 0.68, 0.96), 0.84, rock_w);
                        SPECULAR = 0.22;
                    }
                    """
            }
        };
        mat.SetShaderParameter("mud_albedo", mudA);
        if (mudN != null) mat.SetShaderParameter("mud_normal", mudN);
        if (mudR != null) mat.SetShaderParameter("mud_rough", mudR);
        mat.SetShaderParameter("rock_albedo", rockA);
        if (rockN != null) mat.SetShaderParameter("rock_normal", rockN);
        mat.SetShaderParameter("cobble_albedo", cobA);
        return mat;
    }

    private void Terrain()
    {
        var terrainMat = BuildTerrainMaterial();
        Vector2 UV(Vector3 p) => new(p.X / 4, p.Z / 4);

        // 1. Crisp 2m core terrain for central combat arena [-60, 60]
        var stCore = new SurfaceTool(); stCore.Begin(Mesh.PrimitiveType.Triangles);
        for (int z = -60; z < 60; z += 2)
            for (int x = -60; x < 60; x += 2)
            {
                var a = Land(x, z); var b = Land(x + 2, z); var c = Land(x + 2, z + 2); var d = Land(x, z + 2);
                Tri(stCore, a, b, c, UV(a), UV(b), UV(c)); Tri(stCore, a, c, d, UV(a), UV(c), UV(d));
            }
        var coreMesh = Finish(stCore);
        var coreBody = Add(g, new StaticBody3D { CollisionLayer = 1 });
        ShowMesh(coreBody, coreMesh, terrainMat, default);
        Collider(coreBody, coreMesh.CreateTrimeshShape());

        // 2. Focused high-detail 700m x 700m outer valley terrain [-352, 352] at 4m resolution (excludes inner [-60, 60])
        var stOuter = new SurfaceTool(); stOuter.Begin(Mesh.PrimitiveType.Triangles);
        const int half = 352, step = 4;
        for (int z = -half; z < half; z += step)
            for (int x = -half; x < half; x += step)
            {
                if (x >= -60 && x < 60 && z >= -60 && z < 60) continue;
                var a = Land(x, z); var b = Land(x + step, z); var c = Land(x + step, z + step); var d = Land(x, z + step);
                Tri(stOuter, a, b, c, UV(a), UV(b), UV(c)); Tri(stOuter, a, c, d, UV(a), UV(c), UV(d));
            }
        var outerMesh = Finish(stOuter);
        var outerBody = Add(g, new StaticBody3D { CollisionLayer = 1 });
        ShowMesh(outerBody, outerMesh, terrainMat, default);
        Collider(outerBody, outerMesh.CreateTrimeshShape());
    }

    private void Batch(Mesh mesh, Material material, List<Transform3D> transforms)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = transforms.Count };
        for (int i = 0; i < transforms.Count; i++) mm.SetInstanceTransform(i, transforms[i]);
        Add(g, new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    private void Grass()
    {
        // Living mossy-olive & warm autumn meadow grass blades across the valley!
        foreach (string tint in new[] { "465732", "5e653a", "354428" })
        {
            var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
            for (int i = 0; i < 15; i++)
            {
                var d = Facing(i * 2.4f);
                var a = d * Rand(0, .18f); var b = a + d.Cross(Vector3.Up) * Rand(.009f, .026f);
                var tip = a + Y(Rand(.15f, .48f)) + d * Rand(.07f, .24f);
                Tri(st, a, b, tip, new(0, 1), new(1, 1), new(.5f, 0));
            }
            var mat = Mat(tint, 0, .94f); mat.MetallicSpecular = .12f; mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
            var list = new List<Transform3D>();
            for (int i = 0; i < 22000; i++)
            {
                float span = i < 7000 ? 36 : i < 14000 ? 115 : 295;
                float x = Rand(-span, span), z = Rand(-span, span);
                if (Abs(x - Trail(z)) < Rand(.85f, 1.8f) && Abs(z) < 60) continue;
                // Keep Castle of Zieghart interior & Oakhaven market square flagstones clean
                if (x is > -94 and < 94 && z is > -342 and < -140) continue;
                if (Flat(V(x, 0, z) - V(-135, 0, -85)).Length() < 24f) continue;
                float scale = Rand(.55f, 1.52f) * (.93f + .41f * Sin(x * 1.4f) * Cos(z * 1.7f));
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
        var noise = new FastNoiseLite { Frequency = .038f, Seed = 595, FractalOctaves = 5 };
        Vector3 Peak(int index, int ring)
        {
            var p = Facing(index * Tau / 260) * (350 + ring * 24);
            return p + Y(-4f + ring * 10.5f + noise.GetNoise2D(p.X * .18f, p.Z * .18f) * ring * 6.5f);
        }
        for (int i = 0; i < 260; i++) for (int j = 0; j < 10; j++)
            {
                var a = Peak(i, j); var b = Peak(i + 1, j); var c = Peak(i + 1, j + 1); var d = Peak(i, j + 1);
                Tri(ridge, a, b, c, new(0, 0), new(1, 0), new(1, 1));
                Tri(ridge, a, c, d, new(0, 0), new(1, 1), new(0, 1));
            }
        var m = Mat("293433"); m.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        ShowMesh(g, Finish(ridge), m, default);
    }
}
