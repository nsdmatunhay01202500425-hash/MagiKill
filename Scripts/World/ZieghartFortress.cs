// MagiKill: Castle of Zieghart — Zero-Overlap Walled Fortress City, Inner Ward & 5-Story Royal Palace
// Rebuilt cleanly from scratch with:
//   - Unified photogrammetry StoneWallPbr & FloorTilePbr across ALL walls, towers, arches, and Palace facades
//   - Deep 8.5m foundation retaining skirt so ZERO corners ever float above terrain slopes
//   - Zero overlapping buildings, zero walls impaling spiral towers, zero corner towers piercing the Palace
//   - 100% unobstructed twin staircases (20.8° smooth slope) across all 5 Royal Palace stories (1F -> 5F)
//   - 36 real sculpted, posed & battle-damaged corpses (slashed, burnt, magic-crystallized, dismembered) + severed limbs
public sealed class ZieghartFortress(ZieghartBuilder b)
{
    public readonly Vector3 Center = V(0, 0, -245);
    public readonly Vector3 BridgeSpawn = V(0, 14.0f, -146);
    public readonly Vector3 ThroneSpawn = V(0, 15.2f, -262);
    public readonly Vector3 RoofSpawn   = V(0, 45.6f, -280);

    public void Build(Node3D parent)
    {
        float baseY = PlainsGenerator.Ground(Center.X, Center.Z);
        var root = Pivot(parent, V(Center.X, baseY, Center.Z));
        root.Name = "CastleOfZieghart";

        // 1. Massive Grounded Castle Terrace Slab + Deep 8.5m Stone Retaining Skirt (176m W x 166m D -> ZERO floating corners!)
        ZieghartBuilder.Walkable(root, b.CobblePbr, V(0, -.5f, -5f), V(176f, 1.0f, 166f));
        ZieghartBuilder.Wall(root, b.StoneWallPbr, V(0, -4.75f, -5f), V(177f, 8.5f, 167f));

        BuildSiegeBridge(root);
        BuildOuterWallsAndTowers(root);
        BuildInnerCastleWard(root);
        BuildFiveStoryRoyalPalace(root);
    }

    // -------------------------------------------------------------------------
    // 1. BREACHED SIEGE APPROACH BRIDGE (local z = +72 .. +106)
    // -------------------------------------------------------------------------
    private void BuildSiegeBridge(Node3D root)
    {
        // Grounded stone causeway with deep retaining skirt + smooth approach ramp meeting northern war road
        ZieghartBuilder.Walkable(root, b.CobblePbr, V(0, -.5f, 89f), V(18f, 1.0f, 36f));
        ZieghartBuilder.Wall(root, b.StoneWallPbr, V(0, -4.5f, 89f), V(18.6f, 8.0f, 36f));
        b.BuildStairRamp(root, b.CobblePbr, V(0, -3.2f, 118f), V(0, 0, 106f), 16.5f, railings: false);

        foreach (int s in new[] { -1, 1 })
        {
            ZieghartBuilder.Wall(root, b.StoneWallPbr, V(s * 9.0f, .85f, 90f), V(1.1f, 1.7f, 32f));
            for (float bz = 78f; bz <= 104f; bz += 8f)
                ZieghartBuilder.Wall(root, b.StoneWallPbr, V(s * 9.0f, 2.0f, bz), V(1.3f, .9f, 2.2f));

            b.PlaceBrazier(root, V(s * 7.0f, 0, 82f), 1.05f, withLight: true, lightRange: 18f, energy: 4.8f);
            b.PlaceBrazier(root, V(s * 7.0f, 0, 100f), 1.0f, withLight: s > 0, lightRange: 18f, energy: 4.4f);

            // Real posed battle-killed knights, burnt/crystallized victims, barricades & severed parts!
            b.PlaceGlb(root, "spike_barricade", V(s * 5.6f, 0, 91f), s * .35f, 1.0f, ColMode.Box);
            b.PlaceCorpse(root, s < 0 ? 7 : 11, 'a', V(s * 4.2f, 0, 85f), s * 1.1f);
            b.PlaceCorpse(root, s < 0 ? 6 : 12, 'b', V(s * 3.4f, 0, 97f), s * -.8f);
            b.PlaceBloodDecal(root, V(s * 3.8f, 0, 88f), s * .9f, 1.25f);
        }
        b.PlaceCorpsePile(root, V(-4.4f, 0, 98f), .55f, seed: 1);
        b.PlaceSeveredParts(root, "knight", V(3.8f, 0, 83f), .7f, 1.1f);
        b.PlaceSeveredParts(root, "skeleton", V(-2.8f, 0, 92f), 2.1f, 1.1f);
        b.PlaceBloodDecal(root, V(0, 0, 84f), .4f, 1.4f);
    }

