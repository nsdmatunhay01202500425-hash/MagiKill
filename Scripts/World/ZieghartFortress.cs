// MagiKill: Castle of Zieghart — Colossal Walled Fortress City, Inner Village & 5-Story Royal Palace
// Dark Souls III / Lothric-inspired tragic stronghold on the elevated northern ridge (0, -420):
//   - Breached Siege Approach Bridge strewn with fallen knights, skeletons, blood & fire braziers
//   - Massive Outer Curtain Walls (walkable battlements) & 6 Hollow Enterable Spiral-Stair Wall Towers
//   - Breached Twin-Tower Gatehouse with shattered iron portcullis
//   - Big Enterable, Furnished Walled Inner Village (8 houses, 2 two-story taverns/inns, 6 destroyed homes,
//     blacksmith, stables, market & gallows square, massacre graveyard)
//   - Colossal 5-Story Enterable & Furnished Gothic Royal Palace (64m x 58m x 36m):
//       Story 1: Wide Vaulted Throne Room with Shattered Throne Dais & Piles of Corpses
//       Story 2: Overlooking Galleries & War Council Chamber
//       Story 3: Royal Archive & Grand Library
//       Story 4: Royal Quarters & Bloodied Banquet Hall
//       Story 5: Shattered Crown Belfry & Open-Air Rooftop Arena
public sealed class ZieghartFortress(ZieghartBuilder b)
{
    public readonly Vector3 Center = V(0, 0, -420);
    public readonly Vector3 GateApproach = PlainsGenerator.Land(0, -326);

    public void Build(Node3D parent)
    {
        float baseY = PlainsGenerator.Ground(Center.X, Center.Z);
        var root = Pivot(parent, V(Center.X, baseY, Center.Z));
        root.Name = "CastleOfZieghart";

        // 1. Massive Flagstone Castle Terrace Floor (208m wide x 190m deep, top at local y = 0)
        ZieghartBuilder.Walkable(root, b.CobblePbr, V(0, -.5f, -5f), V(208f, 1.0f, 190f));

        BuildSiegeBridge(root);
        BuildOuterWallsAndTowers(root);
        BuildInnerWalledVillage(root);
        BuildFiveStoryRoyalPalace(root);
    }

    // -------------------------------------------------------------------------
    // 1. BREACHED SIEGE APPROACH BRIDGE (local z = +78 .. +120)
    // -------------------------------------------------------------------------
    private void BuildSiegeBridge(Node3D root)
    {
        // Wide cobbled siege causeway sloping gently down from the gatehouse to the northern war road
        ZieghartBuilder.Walkable(root, b.CobblePbr, V(0, -.5f, 99f), V(18f, 1.0f, 44f));
        b.BuildStairRamp(root, b.CobblePbr, V(0, -2.6f, 129f), V(0, 0, 118f), 16.5f, railings: false);

        // Crenellated stone bridge parapets + bridge support piers + fire braziers + fallen soldiers
        foreach (int s in new[] { -1, 1 })
        {
            ZieghartBuilder.Wall(root, b.RockPbr, V(s * 9.2f, .85f, 99f), V(1.1f, 1.7f, 42f));
            for (float bz = 84f; bz <= 116f; bz += 8f)
                ZieghartBuilder.Wall(root, b.RockPbr, V(s * 9.2f, 2.0f, bz), V(1.3f, .9f, 2.2f));

            b.PlaceBrazier(root, V(s * 7.2f, 0, 86f), 1.05f, withLight: true, lightRange: 18f, energy: 4.8f);
            b.PlaceBrazier(root, V(s * 7.2f, 0, 108f), 1.0f, withLight: s > 0, lightRange: 18f, energy: 4.4f);

            // Siege spike barricades & fallen defenders on the bridge
            b.PlaceGlb(root, "spike_barricade", V(s * 5.8f, 0, 96f), s * .35f, 1.0f, ColMode.Box);
            b.PlaceGlb(root, "castle_corpse_knight", V(s * 4.2f, 0, 91f), s * 1.2f, 1.05f, ColMode.None, sink: .02f);
            b.PlaceGlb(root, "castle_skeleton", V(s * 3.1f, 0, 103f), s * -0.8f, 1.05f, ColMode.None, sink: .02f);
            b.PlaceBloodDecal(root, V(s * 3.8f, 0, 93f), s * .9f, 1.15f);
        }
        b.PlaceGlb(root, "castle_corpse_pile", V(-4.8f, 0, 104f), .5f, .95f, ColMode.Box, sink: .02f);
        b.PlaceGlb(root, "castle_clutter_kit", V(4.6f, 0, 113f), -1.1f, .92f, ColMode.Box, sink: .02f);
        b.PlaceBloodDecal(root, V(0, 0, 88f), .4f, 1.35f);
        b.PlaceBloodDecal(root, V(1.2f, 0, 100f), 2.1f, 1.25f);
    }

