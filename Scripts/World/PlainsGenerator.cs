public sealed class PlainsGenerator(GameRoot g)
{
    private ProceduralTextures Art => g.Art;
    private float Rand(float a, float b) => g.Rng.RandfRange(a, b);
    public const float WorldHalf = 580;

    // Preserve exact original Ashen Plains heights inside r <= 52 for combat & smoke-test parity,
    // then blend smoothly into dramatic Dark Souls hills, ridges, valleys, and the elevated Citadel plateau.
    public static float Ground(float x, float z)
    {
        float core = .36f * Sin(x * .16f) * Cos(z * .21f) + .39f * Sin(z * .13f) + .16f * Sin((z + x) * .39f);
        float r = Sqrt(x * x + z * z);
        if (r <= 52f) return core;
        float blend = SmoothStep(52f, 115f, r);
        float macro = 5.4f * Sin(x * .0095f) * Cos(z * .0085f) + 3.2f * Sin((x - z) * .014f) + 1.8f * Cos((x + z * 1.2f) * .024f);
        // Flatten settlement plateaus cleanly so villages, ricefields, fortress, and ruins sit naturally on the land
        float Flatten(float cx, float cz, float rx, float rz, float targetH)
        {
            float dx = (x - cx) / rx, dz = (z - cz) / rz;
            return 1f - SmoothStep(.55f, 1.0f, Sqrt(dx * dx + dz * dz));
        }
        float h = core + blend * macro;
        // Elevated northern ridge plateau for Castle of Zieghart (0, -420) — widened to cleanly hold the 208m x 190m walled fortress city
        float cit = Flatten(0, -420, 148, 132, 14.5f);
        h = Lerp(h, 14.5f, cit);
        // Smooth approach slope leading up from z=-255 to Castle Siege Bridge at z=-310
        if (Abs(x) < 42 && z is < -250 and > -340)
        {
            float w = (1f - SmoothStep(20f, 42f, Abs(x))) * SmoothStep(-250f, -312f, z);
            h = Lerp(h, 14.5f * SmoothStep(-250f, -315f, z), w * .88f);
        }
        // Sheltered western valley for Oakhaven Village (-340, -190) & Great Ricefields (-370, 35)
        h = Lerp(h, 2.0f, Flatten(-340, -190, 95, 85, 2.0f));
        h = Lerp(h, -1.5f, Flatten(-370, 35, 85, 68, -1.5f));
        // Scorched eastern hollow for Ashenhollow Abandoned Village (340, -180) & Withered Paddies (365, 35)
        h = Lerp(h, 1.2f, Flatten(340, -180, 95, 85, 1.2f));
        h = Lerp(h, -1.8f, Flatten(365, 35, 78, 62, -1.8f));
        // Ancient puzzle ruin plateaus
        h = Lerp(h, 3.2f, Flatten(-250, 290, 38, 38, 3.2f));
        h = Lerp(h, 3.6f, Flatten(265, 275, 42, 42, 3.6f));
        h = Lerp(h, 2.8f, Flatten(0, 360, 40, 44, 2.8f));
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
                image.SetPixel(i, j, new(shade * 1.02f, shade * .98f, shade * .94f));
            }
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    private void Sky()
    {
        // Grim Dark Souls III / Lothric overcast dusk sky with dying amber sun on the horizon
        var sky = new ProceduralSkyMaterial
        {
            SkyTopColor = new("101720"),
            SkyHorizonColor = new("545d63"),
            SkyCover = Clouds(),
            GroundHorizonColor = new("6c6e68"),
            GroundBottomColor = new("1d2020"),
            SkyCurve = .34f,
            SunAngleMax = 11,
            SunCurve = .12f
        };
        bool forward = RenderingServer.GetCurrentRenderingMethod() == "forward_plus";
        if (forward) g.GetViewport().ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Fxaa;
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = new Sky { SkyMaterial = sky },
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new("8a9ba8"),
            AmbientLightEnergy = .76f,
            TonemapMode = Godot.Environment.ToneMapper.Aces,
            TonemapExposure = .88f,
            AdjustmentEnabled = true,
            AdjustmentContrast = 1.08f,
            AdjustmentSaturation = .86f,
            FogEnabled = true,
            FogDensity = .0024f,
            FogLightColor = new("596369"),
            FogSkyAffect = .36f,
            FogHeight = 12f,
            FogHeightDensity = .018f,
            VolumetricFogEnabled = forward,
            VolumetricFogDensity = .0028f,
            VolumetricFogLength = 240,
            VolumetricFogAlbedo = new("77838c"),
            VolumetricFogAmbientInject = .42f,
            GlowEnabled = true,
            GlowIntensity = 1.2f,
            GlowBloom = .06f,
            SsaoEnabled = forward,
            SsaoIntensity = 1.65f,
            SsaoRadius = 1.25f,
            SdfgiEnabled = forward && g.Gi,
            SdfgiCascades = 2
        };
        Add(g, new WorldEnvironment { Environment = env });
        Add(g, new DirectionalLight3D
        {
            RotationDegrees = V(-19, -132, 0),
            LightColor = new("ffd7ab"),
            LightEnergy = 1.62f,
            LightAngularDistance = 2.6f,
            ShadowEnabled = true,
            DirectionalShadowMaxDistance = 165,
            ShadowBlur = 1.35f
        });
        if (forward) Add(g, new FogVolume
        {
            Size = V(1100, 3.8f, 1100),
            Position = V(0, -.5f, -30),
            Material = new FogMaterial { Density = .012f, Albedo = new("6c767c"), EdgeFade = 1.8f, HeightFalloff = .85f }
        });
        for (int i = 0; i < 4; i++)
        {
            var edge = Facing(i * Pi / 2) * WorldHalf;
            var size = i % 2 == 0 ? V(WorldHalf * 2 + 24, 38, 36) : V(36, 38, WorldHalf * 2 + 24);
            if (forward) Add(g, new FogVolume { Position = edge, Size = size, Material = new FogMaterial { Density = .15f, Albedo = new("697378"), EdgeFade = 1.5f } });
            var bound = Add(g, new StaticBody3D { Position = edge, CollisionLayer = 2 });
            Collider(bound, new BoxShape3D { Size = i % 2 == 0 ? V(WorldHalf * 2 + 8, 52, 3) : V(3, 52, WorldHalf * 2 + 8) });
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
                        float rock_w = smoothstep(0.06, 0.22, slope);
                        float cob_w = 0.0;
                        // Blend mossy cobblestone inside Castle of Zieghart plateau & village squares
                        if (world_pos.z < -315.0 && abs(world_pos.x) < 118.0) cob_w = 0.80;
                        if (length(world_pos.xz - vec2(-340.0, -190.0)) < 48.0) cob_w = max(cob_w, 0.55);
                        if (length(world_pos.xz - vec2(340.0, -180.0)) < 48.0) cob_w = max(cob_w, 0.55);
                        // Mossy dark-grass tint variation across the plains
                        float macro = sin(world_pos.x * 0.031) * cos(world_pos.z * 0.027) * 0.5 + 0.5;
                        vec3 grass_tint = mix(vec3(0.76, 0.80, 0.68), vec3(0.62, 0.60, 0.54), macro);
                        vec3 col = mix(mud * grass_tint, cob, cob_w);
                        col = mix(col, rock * 0.92, rock_w);
                        ALBEDO = col;
                        NORMAL_MAP = mix(texture(mud_normal, uv).rgb, texture(rock_normal, uv * 0.75).rgb, rock_w);
                        NORMAL_MAP_DEPTH = 0.95;
                        float r = texture(mud_rough, uv).g;
                        ROUGHNESS = mix(clamp(r * 0.95 + 0.12, 0.22, 0.96), 0.78, rock_w);
                        SPECULAR = mix(0.45, 0.35, rock_w);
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

        // 2. Vast 1.2km x 1.2km open-world outer terrain [-588, 588] at 6m resolution (excludes inner [-60, 60])
        var stOuter = new SurfaceTool(); stOuter.Begin(Mesh.PrimitiveType.Triangles);
        const int half = 588, step = 6;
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

        // Scattered weathered road & field stones
        var rock = Ashlar(V(1, .24f, .8f), g.Rng);
        var stones = new List<Transform3D>();
        for (int i = 0; i < 3200; i++)
        {
            float z = Rand(-55, 55), x = Trail(z) + Rand(-1.58f, 1.58f);
            if (i > 900) { x = Rand(-520, 520); z = Rand(-520, 520); }
            float s = Rand(.18f, 1.15f);
            var basis = new Basis(Vector3.Up, Rand(-Pi, Pi)).Scaled(V(s, i > 900 ? Rand(.4f, 2.8f) : .55f, s));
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
        foreach (string tint in new[] { "4e4d3a", "6f6549", "34392c" })
        {
            var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
            for (int i = 0; i < 15; i++)
            {
                var d = Facing(i * 2.4f);
                var a = d * Rand(0, .18f); var b = a + d.Cross(Vector3.Up) * Rand(.009f, .026f);
                var tip = a + Y(Rand(.14f, .45f)) + d * Rand(.07f, .24f);
                Tri(st, a, b, tip, new(0, 1), new(1, 1), new(.5f, 0));
            }
            var mat = Mat(tint, 0, .97f); mat.MetallicSpecular = .12f; mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
            var list = new List<Transform3D>();
            for (int i = 0; i < 24000; i++)
            {
                float span = i < 7500 ? 32 : i < 14000 ? 110 : 520;
                float x = Rand(-span, span), z = Rand(-span, span);
                if (Abs(x - Trail(z)) < Rand(.85f, 1.8f) && Abs(z) < 60) continue;
                // Keep Castle of Zieghart courtyard and flooded ricefields clean
                if (x is > -118 and < 118 && z is > -528 and < -305) continue;
                if (x is > -435 and < -305 && z is > -15 and < 85) continue;
                float scale = Rand(.52f, 1.48f) * (.93f + .41f * Sin(x * 1.4f) * Cos(z * 1.7f));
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
        var noise = new FastNoiseLite { Frequency = .035f, Seed = 595, FractalOctaves = 5 };
        Vector3 Peak(int index, int ring)
        {
            var p = Facing(index * Tau / 320) * (575 + ring * 26);
            return p + Y(-6f + ring * 11.5f + noise.GetNoise2D(p.X * .18f, p.Z * .18f) * ring * 7.5f);
        }
        for (int i = 0; i < 320; i++) for (int j = 0; j < 11; j++)
            {
                var a = Peak(i, j); var b = Peak(i + 1, j); var c = Peak(i + 1, j + 1); var d = Peak(i, j + 1);
                Tri(ridge, a, b, c, new(0, 0), new(1, 0), new(1, 1));
                Tri(ridge, a, c, d, new(0, 0), new(1, 1), new(0, 1));
            }
        var m = Mat("232a2f"); m.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        ShowMesh(g, Finish(ridge), m, default);
    }
}
