public sealed class ProceduralTextures
{
    public readonly StandardMaterial3D Stone, Bark, Grass, Iron, Steel;
    public readonly StandardMaterial3D Brass = Mat("b08a51", .73f, .34f), Leather = Mat("402e25"), Cloth = Mat("24252b"), Black = Mat("10131a"), Heart = Mat("be9463"), Gold = Glow("ffad37", 4);
    private readonly Shader charring = new() { Code = """
        shader_type spatial;
        uniform sampler2D base_tex : source_color, repeat_enable;
        uniform sampler2D detail : hint_normal, repeat_enable;
        uniform sampler2D grain : repeat_enable;
        uniform float burn_progress : hint_range(0.0,1.0) = 0.0;
        uniform float heat = 0.0;
        uniform float cut_y;
        uniform float side;
        varying float local_y;
        void vertex(){local_y=VERTEX.y;}
        void fragment(){
            if((local_y-cut_y)*side<0.)discard;
            float n=texture(grain,UV).r;
            float mask=smoothstep(0.0,0.28,burn_progress*1.3-(1.0-n));
            ALBEDO=mix(texture(base_tex,UV).rgb,vec3(.009,.006,.004),mask);
            ROUGHNESS=n;
            NORMAL_MAP=texture(detail,UV).rgb;
            float cracks=1.0-smoothstep(0.0,.015,abs(n-.67+.045*sin(UV.y*8.0)));
            EMISSION=vec3(5.0,.61,.04)*mask*heat*cracks*(.8+.2*sin(TIME*9.0+UV.y*15.0));
        }
        """ };
    public ShaderMaterial Wood()
    {
        var m = new ShaderMaterial { Shader = charring };
        m.SetShaderParameter("base_tex", Bark.AlbedoTexture);
        m.SetShaderParameter("detail", Bark.NormalTexture);
        m.SetShaderParameter("grain", Bark.RoughnessTexture); return m;
    }
    public ProceduralTextures()
    {
        Stone = Make(1, "393b38", "989482", 0, .86f);
        Bark = Make(2, "241c19", "796047", 0, .82f);
        Grass = Make(3, "2a2924", "686043", 0, .94f);
        Iron = Make(4, "282d32", "81543a", .62f, .62f);
        Steel = Make(5, "515a62", "a8adb0", .86f, .38f);
    }
    private static StandardMaterial3D Make(int kind, string low, string high, float metal, float rough)
    {
        const int N = 256;
        var noise = new FastNoiseLite { Seed = kind * 193, Frequency = .026f, FractalOctaves = 6, NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth };
        var rng = new RandomNumberGenerator { Seed = (ulong)kind };
        var heights = new float[N, N];
        var albedo = Image.CreateEmpty(N, N, false, Image.Format.Rgba8);
        var normal = Image.CreateEmpty(N, N, false, Image.Format.Rgba8);
        var grain = Image.CreateEmpty(N, N, false, Image.Format.Rgba8);
        Color a = new(low), b = new(high);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = x / (float)N, v = y / (float)N;
                float Sample(float s, float t) => noise.GetNoise2D(s * (kind == 2 ? 5 : 1), t * (kind == 2 ? .48f : 1));
                float n = Lerp(Lerp(Sample(x, y), Sample(x - N, y), u), Lerp(Sample(x, y - N), Sample(x - N, y - N), u), v);
                float h = Clamp(.48f + n * 1.42f + rng.RandfRange(-.13f, .13f), 0, 1);
                if (kind == 2) h *= .75f + .25f * Sin(u * Tau * 23 + n * 4);
                if (kind == 4) h = SmoothStep(.51f, .98f, h);
                heights[x, y] = h;
                albedo.SetPixel(x, y, a.Lerp(b, h));
                float r = Clamp(rough - (kind == 3 ? .13f : .36f) * h, .09f, 1);
                grain.SetPixel(x, y, new(r, r, r));
            }
        float H(int x, int y) => heights[(x + N) % N, (y + N) % N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                var n = V(H(x - 1, y) - H(x + 1, y), H(x, y + 1) - H(x, y - 1), kind == 5 ? 2.4f : .72f).Normalized() * .5f + Vector3.One * .5f;
                normal.SetPixel(x, y, new(n.X, n.Y, n.Z));
            }
        ImageTexture Map(Image i) { i.GenerateMipmaps(); return ImageTexture.CreateFromImage(i); }
        return new() { AlbedoTexture = Map(albedo), NormalEnabled = true, NormalTexture = Map(normal), RoughnessTexture = Map(grain), Metallic = metal, MetallicSpecular = kind == 3 ? .09f : kind == 1 ? .28f : .5f };
    }
}