    // -------------------------------------------------------------------------
    // 2. OUTER CURTAIN WALLS, BREACHED GATEHOUSE & 6 HOLLOW SPIRAL-STAIR TOWERS
    // -------------------------------------------------------------------------
    private void BuildOuterWallsAndTowers(Node3D root)
    {
        // Breached Twin-Tower Gatehouse at South entry (z = +76) — Trimesh walkable passage!
        b.PlaceGlb(root, "castle_gatehouse", V(0, 0, 76f), 0, 1.15f, ColMode.Trimesh, walkable: true, sink: .05f);

        // South Curtain Wall (z = +76, leaving x = -14..+14 open for the Gatehouse)
        float[] southX = [-80f, -64f, -48f, -32f, -20f, 20f, 32f, 48f, 64f, 80f];
        foreach (float wx in southX)
            b.PlaceGlb(root, "castle_curtain_wall", V(wx, 0, 76f), 0, 1.0f, ColMode.Trimesh, walkable: true, sink: .04f);

        // North Curtain Wall (z = -92)
        for (float wx = -80f; wx <= 80f; wx += 16f)
            b.PlaceGlb(root, "castle_curtain_wall", V(wx, 0, -92f), Pi, 1.0f, ColMode.Trimesh, walkable: true, sink: .04f);

        // West & East Curtain Walls (x = ±94, z = -80 .. +64)
        for (float wz = -80f; wz <= 64f; wz += 16f)
        {
            b.PlaceGlb(root, "castle_curtain_wall", V(-94f, 0, wz), Pi * .5f, 1.0f, ColMode.Trimesh, walkable: true, sink: .04f);
            b.PlaceGlb(root, "castle_curtain_wall", V(94f, 0, wz), -Pi * .5f, 1.0f, ColMode.Trimesh, walkable: true, sink: .04f);
        }

        // 6 Hollow Enterable 3-Story Spiral-Stair Wall Towers (doorways face inward to the castle wards!)
        (Vector3 pos, float yaw)[] spiralTowers = [
            (V(-94f, 0, 76f),  Pi * .75f),   // SW Corner Bastion
            (V( 94f, 0, 76f), -Pi * .75f),   // SE Corner Bastion
            (V(-94f, 0, -92f), Pi * .25f),   // NW Corner Bastion
            (V( 94f, 0, -92f),-Pi * .25f),   // NE Corner Bastion
            (V(-94f, 0, 16f),  Pi * .5f),    // West Mid-Wall Tower (enter from West Village!)
            (V( 94f, 0, 16f), -Pi * .5f),    // East Mid-Wall Tower (enter from East Village!)
        ];
        foreach (var (tp, yaw) in spiralTowers)
            b.PlaceGlb(root, "castle_spiral_tower", tp, yaw, 1.05f, ColMode.Trimesh, walkable: true, sink: .04f);

        // Twin Courtyard Rampart Staircases rising straight up onto the South Curtain Wall Battlements (y = 10m!)
        b.BuildStairRamp(root, b.RockPbr, V(-30f, 0, 71f), V(-52f, 10.0f, 71f), 3.6f, railings: true);
        b.BuildStairRamp(root, b.RockPbr, V(30f, 0, 71f), V(52f, 10.0f, 71f), 3.6f, railings: true);
        // Connecting stone walkbridges from stair top to curtain wall rampart
        ZieghartBuilder.Walkable(root, b.RockPbr, V(-52f, 9.8f, 73.5f), V(4.2f, .4f, 4.6f));
        ZieghartBuilder.Walkable(root, b.RockPbr, V(52f, 9.8f, 73.5f), V(4.2f, .4f, 4.6f));

        // Fallen guards & braziers atop the south battlements
        foreach (int s in new[] { -1, 1 })
        {
            b.PlaceBrazier(root, V(s * 34f, 10.0f, 76f), .95f, withLight: false);
            b.PlaceGlb(root, "castle_corpse_knight", V(s * 42f, 10.0f, 75.5f), s * .8f, 1.0f, ColMode.None, sink: .02f);
            b.PlaceGlb(root, "castle_skeleton", V(s * 62f, 10.0f, 75.5f), s * 1.9f, 1.0f, ColMode.None, sink: .02f);
        }
    }

