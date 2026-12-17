using System;
using System.Collections.Generic;
using Godot;

namespace Taken.Cat;

/// <summary>
/// Turns a soft volume into a low-poly papercraft surface: a fine surface is read off a grid
/// (surface nets), then folded down to a few hundred large triangles by collapsing the edges whose
/// loss changes the shape least (quadric error metric).
/// Triangles wind counter-clockwise seen from outside.
/// </summary>
public static class Remesh
{
    public sealed class Surface
    {
        public List<Vector3> Vertices = [];
        public List<int> Triangles = []; // three indices each
    }

    /// <summary>The zero surface of <paramref name="distance"/> inside a box, cells of <paramref name="step"/>.</summary>
    public static Surface SurfaceNets(Func<Vector3, float> distance, Vector3 min, Vector3 max, float step)
    {
        int nx = (int)Mathf.Ceil((max.X - min.X) / step) + 1;
        int ny = (int)Mathf.Ceil((max.Y - min.Y) / step) + 1;
        int nz = (int)Mathf.Ceil((max.Z - min.Z) / step) + 1;
        var f = new float[nx, ny, nz];
        Vector3 At(int i, int j, int k) => min + new Vector3(i, j, k) * step;
        // Sampling the volume is most of the work: one slice per core.
        System.Threading.Tasks.Parallel.For(0, nx, i =>
        {
            for (int j = 0; j < ny; j++)
                for (int k = 0; k < nz; k++)
                    f[i, j, k] = distance(At(i, j, k));
        });

        var surface = new Surface();
        var cell = new int[nx, ny, nz];
        int[,] corners = { { 0, 0, 0 }, { 1, 0, 0 }, { 0, 1, 0 }, { 1, 1, 0 }, { 0, 0, 1 }, { 1, 0, 1 }, { 0, 1, 1 }, { 1, 1, 1 } };
        int[,] edges = { { 0, 1 }, { 2, 3 }, { 4, 5 }, { 6, 7 }, { 0, 2 }, { 1, 3 }, { 4, 6 }, { 5, 7 }, { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 } };
        for (int i = 0; i + 1 < nx; i++)
            for (int j = 0; j + 1 < ny; j++)
                for (int k = 0; k + 1 < nz; k++)
                {
                    cell[i, j, k] = -1;
                    var sum = Vector3.Zero;
                    int crossings = 0;
                    for (int e = 0; e < 12; e++)
                    {
                        int a = edges[e, 0], b = edges[e, 1];
                        float fa = f[i + corners[a, 0], j + corners[a, 1], k + corners[a, 2]];
                        float fb = f[i + corners[b, 0], j + corners[b, 1], k + corners[b, 2]];
                        if (fa < 0f == fb < 0f) continue;
                        float t = fa / (fa - fb);
                        var pa = At(i + corners[a, 0], j + corners[a, 1], k + corners[a, 2]);
                        var pb = At(i + corners[b, 0], j + corners[b, 1], k + corners[b, 2]);
                        sum += pa.Lerp(pb, t);
                        crossings++;
                    }
                    if (crossings == 0) continue;
                    cell[i, j, k] = surface.Vertices.Count;
                    surface.Vertices.Add(sum / crossings);
                }

        // One quad per grid edge the surface crosses, joining the four cells round it. Seen down the
        // edge's axis, the cells are listed counter-clockwise: the quad faces along the axis.
        void Quad(int a, int b, int c, int d, bool outwardAlongAxis)
        {
            if (a < 0 || b < 0 || c < 0 || d < 0) return;
            if (!outwardAlongAxis) (b, d) = (d, b);
            var v = surface.Vertices;
            if (v[a].DistanceSquaredTo(v[c]) <= v[b].DistanceSquaredTo(v[d]))
                surface.Triangles.AddRange([a, b, c, a, c, d]);
            else
                surface.Triangles.AddRange([a, b, d, b, c, d]);
        }
        for (int i = 0; i + 1 < nx; i++)
            for (int j = 1; j + 1 < ny; j++)
                for (int k = 1; k + 1 < nz; k++)
                    if (f[i, j, k] < 0f != f[i + 1, j, k] < 0f)
                        Quad(cell[i, j - 1, k - 1], cell[i, j, k - 1], cell[i, j, k], cell[i, j - 1, k], f[i, j, k] < 0f);
        for (int i = 1; i + 1 < nx; i++)
            for (int j = 0; j + 1 < ny; j++)
                for (int k = 1; k + 1 < nz; k++)
                    if (f[i, j, k] < 0f != f[i, j + 1, k] < 0f)
                        Quad(cell[i - 1, j, k - 1], cell[i - 1, j, k], cell[i, j, k], cell[i, j, k - 1], f[i, j, k] < 0f);
        for (int i = 1; i + 1 < nx; i++)
            for (int j = 1; j + 1 < ny; j++)
                for (int k = 0; k + 1 < nz; k++)
                    if (f[i, j, k] < 0f != f[i, j, k + 1] < 0f)
                        Quad(cell[i - 1, j - 1, k], cell[i, j - 1, k], cell[i, j, k], cell[i - 1, j, k], f[i, j, k] < 0f);
        return surface;
    }

