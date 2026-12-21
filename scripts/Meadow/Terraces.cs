using System.Collections.Generic;
using Godot;

namespace Taken.Meadow;

/// <summary>
/// Land in terraces, after the stepped world of the user's game Alone, at the kitten's scale: square
/// tiles of <see cref="Tile"/>, each flat at a whole number of <see cref="Step"/>s (14 cm, where Alone's
/// were 50 cm for a person), with upright walls between. Gentle slopes: neighbouring tiles are mostly
/// one step apart, never more than two. A hollow holds a pond. Built once, in code, with its collision.
/// </summary>
public sealed class Terraces
{
    public const float Tile = 0.5f, Step = 0.14f;
    public const int Count = 96;                      // tiles a side: 48 m
    public const float Half = Count * Tile / 2f;
    public const int WaterLevel = -4;                  // in steps: tiles below it are under water
    public static float WaterY => WaterLevel * Step + 0.07f;

    private readonly int[,] _level = new int[Count, Count];
    private readonly float[,] _hue = new float[Count, Count]; // 0..1, which grass colour a tile is

    public Terraces(int seed = 7)
    {
        var broad = new FastNoiseLite { Seed = seed, NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex, Frequency = 0.028f, FractalOctaves = 3 };
        var hue = new FastNoiseLite { Seed = seed + 11, NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex, Frequency = 0.09f, FractalOctaves = 2 };
        for (int i = 0; i < Count; i++)
            for (int j = 0; j < Count; j++)
            {
                var (x, z) = Centre(i, j);
                float h = broad.GetNoise2D(x, z) * 2.6f;
                // A hollow for the pond, ahead of where the cat starts and a little aside.
                float pond = Mathf.Exp(-((x - 2.5f) * (x - 2.5f) + (z + 6.5f) * (z + 6.5f)) / 18f);
                h -= pond * 1.6f;
                // The middle flattened a little, where the cat starts.
                h *= Mathf.Lerp(0.35f, 1f, Mathf.Clamp((x * x + z * z) / 30f, 0f, 1f));
                _level[i, j] = Mathf.RoundToInt(h / Step);
                _hue[i, j] = hue.GetNoise2D(x, z) * 0.5f + 0.5f;
            }
        // No neighbours more than two steps apart: the higher one comes down.
        for (int pass = 0; pass < 8; pass++)
            for (int i = 0; i < Count; i++)
                for (int j = 0; j < Count; j++)
                {
                    int lowest = _level[i, j];
                    if (i > 0) lowest = System.Math.Min(lowest, _level[i - 1, j]);
                    if (j > 0) lowest = System.Math.Min(lowest, _level[i, j - 1]);
                    if (i < Count - 1) lowest = System.Math.Min(lowest, _level[i + 1, j]);
                    if (j < Count - 1) lowest = System.Math.Min(lowest, _level[i, j + 1]);
                    if (_level[i, j] > lowest + 2) _level[i, j] = lowest + 2;
                }
    }

    public static (float X, float Z) Centre(int i, int j) => ((i + 0.5f) * Tile - Half, (j + 0.5f) * Tile - Half);

    public static (int I, int J) TileAt(float x, float z) =>
        (Mathf.Clamp(Mathf.FloorToInt((x + Half) / Tile), 0, Count - 1), Mathf.Clamp(Mathf.FloorToInt((z + Half) / Tile), 0, Count - 1));

    /// <summary>The height of the ground at a point (the top of its tile).</summary>
    public float HeightAt(float x, float z)
    {
        var (i, j) = TileAt(x, z);
        return _level[i, j] * Step;
    }

    public int LevelOf(int i, int j) => _level[i, j];
    public float HueOf(int i, int j) => _hue[i, j];
    public bool Wet(int i, int j) => _level[i, j] < WaterLevel;

    /// <summary>The colour of grass on a tile: hay and gold, olive, a little green; darker by the water.</summary>
    public Color GrassColor(int i, int j, float jitter)
    {
        float h = _hue[i, j];
        var hay = new Color(0.74f, 0.62f, 0.34f);
        var gold = new Color(0.82f, 0.7f, 0.4f);
        var olive = new Color(0.45f, 0.5f, 0.24f);
        var green = new Color(0.32f, 0.5f, 0.22f);
        var c = h < 0.4f ? hay.Lerp(gold, h / 0.4f) : h < 0.65f ? gold.Lerp(olive, (h - 0.4f) / 0.25f) : olive.Lerp(green, (h - 0.65f) / 0.35f);
        int above = _level[i, j] - WaterLevel;
        if (above < 2) c = c.Darkened(0.25f - above * 0.08f);
        return c.Lightened(jitter * 0.06f).Darkened(-jitter * 0.06f);
    }