    // -------------------------------------------------------------------------
    // 3. BIG ENTERABLE, FURNISHED WALLED INNER VILLAGE (local z = +6 .. +66)
    // -------------------------------------------------------------------------
    private void BuildInnerWalledVillage(Node3D root)
    {
        // Central Processional Boulevard (x = -12..+12, z = +6..+66) lined with braziers, corpses & blood
        foreach (int s in new[] { -1, 1 })
        {
            for (int i = 0; i < 4; i++)
            {
                float bz = 62f - i * 16f;
                b.PlaceBrazier(root, V(s * 11.5f, 0, bz), 1.0f, withLight: i % 2 == 0, lightRange: 18f, energy: 4.4f);
                if (i % 2 == 1)
                {
                    b.PlaceGlb(root, "castle_corpse_knight", V(s * 8.2f, 0, bz + 3f), s * (1.1f + i * .4f), 1.05f, ColMode.None, sink: .02f);
                    b.PlaceBloodDecal(root, V(s * 7.8f, 0, bz + 2.5f), i * 1.1f, 1.2f);
                }
            }
            b.PlaceGlb(root, "castle_corpse_pile", V(s * 13.5f, 0, 32f), s * .7f, 1.0f, ColMode.Box, sink: .02f);
            b.PlaceGlb(root, "castle_clutter_kit", V(s * 15.5f, 0, 56f), s * 1.4f, .95f, ColMode.Box, sink: .02f);
        }

        // TWO ENTERABLE 2-STORY TAVERNS & INNS flanking the Central Boulevard (with open doors, bars, stairs & 2nd floor beds!)
        b.PlaceGlb(root, "castle_enterable_tavern", V(-28f, 0, 50f), Pi * .5f, 1.05f, ColMode.Trimesh, walkable: true, sink: .04f);
        b.PlaceGlb(root, "castle_enterable_tavern", V(28f, 0, 50f), -Pi * .5f, 1.05f, ColMode.Trimesh, walkable: true, sink: .04f);
        // Grim victims & blood inside both taverns!
        b.PlaceGlb(root, "castle_corpse_villager", V(-27.5f, .42f, 49.5f), .8f, 1.0f, ColMode.None, sink: .02f);
        b.PlaceBloodDecal(root, V(-26.5f, .42f, 50.2f), .3f, .95f);
        b.PlaceGlb(root, "castle_corpse_knight", V(27.5f, .42f, 50.8f), 2.1f, 1.0f, ColMode.None, sink: .02f);
        b.PlaceBloodDecal(root, V(26.5f, .42f, 49.5f), 1.7f, 1.05f);

        // EIGHT ENTERABLE FURNISHED MEDIEVAL HOUSES across West & East Inner Wards (all Trimesh walkable!)
        (Vector3 p, float yaw)[] houses = [
            // West Ward residential lanes
            (V(-46f, 0, 54f), 0f),
            (V(-62f, 0, 52f), .18f),
            (V(-48f, 0, 34f), Pi),
            (V(-74f, 0, 34f), Pi * .5f),
            // East Ward residential lanes
            (V(46f, 0, 54f), 0f),
            (V(62f, 0, 52f), -.18f),
            (V(48f, 0, 34f), Pi),
            (V(74f, 0, 34f), -Pi * .5f),
        ];
        for (int i = 0; i < houses.Length; i++)
        {
            var (hp, yaw) = houses[i];
            b.PlaceGlb(root, "castle_enterable_house", hp, yaw, 1.05f, ColMode.Trimesh, walkable: true, sink: .04f);
            // Put fallen villagers, skeletons, and blood traces inside and on doorsteps!
            b.PlaceGlb(root, i % 2 == 0 ? "castle_corpse_villager" : "castle_skeleton", hp + V(.4f, .42f, .8f), i * 1.1f, 1.0f, ColMode.None, sink: .02f);
            b.PlaceBloodDecal(root, hp + Facing(yaw) * 4.2f, i * .8f, .95f);
        }

        // SIX ENTERABLE DESTROYED / BURNT MEDIEVAL HOMES (jagged stone walls, charred rafters & rubble!)
        (Vector3 p, float yaw)[] burntHomes = [
            (V(-74f, 0, 14f), Pi * .5f),
            (V(-54f, 0, 12f), .25f),
            (V(-34f, 0, 14f), -.15f),
            (V( 74f, 0, 14f), -Pi * .5f),
            (V( 54f, 0, 12f), -.25f),
            (V( 34f, 0, 14f), .15f),
        ];
        for (int i = 0; i < burntHomes.Length; i++)
        {
            var (bp, yaw) = burntHomes[i];
            b.PlaceGlb(root, "castle_destroyed_home", bp, yaw, 1.08f, ColMode.Trimesh, walkable: true, sink: .04f);
            b.PlaceGlb(root, i % 2 == 0 ? "castle_skeleton" : "castle_corpse_knight", bp + V(0, .42f, .6f), i * 1.3f, 1.0f, ColMode.None, sink: .02f);
            b.PlaceBloodDecal(root, bp + V(.5f, .42f, 0), i * .9f, 1.0f);
        }

        // WEST WARD: Ruined Castle Blacksmith + Market & Gallows Execution Square
        b.BuildBlacksmith(root, V(-76f, 0, 58f), Pi * .5f, ruined: true);
        b.PlaceGlb(root, "market_stall", V(-34f, 0, 28f), .2f, 1.0f, ColMode.Box);
        b.PlaceGlb(root, "market_stall", V(-24f, 0, 28f), -.15f, 1.0f, ColMode.Box);
        b.PlaceGlb(root, "castle_clutter_kit", V(-62f, 0, 24f), .9f, 1.05f, ColMode.Box, sink: .02f);
        b.PlaceGlb(root, "castle_corpse_pile", V(-58f, 0, 42f), 1.2f, 1.05f, ColMode.Box, sink: .02f);
        b.PlaceBrazier(root, V(-50f, 0, 44f), 1.0f, withLight: true, lightRange: 18f, energy: 4.2f);

        // EAST WARD: Ruined Castle Stables + Massacre Graveyard & Pyre Square
        b.BuildStables(root, V(72f, 0, 58f), -Pi * .5f, ruined: true);
        for (int k = 0; k < 6; k++)
            b.PlaceGlb(root, "gravestones", V(56f + (k % 3) * 4.5f, 0, 20f + (k / 3) * 4.2f), (k - 2) * .15f, 1.05f, ColMode.Box);
        b.PlaceGlb(root, "castle_clutter_kit", V(28f, 0, 26f), -1.3f, 1.05f, ColMode.Box, sink: .02f);
        b.PlaceGlb(root, "castle_corpse_pile", V(58f, 0, 42f), -1.1f, 1.05f, ColMode.Box, sink: .02f);
        b.PlaceBrazier(root, V(50f, 0, 44f), 1.0f, withLight: true, lightRange: 18f, energy: 4.2f);

        // Eerie gnarled dead trees, vines & side courtyard ruins flanking the Palace outer flanks
        foreach (int s in new[] { -1, 1 })
        {
            b.PlaceGlb(root, "moss_dead_tree", V(s * 68f, 0, -18f), s * 1.1f, 1.15f, ColMode.Trunk);
            b.PlaceGlb(root, "dead_tree", V(s * 62f, 0, -56f), s * 2.1f, 1.1f, ColMode.Trunk);
            b.PlaceGlb(root, "castle_ruins", V(s * 68f, 0, -38f), s * Pi * .5f, 1.15f, ColMode.Trimesh);
            b.PlaceGlb(root, "vine_overgrowth", V(s * 36f, 0, -12f), s * .4f, 1.35f, ColMode.None);
        }
    }

