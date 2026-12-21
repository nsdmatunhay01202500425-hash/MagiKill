// MagiKill: Kingdom of Zieghart — Modular Architectural Builder
// Builds living-layout & slaughtered/abandoned medieval villages (14+ houses, blacksmith,
// horse stables, market, and large terraced ricefields) with full StaticBody3D collision.
public sealed class ZieghartBuilder
{
    private readonly GameRoot g;
    public readonly Material Stone, Wood, DarkWood, BurntWood, Plaster, Thatch, SlateRoof, Moss, Vine, Straw, Iron, Water, Mud, Cobble, BannerRed;
    private readonly Material[] clothPalette;
    private readonly List<Transform3D> riceStalks = [], overgrowth = [], roadCobbles = [];

    public ZieghartBuilder(GameRoot root)
    {
        g = root;
        Stone = g.Art.Stone;
        Wood = g.Art.Wood();
        DarkWood = Mat("3a2b20", .04f, .9f);
        BurntWood = Mat("161312", .02f, .96f);
        Plaster = Mat("9e9482", 0, .93f);
        Thatch = Mat("8d7a4f", 0, .95f);
        SlateRoof = Mat("363d46", .08f, .86f);
        Moss = Mat("344a2a", 0, .94f);
        Vine = Mat("293f22", 0, .92f);
        Straw = Mat("b59b56", 0, .95f);
        Iron = g.Art.Iron;
        Mud = Mat("4a3e31", 0, .92f);
        Cobble = Mat("5c5850", .05f, .9f);
        BannerRed = Mat("6e1620", 0, .88f);
        var waterMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(.14f, .24f, .22f, .82f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            Roughness = .14f,
            Metallic = .28f
        };
        Water = waterMat;
        clothPalette = [Mat("78262a", 0, .9f), Mat("9e7534", 0, .9f), Mat("365066", 0, .9f), Mat("3e573b", 0, .9f), Mat("7a492e", 0, .9f), Mat("a89c86", 0, .9f)];
    }

    // Solid wall / obstacle collider (CollisionLayer = 2: Scenery)
    public static StaticBody3D Wall(Node3D parent, Material mat, Vector3 pos, Vector3 size, Vector3 rot = default)
    {
        var body = Add(parent, new StaticBody3D { Position = pos, Rotation = rot, CollisionLayer = DamageSystem.Scenery });
        Box(body, mat, Vector3.Zero, size);
        Collider(body, new BoxShape3D { Size = size });
        return body;
    }

    // Walkable surface collider (CollisionLayer = 1: Soil + Layer 2 for ray/blink floor checks)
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