    /// <summary>The terraces as a mesh with their collision, under one node.</summary>
    public StaticBody3D Build()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var faces = new List<Vector3>();
        var random = new RandomNumberGenerator { Seed = 1234 };

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, Vector3 normal, bool collide = true)
        {
            // a b c d anticlockwise seen from where the normal points.
            st.SetNormal(normal);
            st.SetColor(color);
            foreach (var v in new[] { a, c, b, a, d, c }) st.AddVertex(v);
            if (collide) faces.AddRange([a, c, b, a, d, c]);
        }
        // The walls collide as long runs, one face from end to end, not a face per tile: a body sliding
        // along a wall catches on the seam between two faces (it stopped the cat dead in a trench).
        var runs = new Dictionary<(int Side, int Line, int Below, int Level), List<int>>();

        int bottom = int.MaxValue;
        foreach (int l in _level) bottom = System.Math.Min(bottom, l);
        bottom -= 2;

        for (int i = 0; i < Count; i++)
            for (int j = 0; j < Count; j++)
            {
                float x0 = i * Tile - Half, z0 = j * Tile - Half, x1 = x0 + Tile, z1 = z0 + Tile;
                float y = _level[i, j] * Step;
                float jitter = random.RandfRange(-1f, 1f);
                var top = Wet(i, j) ? new Color(0.27f, 0.22f, 0.3f).Lightened(jitter * 0.05f) : GrassColor(i, j, jitter).Darkened(0.62f); // the earth under the grass
                Quad(new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), top, Vector3.Up);

                // Walls down to each lower neighbour (or the bottom, at the edge of the land).
                var earth = new Color(0.36f, 0.27f, 0.25f).Lightened(random.RandfRange(-0.04f, 0.06f));
                void Wall(int ni, int nj, Vector3 a, Vector3 b, Vector3 normal)
                {
                    int below = ni < 0 || nj < 0 || ni >= Count || nj >= Count ? bottom : _level[ni, nj];
                    if (below >= _level[i, j]) return;
                    float yb = below * Step;
                    // The top lip of a step a little darker, like the edge of a fold.
                    Quad(new Vector3(b.X, yb, b.Z), new Vector3(a.X, yb, a.Z), new Vector3(a.X, y, a.Z), new Vector3(b.X, y, b.Z), earth, normal, false);
                    // Sides: 0 faces -x, 1 +x, 2 -z, 3 +z; the line is the tile edge's index across, the run goes along.
                    int sideIndex = normal == Vector3.Left ? 0 : normal == Vector3.Right ? 1 : normal == Vector3.Forward ? 2 : 3;
                    int line = sideIndex switch { 0 => i, 1 => i + 1, 2 => j, _ => j + 1 };
                    int along = sideIndex < 2 ? j : i;
                    var key = (sideIndex, line, below, _level[i, j]);
                    if (!runs.TryGetValue(key, out var list)) runs[key] = list = new List<int>();
                    list.Add(along);
                }
                Wall(i - 1, j, new Vector3(x0, 0, z1), new Vector3(x0, 0, z0), Vector3.Left);
                Wall(i + 1, j, new Vector3(x1, 0, z0), new Vector3(x1, 0, z1), Vector3.Right);
                Wall(i, j - 1, new Vector3(x0, 0, z0), new Vector3(x1, 0, z0), Vector3.Forward);
                Wall(i, j + 1, new Vector3(x1, 0, z1), new Vector3(x0, 0, z1), Vector3.Back);
            }

        foreach (var ((side, line, below, level), list) in runs)
        {
            list.Sort();
            for (int n = 0; n < list.Count;)
            {
                int start = list[n], end = start;
                while (n + 1 < list.Count && list[n + 1] == end + 1) { n++; end++; }
                n++;
                float yb = below * Step, yt = level * Step;
                float across = line * Tile - Half, from = start * Tile - Half, to = (end + 1) * Tile - Half;
                // Corners as the tiles' own walls have them.
                (Vector3 a, Vector3 b) = side switch
                {
                    0 => (new Vector3(across, 0f, to), new Vector3(across, 0f, from)),
                    1 => (new Vector3(across, 0f, from), new Vector3(across, 0f, to)),
                    2 => (new Vector3(from, 0f, across), new Vector3(to, 0f, across)),
                    _ => (new Vector3(to, 0f, across), new Vector3(from, 0f, across)),
                };
                var p = new Vector3(b.X, yb, b.Z); var q = new Vector3(a.X, yb, a.Z);
                var r = new Vector3(a.X, yt, a.Z); var t = new Vector3(b.X, yt, b.Z);
                faces.AddRange([p, r, q, p, t, r]);
            }
        }
        var mesh = st.Commit();
        var material = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true,
            VertexColorIsSrgb = true,
            Roughness = 1f,
            SpecularMode = BaseMaterial3D.SpecularModeEnum.Disabled,
        };
        mesh.SurfaceSetMaterial(0, material);
        var body = new StaticBody3D { Name = "Terraces" };
        body.AddChild(new MeshInstance3D { Mesh = mesh, Name = "Mesh" });
        // Solid from both sides: a cat pressed a hair past a wall's face would otherwise be inside, and fall through.
        var shape = new ConcavePolygonShape3D { BackfaceCollision = true };
        shape.SetFaces(faces.ToArray());
        body.AddChild(new CollisionShape3D { Shape = shape });
        return body;
    }
}
