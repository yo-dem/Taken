using Godot;

namespace Taken.Meadow;

/// <summary>
/// Grass over the terraces, at the kitten's scale: tufts of blades a few centimetres to a hand tall,
/// coloured like the ground they grow on, in chunks of 4 m so the far ones are not drawn at all (see
/// scenes/meadow/grass.gdshader for the shaping, the wind, the parting round the cat and the thinning out).
/// None under water. Chunks are made as the camera comes near them and let go of as it leaves them.
/// </summary>
public partial class Grass : Node3D
{
    private const int ChunkTiles = 8;                 // 4 m
    private const float PerSquareMetre = 700f;
    private const float MakeWithin = 15f, DropBeyond = 21f; // metres from the camera to a chunk's middle
    public ShaderMaterial Material { get; private set; } = null!;
    public Node3D? Viewer;

    private Terraces _land = null!;
    private ArrayMesh _blade = null!;
    private readonly FastNoiseLite _patches = new() { Seed = 5, Frequency = 0.18f };
    private readonly System.Collections.Generic.Dictionary<(int, int), MultiMeshInstance3D> _chunks = new();
    private float _check;

    public void Build(Terraces land)
    {
        _land = land;
        Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://scenes/meadow/grass.gdshader") };
        _blade = Blade();
        _blade.SurfaceSetMaterial(0, Material);
        Update(true);
    }

    public override void _Process(double delta)
    {
        _check -= (float)delta;
        if (_check > 0f) return;
        _check = 0.2f;
        Update(false);
    }

    /// <summary>Makes the chunks near the camera that are missing (all of them at once, or one at a time), drops the far ones.</summary>
    private void Update(bool all)
    {
        var at = Viewer?.GlobalPosition ?? Vector3.Zero;
        float Distance(int ci, int cj)
        {
            var (x, z) = Terraces.Centre(ci + ChunkTiles / 2, cj + ChunkTiles / 2);
            return new Vector2(x - at.X, z - at.Z).Length();
        }
        var gone = new System.Collections.Generic.List<(int, int)>();
        foreach (var (key, node) in _chunks)
            if (Distance(key.Item1, key.Item2) > DropBeyond) { node.QueueFree(); gone.Add(key); }
        foreach (var key in gone) _chunks.Remove(key);
        (int, int)? nearest = null;
        float best = MakeWithin;
        for (int ci = 0; ci < Terraces.Count; ci += ChunkTiles)
            for (int cj = 0; cj < Terraces.Count; cj += ChunkTiles)
            {
                if (_chunks.ContainsKey((ci, cj))) continue;
                float d = Distance(ci, cj);
                if (d > MakeWithin) continue;
                if (all) Make(ci, cj);
                else if (d < best) (best, nearest) = (d, (ci, cj));
            }
        if (nearest is { } n) Make(n.Item1, n.Item2);
    }