    // Build a decent walkable medieval house (or its burnt, mossy, half-collapsed ruined counterpart)
    public void BuildHouse(Node3D parent, Vector3 worldPos, float yaw, int variant, bool ruined)
    {
        var root = Pivot(parent, worldPos);
        root.Rotation = Y(yaw);
        float w = 6.2f + (variant % 3) * .8f;
        float d = 5.4f + ((variant + 1) % 2) * .9f;
        float h = 3.1f + (variant % 2) * .35f;
        float t = .32f;
        float doorW = 1.45f, doorH = 2.35f;

        var wallMat = ruined && variant % 3 == 0 ? BurntWood : Plaster;
        var beamMat = ruined ? (variant % 2 == 0 ? BurntWood : DarkWood) : DarkWood;
        var roofMat = ruined ? BurntWood : (variant % 2 == 0 ? SlateRoof : Thatch);

        // Raised stone foundation plinth + walkable interior timber floor
        Walkable(root, Stone, Y(.12f), V(w + .4f, .55f, d + .4f));
        Walkable(root, ruined ? BurntWood : Wood, Y(.40f), V(w - .2f, .08f, d - .2f));

        // Front wall (with walkable doorway opening at center + lintel above)
        float sideSeg = (w - doorW) * .5f;
        float frontH = ruined && variant % 4 == 1 ? h * .68f : h;
        Wall(root, wallMat, V(-(doorW + sideSeg) * .5f, .4f + frontH * .5f, d * .5f - t * .5f), V(sideSeg, frontH, t));
        Wall(root, wallMat, V((doorW + sideSeg) * .5f, .4f + frontH * .5f, d * .5f - t * .5f), V(sideSeg, frontH, t));
        if (!ruined || variant % 3 != 2)
            Wall(root, beamMat, V(0, .4f + doorH + (h - doorH) * .5f, d * .5f - t * .5f), V(doorW + .2f, h - doorH, t + .04f));

        // Back wall
        float backH = ruined && variant % 3 == 0 ? h * .55f : h;
        Wall(root, wallMat, V(0, .4f + backH * .5f, -d * .5f + t * .5f), V(w, backH, t));

        // Left & Right side walls (ruined variants may have a breached gap)
        float leftH = ruined && variant % 2 == 1 ? h * .58f : h;
        Wall(root, wallMat, V(-w * .5f + t * .5f, .4f + leftH * .5f, 0), V(t, leftH, d - t * 2));
        if (ruined && variant % 3 == 1)
        {
            Wall(root, wallMat, V(w * .5f - t * .5f, .4f + h * .45f, -d * .28f), V(t, h * .9f, d * .35f));
            Wall(root, Stone, V(w * .5f + .4f, .35f, d * .15f), V(1.1f, .7f, 1.3f), V(.1f, .4f, .2f)); // collapsed rubble
        }
        else
            Wall(root, wallMat, V(w * .5f - t * .5f, .4f + h * .5f, 0), V(t, h, d - t * 2));

        // Corner timber posts & horizontal mid-beams for medieval half-timbered detail
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                Box(root, beamMat, V(sx * (w * .5f - .08f), .4f + h * .5f, sz * (d * .5f - .08f)), V(.24f, h, .24f));
        Box(root, beamMat, V(0, .4f + h * .5f, d * .5f + .02f), V(w + .1f, .18f, .12f));
        Box(root, beamMat, V(0, .4f + h * .5f, -d * .5f - .02f), V(w + .1f, .18f, .12f));

        // Shuttered window frames on front & sides
        foreach (int sx in new[] { -1, 1 })
        {
            Box(root, beamMat, V(sx * (w * .33f), 1.85f, d * .5f + .04f), V(.92f, .86f, .09f));
            Box(root, Mat("1d2128", .2f, .35f), V(sx * (w * .33f), 1.85f, d * .5f + .06f), V(.68f, .62f, .05f));
        }

        // Gabled pitched roof with overhangs (ruined houses have partial collapsed / charred rafters)
        float roofRun = d * .58f;
        float pitch = .56f;
        float ridgeY = .4f + h + Sin(pitch) * roofRun * .5f;
        if (!ruined || variant % 2 == 0)
        {
            Wall(root, roofMat, V(0, ridgeY, -roofRun * .42f), V(w + .75f, .24f, roofRun), V(-pitch, 0, 0));
            if (!ruined || variant % 4 == 0)
                Wall(root, roofMat, V(0, ridgeY, roofRun * .42f), V(w + .75f, .24f, roofRun), V(pitch, 0, 0));
            else
            {
                // Exposed charred rafters where front roof caved in
                for (int r = -2; r <= 2; r++)
                    Box(root, BurntWood, V(r * (w * .2f), ridgeY - .1f, roofRun * .35f), V(.14f, .14f, roofRun * .85f)).Rotation = V(pitch + .18f, 0, 0);
            }
            Box(root, beamMat, V(0, ridgeY + Sin(pitch) * roofRun * .46f, 0), V(w + .85f, .22f, .22f));
        }
        else
        {
            // Fully collapsed burnt roof: fallen beam & charred debris inside
            Wall(root, BurntWood, V(.4f, .75f, -.3f), V(w * .72f, .26f, .28f), V(.12f, .35f, -.25f));
            Wall(root, Stone, V(-.8f, .55f, .2f), V(1.3f, .62f, 1.1f), V(0, .6f, .1f));
        }

        // Stone chimney
        Wall(root, Stone, V(w * .34f, .4f + h * .75f, -d * .34f), V(.95f, h * 1.45f, .95f));

        // Interior hearth & wooden table
        Wall(root, Stone, V(w * .34f, .75f, -d * .34f), V(1.1f, .7f, 1.1f));
        Wall(root, ruined ? BurntWood : Wood, V(-w * .18f, .82f, -.3f), V(1.45f, .78f, .85f), ruined ? V(.22f, .5f, .15f) : default);

        if (ruined)
        {
            // Moss patches on stone walls & plinth + climbing ivy vines + interior/exterior overgrowth
            Box(root, Moss, V(-w * .5f - .03f, 1.1f, .4f), V(.08f, 1.1f, 1.8f));
            Box(root, Moss, V(w * .28f, .9f, d * .5f + .03f), V(1.4f, .95f, .08f));
            Box(root, Vine, V(-w * .48f, 1.8f, d * .48f), V(.16f, 2.3f, .16f));
            Box(root, Moss, V(w * .34f, h * 1.1f, -d * .34f + .5f), V(.8f, 1.2f, .1f));
            AddOvergrowthCluster(worldPos, 3.8f, 7);
        }
    }

