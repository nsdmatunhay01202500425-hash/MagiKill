// Character space faces -Z. The roll pivot sits at the center of the capsule.
public sealed class KnightRig
{
    public readonly Node3D Roll, Root, Torso, Hand, Sword, Gun, Drum;
    public readonly MeshInstance3D Edge;
    public readonly OmniLight3D Halo;
    private readonly Node3D[] legs = new Node3D[2], knees = new Node3D[2], arms = new Node3D[2], bracers = new Node3D[2];
    private readonly Node3D cloak;
    private readonly bool hero, mage;
    public readonly CharacterModel? Model;
    public Vector3 RightFist => Hand.GlobalPosition;
    public Vector3 LeftFist => Model?.Left.GlobalPosition ?? bracers[0].ToGlobal(Y(-.35f));
    public Vector3 Kick => Model?.Foot.GlobalPosition ?? knees[1].ToGlobal(Y(-.38f));
    public readonly Node3D MuzzlePoint;
    private float stride;
    private bool reinforced;
    private readonly ShaderMaterial rim = new() { Shader = new Shader { Code = """
        shader_type spatial;
        render_mode unshaded, blend_add, depth_draw_never;
        void fragment(){
            float edge=pow(1.0-clamp(dot(NORMAL,VIEW),0.0,1.0),3.2);
            ALBEDO=vec3(1.9,.77,.12);
            ALPHA=edge*(.53+.12*sin(TIME*4.0+VERTEX.y*9.0));
        }
        """ } };
    public void Reinforce(bool on)
    {
        if (reinforced == on) return;
        reinforced = on;
        foreach (var mesh in Root.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
            if (!Hand.IsAncestorOf(mesh)) mesh.MaterialOverlay = on ? rim : null;
    }
    public Vector3 Tip => Model != null && !hero ? Model.Point.GlobalPosition : Sword.ToGlobal(Y(1.49f));
    public Vector3 Muzzle => MuzzlePoint.GlobalPosition;
    public KnightRig(Node3D actor, ProceduralTextures a, Role role)
    {
        hero = role == Role.Assassin; mage = role == Role.Revenant; Roll = Pivot(actor, Y(.94f)); Root = Pivot(Roll, Y(-.94f));
        Torso = Pivot(Root, Y(.94f));
        var metal = hero ? a.Iron : a.Steel;
        var lining = hero ? a.Brass : a.Iron;
        Model = CharacterModel.Load(Root, role);
        if (Model != null)
        {
            Hand = Model.Grip;
            cloak = Torso;
        }
        else
        {
            // Breastplate, layered faulds, baldrics and clasp.
            Tube(Torso, metal, Y(.09f), Y(.54f), .194f, .296f).Scale = V(1.12f, 1, .71f);
            Oval(Torso, metal, V(0, .401f, -.06f), V(.307f, .24f, .186f));
            for (int i = 0; i < 4; i++)
                Tube(Torso, i == 3 ? a.Leather : metal, Y(-.14f + i * .079f), Y(-.044f + i * .079f), .30f - i * .022f, .27f - i * .022f).Scale = V(1.09f, 1, .76f);
            Box(Torso, a.Brass, V(0, .13f, -.19f), V(.11f, .078f, .04f));
            Tube(Torso, a.Leather, V(-.21f, .57f, -.2f), V(.18f, .14f, -.18f), .045f);
            Tube(Torso, a.Black, Y(.52f), Y(.74f), .145f);
            if (hero)
            {
                var clothHood = Mat("393b44");
                Oval(Torso, clothHood, Y(.8f), V(.232f, .29f, .245f));
                Oval(Torso, a.Black, V(0, .785f, -.158f), V(.167f, .21f, .12f));
                for (int i = 0; i < 3; i++) Oval(Torso, clothHood, V(0, .57f + i * .045f, .065f), V(.334f - i * .026f, .085f, .29f - i * .019f)).Rotation = V(0, 0, .1f * i);
            }
            else
            {
                Oval(Torso, metal, Y(.8f), V(.194f, .258f, .209f));
                Tube(Torso, metal, Y(.63f), Y(.83f), .145f, .208f, 9).Position += V(0, 0, -.047f);
                Box(Torso, a.Black, V(0, .834f, -.218f), V(.288f, .046f, .058f));
                Box(Torso, Glow("fc6434", 2), V(0, .831f, -.248f), V(.198f, .015f, .013f));
                Tube(Torso, lining, V(0, .645f, -.183f), V(0, .994f, -.157f), .021f);
                for (int i = -2; i <= 2; i++) Box(Torso, a.Black, V(i * .035f, .735f, -.231f + Abs(i) * .009f), V(.011f, .074f, .012f));
            }
            cloak = Pivot(Torso, V(0, .556f, .16f));
            var cloth = Mat(hero ? "41424a" : "532927"); cloth.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
            var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
            Vector3 Fold(int i, int j)
            {
                float f = j / 10f, u = i / 22f;
                return V((u - .5f) * (.51f + .31f * f), -f * (1.04f + .064f * Sin(i * 17)) * (hero ? 1 : .69f), .07f + .27f * f + .067f * Sin(u * 33 + f) + .08f * Sin(u * Pi));
            }
            for (int i = 0; i < 22; i++) for (int j = 0; j < 10; j++)
                {
                    var p = Fold(i, j); var q = Fold(i + 1, j); var r = Fold(i + 1, j + 1); var s = Fold(i, j + 1);
                    Tri(st, p, q, r, new(0, 0), new(1, 0), new(1, 1)); Tri(st, p, r, s, new(0, 0), new(1, 1), new(0, 1));
                }
            ShowMesh(cloak, Finish(st), cloth, default);
            if (hero)
            {
                for (int i = 0; i < 3; i++)
                {
                    var left = V(-.262f, -.07f + i * .043f, .101f);
                    var center = V(.035f, -.31f + i * .056f, .223f);
                    var right = V(.28f, .016f + i * .027f, .071f);
                    Tube(cloak, cloth, left, center, .046f, .071f);
                    Tube(cloak, cloth, center, right, .072f, .042f);
                }
                Oval(cloak, a.Brass, V(.257f, .028f, .13f), V(.048f, .052f, .023f));
            }
            for (int i = 0; i < 2; i++)
            {
                int side = i * 2 - 1;
                var leg = legs[i] = Pivot(Root, V(side * .146f, .9f, 0));
                Tube(leg, a.Leather, Y(-.435f), default, .096f, .137f);
                var knee = knees[i] = Pivot(leg, Y(-.424f));
                Oval(knee, metal, V(0, 0, -.047f), V(.117f, .125f, .106f));
                Tube(knee, metal, Y(-.393f), Y(-.035f), .072f, .105f);
                Oval(knee, a.Black, V(0, -.38f, -.056f), V(.11f, .096f, .186f));
                Tube(knee, lining, Y(-.31f), Y(-.288f), .091f);
                var arm = arms[i] = Pivot(Torso, V(side * .311f, .479f, 0));
                Tube(arm, a.Leather, Y(-.32f), default, .088f, .11f);
                Oval(arm, metal, default, V(.172f, .158f, .19f));
                for (int k = 0; k < 3; k++)
                {
                    float h = -.105f - k * .056f, r = .153f - k * .012f;
                    Tube(arm, metal, Y(h), Y(h + .073f), r, r - .01f);
                    Tube(arm, lining, Y(h - .009f), Y(h + .006f), r + .003f);
                }
                var bracer = bracers[i] = Pivot(arm, Y(-.314f));
                Tube(bracer, metal, Y(-.31f), default, .074f, .098f);
                for (int k = 0; k < 3; k++) Tube(bracer, lining, Y(-.11f * k - .035f), Y(-.11f * k), .104f - .01f * k);
                Oval(bracer, a.Leather, Y(-.35f), V(.083f, .104f, .08f));
            }
            Hand = Pivot(bracers[1], Y(-.354f));
        }
        Sword = Pivot(Hand, default);
        Sword.Scale = Vector3.One * (Model == null ? 1 : 1 / CharacterModel.Height(role));
        Tube(Sword, a.Leather, Y(-.27f), Y(.155f), .036f);
        Oval(Sword, lining, Y(-.285f), Vector3.One * .061f);
        Tube(Sword, lining, V(-.23f, .136f, 0), V(.23f, .136f, 0), .034f, .034f, 8);
        Tube(Sword, a.Steel, Y(.159f), Y(1.31f), .078f, .049f, 4).Scale = V(1, 1, .37f);
        Tube(Sword, a.Steel, Y(1.31f), Y(1.55f), .049f, 0, 4).Scale = V(1, 1, .37f);
        Edge = Tube(Sword, a.Gold, Y(.17f), Y(1.6f), .093f, .046f, 4); Edge.Scale = V(1, 1, .4f); Edge.Visible = false;
        Gun = Pivot(Hand, default);
        Gun.Scale = Sword.Scale;
        MuzzlePoint = Pivot(Gun, V(0, .13f, -.52f)); MuzzlePoint.Name = "MuzzlePoint";
        Tube(Gun, a.Leather, Y(-.14f), V(0, .14f, -.081f), .062f);
        Tube(Gun, a.Iron, V(0, .13f, .063f), V(0, .13f, -.511f), .056f, .046f, 10);
        Tube(Gun, a.Brass, V(0, .13f, -.478f), V(0, .13f, -.517f), .051f);
        Box(Gun, a.Brass, V(0, .19f, -.26f), V(.023f, .021f, .435f));
        Drum = Pivot(Gun, V(0, .114f, -.156f));
        Tube(Drum, a.Steel, V(0, 0, .094f), V(0, 0, -.092f), .118f);
        for (int i = 0; i < 6; i++)
        {
            var p = Y(.085f).Rotated(Vector3.Back, i * Tau / 6);
            Tube(Drum, a.Brass, p + V(0, 0, .103f), p - V(0, 0, .099f), .033f);
            Tube(Drum, a.Black, p + V(0, 0, .104f), p + V(0, 0, .11f), .021f);
        }
        Halo = Add(Torso, new OmniLight3D { LightColor = new("ffab37"), OmniRange = 2.6f, LightEnergy = 0, Position = Y(.38f) });
        Gun.Visible = false;
        if (!hero && Model != null) { Sword.Visible = false; Edge.Reparent(Root, false); }
        if (mage) Sword.Visible = false;
        Pose(0, 0, -1, false, false, false, 0, 0);
    }
    public void Pose(float dt, float speed, float swing, bool reverse, bool block, bool gun, float aim, float recoil, float lean = 0, int martial = -1, float sign = 0)
    {
        stride += dt * speed * 2.6f;
        float step = Sin(stride) * Min(1, speed * .48f);
        Sword.Visible = !mage && !gun && (Model == null || hero); Gun.Visible = gun;
        if (Model != null)
        {
            Model.Pose(step, swing, reverse, block, gun, aim, recoil, lean, martial, sign);
            if (!hero && !mage)
            {
                var end = Root.ToLocal(Tip);
                var start = Root.ToLocal(RightFist);
                Edge.Position = start.Lerp(end, .565f);
                Edge.Quaternion = new Quaternion(Vector3.Up, (end - start).Normalized());
                Edge.Scale = V(1.44f, start.DistanceTo(end) * .60f, .92f);
            }
            return;
        }
        Torso.Position = Y(.94f + .043f * Abs(step));
        Torso.Rotation = V(lean, 0, 0);
        cloak.Rotation = V(-.078f * speed, .09f * step, .036f * Sin(stride));
        for (int i = 0; i < 2; i++)
        {
            float s = step * (2 * i - 1);
            legs[i].Rotation = V(.48f * s + .12f, 0, .088f * (2 * i - 1));
            knees[i].Rotation = V(-.19f - Max(0, s) * .58f, 0, 0);
            arms[i].Rotation = V(-s * .26f, 0, .19f * (2 * i - 1));
            bracers[i].Rotation = V(.52f, 0, 0);
        }
        Hand.Rotation = Vector3.Zero;
        if (mage)
        {
            float push = swing < 0 ? 0 : Sin(Pi * swing);
            for (int i = 0; i < 2; i++)
            {
                arms[i].Rotation = V(.54f + .52f * sign + (martial == 1 - i ? push : 0), (.24f + .32f * sign) * (i * 2 - 1), 0);
                bracers[i].Rotation = V(.88f + sign * .35f - (martial == 1 - i ? push * .72f : 0), 0, 0);
            }
            if (martial == 2) legs[1].Rotation = V(push * 1.31f, 0, 0);
            return;
        }
        if (gun)
        {
            arms[1].Rotation = V(Pi / 2 + aim + recoil, .06f, 0); bracers[1].Rotation = default;
            Hand.Rotation = V(-Pi / 2, 0, 0);
            arms[0].Rotation = V(1.11f, -.81f, -.14f); bracers[0].Rotation = V(.46f, 0, 0);
        }
        else if (swing >= 0)
        {
            float sweep = SmoothStep(.24f, .72f, swing);
            float yaw = Lerp(-1.55f, 1.55f, sweep) * (reverse ? -1 : 1);
            Torso.Rotation = V(-.19f * Sin(swing * Pi), yaw * .32f, 0);
            arms[1].Rotation = V(1.17f + .61f * Cos(swing * Pi), yaw * .68f, .04f);
            bracers[1].Rotation = V(.27f, 0, 0);
            Hand.Rotation = V(-Pi, 0, 0);
        }
        else
        {
            arms[1].Rotation = V(block ? .88f : .19f, 0, .23f); bracers[1].Rotation = V(block ? 1.23f : .67f, 0, 0);
            Hand.Rotation = V(block ? -2.26f : -2.56f, 0, block ? .94f : -.34f);
        }
    }
}
