using System;
using System.Collections.Generic;
using Godot;

namespace Taken.Cat;

/// <summary>
/// A soft volume made of simple shapes that melt into one another like clay: a signed distance
/// (negative inside, centimetres) built by smoothly joining ellipsoids, round cones and small
/// convex hulls, and smoothly carving others away. Each shape belongs to a bone, which later tells
/// every point of the surface which bones it follows.
/// </summary>
public sealed class Sculpture
{
    public abstract record Shape(int Bone)
    {
        public abstract float Distance(Vector3 p);
    }

    /// <summary>An ellipsoid (approximate distance, good near the surface).</summary>
    public sealed record Ellipsoid(int Bone, Vector3 Centre, Vector3 Radii) : Shape(Bone)
    {
        public override float Distance(Vector3 p)
        {
            var q = p - Centre;
            float k0 = (q / Radii).Length();
            float k1 = (q / (Radii * Radii)).Length();
            return k1 < 1e-6f ? -Mathf.Min(Radii.X, Mathf.Min(Radii.Y, Radii.Z)) : k0 * (k0 - 1f) / k1;
        }
    }

    /// <summary>Two spheres joined by a cone tangent to both: a limb that narrows.</summary>
    public sealed record RoundCone(int Bone, Vector3 A, Vector3 B, float Ra, float Rb) : Shape(Bone)
    {
        public override float Distance(Vector3 p)
        {
            var ba = B - A;
            float l2 = ba.Dot(ba);
            float rr = Ra - Rb;
            float a2 = l2 - rr * rr;
            float il2 = 1f / l2;
            var pa = p - A;
            float y = pa.Dot(ba);
            float z = y - l2;
            var w = pa * l2 - ba * y;
            float x2 = w.Dot(w);
            float y2 = y * y * l2;
            float z2 = z * z * l2;
            float k = Mathf.Sign(rr) * rr * rr * x2;
            if (Mathf.Sign(z) * a2 * z2 > k) return Mathf.Sqrt(x2 + z2) * il2 - Rb;
            if (Mathf.Sign(y) * a2 * y2 < k) return Mathf.Sqrt(x2 + y2) * il2 - Ra;
            return (Mathf.Sqrt(x2 * a2 * il2) + y * rr) * il2 - Ra;
        }
    }

    /// <summary>The convex hull of four points (a pointed ear): the largest distance to its face planes.</summary>
    public sealed record Tetra(int Bone, Vector3[] Points) : Shape(Bone)
    {
        private readonly (Vector3 N, Vector3 P)[] _planes = Planes(Points);

        private static (Vector3, Vector3)[] Planes(Vector3[] v)
        {
            int[][] faces = [[0, 1, 2], [0, 1, 3], [0, 2, 3], [1, 2, 3]];
            var planes = new (Vector3, Vector3)[4];
            for (int f = 0; f < 4; f++)
            {
                var (a, b, c) = (v[faces[f][0]], v[faces[f][1]], v[faces[f][2]]);
                var other = v[6 - faces[f][0] - faces[f][1] - faces[f][2]];
                var n = (b - a).Cross(c - a).Normalized();
                if (n.Dot(other - a) > 0f) n = -n;
                planes[f] = (n, a);
            }
            return planes;
        }

        public override float Distance(Vector3 p)
        {
            float d = float.MinValue;
            foreach (var (n, a) in _planes) d = Mathf.Max(d, n.Dot(p - a));
            return d;
        }
    }

    /// <summary>A half-space: everything behind a plane (a flat cut when intersected).</summary>
    public sealed record Plane(int Bone, Vector3 Point, Vector3 Normal) : Shape(Bone)
    {
        private readonly Vector3 _n = Normal.Normalized();
        public override float Distance(Vector3 p) => _n.Dot(p - Point);
    }

    /// <summary>A whole sculpture used as one shape (a head built and trimmed on its own).</summary>
    public sealed record Group(int Bone, Sculpture Inner) : Shape(Bone)
    {
        public override float Distance(Vector3 p) => Inner.Distance(p);
    }

    private readonly List<(Shape Shape, float Blend, Mode How)> _parts = [];

    /// <summary>Adds a shape, melting into what is there over <paramref name="blend"/> cm.</summary>
    public Sculpture Add(Shape shape, float blend)
    {
        _parts.Add((shape, blend, Mode.Add));
        return this;
    }

    /// <summary>Carves a shape away, its edge softened over <paramref name="blend"/> cm.</summary>
    public Sculpture Carve(Shape shape, float blend)
    {
        _parts.Add((shape, blend, Mode.Carve));
        return this;
    }

    /// <summary>Keeps only what is also inside a shape (a flat cut with a plane), the edge softened over <paramref name="blend"/> cm.</summary>
    public Sculpture Trim(Shape shape, float blend)
    {
        _parts.Add((shape, blend, Mode.Trim));
        return this;
    }

    private enum Mode { Add, Carve, Trim }

    /// <summary>Everything below this height is cut off flat (paws resting on the floor).</summary>
    public float Floor = float.NegativeInfinity;

    public float Distance(Vector3 p)
    {
        float d = float.MaxValue;
        foreach (var (shape, blend, how) in _parts)
        {
            float s = shape.Distance(p);
            d = how switch
            {
                Mode.Carve => -SmoothMin(-d, s, blend),
                Mode.Trim => -SmoothMin(-d, -s, blend),
                _ => SmoothMin(d, s, blend),
            };
        }
        return Mathf.Max(d, Floor - p.Y);
    }

    /// <summary>The distance to a single part (for colouring a region such as an ear's hollow).</summary>
    public float PartDistance(Shape shape, Vector3 p) => shape.Distance(p);

    /// <summary>
    /// Which bones a point of the surface follows, and how much: the shapes it is on or near, the
    /// nearest weighing most, fading over <paramref name="falloff"/> cm. At most four bones.
    /// </summary>
    public (int Bone, float Weight)[] Weights(Vector3 p, float falloff)
    {
        var byBone = new Dictionary<int, float>();
        float nearest = float.MaxValue;
        var distances = new float[_parts.Count];
        for (int i = 0; i < _parts.Count; i++)
        {
            distances[i] = _parts[i].Shape.Distance(p);
            if (_parts[i].How == Mode.Add) nearest = Mathf.Min(nearest, distances[i]);
        }
        for (int i = 0; i < _parts.Count; i++)
        {
            if (_parts[i].How != Mode.Add) continue;
            float t = 1f - (distances[i] - nearest) / falloff;
            if (t <= 0f) continue;
            int bone = _parts[i].Shape.Bone;
            byBone[bone] = Mathf.Max(byBone.GetValueOrDefault(bone), t * t);
        }
        var list = new List<(int, float)>();
        foreach (var (bone, weight) in byBone) list.Add((bone, weight));
        list.Sort((a, b) => b.Item2.CompareTo(a.Item2));
        if (list.Count > 4) list.RemoveRange(4, list.Count - 4);
        float sum = 0f;
        foreach (var (_, w) in list) sum += w;
        for (int i = 0; i < list.Count; i++) list[i] = (list[i].Item1, list[i].Item2 / sum);
        return list.ToArray();
    }

    private static float SmoothMin(float a, float b, float k)
    {
        if (k <= 0f) return Math.Min(a, b);
        float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
        return Math.Min(a, b) - h * h * k * 0.25f;
    }
}
