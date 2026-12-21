// MagiKill: Citadel of Zieghart — Colossal Country Capital Fortress (~160m x 145m)
// Built on the elevated northern ridge (0, -420) using real remodeled medieval castle GLBs
// (castle_modular, fortress_tower, grand_stairway, bifurcated_stairs, curved_stairs, castle_ruins,
// moss_archway, mossy_wall, spike_barricade, gravestones) + PBR cobblestone courtyards & exact collision.
public sealed class ZieghartFortress(ZieghartBuilder b)
{
    public readonly Vector3 Center = V(0, 0, -420);
    public readonly Vector3 GateApproach = PlainsGenerator.Land(0, -334);

    public void Build(Node3D parent)
    {
        float baseY = PlainsGenerator.Ground(Center.X, Center.Z);
        var root = Pivot(parent, V(Center.X, baseY, Center.Z));
        var ember = Glow("ff4824", 3.8f);

        // 1. Massive Flagstone Citadel Terrace (walkable PBR cobblestone courtyard ready for future expansion!)
        ZieghartBuilder.Walkable(root, b.CobblePbr, Y(-.35f), V(156f, 1.2f, 146f));
        // Grand stone causeway approach leading up from the southern ridge slope
        ZieghartBuilder.Walkable(root, b.CobblePbr, V(0, -.30f, 82f), V(20f, 1.0f, 24f));

        // 2. COLOSSAL CENTRAL CASTLE STRUCTURE (real 65m x 20m x 133m modular medieval castle GLB with walkable Trimesh collision!)
        b.PlaceGlb(root, "castle_modular", V(0, .15f, -6f), 0, 1.05f, ColMode.Trimesh, walkable: true, sink: .05f);

        // 3. SIX TOWERING 22m–28m CRENELLATED FORTRESS BASTION TOWERS framing the outer perimeter & gatehouse
        (Vector3 p, float yaw, float sc)[] towers = [
            // Grand South Gatehouse Twin Bastions
            (V(-18f, .1f, 68f), 0, 1.15f),
            (V(18f, .1f, 68f), Pi, 1.15f),
            // Four Massive Outer Curtain Corner Keep Towers
            (V(-72f, .1f, 66f), .4f, 1.25f),
            (V(72f, .1f, 66f), -.4f, 1.25f),
            (V(-72f, .1f, -66f), Pi - .4f, 1.32f),
            (V(72f, .1f, -66f), Pi + .4f, 1.32f),
        ];
        foreach (var (tp, yaw, sc) in towers)
            b.PlaceGlb(root, "fortress_tower", tp, yaw, sc, ColMode.Box, sink: .2f);

        // 4. GRAND CEREMONIAL ARCHWAYS & BREACHED OUTER SIEGE WALLS
        // Monumental South Gate Archway between the twin Gatehouse towers
        b.PlaceGlb(root, "moss_archway", V(0, .1f, 68f), 0, 1.95f, ColMode.Trimesh, sink: .1f);

        // Outer Curtain Walls (East, West, South & North wings made of real mossy stone walls & breached castle ruins)
        for (float wx = -56f; wx <= 56f; wx += 14f)
        {
            if (Abs(wx) < 26f) continue; // keep gatehouse open
            b.PlaceGlb(root, Abs(wx) > 40 ? "mossy_wall" : "castle_ruins", V(wx, .1f, 67f), 0, 1.55f, ColMode.Box);
        }
        for (float wx = -56f; wx <= 56f; wx += 16f)
            b.PlaceGlb(root, wx == 0 ? "castle_ruins" : "mossy_wall", V(wx, .1f, -67f), Pi, 1.65f, ColMode.Box);
        for (float wz = -52f; wz <= 52f; wz += 15f)
        {
            b.PlaceGlb(root, Abs(wz) < 12 ? "castle_ruins" : "mossy_wall", V(-73f, .1f, wz), Pi * .5f, 1.65f, ColMode.Box);
            b.PlaceGlb(root, Abs(wz) < 12 ? "castle_ruins" : "mossy_wall", V(73f, .1f, wz), -Pi * .5f, 1.65f, ColMode.Box);
        }

        // 5. REAL WALKABLE STONE STAIRCASES (Grand Exterior, Bifurcated Royal, & Curved Rampart Stairs!)
        b.PlaceGlb(root, "grand_stairway", V(0, .15f, 54f), Pi, 1.15f, ColMode.Trimesh, walkable: true);
        b.PlaceGlb(root, "bifurcated_stairs", V(0, .15f, -44f), 0, 1.25f, ColMode.Trimesh, walkable: true);
        b.PlaceGlb(root, "curved_stairs", V(-54f, .15f, 24f), .4f, 1.15f, ColMode.Trimesh, walkable: true);
        b.PlaceGlb(root, "curved_stairs", V(54f, .15f, 24f), -.4f, 1.15f, ColMode.Trimesh, walkable: true);

        // 6. OUTER BAILEY RUINED GARRISON BUILDINGS (spacious wings ready for future Zieghart NPCs/bosses!)
        b.PlaceGlb(root, "ruined_house_burnt", V(-52f, .15f, -12f), Pi * .5f, 1.15f, ColMode.Box);
        b.PlaceGlb(root, "ruined_house_a", V(52f, .15f, -12f), -Pi * .5f, 1.15f, ColMode.Box);
        b.PlaceGlb(root, "castle_ruins", V(-50f, .15f, 44f), .3f, 1.1f, ColMode.Trimesh);
        b.PlaceGlb(root, "castle_ruins", V(50f, .15f, 44f), -.3f, 1.1f, ColMode.Trimesh);

        // 7. ZIEGHART MASSACRE STORYTELLING (Siege barricades, mass grave field, dead trees, banners & burning braziers)
        foreach (int s in new[] { -1, 1 })
        {
            // Twin Gatehouse fire braziers
            ZieghartBuilder.SolidCylinder(root, b.Iron, V(s * 11.5f, 1.3f, 75f), .72f, 2.4f);
            Oval(root, ember, V(s * 11.5f, 2.75f, 75f), V(.48f, .58f, .48f));
            Add(root, new OmniLight3D { Position = V(s * 11.5f, 3.8f, 75f), LightColor = new("ff5e2e"), LightEnergy = 6.5f, OmniRange = 22 });

            // Siege spike barricades & fallen defenders' gravestones inside the outer bailey
            b.PlaceGlb(root, "spike_barricade", V(s * 26f, .15f, 52f), s * .35f, 1.15f, ColMode.Box);
            b.PlaceGlb(root, "spike_barricade", V(s * 34f, .15f, 32f), s * -.45f, 1.15f, ColMode.Box);
            for (int k = 0; k < 4; k++)
                b.PlaceGlb(root, "gravestones", V(s * (44f + (k % 2) * 5f), .15f, 8f + (k / 2) * 5f), s * .2f, 1.1f, ColMode.Box);

            // Dead gnarled trees & vines creeping through the shattered stone courtyard
            b.PlaceGlb(root, "moss_dead_tree", V(s * 58f, .1f, -38f), s * 1.1f, 1.1f, ColMode.Trunk);
            b.PlaceGlb(root, "vine_overgrowth", V(s * 20f, .15f, 62f), s * .5f, 1.4f, ColMode.None);

            // Courtyard avenue braziers leading up toward the Inner Citadel
            for (int r = 0; r < 3; r++)
            {
                float bz = 42f - r * 26f;
                ZieghartBuilder.SolidCylinder(root, b.Iron, V(s * 15f, 1.1f, bz), .48f, 1.9f);
                Oval(root, ember, V(s * 15f, 2.25f, bz), V(.34f, .44f, .34f));
                Add(root, new OmniLight3D { Position = V(s * 15f, 3.2f, bz), LightColor = new("ff5c2c"), LightEnergy = 4.2f, OmniRange = 16 });
            }
        }
        b.AddOvergrowthCluster(V(Center.X - 58, baseY, Center.Z + 52), 18f, 30);
        b.AddOvergrowthCluster(V(Center.X + 58, baseY, Center.Z + 52), 18f, 30);
    }
}