    private void Make(int ci, int cj)
    {
        var land = _land;
        var blade = _blade;
        var patches = _patches;
        var random = new RandomNumberGenerator { Seed = (ulong)(ci * 1000 + cj + 1) }; // the same grass every time it is made
        int perTile = Mathf.RoundToInt(PerSquareMetre * Terraces.Tile * Terraces.Tile);
            {
                var transforms = new System.Collections.Generic.List<(Transform3D T, Color C, Color Custom)>();
                for (int i = ci; i < ci + ChunkTiles; i++)
                    for (int j = cj; j < cj + ChunkTiles; j++)
                    {
                        if (land.Wet(i, j)) continue;
                        var (x, z) = Terraces.Centre(i, j);
                        float y = land.LevelOf(i, j) * Terraces.Step;
                        // Patches of short grass, of ordinary and of tall.
                        float patch = patches.GetNoise2D(x, z) * 0.5f + 0.5f;
                        int count = Mathf.RoundToInt(perTile * Mathf.Lerp(0.45f, 1.1f, patch));
                        int k = 0;
                        while (k < count)
                        {
                            // A tuft: a few blades from one root, fanning out.
                            float tx = x + random.RandfRange(-0.25f, 0.25f), tz = z + random.RandfRange(-0.25f, 0.25f);
                            int tuft = random.RandiRange(3, 7);
                            float tall = Mathf.Lerp(0.05f, 0.13f, patch * patch) * random.RandfRange(0.7f, 1.25f);
                            for (int b = 0; b < tuft && k < count; b++, k++)
                            {
                                float bx = tx + random.RandfRange(-0.03f, 0.03f), bz = tz + random.RandfRange(-0.03f, 0.03f);
                                // Not hanging over the edge of the tile into the step below.
                                bx = Mathf.Clamp(bx, x - 0.245f, x + 0.245f);
                                bz = Mathf.Clamp(bz, z - 0.245f, z + 0.245f);
                                float yaw = random.RandfRange(0f, Mathf.Tau);
                                var basis = new Basis(Vector3.Up, yaw);
                                var t = new Transform3D(basis, new Vector3(bx, y, bz));
                                var color = land.GrassColor(i, j, random.RandfRange(-1f, 1f)).Lightened(random.RandfRange(-0.05f, 0.1f));
                                float h = tall * random.RandfRange(0.6f, 1.15f);
                                var custom = new Color(random.RandfRange(0f, Mathf.Tau), random.Randf(), h, random.RandfRange(0.005f, 0.008f));
                                transforms.Add((t, color, custom));
                            }
                        }
                    }
                if (transforms.Count == 0) { _chunks[(ci, cj)] = new MultiMeshInstance3D(); return; }
                var multimesh = new MultiMesh
                {
                    TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                    UseColors = true,
                    UseCustomData = true,
                    Mesh = blade,
                    InstanceCount = transforms.Count,
                };
                // All at once (one call per instance and value would cross into the engine a million times):
                // twelve floats of transform by rows, then the colour, then the custom data.
                var buffer = new float[transforms.Count * 20];
                for (int n = 0; n < transforms.Count; n++)
                {
                    var (t, c, u) = transforms[n];
                    int o = n * 20;
                    buffer[o] = t.Basis.X.X; buffer[o + 1] = t.Basis.Y.X; buffer[o + 2] = t.Basis.Z.X; buffer[o + 3] = t.Origin.X;
                    buffer[o + 4] = t.Basis.X.Y; buffer[o + 5] = t.Basis.Y.Y; buffer[o + 6] = t.Basis.Z.Y; buffer[o + 7] = t.Origin.Y;
                    buffer[o + 8] = t.Basis.X.Z; buffer[o + 9] = t.Basis.Y.Z; buffer[o + 10] = t.Basis.Z.Z; buffer[o + 11] = t.Origin.Z;
                    buffer[o + 12] = c.R; buffer[o + 13] = c.G; buffer[o + 14] = c.B; buffer[o + 15] = c.A;
                    buffer[o + 16] = u.R; buffer[o + 17] = u.G; buffer[o + 18] = u.B; buffer[o + 19] = u.A;
                }
                multimesh.Buffer = buffer;
                if (Tools.Shot.Args.ContainsKey("grasslog")) GD.Print($"GRASS chunk {ci},{cj}: {transforms.Count}");
                var instance = new MultiMeshInstance3D
                {
                    Multimesh = multimesh,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    ExtraCullMargin = 0.3f,
                };
                AddChild(instance);
                _chunks[(ci, cj)] = instance;
            }
    }

    /// <summary>One blade: a strip of three segments to a point; UV x across (-1..1), y along (0..1).</summary>
    private static ArrayMesh Blade()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        st.SetNormal(Vector3.Up);
        float[] along = [0f, 0.35f, 0.7f, 1f];
        var points = new System.Collections.Generic.List<Vector2>();
        foreach (float a in along)
        {
            if (a < 1f) { points.Add(new Vector2(-1f, a)); points.Add(new Vector2(1f, a)); }
            else points.Add(new Vector2(0f, 1f));
        }
        void V(Vector2 p) { st.SetUV(p); st.AddVertex(new Vector3(p.X * 0.01f, p.Y * 0.1f, 0f)); }
        for (int s = 0; s < 2; s++)
        {
            int a = s * 2;
            V(points[a]); V(points[a + 2]); V(points[a + 1]);
            V(points[a + 1]); V(points[a + 2]); V(points[a + 3]);
        }
        V(points[4]); V(points[6]); V(points[5]);
        var mesh = st.Commit();
        return mesh;
    }
}
