public sealed class ModularWorld(GameRoot game)
{
    public void Populate()
    {
        var oak = Assets.Load("dark_oak_tree");
        var trunk = (MeshInstance3D)Assets.Part(oak, "Trunk");
        var hint = Assets.Part(oak, "SlicePlaneHint").Position.Y;
        foreach (var (x, z) in new (int, int)[]{(-4,5),(6,1),(-9,-8),(10,-10),(-16,12),(17,9),(-20,-24),(5,-23),
            (23,-19),(-28,2),(0,23),(31,8),(-12,-31),(14,28),(-24,-36),(29,-33),(-39,-11),(36,18)})
        {
            var tree = new DestructibleTree
            {
                Piece = "Trunk",
                Source = trunk,
                Hint = hint,
                Offset = Y(-2.36f),
                Branches = (MeshInstance3D)Assets.Part(oak, "Branches"),
                Canopy = (MeshInstance3D)Assets.Part(oak, "Canopy")
            };
            tree.Build(game, PlainsGenerator.Land(x, z) + Y(2.36f), V(.84f, 4.72f, .84f), true, game.Rng.RandfRange(-Pi, Pi));
        }
        oak.Free();
        var wall = Assets.Load("stone_ruin_wall"); var tower = Assets.Load("watchtower");
        Assemble(wall, -6.8f, -3, -.31f); Assemble(wall, 14, -18, .58f); Assemble(wall, -24, -19, 1.15f);
        Assemble(tower, 7, -14, 0); Assemble(tower, -31, -28, .6f);
        wall.Free(); tower.Free();
    }
    private void Assemble(Node3D scene, float x, float z, float yaw)
    {
        var blocks = new List<ModularProp>();
        foreach (var m in scene.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
        {
            var bounds = m.Transform * m.GetAabb(); var center = bounds.GetCenter();
            var block = new ModularProp { Piece = m.Name.ToString(), Source = m, Offset = m.Position - center };
            block.Build(game, PlainsGenerator.Land(x, z) + center.Rotated(Vector3.Up, yaw) - Y(.085f), bounds.Size,
                !block.Piece.StartsWith("Stone"), yaw);
            blocks.Add(block);
        }
        foreach (var b in blocks)
        {
            if (!b.Wooden)
            {
                if (b.Source.Position.Y < .56f) continue;
                var below = blocks.Where(s => !s.Wooden && s.Source.Position.Y < b.Source.Position.Y - .46f &&
                    b.Source.Position.Y - s.Source.Position.Y < .8f).OrderBy(s => s.Position.DistanceSquaredTo(b.Position));
                b.Supports.AddRange(below.Take(1));
            }
            else if (b.Post) b.Supports.AddRange(blocks.Where(s => !s.Wooden && s.Source.Position.Y > .8f).OrderBy(s => s.Position.DistanceSquaredTo(b.Position)).Take(1));
            else if (b.Piece.StartsWith("Railing")) b.Supports.Add(blocks.Single(s => s.Piece == "PlatformDeck"));
            else b.Supports.AddRange(blocks.Where(s => s.Post));
        }
    }
}