    // Build a medieval Blacksmith (open forge, glowing hearth, chimney, anvil, barrel, weapon rack)
    public void BuildBlacksmith(Node3D parent, Vector3 worldPos, float yaw, bool ruined)
    {
        var root = Pivot(parent, worldPos);
        root.Rotation = Y(yaw);
        float w = 10.2f, d = 7.2f, h = 3.8f;

        Walkable(root, Cobble, Y(.14f), V(w + .6f, .55f, d + .6f));
        // Solid stone rear & side walls; open front smithing bay
        Wall(root, Stone, V(0, .4f + h * .5f, -d * .5f + .25f), V(w, h, .5f));
        Wall(root, Stone, V(-w * .5f + .25f, .4f + h * .5f, -.6f), V(.5f, h, d - 1.2f));
        Wall(root, Stone, V(w * .5f - .25f, .4f + h * .5f, -1.2f), V(.5f, h, d - 2.4f));

        // Front timber columns holding heavy canopy roof
        var timber = ruined ? BurntWood : DarkWood;
        for (int i = -2; i <= 2; i += 2)
            Wall(root, timber, V(i * 2.2f, .4f + h * .5f, d * .5f - .3f), V(.34f, h, .34f));

        // Pitched smithy roof
        if (!ruined)
        {
            Wall(root, SlateRoof, V(0, .4f + h + .85f, -1.7f), V(w + .9f, .28f, 4.4f), V(-.42f, 0, 0));
            Wall(root, SlateRoof, V(0, .4f + h + .85f, 1.7f), V(w + .9f, .28f, 4.4f), V(.42f, 0, 0));
        }
        else
        {
            Wall(root, BurntWood, V(-1.4f, .4f + h + .7f, -1.6f), V(w * .68f, .28f, 4.2f), V(-.42f, 0, .06f));
            Wall(root, BurntWood, V(2.4f, .85f, .9f), V(4.2f, .25f, .3f), V(.2f, .4f, -.3f));
        }

        // Massive stone forge & tall chimney
        Wall(root, Stone, V(-2.2f, 1.2f, -2.2f), V(2.8f, 1.6f, 2.0f));
        Wall(root, Stone, V(-2.2f, 3.8f, -2.5f), V(1.6f, 5.8f, 1.5f));
        if (!ruined)
        {
            Box(root, Glow("ff5e1a", 4.2f), V(-2.2f, 2.06f, -2.0f), V(1.4f, .18f, 1.0f));
            Add(root, new OmniLight3D { Position = V(-2.2f, 2.8f, -1.6f), LightColor = new("ff8236"), LightEnergy = 4.5f, OmniRange = 11 });
        }
        else
        {
            Box(root, BurntWood, V(-2.2f, 2.06f, -2.0f), V(1.4f, .18f, 1.0f));
            Box(root, Moss, V(-2.2f, 3.2f, -1.7f), V(1.3f, 1.8f, .12f));
            AddOvergrowthCluster(worldPos, 5.0f, 10);
        }

        // Anvil on oak stump + quenching barrel + weapon rack
        SolidCylinder(root, timber, V(.8f, .85f, -.2f), .38f, .88f);
        Wall(root, Iron, V(.8f, 1.48f, -.2f), V(.92f, .36f, .42f));
        SolidCylinder(root, timber, V(2.1f, .88f, -1.1f), .42f, .95f);
        Box(root, Water, V(2.1f, 1.32f, -1.1f), V(.65f, .06f, .65f));
        Wall(root, timber, V(3.8f, 1.3f, -2.6f), V(1.8f, 1.7f, .35f)); // weapon rack
        for (int s = -1; s <= 1; s++)
            Box(root, Iron, V(3.8f + s * .42f, 1.5f, -2.38f), V(.07f, 1.25f, .04f));
    }