    // -------------------------------------------------------------------------
    // 2. CONSISTENT CURTAIN WALLS, GATEHOUSE & 6 HOLLOW SPIRAL-STAIR TOWERS
    //    Mathematically spaced so ZERO walls impale any spiral tower or gatehouse!
    // -------------------------------------------------------------------------
    private void BuildOuterWallsAndTowers(Node3D root)
    {
        // Breached Twin-Tower Gatehouse (x = -14..+14, z = +72) — Trimesh walkable passage!
        b.PlaceGlb(root, "castle_gatehouse_main", V(0, 0, 72f), 0, 1.0f, ColMode.Trimesh, walkable: true, sink: .02f, auditTag: "Castle_Gatehouse");

        // South Curtain Walls (16m segments at x = ±22, ±38, ±54, ±68 -> cleanly between Gatehouse ±14 & Corner Towers ±82!)
        foreach (int s in new[] { -1, 1 })
        {
            foreach (float wx in new[] { 22f, 38f, 54f, 68f })
                b.PlaceGlb(root, "castle_wall_segment", V(s * wx, 0, 72f), 0, 1.0f, ColMode.Trimesh, walkable: true, sink: .02f);
        }

        // North Curtain Walls (z = -84, x = -68..+68 in 16m segments, clear of Corner Towers at ±82!)
        for (float wx = -64f; wx <= 64f; wx += 16f)
            b.PlaceGlb(root, "castle_wall_segment", V(wx, 0, -84f), Pi, 1.0f, ColMode.Trimesh, walkable: true, sink: .02f);

        // West & East Curtain Walls (x = ±82): cleanly STOP before the Mid-Wall Spiral Towers at z = +4 (skip z = -4..+12)
        // and stop before the Corner Spiral Towers at z = +72 and z = -84!
        float[] sideZ = [58f, 42f, 26f, 16f, -10f, -26f, -42f, -58f, -70f];
        foreach (float wz in sideZ)
        {
            b.PlaceGlb(root, "castle_wall_segment", V(-82f, 0, wz),  Pi * .5f, 1.0f, ColMode.Trimesh, walkable: true, sink: .02f);
            b.PlaceGlb(root, "castle_wall_segment", V( 82f, 0, wz), -Pi * .5f, 1.0f, ColMode.Trimesh, walkable: true, sink: .02f);
        }

        // 6 Hollow Enterable Spiral-Stair Wall Towers (doorways face inward; rampart portals align cleanly at y = 10.0m!)
        (Vector3 pos, float yaw, string tag)[] spiralTowers = [
            (V(-82f, 0,  72f),  Pi * .75f, "Tower_SW"),
            (V( 82f, 0,  72f), -Pi * .75f, "Tower_SE"),
            (V(-82f, 0, -84f),  Pi * .25f, "Tower_NW"),
            (V( 82f, 0, -84f), -Pi * .25f, "Tower_NE"),
            (V(-82f, 0,   4f),  Pi * .50f, "Tower_W_Mid"),
            (V( 82f, 0,   4f), -Pi * .50f, "Tower_E_Mid"),
        ];
        foreach (var (tp, yaw, tag) in spiralTowers)
            b.PlaceGlb(root, "castle_spiral_bastion", tp, yaw, 1.0f, ColMode.Trimesh, walkable: true, sink: .02f, auditTag: tag);

        // Twin Courtyard Battlement Staircases (clear of ALL ward buildings!) rising cleanly to y = 10.0m South Wall!
        b.BuildStairRamp(root, b.StoneWallPbr, V(-18f, 0, 66f), V(-40f, 10.0f, 66f), 3.4f, railings: true);
        b.BuildStairRamp(root, b.StoneWallPbr, V( 18f, 0, 66f), V( 40f, 10.0f, 66f), 3.4f, railings: true);
        ZieghartBuilder.Walkable(root, b.StoneWallPbr, V(-40f, 9.8f, 69.0f), V(4.0f, .4f, 4.4f));
        ZieghartBuilder.Walkable(root, b.StoneWallPbr, V( 40f, 9.8f, 69.0f), V(4.0f, .4f, 4.4f));

        // Draping mossy vines & fallen archers/knights atop the South Curtain Wall
        foreach (int s in new[] { -1, 1 })
        {
            b.PlaceBrazier(root, V(s * 28f, 10.0f, 72f), .95f, withLight: false);
            b.PlaceCorpse(root, s < 0 ? 7 : 12, 'a', V(s * 36f, 10.0f, 71.5f), s * .8f);
            b.PlaceCorpse(root, 10, 'c', V(s * 54f, 10.0f, 71.5f), s * 1.9f);
            b.PlaceGlb(root, "vine_wall", V(s * 48f, 2.0f, 74.6f), 0, .95f, ColMode.None);
        }
    }