    // -------------------------------------------------------------------------
    // 4. COLOSSAL 5-STORY ENTERABLE & FURNISHED GOTHIC ROYAL PALACE
    //    64m wide (x = -32..+32) x 58m deep (z = -71..-13), plinth y = +1.2m
    //    Stories:
    //      S1 (y= 0.0m): Wide Vaulted Throne Room + Shattered Throne + Corpse Piles
    //      S2 (y= 7.5m): Overlooking Throne Galleries & War Council
    //      S3 (y=14.5m): Royal Archive & Grand Library
    //      S4 (y=21.5m): Royal Quarters & Bloodied Banquet Hall
    //      S5 (y=28.5m): Shattered Crown Belfry & Open-Air Rooftop Arena
    // -------------------------------------------------------------------------
    private void BuildFiveStoryRoyalPalace(Node3D root)
    {
        var palace = Pivot(root, V(0, 1.2f, 0));
        palace.Name = "RoyalPalace5Story";

        const float W = 64f, halfW = 32f;
        const float zSouth = -13f, zNorth = -71f, zMid = -42f, D = 58f;
        const float y1 = 0f, y2 = 7.5f, y3 = 14.5f, y4 = 21.5f, y5 = 28.5f;
        const float wallT = 1.6f;

        // Grand Stepped Stone Approach into the Palace Entrance (z = +5 -> -13, climbing 0 -> +1.2m)
        b.BuildStairRamp(root, b.CobblePbr, V(0, 0, 5f), V(0, 1.2f, -12.5f), 14.5f, railings: true);
        foreach (int s in new[] { -1, 1 })
        {
            b.PlaceBrazier(root, V(s * 8.6f, 0, 4f), 1.2f, withLight: true, lightRange: 20f, energy: 5.2f);
            b.PlaceGlb(root, "castle_corpse_knight", V(s * 5.2f, .45f, -3f), s * 1.3f, 1.05f, ColMode.None, sink: .02f);
            b.PlaceBloodDecal(root, V(s * 3.5f, .65f, -6f), s * .8f, 1.25f);
        }

        // Four Towering Exterior Corner Gothic Spires framing the 5-Story Royal Palace
        foreach (int sx in new[] { -1, 1 })
            foreach (float tz in new[] { zSouth - 1f, zNorth + 1f })
                b.PlaceGlb(palace, "fortress_tower", V(sx * (halfW + 3.8f), -1.2f, tz), sx > 0 ? Pi : 0, 1.55f, ColMode.Box, sink: .2f);

        // STORY 1 FLOOR SLAB (Full 64m x 58m walkable stone flagstones)
        ZieghartBuilder.Walkable(palace, b.CobblePbr, V(0, -.6f, zMid), V(W + 4f, 1.2f, D + 4f));

        // EXTERIOR PALACE SHELL WALLS (rising full 28.5m height from y=0 to y=28.5m!)
        // South Facade (z = -13) with monumental 12m-wide x 10.5m-tall open Gothic Palace Portal!
        ZieghartBuilder.Wall(palace, b.RockPbr, V(-19f, 14.25f, zSouth), V(26f, 28.5f, wallT));
        ZieghartBuilder.Wall(palace, b.RockPbr, V( 19f, 14.25f, zSouth), V(26f, 28.5f, wallT));
        ZieghartBuilder.Wall(palace, b.RockPbr, V(0, 10.5f + 9.0f, zSouth), V(12f, 18.0f, wallT)); // above entrance portal
        b.PlaceGlb(palace, "castle_gothic_arch_bay", V(0, 0, zSouth + .5f), 0, 1.15f, ColMode.Trimesh, sink: .04f);

        // North Rear Wall (z = -71), West Wall (x = -32), East Wall (x = +32)
        ZieghartBuilder.Wall(palace, b.RockPbr, V(0, 14.25f, zNorth), V(W, 28.5f, wallT));
        ZieghartBuilder.Wall(palace, b.RockPbr, V(-halfW, 14.25f, zMid), V(wallT, 28.5f, D));
        ZieghartBuilder.Wall(palace, b.RockPbr, V( halfW, 14.25f, zMid), V(wallT, 28.5f, D));

        // Exterior Gothic Buttress Pilasters & Tattered Banners along West, East & South Palace Facades
        for (float bz = zSouth - 8f; bz >= zNorth + 8f; bz -= 12f)
        {
            foreach (int s in new[] { -1, 1 })
            {
                ZieghartBuilder.Wall(palace, b.Stone, V(s * (halfW + 1.2f), 14.25f, bz), V(2.2f, 28.5f, 1.8f));
                Box(palace, b.BannerRed, V(s * (halfW + 2.4f), 17f, bz), V(.12f, 9.5f, 2.2f));
            }
        }
        foreach (int s in new[] { -1, 1 })
            Box(palace, b.BannerRed, V(s * 12.5f, 17f, zSouth + 1.0f), V(2.6f, 10.5f, .12f));

        // =====================================================================
        // STORY 1 (y = 0): WIDE VAULTED THRONE ROOM WITH PILES OF CORPSES
        // =====================================================================
        // Torn Crimson Royal Carpet down the vast central nave (32m wide between arch colonnades!)
        Box(palace, b.CrimsonCarpet, V(0, .03f, -35f), V(7.5f, .05f, 40f));

        // Twin Cathedral Gothic Arch Colonnades running north-south at x = ±14.5m!
        for (float az = -20f; az >= -56f; az -= 12f)
        {
            b.PlaceGlb(palace, "castle_gothic_arch_bay", V(-14.5f, y1, az), Pi * .5f, 1.05f, ColMode.Trimesh, sink: .03f);
            b.PlaceGlb(palace, "castle_gothic_arch_bay", V( 14.5f, y1, az), -Pi * .5f, 1.05f, ColMode.Trimesh, sink: .03f);
        }
        // Monumental Throne Framing Arch at z = -56
        b.PlaceGlb(palace, "castle_gothic_arch_bay", V(0, y1, -56f), 0, 1.25f, ColMode.Trimesh, sink: .03f);

        // SHATTERED GOTHIC ROYAL THRONE & 3-TIER STEPPED DAIS at the North End (z = -62)
        b.PlaceGlb(palace, "castle_shattered_throne", V(0, y1, -62.5f), 0, 1.28f, ColMode.Trimesh, walkable: true, sink: .03f);

        // HANGING IRON RING CHANDELIERS suspended from the 14.5m cathedral vault + warm atmospheric lights!
        for (int i = 0; i < 4; i++)
        {
            float cz = -22f - i * 11.5f;
            b.PlaceGlb(palace, "castle_chandelier", V(0, 9.4f, cz), i * .5f, 1.25f, ColMode.None);
            if (i % 2 == 0)
                Add(palace, new OmniLight3D { Position = V(0, 9.2f, cz), LightColor = new("ff8a3d"), LightEnergy = 6.2f, OmniRange = 28f });
        }

        // BURNING THRONE ROOM FIRE BRAZIERS along both nave aisles & flanking the Shattered Throne!
        foreach (int s in new[] { -1, 1 })
        {
            b.PlaceBrazier(palace, V(s * 10.2f, y1, -22f), 1.15f, withLight: true, lightRange: 22f, energy: 5.0f);
            b.PlaceBrazier(palace, V(s * 10.2f, y1, -42f), 1.15f, withLight: false);
            b.PlaceBrazier(palace, V(s * 8.8f, y1, -57f), 1.25f, withLight: true, lightRange: 24f, energy: 5.6f);
        }

        // PILES OF FALLEN KNIGHT CORPSES, SKELETONS & DRIED BLOOD ACROSS THE WIDE THRONE ROOM FLOOR!
        (Vector3 p, float yaw, float sc)[] thronePiles = [
            (V(-6.8f, y1, -26f),  .4f, 1.18f),
            (V( 7.2f, y1, -29f), -.9f, 1.15f),
            (V(-8.2f, y1, -40f), 1.6f, 1.22f),
            (V( 7.8f, y1, -44f), -1.8f, 1.20f),
            (V(-6.2f, y1, -53f),  .9f, 1.25f),
            (V( 6.4f, y1, -54f), -1.2f, 1.25f),
            (V(-19f,  y1, -34f), 2.1f, 1.05f),
            (V( 19f,  y1, -48f), -.5f, 1.05f),
        ];
        foreach (var (pp, yaw, sc) in thronePiles)
        {
            b.PlaceGlb(palace, "castle_corpse_pile", pp, yaw, sc, ColMode.Box, sink: .02f);
            b.PlaceBloodDecal(palace, pp, yaw + .7f, 1.45f);
        }
        for (int i = 0; i < 12; i++)
        {
            float sx = (i % 2 == 0 ? -1 : 1) * (3.2f + (i % 4) * 3.8f);
            float sz = -18f - i * 3.4f;
            b.PlaceGlb(palace, i % 3 == 0 ? "castle_skeleton" : "castle_corpse_knight", V(sx, y1, sz), i * 1.15f, 1.08f, ColMode.None, sink: .02f);
            if (i % 2 == 0) b.PlaceBloodDecal(palace, V(sx, y1, sz), i * .7f, 1.15f);
        }
        // Fallen king's royal guard slumped right on the shattered throne dais steps!
        b.PlaceGlb(palace, "castle_corpse_knight", V(-2.2f, .78f, -58.5f), .6f, 1.12f, ColMode.None, sink: .02f);
        b.PlaceGlb(palace, "castle_skeleton", V(2.4f, .78f, -59.0f), -1.1f, 1.10f, ColMode.None, sink: .02f);
        b.PlaceBloodDecal(palace, V(0, .05f, -55f), .2f, 1.6f);

        // TWIN WIDE GRAND STAIRCASES: Story 1 (y=0) -> Story 2 (y=7.5m) along West & East outer aisles
        foreach (int s in new[] { -1, 1 })
            b.BuildStairRamp(palace, b.RockPbr, V(s * 26.5f, y1, -18f), V(s * 26.5f, y2, -38f), 5.2f, railings: true);

        // =====================================================================
        // STORY 2 (y = 7.5m): OVERLOOKING THRONE GALLERIES & WAR COUNCIL CHAMBER
        // =====================================================================
        // U-shaped balconies overlooking the 14.5m-tall Throne Room Nave below!
        // West & East Side Gallery Wings (leave x = ±26.5, z = -18..-38 open above Flight 1->2!)
        foreach (int s in new[] { -1, 1 })
        {
            ZieghartBuilder.Walkable(palace, b.CobblePbr, V(s * 18.5f, y2 - .25f, -42f), V(9.5f, .5f, 56f));      // inner balcony overlook
            ZieghartBuilder.Walkable(palace, b.CobblePbr, V(s * 27.0f, y2 - .25f, -54.5f), V(8.5f, .5f, 32f));    // stair landing & north wing
            // Carved stone balcony balustrade overlooking the Throne Room nave
            ZieghartBuilder.Wall(palace, b.RockPbr, V(s * 14.0f, y2 + .65f, -36f), V(.6f, 1.3f, 40f));
        }
        // South Overlooking Bridge connecting West & East Galleries above the Palace Entrance!
        ZieghartBuilder.Walkable(palace, b.CobblePbr, V(0, y2 - .25f, -18.5f), V(38f, .5f, 9.5f));
        ZieghartBuilder.Wall(palace, b.RockPbr, V(0, y2 + .65f, -23.0f), V(28f, 1.3f, .6f));
        // North War Council Balcony Chamber overlooking behind the Throne (z = -56..-70)
        ZieghartBuilder.Walkable(palace, b.CobblePbr, V(0, y2 - .25f, -63.5f), V(46f, .5f, 14f));
        ZieghartBuilder.Wall(palace, b.RockPbr, V(0, y2 + .65f, -56.8f), V(28f, 1.3f, .6f));

        // War Council Furnishings (massive war-map oak table, benches, braziers, fallen commanders & skeletons)
        ZieghartBuilder.Wall(palace, b.DarkWood, V(0, y2 + .55f, -63.5f), V(10.5f, 1.05f, 3.4f));
        foreach (int s in new[] { -1, 1 })
        {
            ZieghartBuilder.Wall(palace, b.DarkWood, V(s * 6.5f, y2 + .45f, -63.5f), V(1.1f, .9f, 2.2f));
            b.PlaceBrazier(palace, V(s * 11f, y2, -62f), 1.0f, withLight: s > 0, lightRange: 22f, energy: 4.5f);
            b.PlaceGlb(palace, "castle_corpse_knight", V(s * 4.5f, y2, -60.5f), s * 1.4f, 1.05f, ColMode.None, sink: .02f);
            b.PlaceGlb(palace, "castle_skeleton", V(s * 17.5f, y2, -32f), s * .9f, 1.05f, ColMode.None, sink: .02f);
            b.PlaceBloodDecal(palace, V(s * 3.8f, y2, -61f), s * .5f, 1.2f);
        }

        // TWIN STAIRCASES: Story 2 (y=7.5m) -> Story 3 (y=14.5m) along West & East outer corridors
        foreach (int s in new[] { -1, 1 })
            b.BuildStairRamp(palace, b.RockPbr, V(s * 26.5f, y2, -40f), V(s * 26.5f, y3, -58f), 5.2f, railings: true);

        // =====================================================================
        // STORY 3 (y = 14.5m): ROYAL ARCHIVE & GRAND LIBRARY (Grand Archives!)
        // =====================================================================
        // Full floor slab leaving open stairwells at x = ±26.5, z = -39..-58 (for Flight 2->3)
        ZieghartBuilder.Walkable(palace, b.CobblePbr, V(0, y3 - .25f, zMid), V(45.5f, .5f, D - 1f));            // huge 45.5m wide main library floor!
        foreach (int s in new[] { -1, 1 })
        {
            ZieghartBuilder.Walkable(palace, b.CobblePbr, V(s * 27.0f, y3 - .25f, -26f), V(9.0f, .5f, 25f));    // south corridor + Flight 3->4 launch
            ZieghartBuilder.Walkable(palace, b.CobblePbr, V(s * 27.0f, y3 - .25f, -64.5f), V(9.0f, .5f, 12f));  // north landing from Flight 2->3
            ZieghartBuilder.Wall(palace, b.RockPbr, V(s * 23.2f, y3 + .65f, -48.5f), V(.5f, 1.3f, 19f));        // stairwell guard rail
        }

        // 16 Towering Sculpted Bookshelves arranged in symmetrical Grand Archive rows + reading tables + chandeliers!
        for (int row = 0; row < 4; row++)
        {
            float rz = -22f - row * 12.5f;
            foreach (int s in new[] { -1, 1 })
            {
                b.PlaceGlb(palace, "castle_bookshelf", V(s * 16.5f, y3, rz), s > 0 ? -Pi * .5f : Pi * .5f, 1.15f, ColMode.Box, sink: .02f);
                b.PlaceGlb(palace, "castle_bookshelf", V(s * 8.5f, y3, rz), row % 2 == 0 ? 0 : Pi, 1.15f, ColMode.Box, sink: .02f);
            }
        }
        // Central archive oak reading tables, warm chandeliers, fallen scholars & blood
        for (int i = 0; i < 3; i++)
        {
            float tz = -26f - i * 15f;
            ZieghartBuilder.Wall(palace, b.DarkWood, V(0, y3 + .5f, tz), V(4.8f, .96f, 2.2f));
            b.PlaceGlb(palace, "castle_chandelier", V(0, y3 + 4.8f, tz), i * .7f, 1.0f, ColMode.None);
            if (i != 1)
                Add(palace, new OmniLight3D { Position = V(0, y3 + 4.6f, tz), LightColor = new("ff9044"), LightEnergy = 4.6f, OmniRange = 26f });
        }
        b.PlaceGlb(palace, "castle_corpse_pile", V(-4.5f, y3, -34f), .6f, 1.0f, ColMode.Box, sink: .02f);
        b.PlaceGlb(palace, "castle_corpse_villager", V(5.2f, y3, -46f), 1.9f, 1.05f, ColMode.None, sink: .02f);
        b.PlaceGlb(palace, "castle_skeleton", V(-12.5f, y3, -52f), -.7f, 1.05f, ColMode.None, sink: .02f);
        b.PlaceBloodDecal(palace, V(-3.8f, y3, -35f), .4f, 1.3f);
        b.PlaceBloodDecal(palace, V(4.5f, y3, -45f), 1.8f, 1.1f);

        // TWIN STAIRCASES: Story 3 (y=14.5m) -> Story 4 (y=21.5m) climbing south along West & East corridors
        foreach (int s in new[] { -1, 1 })
            b.BuildStairRamp(palace, b.RockPbr, V(s * 26.5f, y3, -36f), V(s * 26.5f, y4, -18f), 5.2f, railings: true);

        // =====================================================================
        // STORY 4 (y = 21.5m): ROYAL QUARTERS & BLOODIED BANQUET HALL
        // =====================================================================
        // Full floor slab leaving open stairwells at x = ±26.5, z = -18..-37 (for Flight 3->4)
        ZieghartBuilder.Walkable(palace, b.CobblePbr, V(0, y4 - .25f, zMid), V(45.5f, .5f, D - 1f));
        foreach (int s in new[] { -1, 1 })
        {
            ZieghartBuilder.Walkable(palace, b.CobblePbr, V(s * 27.0f, y4 - .25f, -54.5f), V(9.0f, .5f, 32f));  // north wing + Flight 4->5 launch
            ZieghartBuilder.Walkable(palace, b.CobblePbr, V(s * 27.0f, y4 - .25f, -15.5f), V(9.0f, .5f, 4.5f)); // south landing from Flight 3->4
            ZieghartBuilder.Wall(palace, b.RockPbr, V(s * 23.2f, y4 + .65f, -27.5f), V(.5f, 1.3f, 19f));        // stairwell guard rail
        }

        // Center Royal Banquet Hall: 26m-long Oak Banquet Table, Crimson Runner, Chandeliers, Slaughtered Feast!
        ZieghartBuilder.Wall(palace, b.DarkWood, V(0, y4 + .52f, -42f), V(4.2f, 1.0f, 26f));
        Box(palace, b.CrimsonCarpet, V(0, y4 + 1.04f, -42f), V(2.4f, .04f, 25f));
        for (int i = 0; i < 3; i++)
        {
            float cz = -30f - i * 12f;
            b.PlaceGlb(palace, "castle_chandelier", V(0, y4 + 4.8f, cz), i * .9f, 1.05f, ColMode.None);
            if (i != 1)
                Add(palace, new OmniLight3D { Position = V(0, y4 + 4.6f, cz), LightColor = new("ff7d38"), LightEnergy = 4.6f, OmniRange = 26f });
        }
        // Flanking King & Queen's Royal Bedchambers (partitioned suites with wide open doorways + royal beds + hearths!)
        foreach (int s in new[] { -1, 1 })
        {
            // Partition walls with a wide 6m doorway in the center
            ZieghartBuilder.Wall(palace, b.RockPbr, V(s * 11.5f, y4 + 3.4f, -24f), V(.9f, 6.8f, 16f));
            ZieghartBuilder.Wall(palace, b.RockPbr, V(s * 11.5f, y4 + 3.4f, -56f), V(.9f, 6.8f, 22f));
            // Royal Canopied Bed & Hearth inside each chamber
            ZieghartBuilder.Wall(palace, b.DarkWood, V(s * 17.5f, y4 + .55f, -54f), V(4.2f, 1.0f, 5.2f));
            Box(palace, b.CrimsonCarpet, V(s * 17.5f, y4 + 1.12f, -54f), V(3.8f, .24f, 4.6f));
            b.PlaceGlb(palace, "castle_bookshelf", V(s * 17.5f, y4, -66f), 0, 1.1f, ColMode.Box, sink: .02f);
            b.PlaceBrazier(palace, V(s * 15.5f, y4, -44f), 1.0f, withLight: false);
            b.PlaceGlb(palace, "castle_corpse_knight", V(s * 4.5f, y4, -36f), s * 1.1f, 1.05f, ColMode.None, sink: .02f);
            b.PlaceGlb(palace, "castle_corpse_villager", V(s * 15.0f, y4, -50f), s * -1.4f, 1.05f, ColMode.None, sink: .02f);
            b.PlaceBloodDecal(palace, V(s * 4.2f, y4, -38f), s * .8f, 1.35f);
        }
        b.PlaceGlb(palace, "castle_corpse_pile", V(0, y4, -24f), .4f, 1.1f, ColMode.Box, sink: .02f);

        // TWIN STAIRCASES: Story 4 (y=21.5m) -> Story 5 Rooftop Arena (y=28.5m)
        foreach (int s in new[] { -1, 1 })
            b.BuildStairRamp(palace, b.RockPbr, V(s * 26.5f, y4, -40f), V(s * 26.5f, y5, -58f), 5.2f, railings: true);

        // =====================================================================
        // STORY 5 (y = 28.5m): SHATTERED CROWN BELFRY & OPEN-AIR ROOFTOP ARENA
        // =====================================================================
        // Vast panoramic stone rooftop terrace (leaving stairwell cutouts at x = ±26.5, z = -39..-58)
        ZieghartBuilder.Walkable(palace, b.CobblePbr, V(0, y5 - .25f, zMid), V(45.5f, .5f, D + 1f));
        foreach (int s in new[] { -1, 1 })
        {
            ZieghartBuilder.Walkable(palace, b.CobblePbr, V(s * 27.0f, y5 - .25f, -26f), V(10f, .5f, 25f));
            ZieghartBuilder.Walkable(palace, b.CobblePbr, V(s * 27.0f, y5 - .25f, -64.5f), V(10f, .5f, 12.5f));
            ZieghartBuilder.Wall(palace, b.RockPbr, V(s * 23.2f, y5 + .65f, -48.5f), V(.5f, 1.3f, 19f));
        }

        // Chest-high Gothic Rooftop Battlements & Merlons around all 4 edges (safe panoramic arena!)
        ZieghartBuilder.Wall(palace, b.RockPbr, V(0, y5 + .75f, zSouth), V(W, 1.5f, 1.2f));
        ZieghartBuilder.Wall(palace, b.RockPbr, V(0, y5 + .75f, zNorth), V(W, 1.5f, 1.2f));
        ZieghartBuilder.Wall(palace, b.RockPbr, V(-halfW, y5 + .75f, zMid), V(1.2f, 1.5f, D));
        ZieghartBuilder.Wall(palace, b.RockPbr, V( halfW, y5 + .75f, zMid), V(1.2f, 1.5f, D));
        for (float mx = -28f; mx <= 28f; mx += 7f)
        {
            ZieghartBuilder.Wall(palace, b.Stone, V(mx, y5 + 1.95f, zSouth), V(2.4f, 1.1f, 1.3f));
            ZieghartBuilder.Wall(palace, b.Stone, V(mx, y5 + 1.95f, zNorth), V(2.4f, 1.1f, 1.3f));
        }
        for (float mz = zNorth + 5f; mz <= zSouth - 5f; mz += 7.5f)
        {
            ZieghartBuilder.Wall(palace, b.Stone, V(-halfW, y5 + 1.95f, mz), V(1.3f, 1.1f, 2.4f));
            ZieghartBuilder.Wall(palace, b.Stone, V( halfW, y5 + 1.95f, mz), V(1.3f, 1.1f, 2.4f));
        }

        // Shattered Gothic Crown Belfry Pavilion crowning the Palace North End (y = 28.5m -> 42m!)
        b.PlaceGlb(palace, "castle_gothic_arch_bay", V(0, y5, -56f), 0, 1.25f, ColMode.Trimesh, sink: .03f);
        b.PlaceGlb(palace, "castle_gothic_arch_bay", V(-8f, y5, -62f), Pi * .5f, 1.1f, ColMode.Trimesh, sink: .03f);
        b.PlaceGlb(palace, "castle_gothic_arch_bay", V( 8f, y5, -62f), -Pi * .5f, 1.1f, ColMode.Trimesh, sink: .03f);
        // Glowing Rooftop Braziers, Corpse Pile & Last Defenders beneath the storm sky!
        foreach (int s in new[] { -1, 1 })
        {
            b.PlaceBrazier(palace, V(s * 14f, y5, -24f), 1.2f, withLight: true, lightRange: 26f, energy: 5.5f);
            b.PlaceBrazier(palace, V(s * 14f, y5, -54f), 1.2f, withLight: s > 0, lightRange: 26f, energy: 5.5f);
            b.PlaceGlb(palace, "castle_corpse_knight", V(s * 6.5f, y5, -42f), s * 1.2f, 1.08f, ColMode.None, sink: .02f);
            b.PlaceGlb(palace, "castle_skeleton", V(s * 11f, y5, -36f), s * -1.8f, 1.08f, ColMode.None, sink: .02f);
        }
        b.PlaceGlb(palace, "castle_corpse_pile", V(0, y5, -46f), .9f, 1.22f, ColMode.Box, sink: .02f);
        b.PlaceBloodDecal(palace, V(0, y5, -45f), .5f, 1.65f);
    }
}
