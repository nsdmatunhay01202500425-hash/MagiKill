// MagiKill: Citadel of Zieghart — Massive Capital Fortress (110m x 92m, 28m Spires)
// Victim of the Zieghart mass slaughter. Built with spacious walkable courtyards,
// climbable ramparts, barracks, armory, and a grand pillared Keep hall ready for expansion.
public sealed class ZieghartFortress(GameRoot g, ZieghartBuilder b)
{
    public readonly Vector3 Center = V(0, 0, -166);
    public readonly Vector3 GateApproach = PlainsGenerator.Land(0, -110);

    public void Build(Node3D parent)
    {
        float baseY = PlainsGenerator.Ground(Center.X, Center.Z) + .45f;
        var root = Pivot(parent, V(Center.X, baseY, Center.Z));

        float fw = 110f, fd = 92f; // 110m wide x 92m deep outer curtain
        float wallH = 9.5f, wallT = 3.4f;
        float gateGap = 12f;

        var darkStone = Mat("383736", .08f, .9f);
        var marble = Mat("6e6a62", .1f, .78f);
        var ember = Glow("ff4824", 3.2f);

        // 1. Grand Flagstone Courtyard Floor (walkable across entire fortress footprint)
        ZieghartBuilder.Walkable(root, b.Cobble, Y(-.45f), V(fw - 1f, 1.4f, fd - 1f));
        // Approach causeway leading south to the breached gate
        ZieghartBuilder.Walkable(root, b.Cobble, V(0, -.35f, fd * .5f + 9f), V(15f, 1.1f, 18f));

        // 2. Outer Curtain Walls + Walkable Battlement Ramparts
        // South Curtain (split by 12m Grand Breached Gate)
        float southSeg = (fw - gateGap) * .5f;
        foreach (int s in new[] { -1, 1 })
        {
            float sx = s * (gateGap * .5f + southSeg * .5f);
            ZieghartBuilder.Wall(root, b.Stone, V(sx, wallH * .5f, fd * .5f), V(southSeg, wallH, wallT));
            ZieghartBuilder.Walkable(root, darkStone, V(sx, wallH + .15f, fd * .5f), V(southSeg, .35f, wallT + .5f));
            AddCrenellations(root, V(sx, wallH + .95f, fd * .5f + wallT * .42f), southSeg - 2f, true, darkStone);
        }
        // North Curtain
        ZieghartBuilder.Wall(root, b.Stone, V(0, wallH * .5f, -fd * .5f), V(fw, wallH, wallT));
        ZieghartBuilder.Walkable(root, darkStone, V(0, wallH + .15f, -fd * .5f), V(fw, .35f, wallT + .5f));
        AddCrenellations(root, V(0, wallH + .95f, -fd * .5f - wallT * .42f), fw - 6f, true, darkStone);
        // West & East Curtains
        foreach (int s in new[] { -1, 1 })
        {
            float wx = s * fw * .5f;
            ZieghartBuilder.Wall(root, b.Stone, V(wx, wallH * .5f, 0), V(wallT, wallH, fd));
            ZieghartBuilder.Walkable(root, darkStone, V(wx, wallH + .15f, 0), V(wallT + .5f, .35f, fd));
            AddCrenellations(root, V(wx + s * wallT * .42f, wallH + .95f, 0), fd - 6f, false, darkStone);
        }

        // 3. Grand Breached Gatehouse (Twin 17m Towers, Archway Lintel & Shattered Portcullis)
        foreach (int s in new[] { -1, 1 })
        {
            float gx = s * (gateGap * .5f + 4.4f);
            ZieghartBuilder.Wall(root, darkStone, V(gx, 8.5f, fd * .5f + .5f), V(8.8f, 17f, 9.2f));
            ZieghartBuilder.Walkable(root, b.Stone, V(gx, 17.2f, fd * .5f + .5f), V(9.4f, .45f, 9.8f));
            AddTowerParapet(root, V(gx, 18.0f, fd * .5f + .5f), 9.0f, darkStone);
            // Tattered Zieghart crimson banners hanging down the gatehouse towers
            Box(root, b.BannerRed, V(gx, 10.5f, fd * .5f + 5.2f), V(2.2f, 7.2f, .14f));
            Box(root, b.Moss, V(gx - s * 2.1f, 3.2f, fd * .5f + 5.15f), V(2.6f, 4.1f, .1f));
            // Gatehouse siege braziers
            ZieghartBuilder.SolidCylinder(root, b.Iron, V(s * 7.8f, 1.2f, fd * .5f + 6.5f), .68f, 2.2f);
            Oval(root, ember, V(s * 7.8f, 2.55f, fd * .5f + 6.5f), V(.45f, .55f, .45f));
            Add(root, new OmniLight3D { Position = V(s * 7.8f, 3.4f, fd * .5f + 6.5f), LightColor = new("ff6232"), LightEnergy = 5.5f, OmniRange = 16 });
        }
        // Heavy arched lintel over the 12m gate opening (clearance = 7.4m high)
        ZieghartBuilder.Wall(root, darkStone, V(0, 10.6f, fd * .5f), V(gateGap + 1.5f, 6.4f, 4.4f));
        // Broken iron portcullis spikes hanging from the top of the archway
        for (int i = -4; i <= 4; i++)
            Box(root, b.Iron, V(i * 1.2f, 7.1f + (Abs(i) % 2) * .45f, fd * .5f + .6f), V(.16f, 1.8f, .16f));

        // 4. Four Corner Bastion Towers (10m x 10m, 16.5m tall)
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
            {
                var tp = V(sx * (fw * .5f + 1.2f), 8.25f, sz * (fd * .5f + 1.2f));
                ZieghartBuilder.Wall(root, darkStone, tp, V(10.5f, 16.5f, 10.5f));
                ZieghartBuilder.Walkable(root, b.Stone, V(tp.X, 16.7f, tp.Z), V(11.1f, .45f, 11.1f));
                AddTowerParapet(root, V(tp.X, 17.5f, tp.Z), 10.6f, darkStone);
                Box(root, b.Moss, V(tp.X - sx * 5.3f, 3.4f, tp.Z), V(.12f, 5.2f, 3.8f));
            }

        // 5. Walkable Stone Staircases climbing up to the West & East Ramparts (smooth sloped ramp colliders!)
        foreach (int s in new[] { -1, 1 })
        {
            // Stair ramp from ground (y=0, z=24) up to rampart (y=9.5, z=-4) -> run=28m, rise=9.5m
            float rise = wallH, run = 28f;
            float len = Sqrt(rise * rise + run * run);
            float slope = Atan2(rise, run);
            float rx = s * (fw * .5f - 3.6f);
            ZieghartBuilder.Walkable(root, b.Stone, V(rx, rise * .5f - .25f, 10f), V(3.6f, .7f, len), V(slope, 0, 0));
            ZieghartBuilder.Wall(root, darkStone, V(rx, rise * .25f, 10f), V(3.2f, rise * .5f, run * .65f));
        }

        // 6. Outer Bailey Buildings: West Barracks & East Armory (walkable open interiors!)
        BuildFortressHall(root, V(-34f, 0, 14f), 22f, 11f, 5.2f, true, darkStone);  // West Barracks
        BuildFortressHall(root, V(34f, 0, 14f), 22f, 11f, 5.2f, false, darkStone); // East Armory

        // 7. Monumental Courtyard Avenue & Zieghart Slaughter Memorial Plaza
        for (int i = 0; i < 4; i++)
        {
            float pz = 30f - i * 11.5f;
            foreach (int s in new[] { -1, 1 })
            {
                ZieghartBuilder.SolidCylinder(root, marble, V(s * 11.5f, 3.6f, pz), .72f, 7.2f);
                Box(root, darkStone, V(s * 11.5f, 7.45f, pz), V(2.0f, .55f, 2.0f));
                Box(root, b.BannerRed, V(s * 11.5f, 4.8f, pz + .8f), V(1.1f, 3.6f, .08f));
            }
        }
        // Central Shattered Memorial Dais with embedded blades of fallen Zieghart knights
        ZieghartBuilder.Walkable(root, marble, V(0, .35f, 16f), V(10.5f, .7f, 10.5f));
        ZieghartBuilder.Wall(root, darkStone, V(0, 1.55f, 16f), V(3.2f, 1.8f, 3.2f));
        for (int k = 0; k < 8; k++)
        {
            float a = k * Tau / 8f;
            var sp = V(Cos(a) * 3.8f, .95f, 16f + Sin(a) * 3.8f);
            Box(root, b.Iron, sp, V(.09f, 1.55f, .04f)).Rotation = V(g.Rng.RandfRange(-.25f, .25f), a, g.Rng.RandfRange(-.2f, .2f));
            Box(root, b.Iron, sp + Y(.48f), V(.38f, .07f, .07f)).Rotation = Y(a);
        }

        // 8. MASSIVE INNER CITADEL KEEP (40m x 34m, 22m tall + Twin 28m Spire Towers)
        BuildInnerKeep(root, V(0, 0, -23f), darkStone, marble, ember);

        // Overgrowth & moss scattered along breached siege edges
        b.AddOvergrowthCluster(V(Center.X - 42, baseY, Center.Z + 38), 12f, 20);
        b.AddOvergrowthCluster(V(Center.X + 42, baseY, Center.Z + 38), 12f, 20);
    }