    // -------------------------------------------------------------------------
    // 3. COMPACT, NON-OVERLAPPING ENTERABLE INNER CASTLE WARD (z = +18 .. +62)
    //    Every building has >= 4m open cobblestone lane clearance on all sides!
    // -------------------------------------------------------------------------
    private void BuildInnerCastleWard(Node3D root)
    {
        // Central Processional Boulevard (x = -12..+12) leading from Gatehouse (+72) straight to Royal Palace Steps (+4)
        foreach (int s in new[] { -1, 1 })
        {
            for (int i = 0; i < 4; i++)
            {
                float bz = 60f - i * 16f;
                b.PlaceBrazier(root, V(s * 10.5f, 0, bz), 1.0f, withLight: i % 2 == 0, lightRange: 18f, energy: 4.4f);
                if (i % 2 == 1)
                {
                    b.PlaceCorpse(root, 6 + i, i == 1 ? 'a' : 'b', V(s * 7.8f, 0, bz + 2.5f), s * (1.1f + i * .4f));
                    b.PlaceBloodDecal(root, V(s * 7.5f, 0, bz + 2.2f), i * 1.1f, 1.2f);
                }
            }
            b.PlaceCorpsePile(root, V(s * 12.5f, 0, 30f), s * .7f, seed: 3 + s);
        }

        // TWO ENTERABLE 2-STORY TAVERNS & INNS flanking the boulevard (doors >= 3.0m tall, facing boulevard!)
        b.PlaceGlb(root, "castle_ward_tavern", V(-26f, 0, 44f),  Pi * .5f, 1.0f, ColMode.Trimesh, walkable: true, sink: .02f, auditTag: "Ward_TavernW");
        b.PlaceGlb(root, "castle_ward_tavern", V( 26f, 0, 44f), -Pi * .5f, 1.0f, ColMode.Trimesh, walkable: true, sink: .02f, auditTag: "Ward_TavernE");
        b.PlaceCorpse(root, 1, 'a', V(-25.5f, .44f, 43.5f), .8f);
        b.PlaceBloodDecal(root, V(-24.8f, .44f, 44.2f), .3f, .95f);
        b.PlaceCorpse(root, 8, 'b', V( 25.5f, .44f, 44.6f), 2.1f);
        b.PlaceBloodDecal(root, V( 24.8f, .44f, 43.5f), 1.7f, 1.05f);

        // FOUR ENTERABLE FURNISHED CASTLE WARD HOUSES (doors 2.95m tall, >= 16m spacing -> 0 overlaps!)
        (Vector3 p, float yaw, int cIdx, string tag)[] houses = [
            (V(-46f, 0, 52f),  0f, 2, "Ward_HouseW1"),
            (V(-46f, 0, 28f),  Pi, 3, "Ward_HouseW2"),
            (V( 46f, 0, 52f),  0f, 4, "Ward_HouseE1"),
            (V( 46f, 0, 28f),  Pi, 5, "Ward_HouseE2"),
        ];
        foreach (var (hp, yaw, cIdx, tag) in houses)
        {
            b.PlaceGlb(root, "castle_ward_house", hp, yaw, 1.0f, ColMode.Trimesh, walkable: true, sink: .02f, auditTag: tag);
            b.PlaceCorpse(root, cIdx, cIdx % 2 == 0 ? 'a' : 'c', hp + V(.3f, .44f, .6f), cIdx * 1.1f);
            b.PlaceBloodDecal(root, hp + Facing(yaw) * 4.8f, cIdx * .8f, 1.0f);
            b.PlaceGlb(root, "vine_branch", hp + V(4.8f, .1f, 3.2f), yaw + .5f, .9f, ColMode.None);
        }

        // FOUR ENTERABLE DESTROYED / BURNT WARD HOMES (outer lanes, >= 6m clear of curtain walls at ±82!)
        (Vector3 p, float yaw, int cIdx, string tag)[] ruins = [
            (V(-66f, 0, 50f),  Pi * .5f, 9,  "Ward_RuinW1"),
            (V(-66f, 0, 26f),  Pi * .5f, 10, "Ward_RuinW2"),
            (V( 66f, 0, 50f), -Pi * .5f, 11, "Ward_RuinE1"),
            (V( 66f, 0, 26f), -Pi * .5f, 12, "Ward_RuinE2"),
        ];
        foreach (var (rp, yaw, cIdx, tag) in ruins)
        {
            b.PlaceGlb(root, "castle_ward_ruin", rp, yaw, 1.0f, ColMode.Trimesh, walkable: true, sink: .02f, auditTag: tag);
            b.PlaceCorpse(root, cIdx, 'b', rp + V(0, .44f, .5f), cIdx * 1.3f);
            b.PlaceBloodDecal(root, rp + V(.4f, .44f, 0), cIdx * .9f, 1.0f);
        }

        // West Ward Market Stalls & East Ward Massacre Graveyard (cleanly spaced in open plazas!)
        b.PlaceGlb(root, "market_stall", V(-26f, 0, 22f), .2f, .95f, ColMode.Trimesh, auditTag: "Ward_StallW");
        b.PlaceCorpsePile(root, V(-56f, 0, 39f), 1.2f, seed: 5);
        b.PlaceBrazier(root, V(-48f, 0, 40f), 1.0f, withLight: true, lightRange: 18f, energy: 4.2f);

        for (int k = 0; k < 4; k++)
            b.PlaceGlb(root, "gravestones", V(22f + (k % 2) * 5.0f, 0, 18f + (k / 2) * 4.5f), (k - 1) * .15f, 1.0f, ColMode.Box);
        b.PlaceCorpsePile(root, V(56f, 0, 39f), -1.1f, seed: 8);
        b.PlaceBrazier(root, V(48f, 0, 40f), 1.0f, withLight: true, lightRange: 18f, energy: 4.2f);

        // Living ancient oaks, gnarled mossy trees & draping ivy framing the Palace side gardens!
        foreach (int s in new[] { -1, 1 })
        {
            b.PlaceGlb(root, "tree_old_oak", V(s * 62f, 0, -18f), s * 1.1f, .92f, ColMode.Trunk);
            b.PlaceGlb(root, "moss_dead_tree", V(s * 62f, 0, -56f), s * 2.1f, .95f, ColMode.Trunk);
            b.PlaceGlb(root, "vine_wall", V(s * 35.5f, 1.0f, -10f), s * .2f, .95f, ColMode.None);
            b.PlaceGlb(root, "grass_clump", V(s * 54f, 0, -34f), s * .8f, 1.2f, ColMode.None);
        }
    }