    // Build Horse Stables (4 stalls, hay bales, water trough, fenced paddock)
    public void BuildStables(Node3D parent, Vector3 worldPos, float yaw, bool ruined)
    {
        var root = Pivot(parent, worldPos);
        root.Rotation = Y(yaw);
        float w = 14.4f, d = 6.2f, h = 3.5f;
        var timber = ruined ? BurntWood : DarkWood;

        Walkable(root, Mud, Y(.10f), V(w + .6f, .45f, d + .6f));
        Wall(root, Stone, V(0, .4f + h * .5f, -d * .5f + .2f), V(w, h, .4f));
        Wall(root, timber, V(-w * .5f + .2f, .4f + h * .5f, 0), V(.4f, h, d));
        Wall(root, timber, V(w * .5f - .2f, .4f + h * .5f, 0), V(.4f, h, d));

        // 4 Stall partitions & front posts
        for (int i = 0; i <= 4; i++)
        {
            float sx = -w * .5f + i * (w / 4f);
            if (i is > 0 and < 4)
                Wall(root, timber, V(sx, 1.1f, -.4f), V(.2f, 1.55f, d - 1.4f));
            Wall(root, timber, V(sx, .4f + h * .5f, d * .5f - .2f), V(.28f, h, .28f));
        }

        // Sloped stable roof
        if (!ruined)
            Wall(root, Thatch, V(0, .4f + h + .55f, 0), V(w + 1.0f, .28f, d + 1.4f), V(.26f, 0, 0));
        else
        {
            Wall(root, BurntWood, V(-3.2f, .4f + h + .45f, -.2f), V(w * .52f, .26f, d + 1.0f), V(.26f, 0, -.07f));
            Box(root, Moss, V(0, 1.4f, -d * .5f + .44f), V(4.2f, 1.2f, .1f));
            AddOvergrowthCluster(worldPos, 6.2f, 12);
        }

        // Hay bales & water trough
        for (int i = 0; i < 4; i++)
            Wall(root, ruined ? Mud : Straw, V(-5.2f + i * 3.5f, .78f, -1.8f), V(1.35f, .85f, .95f), V(0, i * .3f, 0));
        Wall(root, Stone, V(0, .65f, d * .5f + 1.8f), V(2.6f, .62f, .85f));
        Box(root, Water, V(0, .92f, d * .5f + 1.8f), V(2.3f, .06f, .6f));

        // Fenced paddock corral in front of stables
        float px = 11.0f, pz = 9.0f;
        Wall(root, timber, V(-px * .5f, .75f, d * .5f + pz * .5f), V(.22f, 1.15f, pz));
        Wall(root, timber, V(px * .5f, .75f, d * .5f + pz * .5f), V(.22f, 1.15f, pz));
        Wall(root, timber, V(-2.9f, .75f, d * .5f + pz), V(5.2f, 1.15f, .22f));
        if (!ruined) Wall(root, timber, V(2.9f, .75f, d * .5f + pz), V(5.2f, 1.15f, .22f));
    }

