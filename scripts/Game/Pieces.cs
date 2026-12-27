using System.Collections.Generic;
using Godot;

namespace Taken.Game;

/// <summary>
/// Many small shapes of coloured card put together into one mesh, a surface for each colour, so that a thing with
/// a hundred parts (a wheel's spokes, a chain) costs as little to draw as a few boxes. Faces are flat, as cut and folded.
/// </summary>
public sealed class Pieces
{
    private readonly Dictionary<Color, SurfaceTool> _tools = [];

    private SurfaceTool Of(Color colour)
    {
        if (_tools.TryGetValue(colour, out var tool)) return tool;
        tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetSmoothGroup(uint.MaxValue);
        return _tools[colour] = tool;
    }

    /// <summary>A shell through rings of corners, each with as many, one after the other; its ends closed unless told not to.</summary>
    public void Loft(IReadOnlyList<Vector3[]> rings, Color colour, bool ends = true)
    {
        var tool = Of(colour);
        int n = rings[0].Length;
        // Which way round its rings run is worked out, so that its faces always look outward: from the room it holds, its ends
        // closed (more or less than none), right for any shape. (Faces looking away from its middle would not do: a wide flat foot
        // under a tall stem was turned inside out, and its underside flickered in the table's top.)
        var middle = Vector3.Zero;
        foreach (var ring in rings) foreach (var p in ring) middle += p / (n * rings.Count);
        float outward = 0f;
        for (int r = 0; r + 1 < rings.Count; r++)
            for (int i = 0; i < n; i++)
            {
                Vector3 a = rings[r][i], b = rings[r][(i + 1) % n], c = rings[r + 1][i], d = rings[r + 1][(i + 1) % n];
                Holds(a, b, c);
                Holds(b, d, c);
            }
        for (int i = 2; i < n; i++)
        {
            Holds(rings[0][0], rings[0][i], rings[0][i - 1]);
            Holds(rings[^1][0], rings[^1][i - 1], rings[^1][i]);
        }
        void Holds(Vector3 a, Vector3 b, Vector3 c) => outward += (b - a).Cross(c - a).Dot(a - middle);
        void Face(Vector3 a, Vector3 b, Vector3 c)
        {
            if ((b - a).Cross(c - a).LengthSquared() < 1e-14f) return;
            tool.AddVertex(a);
            tool.AddVertex(outward > 0f ? c : b); // (Godot's front faces wind clockwise)
            tool.AddVertex(outward > 0f ? b : c);
        }
        for (int r = 0; r + 1 < rings.Count; r++)
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Face(rings[r][i], rings[r][j], rings[r + 1][i]);
                Face(rings[r][j], rings[r + 1][j], rings[r + 1][i]);
            }
        if (!ends) return;
        for (int i = 2; i < n; i++)
        {
            Face(rings[0][0], rings[0][i], rings[0][i - 1]);
            Face(rings[^1][0], rings[^1][i - 1], rings[^1][i]);
        }
    }

    /// <summary>Something turned on a lathe round the axis of a frame (its Y): radius and height, one after the other.</summary>
    public void Turned(Transform3D at, IReadOnlyList<Vector2> profile, int sides, Color colour, bool ends = true)
    {
        var rings = new List<Vector3[]>();
        foreach (var p in profile)
        {
            var ring = new Vector3[sides];
            for (int i = 0; i < sides; i++) ring[i] = at * (new Vector3(0f, p.Y, p.X).Rotated(Vector3.Up, i * Mathf.Tau / sides));
            rings.Add(ring);
        }
        Loft(rings, colour, ends);
    }

    /// <summary>A ring round the axis of a frame (its Y): a tyre, a hoop, a coil of rope.</summary>
    public void Ring(Transform3D at, float radius, float thick, float high, int sides, Color colour, int round = 6, float from = 0f, float to = 360f)
    {
        bool whole = to - from >= 359.9f;
        int steps = Mathf.Max(2, Mathf.RoundToInt(sides * (to - from) / 360f));
        var rings = new List<Vector3[]>();
        for (int i = 0; i <= steps; i++)
        {
            float turn = Mathf.DegToRad(whole && i == steps ? from : Mathf.Lerp(from, to, i / (float)steps));
            var ring = new Vector3[round];
            for (int k = 0; k < round; k++)
            {
                float a = (k + 0.5f) * Mathf.Tau / round;
                ring[k] = at * new Vector3(0f, Mathf.Sin(a) * high, radius + Mathf.Cos(a) * thick).Rotated(Vector3.Up, turn);
            }
            rings.Add(ring);
        }
        // (By its own middle one could not tell its outside: each piece of it by itself.)
        for (int i = 0; i < steps; i++) Loft([rings[i], rings[i + 1]], colour, ends: false);
        if (whole) return;
        Loft([rings[0], System.Array.ConvertAll(rings[0], _ => Middle(rings[0]))], colour, ends: false);
        Loft([rings[^1], System.Array.ConvertAll(rings[^1], _ => Middle(rings[^1]))], colour, ends: false);
        static Vector3 Middle(Vector3[] ring)
        {
            var m = Vector3.Zero;
            foreach (var p in ring) m += p / ring.Length;
            return m;
        }
    }

    /// <summary>A round rod between two points, as thick at each end as told.</summary>
    public void Rod(Vector3 a, Vector3 b, float radius, Color colour, int sides = 6, float? tip = null)
    {
        var along = b - a;
        if (along.Length() < 1e-5f) return;
        Turned(new Transform3D(Upright(along), a), [new(radius, 0f), new(tip ?? radius, along.Length())], sides, colour);
    }

    /// <summary>A rod bent through several points.</summary>
    public void Bent(float radius, Color colour, params Vector3[] through)
    {
        for (int i = 0; i + 1 < through.Length; i++)
        {
            Rod(through[i], through[i + 1], radius, colour);
            if (i > 0) Turned(new Transform3D(Basis.Identity, through[i]), [new(radius * 0.6f, -radius * 0.8f), new(radius, 0f), new(radius * 0.6f, radius * 0.8f)], 6, colour);
        }
    }

    /// <summary>A flat round, seen from both sides.</summary>
    public void Disc(Vector3 at, Vector3 axis, float radius, float thick, Color colour, int sides = 10) =>
        Turned(new Transform3D(Upright(axis), at), [new(radius, -thick / 2f), new(radius, thick / 2f)], sides, colour);

    public void Box(Vector3 at, Vector3 size, Color colour, Vector3 turn = default)
    {
        var basis = Basis.FromEuler(turn * (Mathf.Pi / 180f));
        Vector3 h = size / 2f;
        Vector3[] Side(float x) => [at + basis * new Vector3(x, -h.Y, -h.Z), at + basis * new Vector3(x, h.Y, -h.Z), at + basis * new Vector3(x, h.Y, h.Z), at + basis * new Vector3(x, -h.Y, h.Z)];
        Loft([Side(-h.X), Side(h.X)], colour);
    }

    /// <summary>A frame whose Y runs along a way.</summary>
    public static Basis Upright(Vector3 along)
    {
        var y = along.Normalized();
        var x = (Mathf.Abs(y.Y) > 0.98f ? Vector3.Right : Vector3.Up).Cross(y).Normalized();
        return new Basis(x, y, x.Cross(y));
    }

    public MeshInstance3D Into(Node3D parent, System.Func<Color, Material> look)
    {
        var mesh = new ArrayMesh();
        foreach (var (colour, tool) in _tools)
        {
            tool.GenerateNormals();
            tool.Commit(mesh);
            mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, look(colour));
        }
        var instance = new MeshInstance3D { Mesh = mesh };
        parent.AddChild(instance);
        return instance;
    }

    /// <summary>All of it as one surface, each piece's colour in its corners, for a shader that reads them.</summary>
    public ArrayMesh Painted(Material look, Vector3 shift = default)
    {
        var corners = new List<Vector3>();
        var normals = new List<Vector3>();
        var colours = new List<Color>();
        foreach (var (colour, tool) in _tools)
        {
            tool.GenerateNormals();
            var arrays = tool.CommitToArrays();
            var some = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            foreach (var one in some) corners.Add(one + shift);
            normals.AddRange(arrays[(int)Mesh.ArrayType.Normal].AsVector3Array());
            foreach (var _ in some) colours.Add(colour);
        }
        var all = new Godot.Collections.Array();
        all.Resize((int)Mesh.ArrayType.Max);
        all[(int)Mesh.ArrayType.Vertex] = corners.ToArray();
        all[(int)Mesh.ArrayType.Normal] = normals.ToArray();
        all[(int)Mesh.ArrayType.Color] = colours.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, all);
        mesh.SurfaceSetMaterial(0, look);
        return mesh;
    }
}