    private void BuildFortressHall(Node3D parent, Vector3 pos, float w, float d, float h, bool faceEast, Material trim)
    {
        var hall = Pivot(parent, pos);
        hall.Rotation = Y(faceEast ? Pi * .5f : -Pi * .5f);
        float t = .65f, doorW = 4.2f;
        ZieghartBuilder.Walkable(hall, b.Cobble, Y(.15f), V(w, .45f, d));
        // Back & side walls
        ZieghartBuilder.Wall(hall, b.Stone, V(0, h * .5f, -d * .5f + t * .5f), V(w, h, t));
        ZieghartBuilder.Wall(hall, b.Stone, V(-w * .5f + t * .5f, h * .5f, 0), V(t, h, d));
        ZieghartBuilder.Wall(hall, b.Stone, V(w * .5f - t * .5f, h * .5f, 0), V(t, h, d));
        // Front wall with wide open hall entrance
        float seg = (w - doorW) * .5f;
        ZieghartBuilder.Wall(hall, b.Stone, V(-(doorW + seg) * .5f, h * .5f, d * .5f - t * .5f), V(seg, h, t));
        ZieghartBuilder.Wall(hall, b.Stone, V((doorW + seg) * .5f, h * .5f, d * .5f - t * .5f), V(seg, h, t));
        ZieghartBuilder.Wall(hall, trim, V(0, h - .75f, d * .5f - t * .5f), V(doorW + .6f, 1.5f, t + .1f));
        // Partial collapsed roof beams (siege damage)
        ZieghartBuilder.Wall(hall, b.SlateRoof, V(-w * .22f, h + .85f, 0), V(w * .55f, .35f, d + .8f), V(.18f, 0, 0));
        for (int r = 1; r <= 3; r++)
            Box(hall, b.BurntWood, V(r * 2.8f, h + .5f, 0), V(.26f, .26f, d)).Rotation = V(.15f, 0, -.08f);
        // Interior pillars / barracks benches
        for (int i = -2; i <= 2; i++)
            ZieghartBuilder.Wall(hall, b.DarkWood, V(i * 3.8f, .65f, -2.6f), V(2.2f, .75f, 1.1f));
    }

