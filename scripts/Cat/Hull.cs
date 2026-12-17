using System.Collections.Generic;
using Godot;

namespace Taken.Cat;

/// <summary>
/// The convex hull of a few points (incremental): the smallest closed solid of flat faces round
/// them, like a sheet of card folded tight over pins. Triangles wind counter-clockwise from outside.
/// </summary>
public static class Hull
{
    public static List<(Vector3 A, Vector3 B, Vector3 C)> Of(IReadOnlyList<Vector3> points)
    {
        const float eps = 1e-4f;
        var p = new List<Vector3>(points);
        var faces = new List<(int A, int B, int C)>();

        // A first tetrahedron from points far apart.
        int i0 = 0, i1 = 1;
        for (int i = 0; i < p.Count; i++)
        {
            if (p[i].X < p[i0].X) i0 = i;
            if (p[i].X > p[i1].X) i1 = i;
        }
        int i2 = -1;
        float best = 0f;
        for (int i = 0; i < p.Count; i++)
        {
            float d = (p[i] - p[i0]).Cross(p[i1] - p[i0]).Length();
            if (d > best) (best, i2) = (d, i);
        }
        int i3 = -1;
        best = 0f;
        var n0 = (p[i1] - p[i0]).Cross(p[i2] - p[i0]).Normalized();
        for (int i = 0; i < p.Count; i++)
        {
            float d = Mathf.Abs(n0.Dot(p[i] - p[i0]));
            if (d > best) (best, i3) = (d, i);
        }
        if (n0.Dot(p[i3] - p[i0]) > 0f) (i1, i2) = (i2, i1);
        faces.Add((i0, i1, i2));
        faces.Add((i0, i3, i1));
        faces.Add((i1, i3, i2));
        faces.Add((i2, i3, i0));

        Vector3 Normal((int A, int B, int C) f) => (p[f.B] - p[f.A]).Cross(p[f.C] - p[f.A]).Normalized();

        for (int i = 0; i < p.Count; i++)
        {
            if (i == i0 || i == i1 || i == i2 || i == i3) continue;
            var visible = new List<(int, int, int)>();
            var kept = new List<(int, int, int)>();
            foreach (var f in faces)
                (Normal(f).Dot(p[i] - p[f.A]) > eps ? visible : kept).Add(f);
            if (visible.Count == 0) continue;
            var edges = new HashSet<(int, int)>();
            foreach (var (a, b, c) in visible)
            {
                edges.Add((a, b));
                edges.Add((b, c));
                edges.Add((c, a));
            }
            foreach (var (u, v) in edges)
                if (!edges.Contains((v, u))) kept.Add((u, v, i));
            faces = kept;
        }

        var result = new List<(Vector3, Vector3, Vector3)>();
        foreach (var (a, b, c) in faces) result.Add((p[a], p[b], p[c]));
        return result;
    }
}
