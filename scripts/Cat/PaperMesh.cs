using System;
using System.Collections.Generic;
using Godot;

namespace Taken.Cat;

/// <summary>
/// Builds a flat-shaded, rigidly skinned mesh out of faceted solids, like folded paper:
/// every triangle has its own vertices and normal, and belongs to one bone.
/// Positions are given in centimetres in the model's rest pose and stored in metres.
/// </summary>
public sealed class PaperMesh
{
    public const float Cm = 0.01f;

    /// <summary>One cross-section of a lofted solid: centre, half width (side) and half height.</summary>
    public readonly record struct Ring(Vector3 Centre, float Rx, float Ry);

    private readonly List<Vector3> _vertices = [];
    private readonly List<Vector3> _normals = [];
    private readonly List<Color> _colors = [];
    private readonly List<int> _bones = [];
    private readonly List<float> _weights = [];
    private int _faces;

    /// <summary>How much each face's shade varies, so the paper reads as facets rather than plastic.</summary>
    public float Jitter = 0.035f;

    /// <summary>
    /// A tube through the rings, capped at both ends. <paramref name="sides"/> facets around;
    /// the cross-section's width follows <paramref name="side"/> (default: the model's X axis).
    /// <paramref name="capBulge"/> pushes each cap's centre outward by that fraction of its ring.
    /// </summary>
    public void Loft(int bone, Color color, int sides, Ring[] rings, float capBulge = 0.25f, Vector3? side = null)
    {
        var lateral = side ?? Vector3.Right;
        var points = new Vector3[rings.Length][];
        var axes = new Vector3[rings.Length];
        for (int i = 0; i < rings.Length; i++)
        {
            var a = rings[Math.Max(i - 1, 0)].Centre;
            var b = rings[Math.Min(i + 1, rings.Length - 1)].Centre;
            var forward = (b - a).Normalized();
            axes[i] = forward;
            var x = (lateral - forward * lateral.Dot(forward)).Normalized();
            var y = forward.Cross(x);
            points[i] = new Vector3[sides];
            for (int k = 0; k < sides; k++)
            {
                float t = Mathf.Tau * (k + 0.5f) / sides; // half a step: flat top and bottom
                points[i][k] = rings[i].Centre + x * (rings[i].Rx * Mathf.Cos(t)) + y * (rings[i].Ry * Mathf.Sin(t));
            }
        }

        for (int i = 0; i + 1 < rings.Length; i++)
        {
            var mid = (rings[i].Centre + rings[i + 1].Centre) * 0.5f;
            for (int k = 0; k < sides; k++)
            {
                int n = (k + 1) % sides;
                Quad(bone, color, points[i][k], points[i + 1][k], points[i + 1][n], points[i][n], mid);
            }
        }

        Cap(bone, color, points[0], rings[0], -axes[0], capBulge);
        Cap(bone, color, points[^1], rings[^1], axes[^1], capBulge);
    }

    private void Cap(int bone, Color color, Vector3[] ring, Ring r, Vector3 outward, float bulge)
    {
        var tip = r.Centre + outward * (Mathf.Min(r.Rx, r.Ry) * bulge);
        var inside = r.Centre - outward;
        for (int k = 0; k < ring.Length; k++)
            Tri(bone, color, ring[k], ring[(k + 1) % ring.Length], tip, inside, faceted: true);
    }

    /// <summary>Two triangles; split along the shorter diagonal, as a paper fold would be.</summary>
    public void Quad(int bone, Color color, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
    {
        if (a.DistanceSquaredTo(c) <= b.DistanceSquaredTo(d))
        {
            Tri(bone, color, a, b, c, inside);
            Tri(bone, color, a, c, d, inside);
        }
        else
        {
            Tri(bone, color, a, b, d, inside);
            Tri(bone, color, b, c, d, inside);
        }
    }

    /// <summary>A flat polygon (eyes, nose) lying on a surface, raised a little along its normal.</summary>
    public void Disc(int bone, Color color, Vector3 centre, Vector3 normal, Vector3 up, float rx, float ry, int sides, float lift = 0.06f)
    {
        normal = normal.Normalized();
        var x = up.Cross(normal).Normalized();
        var y = normal.Cross(x);
        var c = centre + normal * lift;
        var ring = new Vector3[sides];
        for (int k = 0; k < sides; k++)
        {
            float t = Mathf.Tau * k / sides + Mathf.Pi / 2f;
            ring[k] = c + x * (rx * Mathf.Cos(t)) + y * (ry * Mathf.Sin(t));
        }
        for (int k = 1; k + 1 < sides; k++)
            Tri(bone, color, ring[0], ring[k], ring[k + 1], c - normal, faceted: true, jitter: false);
    }

    /// <summary>A closed solid from a few points (ears): every face of their hull that contains the points.</summary>
    public void Pyramid(int bone, Color color, Vector3 apex, Vector3[] baseRing, Color? front = null, int frontFace = -1)
    {
        var centre = apex;
        foreach (var p in baseRing) centre += p;
        centre /= baseRing.Length + 1;
        for (int k = 0; k < baseRing.Length; k++)
            Tri(bone, k == frontFace && front is { } f ? f : color, baseRing[k], baseRing[(k + 1) % baseRing.Length], apex, centre);
        for (int k = 1; k + 1 < baseRing.Length; k++)
            Tri(bone, color, baseRing[0], baseRing[k], baseRing[k + 1], centre);
    }

    /// <summary>
    /// One triangle (in centimetres), facing away from <paramref name="inside"/>. Godot's front faces
    /// wind clockwise seen from outside.
    /// </summary>
    public void Tri(int bone, Color color, Vector3 a, Vector3 b, Vector3 c, Vector3 inside, bool faceted = true, bool jitter = true)
    {
        var cross = (b - a).Cross(c - a);
        if (cross.LengthSquared() < 1e-10f) return;
        var centroid = (a + b + c) / 3f;
        if (cross.Dot(centroid - inside) > 0f) (b, c) = (c, b);
        var normal = -(b - a).Cross(c - a).Normalized();

        if (jitter)
        {
            float h = Hash(_faces) - 0.5f, w = Hash(_faces + 7919) - 0.5f;
            color = new Color(
                Mathf.Clamp(color.R + h * Jitter + w * Jitter * 0.3f, 0f, 1f),
                Mathf.Clamp(color.G + h * Jitter, 0f, 1f),
                Mathf.Clamp(color.B + h * Jitter - w * Jitter * 0.3f, 0f, 1f));
        }
        _faces++;

        foreach (var p in new[] { a, b, c })
        {
            _vertices.Add(p * Cm);
            _normals.Add(normal);
            _colors.Add(color);
            _bones.AddRange([bone, 0, 0, 0]);
            _weights.AddRange([1f, 0f, 0f, 0f]);
        }
    }

    public ArrayMesh Build(Material material)
    {
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = _vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = _colors.ToArray();
        arrays[(int)Mesh.ArrayType.Bones] = _bones.ToArray();
        arrays[(int)Mesh.ArrayType.Weights] = _weights.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, material);
        // Posed parts move far from their rest place: never cull the cat by its rest box.
        mesh.CustomAabb = new Aabb(new Vector3(-1f, -1f, -1f), new Vector3(2f, 2f, 2f));
        return mesh;
    }

    public int Triangles => _faces;

    private static float Hash(int n)
    {
        uint x = (uint)n * 747796405u + 2891336453u;
        x = ((x >> (int)((x >> 28) + 4u)) ^ x) * 277803737u;
        x = (x >> 22) ^ x;
        return x / (float)uint.MaxValue;
    }
}