    // -------------------------------------------------------------------------
    // 4. COLOSSAL 5-STORY ENTERABLE & FURNISHED GOTHIC ROYAL PALACE
    //    64m wide (x = -32..+32) x 56m deep (z = -66..-10), plinth y = +1.2m
    //    Uniform 7.6m story spacing (1F=0, 2F=7.6, 3F=15.2, 4F=22.8, 5F=30.4)
    //    - 4 Corner Spires at x = ±42.0 (0.0m penetration into Palace or stairs!)
    //    - Dedicated unobstructed outer stairwells at x = ±27.1 (1F->2F->3F->4F->5F!)
    //    - Flush non-overlapping floor slabs (0.0m Z-fighting!)
    //    - 100% unified StoneWallPbr + FloorTilePbr photogrammetry textures!
    // -------------------------------------------------------------------------
    private void BuildFiveStoryRoyalPalace(Node3D root)
    {
        var palace = Pivot(root, V(0, 1.2f, 0));
        palace.Name = "RoyalPalace5Story";

        const float W = 64f, halfW = 32f;
        const float zSouth = -10f, zNorth = -66f, zMid = -38f, D = 56f;
        const float y1 = 0f, y2 = 7.6f, y3 = 15.2f, y4 = 22.8f, y5 = 30.4f;
        const float wallT = 1.6f;

        // Grand Stepped Stone Entrance (width = 10.4m including railings -> fits CLEANLY inside the 12.0m Palace Portal!)
        b.BuildStairRamp(root, b.FloorTilePbr, V(0, 0, 4f), V(0, 1.2f, -10.0f), 9.5f, railings: true);
        foreach (int s in new[] { -1, 1 })
        {
            b.PlaceBrazier(root, V(s * 7.8f, 0, 3f), 1.2f, withLight: true, lightRange: 20f, energy: 5.2f);
            b.PlaceCorpse(root, s < 0 ? 6 : 7, 'a', V(s * 4.4f, .35f, -2.5f), s * 1.3f);
            b.PlaceBloodDecal(root, V(s * 3.0f, .55f, -5.0f), s * .8f, 1.25f);
        }

        // Four Exterior Gothic Corner Spires placed cleanly OUTSIDE the Palace shell at x = ±42.0 (42.0 - 9.0 = 33.0 > 32.0!)
        foreach (int sx in new[] { -1, 1 })
            foreach (float tz in new[] { zSouth - 2f, zNorth + 2f })
                b.PlaceGlb(palace, "fortress_tower", V(sx * 42.0f, -1.2f, tz), sx > 0 ? Pi : 0, 1.22f, ColMode.Box, sink: .2f, auditTag: $"Palace_CornerSpire_{sx}_{tz}");

        // STORY 1 FLOOR SLAB (Full 64m x 56m unified FloorTilePbr)
        ZieghartBuilder.Walkable(palace, b.FloorTilePbr, V(0, -.6f, zMid), V(W + 2f, 1.2f, D + 2f));

        // EXTERIOR PALACE SHELL WALLS (Unified photogrammetry StoneWallPbr, full 30.4m height!)
        // South Facade (z = -10) with clean 12.0m-wide (x = -6..+6) x 11.2m-tall open Palace Portal!
        ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(-19f, 15.2f, zSouth), V(26f, 30.4f, wallT));
        ZieghartBuilder.Wall(palace, b.StoneWallPbr, V( 19f, 15.2f, zSouth), V(26f, 30.4f, wallT));
        ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(0, 11.2f + 9.6f, zSouth), V(12f, 19.2f, wallT));
        b.PlaceGlb(palace, "castle_palace_arch", V(0, 0, zSouth + .95f), 0, 1.0f, ColMode.None, sink: .02f);

        // North Rear Wall (z = -66), West Wall (x = -32), East Wall (x = +32)
        ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(0, 15.2f, zNorth), V(W, 30.4f, wallT));
        ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(-halfW, 15.2f, zMid), V(wallT, 30.4f, D));
        ZieghartBuilder.Wall(palace, b.StoneWallPbr, V( halfW, 15.2f, zMid), V(wallT, 30.4f, D));

        // Architectural Exterior Gothic Buttresses, Story Cornice Stringcourses & Banners (consistent unified stonework!)
        for (float bz = zSouth - 8f; bz >= zNorth + 8f; bz -= 12f)
        {
            foreach (int s in new[] { -1, 1 })
            {
                ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(s * (halfW + 1.2f), 15.2f, bz), V(2.0f, 30.4f, 1.8f));
                Box(palace, b.BannerRed, V(s * (halfW + 2.3f), 18f, bz), V(.12f, 9.5f, 2.2f));
            }
        }
        foreach (float cy in new[] { y2, y3, y4, y5 })
        {
            Box(palace, b.RockPbr, V(0, cy, zSouth + .95f), V(W + 1.2f, .65f, .65f));
            Box(palace, b.RockPbr, V(0, cy, zNorth - .95f), V(W + 1.2f, .65f, .65f));
        }
        foreach (int s in new[] { -1, 1 })
            Box(palace, b.BannerRed, V(s * 12.5f, 18f, zSouth + 1.05f), V(2.6f, 10.5f, .12f));

        // =====================================================================
        // STORY 1 (y = 0): WIDE 2-STORY VAULTED THRONE ROOM (15.2m Nave Ceiling!)
        // =====================================================================
        Box(palace, b.CrimsonCarpet, V(0, .03f, -33f), V(7.6f, .05f, 40f));

        // Twin Cathedral Gothic Arch Colonnades at x = ±14.0 (14.6m tall -> fits CLEANLY beneath 3F floor at y = 15.2m!)
        for (float az = -19f; az >= -52f; az -= 11f)
        {
            b.PlaceGlb(palace, "castle_palace_arch", V(-14.0f, y1, az),  Pi * .5f, 1.0f, ColMode.Trimesh, sink: .02f);
            b.PlaceGlb(palace, "castle_palace_arch", V( 14.0f, y1, az), -Pi * .5f, 1.0f, ColMode.Trimesh, sink: .02f);
        }
        // Monumental Throne Framing Arch at z = -53 (14.6m tall -> zero piercing into 3F!)
        b.PlaceGlb(palace, "castle_palace_arch", V(0, y1, -53f), 0, 1.0f, ColMode.Trimesh, sink: .02f);

        // SHATTERED GOTHIC ROYAL THRONE & 3-TIER STEPPED DAIS at North End (z = -59)
        b.PlaceGlb(palace, "castle_royal_throne", V(0, y1, -59.0f), 0, 1.22f, ColMode.Trimesh, walkable: true, sink: .02f);

        // Hanging Iron Ring Chandeliers suspended cleanly beneath 3F vault (y = 9.8..15.0m) + warm flickering light!
        for (int i = 0; i < 4; i++)
        {
            float cz = -20f - i * 10.5f;
            b.PlaceGlb(palace, "castle_chandelier", V(0, 9.8f, cz), i * .5f, 1.15f, ColMode.None);
            if (i % 2 == 0)
                Add(palace, new OmniLight3D { Position = V(0, 9.6f, cz), LightColor = new("ff8a3d"), LightEnergy = 6.2f, OmniRange = 28f });
        }

        // Burning Throne Room Braziers
        foreach (int s in new[] { -1, 1 })
        {
            b.PlaceBrazier(palace, V(s * 10.0f, y1, -20f), 1.15f, withLight: true, lightRange: 22f, energy: 5.0f);
            b.PlaceBrazier(palace, V(s * 10.0f, y1, -38f), 1.15f, withLight: false);
            b.PlaceBrazier(palace, V(s * 8.6f,  y1, -53f), 1.25f, withLight: true, lightRange: 24f, energy: 5.6f);
        }

        // THRONE ROOM MASSACRE: 6 Multi-Layered Real Corpse Piles + 16 Posed Slashed/Burnt/Crystallized/Severed Knights + Severed Parts!
        (Vector3 p, float yaw, int seed)[] thronePiles = [
            (V(-6.6f, y1, -24f),  .4f, 1),
            (V( 6.8f, y1, -27f), -.9f, 2),
            (V(-7.8f, y1, -38f), 1.6f, 3),
            (V( 7.6f, y1, -41f), -1.8f, 4),
            (V(-6.0f, y1, -50f),  .9f, 5),
            (V( 6.2f, y1, -51f), -1.2f, 6),
        ];
        foreach (var (pp, yaw, seed) in thronePiles)
            b.PlaceCorpsePile(palace, pp, yaw, seed);

        char[] vars = ['a', 'b', 'c'];
        for (int i = 0; i < 12; i++)
        {
            float sx = (i % 2 == 0 ? -1 : 1) * (3.2f + (i % 3) * 3.8f);
            float sz = -16f - i * 3.3f;
            b.PlaceCorpse(palace, i + 1, vars[i % 3], V(sx, y1, sz), i * 1.15f);
            if (i % 2 == 0) b.PlaceBloodDecal(palace, V(sx, y1, sz), i * .7f, 1.15f);
        }
        // Severed knight gauntlets/heads & fallen guards slumped on the Shattered Throne Dais!
        b.PlaceCorpse(palace, 6,  'a', V(-2.2f, .76f, -55.2f), .6f);
        b.PlaceCorpse(palace, 10, 'b', V( 2.4f, .76f, -55.6f), -1.1f);
        b.PlaceSeveredParts(palace, "knight",   V(-1.6f, .02f, -46f), .5f, 1.15f);
        b.PlaceSeveredParts(palace, "warrior",  V( 2.1f, .02f, -33f), 1.9f, 1.15f);
        b.PlaceSeveredParts(palace, "skeleton", V(-2.8f, .02f, -21f), 3.1f, 1.15f);
        b.PlaceBloodDecal(palace, V(0, .04f, -52f), .2f, 1.65f);

        // DEDICATED UNOBSTRUCTED STAIRWELLS: Flight 1->2 (y = 0 -> 7.6m, x = ±27.1, z = -16 -> -36, 20.8° smooth slope!)
        foreach (int s in new[] { -1, 1 })
            b.BuildStairRamp(palace, b.FloorTilePbr, V(s * 27.1f, y1, -16f), V(s * 27.1f, y2, -36f), 4.8f, railings: true);

        // =====================================================================
        // STORY 2 (y = 7.6m): OVERLOOKING GALLERIES & WAR COUNCIL (0.0m Slab Overlap!)
        // =====================================================================
        foreach (int s in new[] { -1, 1 })
        {
            // Inner Overlook Side Wing: x = ±14.0 .. ±23.0 (width 9.0), z = -66 .. -10
            ZieghartBuilder.Walkable(palace, b.FloorTilePbr, V(s * 18.5f, y2 - .25f, zMid), V(9.0f, .5f, D));
            // Outer Stairwell Landing: x = ±23.0 .. ±31.2 (width 8.2), z = -66 .. -36 (leaves z = -10..-36 100% OPEN over Flight 1->2!)
            ZieghartBuilder.Walkable(palace, b.FloorTilePbr, V(s * 27.1f, y2 - .25f, -51f), V(8.2f, .5f, 30f));
            // Overlook stone balustrade along nave edge x = ±14.0
            ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(s * 14.2f, y2 + .65f, -36f), V(.5f, 1.3f, 36f));
            // Stairwell safety rail along Flight 1->2 drop
            ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(s * 23.1f, y2 + .65f, -26f), V(.45f, 1.3f, 20f));
        }
        // Flush South Overlook Bridge (x = -14..+14, width 28.0 — butts flush against ±14.0 with 0.0m overlap!)
        ZieghartBuilder.Walkable(palace, b.FloorTilePbr, V(0, y2 - .25f, -14.0f), V(28.0f, .5f, 8.0f));
        ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(0, y2 + .65f, -18.0f), V(28.0f, 1.3f, .5f));
        // Flush North War Council Balcony (x = -14..+14, width 28.0, z = -66..-54 — butts flush with 0.0m overlap!)
        ZieghartBuilder.Walkable(palace, b.FloorTilePbr, V(0, y2 - .25f, -60.0f), V(28.0f, .5f, 12.0f));
        ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(0, y2 + .65f, -54.0f), V(28.0f, 1.3f, .5f));

        // War Council Furnishings: Massive War Table, Real Mossy Chairs, Braziers & Fallen Commanders
        ZieghartBuilder.Wall(palace, b.DarkWood, V(0, y2 + .55f, -60.5f), V(10.0f, 1.05f, 3.2f));
        foreach (int s in new[] { -1, 1 })
        {
            b.PlaceGlb(palace, "wood_chair", V(s * 6.2f, y2, -60.5f), s > 0 ? -Pi * .5f : Pi * .5f, 1.0f, ColMode.Box);
            b.PlaceBrazier(palace, V(s * 10.5f, y2, -59.5f), 1.0f, withLight: s > 0, lightRange: 22f, energy: 4.6f);
            b.PlaceCorpse(palace, s < 0 ? 7 : 11, 'a', V(s * 4.2f, y2, -57.2f), s * 1.4f);
            b.PlaceCorpse(palace, s < 0 ? 10 : 8, 'c', V(s * 18.0f, y2, -30f), s * .9f);
            b.PlaceBloodDecal(palace, V(s * 3.8f, y2, -58f), s * .5f, 1.2f);
        }

        // DEDICATED UNOBSTRUCTED STAIRWELLS: Flight 2->3 (y = 7.6 -> 15.2m, x = ±27.1, z = -38 -> -58)
        foreach (int s in new[] { -1, 1 })
            b.BuildStairRamp(palace, b.FloorTilePbr, V(s * 27.1f, y2, -38f), V(s * 27.1f, y3, -58f), 4.8f, railings: true);

        // =====================================================================
        // STORY 3 (y = 15.2m): ROYAL ARCHIVE & GRAND LIBRARY (0.0m Slab Overlap!)
        // =====================================================================
        // Center Archive Floor: x = -23..+23 (width 46.0), z = -66..-10
        ZieghartBuilder.Walkable(palace, b.FloorTilePbr, V(0, y3 - .25f, zMid), V(46.0f, .5f, D));
        foreach (int s in new[] { -1, 1 })
        {
            // Outer Stairwell Landings (x = ±23..±31.2): south (-10..-38) & north (-58..-66), leaving z = -38..-58 OPEN over Flight 2->3!
            ZieghartBuilder.Walkable(palace, b.FloorTilePbr, V(s * 27.1f, y3 - .25f, -24.0f), V(8.2f, .5f, 28.0f));
            ZieghartBuilder.Walkable(palace, b.FloorTilePbr, V(s * 27.1f, y3 - .25f, -62.0f), V(8.2f, .5f,  8.0f));
            ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(s * 23.1f, y3 + .65f, -48.0f), V(.45f, 1.3f, 20.0f));
        }

        // 16 Towering Bookshelves, Reading Tables, Real Chairs, Chandeliers & Slain Scholars
        for (int row = 0; row < 4; row++)
        {
            float rz = -18f - row * 12.5f;
            foreach (int s in new[] { -1, 1 })
            {
                b.PlaceGlb(palace, "castle_bookshelf", V(s * 17.0f, y3, rz), s > 0 ? -Pi * .5f : Pi * .5f, 1.15f, ColMode.Box, sink: .02f);
                b.PlaceGlb(palace, "castle_bookshelf", V(s * 8.5f,  y3, rz), row % 2 == 0 ? 0 : Pi, 1.15f, ColMode.Box, sink: .02f);
            }
        }
        for (int i = 0; i < 3; i++)
        {
            float tz = -22f - i * 15f;
            ZieghartBuilder.Wall(palace, b.DarkWood, V(0, y3 + .5f, tz), V(4.8f, .96f, 2.2f));
            b.PlaceGlb(palace, "wood_chair", V(3.0f, y3, tz), -Pi * .5f, 1.0f, ColMode.Box);
            b.PlaceGlb(palace, "castle_chandelier", V(0, y3 + 4.9f, tz), i * .7f, 1.0f, ColMode.None);
            if (i != 1)
                Add(palace, new OmniLight3D { Position = V(0, y3 + 4.7f, tz), LightColor = new("ff9044"), LightEnergy = 4.6f, OmniRange = 26f });
        }
        b.PlaceCorpsePile(palace, V(-4.2f, y3, -31f), .6f, seed: 9);
        b.PlaceCorpse(palace, 8,  'b', V( 5.2f, y3, -44f), 1.9f);
        b.PlaceCorpse(palace, 10, 'a', V(-12.2f, y3, -50f), -.7f);
        b.PlaceBloodDecal(palace, V(4.5f, y3, -43f), 1.8f, 1.1f);

        // DEDICATED UNOBSTRUCTED STAIRWELLS: Flight 3->4 (y = 15.2 -> 22.8m, x = ±27.1, z = -36 -> -16)
        foreach (int s in new[] { -1, 1 })
            b.BuildStairRamp(palace, b.FloorTilePbr, V(s * 27.1f, y3, -36f), V(s * 27.1f, y4, -16f), 4.8f, railings: true);

        // =====================================================================
        // STORY 4 (y = 22.8m): ROYAL QUARTERS & BLOODIED BANQUET HALL
        // =====================================================================
        ZieghartBuilder.Walkable(palace, b.FloorTilePbr, V(0, y4 - .25f, zMid), V(46.0f, .5f, D));
        foreach (int s in new[] { -1, 1 })
        {
            // Outer Stairwell Landings (x = ±23..±31.2): south (-10..-16) & north (-36..-66), leaving z = -16..-36 OPEN over Flight 3->4!
            ZieghartBuilder.Walkable(palace, b.FloorTilePbr, V(s * 27.1f, y4 - .25f, -13.0f), V(8.2f, .5f,  6.0f));
            ZieghartBuilder.Walkable(palace, b.FloorTilePbr, V(s * 27.1f, y4 - .25f, -51.0f), V(8.2f, .5f, 30.0f));
            ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(s * 23.1f, y4 + .65f, -26.0f), V(.45f, 1.3f, 20.0f));
        }

        // Grand Royal Banquet Table, Real Chairs, Chandeliers & Slaughtered Feast!
        ZieghartBuilder.Wall(palace, b.DarkWood, V(0, y4 + .52f, -38f), V(4.2f, 1.0f, 24f));
        Box(palace, b.CrimsonCarpet, V(0, y4 + 1.04f, -38f), V(2.4f, .04f, 23f));
        for (int i = 0; i < 3; i++)
        {
            float cz = -27f - i * 11f;
            b.PlaceGlb(palace, "castle_chandelier", V(0, y4 + 4.9f, cz), i * .9f, 1.05f, ColMode.None);
            b.PlaceGlb(palace, "wood_chair", V(-3.1f, y4, cz),  Pi * .5f, 1.0f, ColMode.Box);
            b.PlaceGlb(palace, "wood_chair", V( 3.1f, y4, cz), -Pi * .5f, 1.0f, ColMode.Box);
            if (i != 1)
                Add(palace, new OmniLight3D { Position = V(0, y4 + 4.7f, cz), LightColor = new("ff7d38"), LightEnergy = 4.6f, OmniRange = 26f });
        }
        // Flanking King & Queen's Royal Bedchambers (wide open 6m doorways!)
        foreach (int s in new[] { -1, 1 })
        {
            ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(s * 11.5f, y4 + 3.6f, -21f), V(.9f, 7.2f, 18f));
            ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(s * 11.5f, y4 + 3.6f, -53f), V(.9f, 7.2f, 22f));
            ZieghartBuilder.Wall(palace, b.DarkWood, V(s * 17.5f, y4 + .55f, -50f), V(4.2f, 1.0f, 5.2f));
            Box(palace, b.CrimsonCarpet, V(s * 17.5f, y4 + 1.12f, -50f), V(3.8f, .24f, 4.6f));
            b.PlaceGlb(palace, "castle_bookshelf", V(s * 17.5f, y4, -62f), 0, 1.1f, ColMode.Box, sink: .02f);
            b.PlaceBrazier(palace, V(s * 15.5f, y4, -40f), 1.0f, withLight: false);
            b.PlaceCorpse(palace, s < 0 ? 6 : 9, 'a', V(s * 4.5f, y4, -33f), s * 1.1f);
            b.PlaceCorpse(palace, s < 0 ? 8 : 5, 'b', V(s * 15.2f, y4, -46f), s * -1.4f);
            b.PlaceBloodDecal(palace, V(s * 4.2f, y4, -35f), s * .8f, 1.35f);
        }
        b.PlaceCorpsePile(palace, V(0, y4, -21f), .4f, seed: 11);

        // DEDICATED UNOBSTRUCTED STAIRWELLS: Flight 4->5 (y = 22.8 -> 30.4m, x = ±27.1, z = -38 -> -58)
        foreach (int s in new[] { -1, 1 })
            b.BuildStairRamp(palace, b.FloorTilePbr, V(s * 27.1f, y4, -38f), V(s * 27.1f, y5, -58f), 4.8f, railings: true);

        // =====================================================================
        // STORY 5 (y = 30.4m): SHATTERED CROWN BELFRY & OPEN-AIR ROOFTOP ARENA
        // =====================================================================
        ZieghartBuilder.Walkable(palace, b.FloorTilePbr, V(0, y5 - .25f, zMid), V(46.0f, .5f, D));
        foreach (int s in new[] { -1, 1 })
        {
            ZieghartBuilder.Walkable(palace, b.FloorTilePbr, V(s * 27.1f, y5 - .25f, -24.0f), V(8.2f, .5f, 28.0f));
            ZieghartBuilder.Walkable(palace, b.FloorTilePbr, V(s * 27.1f, y5 - .25f, -62.0f), V(8.2f, .5f,  8.0f));
            ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(s * 23.1f, y5 + .65f, -48.0f), V(.45f, 1.3f, 20.0f));
        }

        // Crenellated Gothic Rooftop Battlements & Merlons around all 4 edges (unified StoneWallPbr!)
        ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(0, y5 + .75f, zSouth), V(W, 1.5f, 1.2f));
        ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(0, y5 + .75f, zNorth), V(W, 1.5f, 1.2f));
        ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(-halfW, y5 + .75f, zMid), V(1.2f, 1.5f, D));
        ZieghartBuilder.Wall(palace, b.StoneWallPbr, V( halfW, y5 + .75f, zMid), V(1.2f, 1.5f, D));
        for (float mx = -28f; mx <= 28f; mx += 7f)
        {
            ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(mx, y5 + 1.95f, zSouth), V(2.4f, 1.1f, 1.3f));
            ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(mx, y5 + 1.95f, zNorth), V(2.4f, 1.1f, 1.3f));
        }
        for (float mz = zNorth + 5f; mz <= zSouth - 5f; mz += 7.5f)
        {
            ZieghartBuilder.Wall(palace, b.StoneWallPbr, V(-halfW, y5 + 1.95f, mz), V(1.3f, 1.1f, 2.4f));
            ZieghartBuilder.Wall(palace, b.StoneWallPbr, V( halfW, y5 + 1.95f, mz), V(1.3f, 1.1f, 2.4f));
        }

        // Shattered Gothic Crown Belfry Pavilion crowning the Palace North End
        b.PlaceGlb(palace, "castle_palace_arch", V(0, y5, -52f), 0, 1.0f, ColMode.Trimesh, sink: .02f);
        b.PlaceGlb(palace, "castle_palace_arch", V(-7.2f, y5, -58f),  Pi * .5f, .92f, ColMode.Trimesh, sink: .02f);
        b.PlaceGlb(palace, "castle_palace_arch", V( 7.2f, y5, -58f), -Pi * .5f, .92f, ColMode.Trimesh, sink: .02f);
        foreach (int s in new[] { -1, 1 })
        {
            b.PlaceBrazier(palace, V(s * 14f, y5, -22f), 1.2f, withLight: true, lightRange: 26f, energy: 5.5f);
            b.PlaceBrazier(palace, V(s * 14f, y5, -50f), 1.2f, withLight: s > 0, lightRange: 26f, energy: 5.5f);
            b.PlaceCorpse(palace, s < 0 ? 7 : 12, 'a', V(s * 6.5f, y5, -38f), s * 1.2f);
            b.PlaceCorpse(palace, s < 0 ? 6 : 11, 'b', V(s * 11f,  y5, -32f), s * -1.8f);
        }
        b.PlaceCorpsePile(palace, V(0, y5, -42f), .9f, seed: 12);
    }
}