    /// <summary>A symmetric 4×4 matrix kept as its 10 distinct entries: the summed squared distance to planes.</summary>
    private struct Quadric
    {
        public double A, B, C, D, E, F, G, H, I, J; // aa ab ac ad bb bc bd cc cd dd

        public static Quadric Plane(Vector3 n, float d, double weight) => new()
        {
            A = n.X * n.X * weight, B = n.X * n.Y * weight, C = n.X * n.Z * weight, D = n.X * d * weight,
            E = n.Y * n.Y * weight, F = n.Y * n.Z * weight, G = n.Y * d * weight,
            H = n.Z * n.Z * weight, I = n.Z * d * weight, J = (double)d * d * weight,
        };

        public static Quadric operator +(Quadric p, Quadric q) => new()
        {
            A = p.A + q.A, B = p.B + q.B, C = p.C + q.C, D = p.D + q.D, E = p.E + q.E,
            F = p.F + q.F, G = p.G + q.G, H = p.H + q.H, I = p.I + q.I, J = p.J + q.J,
        };

        public readonly double Error(Vector3 v)
        {
            double x = v.X, y = v.Y, z = v.Z;
            return A * x * x + 2 * B * x * y + 2 * C * x * z + 2 * D * x + E * y * y + 2 * F * y * z + 2 * G * y
                + H * z * z + 2 * I * z + J;
        }

        /// <summary>The point of least error, when the matrix can be inverted.</summary>
        public readonly bool Best(out Vector3 v)
        {
            double det = A * (E * H - F * F) - B * (B * H - F * C) + C * (B * F - E * C);
            v = Vector3.Zero;
            if (Math.Abs(det) < 1e-9) return false;
            double inv = 1.0 / det;
            double x = -(D * (E * H - F * F) - B * (G * H - F * I) + C * (G * F - E * I)) * inv;
            double y = -(A * (G * H - I * F) - D * (B * H - F * C) + C * (B * I - G * C)) * inv;
            double z = -(A * (E * I - F * G) - B * (B * I - G * C) + D * (B * F - E * C)) * inv;
            v = new Vector3((float)x, (float)y, (float)z);
            return true;
        }
    }

