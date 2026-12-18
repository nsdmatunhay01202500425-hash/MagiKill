// The bundle weights several disconnected pieces of the gown and jewelry to
// the hand bones. Separate the islands below the shoulders before repainting
// these influences in memory. Keep all triangles, UVs, materials and clips.
public static class DemonSkin
{
    public static void Correct(MeshInstance3D part)
    {
        var src = part.Mesh;
        if (src.GetSurfaceCount() != 8 || part.Skin.GetBindCount() != 17) return;
        var dst = new ArrayMesh();
        for (int i = 0; i < src.GetSurfaceCount(); i++)
        {
            using var a = src.SurfaceGetArrays(i);
            var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            int[] faces = a[(int)Mesh.ArrayType.Index].AsInt32Array();
            var indices = new int[v.Length * 4]; var weights = new float[indices.Length];
            int[] parent = Enumerable.Range(0, v.Length).ToArray();
            int Find(int j) { while (parent[j] != j) { parent[j] = parent[parent[j]]; j = parent[j]; } return j; }
            void Link(int x, int y)
            {
                if (i == 3 && Max(v[x].Y, v[y].Y) > 1.795f) return;
                parent[Find(x)] = Find(y);
            }
            var welded = new Dictionary<Vector3, int>();
            for (int j = 0; j < v.Length; j++) if (!welded.TryAdd(v[j], j)) Link(j, welded[v[j]]);
            for (int j = 0; j < faces.Length; j += 3)
            {
                Link(faces[j], faces[j + 1]); Link(faces[j + 1], faces[j + 2]); Link(faces[j], faces[j + 2]);
            }
            var bounds = new Dictionary<int, Aabb>();
            for (int j = 0; j < v.Length; j++)
            {
                int root = Find(j);
                bounds[root] = bounds.TryGetValue(root, out var b) ? b.Expand(v[j]) : new Aabb(v[j], default);
            }
            for (int j = 0; j < v.Length; j++)
            {
                int k = 4 * j; var p = v[j]; var box = bounds[Find(j)]; var center = box.GetCenter();
                void Paint(int first, int second, float t)
                {
                    indices[k] = first; indices[k + 1] = second; weights[k] = 1 - t; weights[k + 1] = t;
                }
                bool left = center.X > .105f && (box.End.Z > .47f || box.Position.X > .139f);
                bool right = center.X < -.114f && box.Position.Y > 1.12f && box.End.Z < .3f;
                if (i is 1 or 3 && (left || right) && p.Y < 1.84f)
                {
                    int arm = left ? 6 : 10;
                    float lower = left ? SmoothStep(.32f, .43f, p.Z) : 1 - SmoothStep(1.48f, 1.6f, p.Y);
                    float palm = left ? SmoothStep(.53f, .62f, p.Z) : 1 - SmoothStep(1.29f, 1.37f, p.Y);
                    if (p.Y > 1.73f) Paint(arm, 2, SmoothStep(1.73f, 1.84f, p.Y));
                    else if (palm > 0) Paint(arm + 1, arm + 2, palm);
                    else Paint(arm, arm + 1, lower);
                }
                else if (i is 2 or 6 or 7) Paint(4, 4, 0);
                else if (i == 5 || i == 4) Paint(2, 2, 0);
                else if (p.Y < 1.27f)
                {
                    int cloth = p.Z < .04f ? 15 : 13;
                    if (p.Y < .84f) Paint(cloth + 1, cloth, SmoothStep(.33f, .84f, p.Y));
                    else Paint(cloth, 0, SmoothStep(.84f, 1.27f, p.Y));
                }
                else if (p.Y < 1.53f) Paint(0, 1, SmoothStep(1.27f, 1.53f, p.Y));
                else if (p.Y < 1.85f) Paint(1, 2, SmoothStep(1.53f, 1.7f, p.Y));
                else Paint(2, 4, SmoothStep(1.85f, 2.01f, p.Y));
            }
            a[(int)Mesh.ArrayType.Bones] = indices; a[(int)Mesh.ArrayType.Weights] = weights;
            dst.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
            dst.SurfaceSetMaterial(i, src.SurfaceGetMaterial(i));
        }
        part.Mesh = dst;
    }
}