    // Build Village Market Square (6 cloth-awning stalls, crates, carts, central stone well)
    public void BuildMarket(Node3D parent, Vector3 worldPos, float yaw, bool ruined)
    {
        var root = Pivot(parent, worldPos);
        root.Rotation = Y(yaw);
        var timber = ruined ? BurntWood : DarkWood;

        // Cobblestone plaza slab
        Walkable(root, Cobble, Y(.08f), V(24, .35f, 18));

        // Central stone well with timber roofed winch
        SolidCylinder(root, Stone, Y(.72f), 1.25f, 1.05f);
        Box(root, Water, Y(1.0f), V(1.6f, .06f, 1.6f));
        Wall(root, timber, V(-1.15f, 1.75f, 0), V(.18f, 2.2f, .18f));
        Wall(root, timber, V(1.15f, 1.75f, 0), V(.18f, 2.2f, .18f));
        if (!ruined)
        {
            Wall(root, SlateRoof, V(0, 3.05f, -.65f), V(2.9f, .16f, 1.55f), V(-.45f, 0, 0));
            Wall(root, SlateRoof, V(0, 3.05f, .65f), V(2.9f, .16f, 1.55f), V(.45f, 0, 0));
        }

        // 6 Merchant Stalls arranged around the square
        (Vector3 pos, float rot)[] stalls = [
            (V(-8.2f, 0, -5.6f), .18f), (V(0, 0, -6.5f), 0), (V(8.2f, 0, -5.6f), -.18f),
            (V(-8.2f, 0, 5.6f), Pi - .18f), (V(0, 0, 6.5f), Pi), (V(8.2f, 0, 5.6f), Pi + .18f)
        ];
        for (int i = 0; i < stalls.Length; i++)
        {
            var s = Pivot(root, stalls[i].pos);
            s.Rotation = Y(stalls[i].rot + (ruined ? (i % 2 == 0 ? .24f : -.18f) : 0));
            // Counter table
            Wall(s, timber, V(0, .68f, 0), V(3.4f, .95f, 1.25f), ruined && i % 2 == 1 ? V(.14f, 0, .18f) : default);
            // Corner canopy posts
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    Box(s, timber, V(sx * 1.6f, 1.45f, sz * .55f), V(.14f, 2.4f, .14f));
            // Awning canopy
            if (!ruined || i % 3 == 0)
                Wall(s, ruined ? BurntWood : clothPalette[i % clothPalette.Length], V(0, 2.65f, 0), V(3.7f, .12f, 2.1f), V(.22f, 0, 0));
            // Crates & barrels beside stall
            Wall(s, timber, V(2.25f, .52f, -.1f), V(.75f, .75f, .75f));
            SolidCylinder(s, timber, V(-2.25f, .56f, .15f), .36f, .86f);
        }

        // 2 Wooden merchant carts
        foreach (int side in new[] { -1, 1 })
        {
            var cart = Pivot(root, V(side * 9.8f, .55f, 0));
            cart.Rotation = ruined ? V(.22f * side, side * .6f, .35f * side) : Y(side * .3f);
            Wall(cart, timber, Vector3.Zero, V(2.6f, .75f, 1.55f));
            foreach (int wx in new[] { -.9f, .9f })
                foreach (int wz in new[] { -.88f, .88f })
                    Box(cart, DarkWood, V(wx, -.15f, wz), V(.72f, .72f, .12f));
        }

        if (ruined)
        {
            // Grim Zieghart massacre memorial pyre & tattered crimson banner in center
            Wall(root, BurntWood, V(3.2f, .32f, 2.2f), V(2.2f, .36f, 2.2f), V(0, .4f, 0));
            Box(root, Glow("c23418", 2.2f), V(3.2f, .52f, 2.2f), V(.8f, .12f, .8f));
            Add(root, new OmniLight3D { Position = V(3.2f, 1.4f, 2.2f), LightColor = new("ff5428"), LightEnergy = 2.0f, OmniRange = 7 });
            AddOvergrowthCluster(worldPos, 10.5f, 18);
        }
    }