    /// <summary>
    /// Collapses edges, cheapest first, until about <paramref name="target"/> triangles are left. An
    /// edge is kept when collapsing it would fold a face over or pinch the surface.
    /// </summary>
    public static Surface Simplify(Surface input, int target)
    {
        var v = new List<Vector3>(input.Vertices);
        var t = new List<int>(input.Triangles);
        int triangles = t.Count / 3;
        var alive = new bool[triangles];
        var faces = new List<HashSet<int>>();
        var quadric = new Quadric[v.Count];
        var stamp = new int[v.Count];
        var gone = new bool[v.Count];
        for (int i = 0; i < v.Count; i++) faces.Add([]);
        for (int f = 0; f < triangles; f++)
        {
            alive[f] = true;
            var (a, b, c) = (v[t[3 * f]], v[t[3 * f + 1]], v[t[3 * f + 2]]);
            var cross = (b - a).Cross(c - a);
            double area = cross.Length() * 0.5;
            if (area < 1e-12) continue;
            var n = cross.Normalized();
            var q = Quadric.Plane(n, -n.Dot(a), area);
            for (int k = 0; k < 3; k++)
            {
                quadric[t[3 * f + k]] += q;
                faces[t[3 * f + k]].Add(f);
            }
        }

        var heap = new PriorityQueue<(int A, int B, int Sa, int Sb, Vector3 To), double>();
        void Push(int a, int b)
        {
            var q = quadric[a] + quadric[b];
            var mid = (v[a] + v[b]) * 0.5f;
            Vector3 best = mid;
            double cost = q.Error(mid);
            foreach (var candidate in new[] { v[a], v[b] })
            {
                double e = q.Error(candidate);
                if (e < cost) (cost, best) = (e, candidate);
            }
            // The optimal point only if it stays near the edge (thin parts make it fly off).
            if (q.Best(out var optimal) && optimal.DistanceTo(mid) < v[a].DistanceTo(v[b]))
            {
                double e = q.Error(optimal);
                if (e < cost) (cost, best) = (e, optimal);
            }
            heap.Enqueue((a, b, stamp[a], stamp[b], best), cost);
        }
        HashSet<int> Neighbours(int a)
        {
            var set = new HashSet<int>();
            foreach (int f in faces[a])
                for (int k = 0; k < 3; k++)
                    if (t[3 * f + k] != a) set.Add(t[3 * f + k]);
            return set;
        }
        bool Flips(int a, int b, Vector3 to)
        {
            foreach (int f in faces[a])
            {
                int i0 = t[3 * f], i1 = t[3 * f + 1], i2 = t[3 * f + 2];
                if (i0 == b || i1 == b || i2 == b) continue;
                var before = (v[i1] - v[i0]).Cross(v[i2] - v[i0]);
                var p0 = i0 == a ? to : v[i0];
                var p1 = i1 == a ? to : v[i1];
                var p2 = i2 == a ? to : v[i2];
                var after = (p1 - p0).Cross(p2 - p0);
                if (after.LengthSquared() < 1e-12f) return true;
                if (before.Normalized().Dot(after.Normalized()) < 0.3f) return true;
            }
            return false;
        }

        for (int f = 0; f < triangles; f++)
            for (int k = 0; k < 3; k++)
            {
                int a = t[3 * f + k], b = t[3 * f + (k + 1) % 3];
                if (a < b) Push(a, b);
            }

        while (triangles > target && heap.TryDequeue(out var edge, out _))
        {
            var (a, b, sa, sb, to) = edge;
            if (gone[a] || gone[b] || stamp[a] != sa || stamp[b] != sb) continue;
            var na = Neighbours(a);
            var nb = Neighbours(b);
            if (!na.Contains(b)) continue;
            int shared = 0;
            foreach (int n in na) if (nb.Contains(n)) shared++;
            if (shared != 2) continue; // would pinch the surface
            if (Flips(a, b, to) || Flips(b, a, to)) continue;

            v[a] = to;
            quadric[a] += quadric[b];
            foreach (int f in faces[b])
            {
                bool hasA = t[3 * f] == a || t[3 * f + 1] == a || t[3 * f + 2] == a;
                if (hasA)
                {
                    alive[f] = false;
                    triangles--;
                    for (int k = 0; k < 3; k++)
                        if (t[3 * f + k] != b) faces[t[3 * f + k]].Remove(f);
                }
                else
                {
                    for (int k = 0; k < 3; k++)
                        if (t[3 * f + k] == b) t[3 * f + k] = a;
                    faces[a].Add(f);
                }
            }
            faces[b].Clear();
            gone[b] = true;
            stamp[a]++;
            foreach (int n in Neighbours(a))
            {
                stamp[n]++;
                foreach (int m in Neighbours(n)) Push(n, m);
            }
        }

        var output = new Surface();
        var remap = new int[v.Count];
        Array.Fill(remap, -1);
        for (int f = 0; f < alive.Length; f++)
        {
            if (!alive[f]) continue;
            for (int k = 0; k < 3; k++)
            {
                int i = t[3 * f + k];
                if (remap[i] < 0)
                {
                    remap[i] = output.Vertices.Count;
                    output.Vertices.Add(v[i]);
                }
                output.Triangles.Add(remap[i]);
            }
        }
        return output;
    }
}