    private void BuildInnerKeep(Node3D parent, Vector3 pos, Material darkStone, Material marble, Material ember)
    {
        var keep = Pivot(parent, pos);
        float kw = 40f, kd = 34f, kh = 21f, kt = 2.0f;
        float entryW = 9.5f, entryH = 9.0f;

        // Elevated Keep Plinth + Walkable Grand Throne Hall Floor (y = 1.6m)
        ZieghartBuilder.Walkable(keep, marble, Y(.8f), V(kw + 1.5f, 1.6f, kd + 1.5f));
        // Smooth walkable Grand Entrance Staircase on the south face
        ZieghartBuilder.Walkable(keep, marble, V(0, .75f, kd * .5f + 4.4f), V(12f, .6f, 8.6f), V(.20f, 0, 0));

        // South facade split by towering 9.5m x 9m arched Keep Entrance
        float seg = (kw - entryW) * .5f;
        ZieghartBuilder.Wall(keep, b.Stone, V(-(entryW + seg) * .5f, 1.6f + kh * .5f, kd * .5f - kt * .5f), V(seg, kh, kt));
        ZieghartBuilder.Wall(keep, b.Stone, V((entryW + seg) * .5f, 1.6f + kh * .5f, kd * .5f - kt * .5f), V(seg, kh, kt));
        ZieghartBuilder.Wall(keep, darkStone, V(0, 1.6f + entryH + (kh - entryH) * .5f, kd * .5f - kt * .5f), V(entryW + 1.2f, kh - entryH, kt + .2f));

        // North, West, East massive Keep walls
        ZieghartBuilder.Wall(keep, b.Stone, V(0, 1.6f + kh * .5f, -kd * .5f + kt * .5f), V(kw, kh, kt));
        ZieghartBuilder.Wall(keep, b.Stone, V(-kw * .5f + kt * .5f, 1.6f + kh * .5f, 0), V(kt, kh, kd));
        ZieghartBuilder.Wall(keep, b.Stone, V(kw * .5f - kt * .5f, 1.6f + kh * .5f, 0), V(kt, kh, kd));

        // Twin 28m Spire Towers flanking the Keep front corners
        foreach (int s in new[] { -1, 1 })
        {
            var sp = V(s * (kw * .5f + 2.2f), 14f, kd * .5f - 1.5f);
            ZieghartBuilder.Wall(keep, darkStone, sp, V(7.5f, 28f, 7.5f));
            AddTowerParapet(keep, V(sp.X, 28.6f, sp.Z), 7.6f, darkStone);
            Tube(keep, b.SlateRoof, V(sp.X, 28.4f, sp.Z), V(sp.X, 34.5f, sp.Z), 3.6f, .15f, 8);
        }

        // Vaulted Roof framing (open central rift so storm/moonlight pours into the Throne Hall)
        ZieghartBuilder.Wall(keep, b.SlateRoof, V(-kw * .32f, 1.6f + kh + .6f, 0), V(kw * .36f, .6f, kd + 1f));
        ZieghartBuilder.Wall(keep, b.SlateRoof, V(kw * .32f, 1.6f + kh + .6f, 0), V(kw * .36f, .6f, kd + 1f));
        for (int z = -12; z <= 12; z += 6)
            Box(keep, darkStone, V(0, 1.6f + kh + .3f, z), V(kw, .75f, .9f));

        // Interior Grand Colonnade (8 massive stone pillars flanking the crimson carpet)
        Box(keep, b.BannerRed, V(0, 1.64f, 1.5f), V(5.4f, .06f, 24f));
        for (int r = 0; r < 4; r++)
        {
            float pz = 10f - r * 6.5f;
            foreach (int s in new[] { -1, 1 })
            {
                ZieghartBuilder.SolidCylinder(keep, marble, V(s * 9.5f, 1.6f + 8.5f, pz), .95f, 17f);
                Box(keep, darkStone, V(s * 9.5f, 1.6f + .45f, pz), V(2.4f, .9f, 2.4f));
            }
        }

        // Raised Shattered Throne Dais of Zieghart at North end of Keep Hall
        ZieghartBuilder.Walkable(keep, marble, V(0, 2.15f, -11.5f), V(12f, 1.1f, 7.5f));
        ZieghartBuilder.Walkable(keep, marble, V(0, 1.85f, -7.2f), V(8f, .55f, 2.2f));
        // Shattered Throne Seat & Towering Backrest
        ZieghartBuilder.Wall(keep, darkStone, V(0, 3.6f, -12.6f), V(2.8f, 2.1f, 1.8f));
        ZieghartBuilder.Wall(keep, darkStone, V(0, 5.8f, -13.3f), V(2.6f, 4.2f, .55f));
        // Huge crimson Zieghart banner behind the throne + twin crimson flame braziers
        Box(keep, b.BannerRed, V(0, 11.2f, -kd * .5f + 2.2f), V(7.5f, 12.5f, .16f));
        foreach (int s in new[] { -1, 1 })
        {
            ZieghartBuilder.SolidCylinder(keep, b.Iron, V(s * 5.2f, 3.4f, -10.5f), .52f, 1.6f);
            Oval(keep, ember, V(s * 5.2f, 4.4f, -10.5f), V(.36f, .46f, .36f));
            Add(keep, new OmniLight3D { Position = V(s * 5.2f, 5.2f, -10.5f), LightColor = new("ff5230"), LightEnergy = 5.0f, OmniRange = 18 });
        }
    }

    private static void AddCrenellations(Node3D parent, Vector3 center, float length, bool alongX, Material mat)
    {
        int count = Max(2, (int)(length / 3.2f));
        for (int i = 0; i < count; i++)
        {
            float off = -length * .5f + (i + .5f) * (length / count);
            var pos = alongX ? center + V(off, 0, 0) : center + V(0, 0, off);
            var size = alongX ? V(1.5f, 1.4f, .85f) : V(.85f, 1.4f, 1.5f);
            ZieghartBuilder.Wall(parent, mat, pos, size);
        }
    }

    private static void AddTowerParapet(Node3D parent, Vector3 topCenter, float width, Material mat)
    {
        float half = width * .5f - .45f;
        foreach (int s in new[] { -1, 1 })
        {
            AddCrenellations(parent, topCenter + V(0, 0, s * half), width - 1.2f, true, mat);
            AddCrenellations(parent, topCenter + V(s * half, 0, 0), width - 1.2f, false, mat);
        }
    }
}