    // Build Big Terraced Ricefield (~78m x 56m) with walkable mud dikes, water, bridges, waterwheel & batched stalks
    public void BuildRicefield(Node3D parent, Vector3 center, bool abandoned)
    {
        var root = Pivot(parent, center);
        int cols = 4, rows = 3;
        float cellW = 18.0f, cellD = 17.5f;
        float totalW = cols * cellW, totalD = rows * cellD;
        float baseY = center.Y;

        // Outer perimeter walkable mud bund walls
        Walkable(root, Mud, V(0, .35f, -totalD * .5f), V(totalW + 2.4f, 1.1f, 1.8f));
        Walkable(root, Mud, V(0, .35f, totalD * .5f), V(totalW + 2.4f, 1.1f, 1.8f));
        Walkable(root, Mud, V(-totalW * .5f, .35f, 0), V(1.8f, 1.1f, totalD + 2.4f));
        Walkable(root, Mud, V(totalW * .5f, .35f, 0), V(1.8f, 1.1f, totalD + 2.4f));

        // Internal terraced mud walkways (walkable!) + flooded paddy water beds + rice stalks
        for (int r = 0; r < rows; r++)
        {
            float z0 = -totalD * .5f + (r + .5f) * cellD;
            float tierY = .12f * (rows - 1 - r);
            if (r > 0)
                Walkable(root, Mud, V(0, .32f + tierY, -totalD * .5f + r * cellD), V(totalW, 1.0f, 1.45f));

            for (int c = 0; c < cols; c++)
            {
                float x0 = -totalW * .5f + (c + .5f) * cellW;
                if (r == 0 && c > 0)
                    Walkable(root, Mud, V(-totalW * .5f + c * cellW, .32f, 0), V(1.45f, 1.0f, totalD));

                // Shallow flooded paddy floor (walkable) + water sheen
                Walkable(root, Mud, V(x0, tierY - .15f, z0), V(cellW - 1.4f, .45f, cellD - 1.4f));
                if (!abandoned)
                    Box(root, Water, V(x0, tierY + .18f, z0), V(cellW - 1.5f, .05f, cellD - 1.5f));

                // Populate dense neat rows of rice stalks (or overgrown weeds if abandoned)
                float margin = 1.6f;
                int nx = abandoned ? 7 : 12, nz = abandoned ? 7 : 12;
                for (int ix = 0; ix < nx; ix++)
                    for (int iz = 0; iz < nz; iz++)
                    {
                        float rx = x0 - (cellW * .5f - margin) + (cellW - margin * 2) * ix / (nx - 1f) + g.Rng.RandfRange(-.25f, .25f);
                        float rz = z0 - (cellD * .5f - margin) + (cellD - margin * 2) * iz / (nz - 1f) + g.Rng.RandfRange(-.25f, .25f);
                        float sc = g.Rng.RandfRange(.75f, 1.25f);
                        var worldPt = V(center.X + rx, baseY + tierY + .08f, center.Z + rz);
                        var xform = new Transform3D(new Basis(Vector3.Up, g.Rng.RandfRange(0, Tau)).Scaled(Vector3.One * sc), worldPt);
                        if (abandoned) overgrowth.Add(xform);
                        else riceStalks.Add(xform);
                    }
            }
        }

        // Wooden irrigation footbridges across the central canal
        foreach (float bz in new[] { -12f, 12f })
            Walkable(root, abandoned ? BurntWood : Wood, V(0, .92f, bz), V(4.2f, .22f, 2.2f));

        // Wooden Waterwheel Mill Shed on the east bank
        var mill = Pivot(root, V(totalW * .5f + 4.2f, 0, -6));
        Walkable(mill, Stone, Y(.15f), V(6.0f, .6f, 5.4f));
        Wall(mill, abandoned ? BurntWood : Wood, V(0, 1.8f, -2.5f), V(5.6f, 3.2f, .32f));
        Wall(mill, abandoned ? BurntWood : Wood, V(2.7f, 1.8f, 0), V(.32f, 3.2f, 5.0f));
        Wall(mill, abandoned ? BurntWood : Wood, V(-2.7f, 1.8f, 0), V(.32f, 3.2f, 5.0f));
        Wall(mill, abandoned ? BurntWood : Thatch, V(0, 3.8f, 0), V(6.4f, .25f, 6.0f), V(.24f, 0, 0));
        // Waterwheel on the paddy-facing side
        var wheel = Pivot(mill, V(-3.1f, 1.55f, 0));
        for (int spoke = 0; spoke < 6; spoke++)
            Box(wheel, DarkWood, Vector3.Zero, V(.18f, 2.9f, .28f)).Rotation = V(spoke * Pi / 6f, 0, 0);
    }

    // Build a complete Zieghart Village (15 intact houses or 14 ruined houses + blacksmith + stables + market + ricefield)
    public void BuildVillage(Node3D parent, Vector3 center, bool ruined)
    {
        var village = Pivot(parent, Vector3.Zero);

        // Central Market Square
        BuildMarket(village, PlainsGenerator.Land(center.X, center.Z), 0, ruined);

        // Blacksmith on the north-west corner of the square
        BuildBlacksmith(village, PlainsGenerator.Land(center.X - 20, center.Z - 14), .32f, ruined);

        // Horse Stables on the north-east edge
        BuildStables(village, PlainsGenerator.Land(center.X + 22, center.Z - 15), -.25f, ruined);

        // 15 decent medieval houses (intact village) or 14 ruined houses (abandoned village) arranged in streets
        (float dx, float dz, float yaw)[] plots = [
            // North residential row
            (-30, -28, 0.08f), (-18, -30, -0.05f), (-6, -29, 0.10f), (6, -30, -0.06f), (18, -31, 0.07f),
            // West avenue
            (-32, -12, Pi * .5f), (-33, 2, Pi * .5f - .08f), (-31, 16, Pi * .5f + .06f), (-20, 22, Pi),
            // East avenue
            (32, -2, -Pi * .5f + .06f), (33, 12, -Pi * .5f), (26, 23, Pi - .12f),
            // South lane
            (-8, 22, Pi + .04f), (4, 23, Pi - .05f), (15, 22, Pi + .08f)
        ];
        int count = ruined ? 14 : plots.Length;
        for (int i = 0; i < count; i++)
        {
            var (dx, dz, yaw) = plots[i];
            BuildHouse(village, PlainsGenerator.Land(center.X + dx, center.Z + dz), yaw, i, ruined);
        }

        // Cobblestone lane pavers running through the village
        for (float t = -36; t <= 36; t += 2.2f)
        {
            AddCobble(center.X + t, center.Z + 14);
            AddCobble(center.X + t, center.Z - 21);
        }
        for (float t = -34; t <= 28; t += 2.2f)
            AddCobble(center.X - 14, center.Z + t);

        // Big Ricefield south of the village
        BuildRicefield(village, PlainsGenerator.Land(center.X - (ruined ? -10 : 10), center.Z + 87), ruined);
    }

    public void AddRoad(Vector3 from, Vector3 to, float width = 3.2f)
    {
        float dist = Flat(to - from).Length();
        int steps = Max(2, CeilToInt(dist / 2.2f));
        var side = Flat(to - from).Normalized().Cross(Vector3.Up);
        for (int i = 0; i <= steps; i++)
        {
            var p = from.Lerp(to, i / (float)steps);
            for (int k = -1; k <= 1; k++)
            {
                var q = p + side * (k * width * .32f + g.Rng.RandfRange(-.3f, .3f));
                AddCobble(q.X, q.Z);
            }
        }
    }

    private void AddCobble(float x, float z)
    {
        float s = g.Rng.RandfRange(.55f, 1.15f);
        roadCobbles.Add(new(new Basis(Vector3.Up, g.Rng.RandfRange(0, Tau)).Scaled(V(s, .14f, s * .85f)), PlainsGenerator.Land(x, z) + Y(.02f)));
    }

    public void AddOvergrowthCluster(Vector3 around, float radius, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float a = g.Rng.RandfRange(0, Tau);
            float r = g.Rng.RandfRange(.4f, radius);
            float x = around.X + Cos(a) * r, z = around.Z + Sin(a) * r;
            float sc = g.Rng.RandfRange(.65f, 1.65f);
            overgrowth.Add(new(new Basis(Vector3.Up, g.Rng.RandfRange(0, Tau)).Scaled(Vector3.One * sc), PlainsGenerator.Land(x, z) - Y(.03f)));
        }
    }

    // Flush all batched rice stalks, ruined overgrowth bushes, and road cobblestones into fast MultiMeshInstance3Ds
    public void FinalizeBatches(Node3D parent)
    {
        if (riceStalks.Count > 0)
        {
            var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
            for (int i = 0; i < 12; i++)
            {
                var d = Facing(i * Tau / 12f);
                var a = d * .08f;
                var b = a + d.Cross(Vector3.Up) * .038f;
                var tip = a + Y(g.Rng.RandfRange(.68f, .96f)) + d * .22f;
                Tri(st, a, b, tip, new(0, 1), new(1, 1), new(.5f, 0));
            }
            var riceMat = Mat("6e8b3d", 0, .86f);
            riceMat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
            EmitBatch(parent, Finish(st), riceMat, riceStalks);
        }

        if (overgrowth.Count > 0)
        {
            var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
            for (int i = 0; i < 14; i++)
            {
                var d = Facing(i * 2.399f);
                var a = d * .12f;
                var b = a + d.Cross(Vector3.Up) * .22f;
                var tip = a + Y(g.Rng.RandfRange(.48f, .95f)) + d * .42f;
                Tri(st, a, b, tip, new(0, 1), new(1, 1), new(.5f, 0));
            }
            var weedMat = Mat("2e4423", 0, .94f);
            weedMat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
            EmitBatch(parent, Finish(st), weedMat, overgrowth);
        }

        if (roadCobbles.Count > 0)
            EmitBatch(parent, new BoxMesh { Size = V(1, .2f, 1) }, Cobble, roadCobbles);
    }

    private static void EmitBatch(Node3D parent, Mesh mesh, Material mat, List<Transform3D> list)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = list.Count };
        for (int i = 0; i < list.Count; i++) mm.SetInstanceTransform(i, list[i]);
        Add(parent, new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
}
