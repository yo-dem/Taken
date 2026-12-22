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
    private readonly List<float> _fur = []; // per vertex: 1 where fur grows, 0 on bare parts (eyes, nose)

    /// <summary>While set, what is added grows no fur (eyes, nose, the inside of the ears).</summary>
    public bool Bare;

    /// <summary>The bare discs (eyes, nose): rest centre (metres) and radius, so fur round them is kept off.</summary>
    public readonly List<Vector4> BareSpots = [];

    /// <summary>Puffs (whisker pads, chin): rest centre (metres) and radius, where the fur is short.</summary>
    public readonly List<Vector4> ShortSpots = [];
    private readonly List<(Vector3 A, Vector3 B, Vector3 C)> _shapes = []; // every triangle, in cm
    private int _faces, _lofts;

    /// <summary>How much each face's shade varies, so the paper reads as facets rather than plastic.</summary>
    public float Jitter = 0.035f;

    /// <summary>How far (a fraction of the radius) each loft point strays from its regular place.</summary>
    public float Wobble = 0.06f;

    /// <summary>
    /// A tube through the rings, capped at both ends. <paramref name="sides"/> facets around;
    /// the cross-section's width follows <paramref name="side"/> (default: the model's X axis).
    /// <paramref name="capBulge"/> pushes each cap's centre outward by that fraction of its ring.
    /// </summary>
    public void Loft(int bone, Color color, int sides, Ring[] rings, float capBulge = 0.25f, Vector3? side = null)
    {
        var lateral = side ?? Vector3.Right;
        int seed = _lofts++;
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
                // Irregular facets, as cut paper: each point a little in or out (and along the
                // tube), the same for a point and its mirror image so the cat stays symmetric.
                int mirror = ((sides / 2 - 1 - k) % sides + sides) % sides;
                int key = Math.Min(k, mirror) + 97 * i + 7919 * SymmetricSeed(rings, seed);
                float r = 1f + (Hash(key) - 0.5f) * 2f * Wobble;
                float along = (Hash(key + 31337) - 0.5f) * Wobble * 2f * Mathf.Min(rings[i].Rx, rings[i].Ry);
                points[i][k] = rings[i].Centre + forward * along
                    + x * (rings[i].Rx * r * Mathf.Cos(t)) + y * (rings[i].Ry * r * Mathf.Sin(t));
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

    /// <summary>
    /// A solid through cross-sections drawn by hand, each in a plane across the Z axis at its centre:
    /// the right half's points (x ≥ 0, y up) from the top of the middle line down to its bottom, mirrored
    /// for the left half. Every section needs the same number of points. The back is closed with a fan
    /// round a point pushed out by <paramref name="backBulge"/> cm, the front with a fan to <paramref name="tip"/>.
    /// </summary>
    public void Sections(int bone, Color color, (Vector3 Centre, Vector2[] Right)[] sections, float backBulge, Vector3 tip)
    {
        var rings = new Vector3[sections.Length][];
        for (int i = 0; i < sections.Length; i++)
        {
            var (c, right) = sections[i];
            var ring = new List<Vector3>();
            foreach (var p in right) ring.Add(c + new Vector3(p.X, p.Y, 0f));
            for (int k = right.Length - 2; k >= 1; k--) ring.Add(c + new Vector3(-right[k].X, right[k].Y, 0f));
            rings[i] = ring.ToArray();
        }
        for (int i = 0; i + 1 < rings.Length; i++)
        {
            var mid = (sections[i].Centre + sections[i + 1].Centre) * 0.5f;
            int n = rings[i].Length;
            for (int k = 0; k < n; k++)
                Quad(bone, color, rings[i][k], rings[i + 1][k], rings[i + 1][(k + 1) % n], rings[i][(k + 1) % n], mid);
        }
        var back = sections[0].Centre + Vector3.Forward * backBulge; // Godot's Forward is -Z: the back
        var first = rings[0];
        for (int k = 0; k < first.Length; k++)
            Tri(bone, color, first[k], first[(k + 1) % first.Length], back, sections[0].Centre + Vector3.Back);
        var last = rings[^1];
        var inside = sections[^1].Centre + Vector3.Forward * 2f;
        for (int k = 0; k < last.Length; k++)
            Tri(bone, color, last[k], last[(k + 1) % last.Length], tip, inside);
    }

    /// <summary>The same number for a loft and its mirror image (left and right legs), from its first ring.</summary>
    private static int SymmetricSeed(Ring[] rings, int fallback)
    {
        var c = rings[0].Centre;
        return Mathf.RoundToInt(Mathf.Abs(c.X) * 10f) * 73856093 ^ Mathf.RoundToInt(c.Y * 10f) * 19349663
            ^ Mathf.RoundToInt(c.Z * 10f) * 83492791 ^ rings.Length;
    }

    /// <summary>
    /// The nearest point where a ray (centimetres) meets the triangles from <paramref name="first"/>
    /// to <paramref name="last"/> (as counted by <see cref="Triangles"/>), with that face's normal.
    /// </summary>
    public bool Project(Vector3 origin, Vector3 direction, int first, int last, out Vector3 point, out Vector3 normal)
    {
        point = normal = Vector3.Zero;
        float best = float.MaxValue;
        direction = direction.Normalized();
        for (int f = first; f < last; f++)
        {
            var (a, b, c) = _shapes[f];
            Vector3 e1 = b - a, e2 = c - a, pv = direction.Cross(e2);
            float det = e1.Dot(pv);
            if (Mathf.Abs(det) < 1e-8f) continue;
            float inv = 1f / det;
            var tv = origin - a;
            float u = tv.Dot(pv) * inv;
            if (u < 0f || u > 1f) continue;
            var qv = tv.Cross(e1);
            float v = direction.Dot(qv) * inv;
            if (v < 0f || u + v > 1f) continue;
            float t = e2.Dot(qv) * inv;
            if (t <= 0f || t >= best) continue;
            best = t;
            point = origin + direction * t;
            normal = _normals[f * 3];
        }
        return best < float.MaxValue;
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
    public void Disc(int bone, Color color, Vector3 centre, Vector3 normal, Vector3 up, float rx, float ry, int sides, float lift = 0.06f, bool spot = true)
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
        if (spot) BareSpots.Add(new Vector4(c.X * Cm, c.Y * Cm, c.Z * Cm, Mathf.Max(rx, ry) * Cm));
        bool bare = Bare;
        Bare = true;
        for (int k = 1; k + 1 < sides; k++)
            Tri(bone, color, ring[0], ring[k], ring[k + 1], c - normal, faceted: true, jitter: false);
        Bare = bare;
    }

    /// <summary>
    /// A small stuffed nose (centimetres), like a soft toy's: a rounded triangle, point down, its top
    /// edge wide and nearly straight, lying on the surface at <paramref name="centre"/> and puffed out
    /// <paramref name="depth"/> along <paramref name="normal"/> like a little cushion; two nostrils
    /// low on its sides. No fur on it.
    /// </summary>
    public void Nose(int bone, Color color, Vector3 centre, Vector3 normal, float width, float height, float depth,
        float round, float top, float nostril)
    {
        normal = normal.Normalized();
        var x = Vector3.Up.Cross(normal).Normalized();
        var y = normal.Cross(x).Normalized();
        // A wide top: its corners further out, the point lower and blunter.
        Vector2[] corners = [new(-width * (1f + 0.25f * top), height * 0.4f), new(width * (1f + 0.25f * top), height * 0.4f), new(0f, -height * 0.85f)];
        var outline = new List<Vector2>();
        const int perCorner = 4;
        for (int i = 0; i < 3; i++)
        {
            Vector2 at = corners[i], before = corners[(i + 2) % 3], after = corners[(i + 1) % 3];
            float share = i == 2 ? 0.5f : 0.4f * (1f - 0.5f * top); // the point rounder, the top corners sharper as it widens
            float r = round * share * Mathf.Min((before - at).Length(), (after - at).Length());
            Vector2 from = at + (before - at).Normalized() * r, to = at + (after - at).Normalized() * r;
            for (int k = 0; k < perCorner; k++)
            {
                float t = k / (perCorner - 1f);
                outline.Add(from.Lerp(at, t).Lerp(at.Lerp(to, t), t));
            }
        }
        Vector3 On(Vector2 p, float scale, float raise) => centre + normal * raise + (x * p.X + y * p.Y) * scale;
        var inside = centre - normal * 2f;
        bool bare = Bare;
        Bare = true;
        int n = outline.Count;
        // A cushion: rings rising steeply at the edge and flattening on top.
        const int rings = 3;
        Vector3 Ring(int ring, int i)
        {
            float t = (float)ring / rings;
            return On(outline[i % n], 1f - 0.4f * t * t, -0.05f + (depth + 0.05f) * Mathf.Sin(t * Mathf.Pi / 2f));
        }
        var apex = centre + normal * (depth + 0.02f) + y * (height * 0.05f);
        for (int i = 0; i < n; i++)
        {
            for (int ring = 0; ring < rings; ring++)
                Quad(bone, color, Ring(ring, i), Ring(ring, i + 1), Ring(ring + 1, i + 1), Ring(ring + 1, i), inside);
            Tri(bone, color, Ring(rings, i), Ring(rings, i + 1), apex, inside);
        }
        // Nostrils: two small dark slits low on the sides, slanting up and outward.
        if (nostril > 0.01f)
            foreach (float sign in new[] { -1f, 1f })
            {
                var at2 = new Vector2(sign * width * 0.42f, -height * 0.12f);
                var on = On(at2, 0.85f, depth * 0.72f);
                var face = (normal * 1.2f + x * sign * 0.5f - y * 0.3f).Normalized();
                var slant = (y + x * sign * 0.6f).Normalized();
                Disc(bone, color.Darkened(0.55f), on, face, slant, width * 0.08f * nostril, width * 0.17f * nostril, 6, lift: 0.03f, spot: false);
            }
        Bare = bare;
        // Negative: short fur round it, none only under it.
        BareSpots.Add(new Vector4(centre.X * Cm, centre.Y * Cm, centre.Z * Cm, -width * 0.7f * Cm));
    }

    /// <summary>
    /// A rounded puff (centimetres), a little faceted ball squashed to the radii given along the
    /// model's axes: a whisker pad, a chin. Half sunk in the face, it bulges out of it.
    /// </summary>
    public void Puff(int bone, Color color, Vector3 centre, Vector3 radii)
    {
        var points = new List<Vector3>();
        const int rings = 5, around = 9;
        points.Add(centre + new Vector3(0f, 0f, radii.Z));
        points.Add(centre - new Vector3(0f, 0f, radii.Z));
        for (int i = 1; i < rings; i++)
        {
            float lat = Mathf.Pi * i / rings;
            for (int k = 0; k < around; k++)
            {
                float lon = Mathf.Tau * (k + 0.5f * (i % 2)) / around;
                points.Add(centre + new Vector3(radii.X * Mathf.Sin(lat) * Mathf.Cos(lon), radii.Y * Mathf.Sin(lat) * Mathf.Sin(lon), radii.Z * Mathf.Cos(lat)));
            }
        }
        foreach (var (a, b, c) in Hull.Of(points)) Tri(bone, color, a, b, c, centre);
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
    /// A hollow ear: a three-sided pyramid whose front face (base[0], base[1], apex) is open, with a thin
    /// paper rim round a cavity that sinks <paramref name="depth"/> of the way toward base[2] (the back).
    /// </summary>
    public void Ear(int bone, Color color, Color cavity, Vector3 apex, Vector3[] baseRing, float rim = 0.22f, float depth = 0.55f)
    {
        var centre = (apex + baseRing[0] + baseRing[1] + baseRing[2]) / 4f;
        // The closed back: two side faces and the bottom against the head.
        Tri(bone, color, baseRing[1], baseRing[2], apex, centre);
        Tri(bone, color, baseRing[2], baseRing[0], apex, centre);
        Tri(bone, color, baseRing[0], baseRing[1], baseRing[2], centre);

        Vector3[] front = [baseRing[0], baseRing[1], apex];
        var middle = (front[0] + front[1] + front[2]) / 3f;
        var hollow = middle.Lerp(baseRing[2], depth);
        var behind = hollow + (hollow - middle).Normalized() * 3f;
        var inner = new Vector3[3];
        for (int k = 0; k < 3; k++) inner[k] = front[k].Lerp(middle, rim * 1.6f);
        for (int k = 0; k < 3; k++)
        {
            int n = (k + 1) % 3;
            Quad(bone, color, front[k], front[n], inner[n], inner[k], centre);
            bool bare = Bare;
            Bare = true;
            Tri(bone, cavity, inner[k], inner[n], hollow, behind);
            Bare = bare;
        }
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

        _shapes.Add((a, b, c));
        foreach (var p in new[] { a, b, c })
        {
            _vertices.Add(p * Cm);
            _normals.Add(normal);
            _colors.Add(color);
            _bones.AddRange([bone, 0, 0, 0]);
            _weights.AddRange([1f, 0f, 0f, 0f]);
            _fur.Add(Bare ? 0f : 1f);
        }
    }

    /// <summary>
    /// A whole surface (centimetres, counter-clockwise from outside) whose corners follow several bones:
    /// each triangle stays one flat facet with its own shade.
    /// </summary>
    public void Skinned(IReadOnlyList<Vector3> vertices, IReadOnlyList<int> triangles,
        IReadOnlyList<(int Bone, float Weight)[]> weights, Func<Vector3, Color> color)
    {
        for (int f = 0; f + 2 < triangles.Count; f += 3)
        {
            // Godot's front faces wind clockwise: a, c, b.
            int[] corner = [triangles[f], triangles[f + 2], triangles[f + 1]];
            var a = vertices[corner[0]];
            var b = vertices[corner[1]];
            var c = vertices[corner[2]];
            var cross = (b - a).Cross(c - a);
            if (cross.LengthSquared() < 1e-10f) continue;
            var normal = -cross.Normalized();
            var shade = color((a + b + c) / 3f);
            float h = Hash(_faces) - 0.5f, w = Hash(_faces + 7919) - 0.5f;
            shade = new Color(
                Mathf.Clamp(shade.R + h * Jitter + w * Jitter * 0.3f, 0f, 1f),
                Mathf.Clamp(shade.G + h * Jitter, 0f, 1f),
                Mathf.Clamp(shade.B + h * Jitter - w * Jitter * 0.3f, 0f, 1f));
            _faces++;
            _shapes.Add((a, b, c));
            foreach (int i in corner)
            {
                _vertices.Add(vertices[i] * Cm);
                _normals.Add(normal);
                _colors.Add(shade);
                _fur.Add(Bare ? 0f : 1f);
                var bw = weights[i];
                for (int k = 0; k < 4; k++)
                {
                    _bones.Add(k < bw.Length ? bw[k].Bone : 0);
                    _weights.Add(k < bw.Length ? bw[k].Weight : 0f);
                }
            }
        }
    }

    /// <summary>
    /// A whisker (centimetres): a thin tapering strand from <paramref name="root"/> along
    /// <paramref name="along"/>, bending down by <paramref name="droop"/> at the tip. Two crossed
    /// ribbons, each seen from both sides, so it shows from anywhere. Marked for the shader to colour.
    /// </summary>
    public void Whisker(int bone, Vector3 root, Vector3 along, float length, float width, float droop, int segments = 6)
    {
        along = along.Normalized();
        var across = along.Cross(Vector3.Up).Normalized();
        var up = across.Cross(along).Normalized();
        Vector3 At(float t) => root + along * (length * t) + Vector3.Down * (droop * t * t);
        float Half(float t) => width * 0.5f * (1f - 0.85f * t);
        int from = _vertices.Count;
        foreach (var side in new[] { up, across })
            for (int i = 0; i < segments; i++)
            {
                float t0 = (float)i / segments, t1 = (float)(i + 1) / segments;
                Vector3 a = At(t0) - side * Half(t0), b = At(t0) + side * Half(t0);
                Vector3 c = At(t1) + side * Half(t1), d = At(t1) - side * Half(t1);
                var normal = side.Cross(At(t1) - At(t0)).Normalized();
                var middle = (a + b + c + d) / 4f;
                foreach (var inside in new[] { middle - normal, middle + normal })
                {
                    Tri(bone, Colors.White, a, b, c, inside, jitter: false);
                    Tri(bone, Colors.White, a, c, d, inside, jitter: false);
                }
            }
        for (int i = from; i < _fur.Count; i++) _fur[i] = 2f;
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
        (arrays[(int)Mesh.ArrayType.Tangent], arrays[(int)Mesh.ArrayType.Custom0]) = FurData();
        var mesh = new ArrayMesh();
        var custom = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, null, null, custom);
        mesh.SurfaceSetMaterial(0, material);
        // Posed parts move far from their rest place: never cull the cat by its rest box.
        mesh.CustomAabb = new Aabb(new Vector3(-1f, -1f, -1f), new Vector3(2f, 2f, 2f));
        return mesh;
    }

    public int Triangles => _faces;

    /// <summary>
    /// For a fur shader, which grows the surface outward in shells. The tangent carries a smooth
    /// normal (the facets' own normals, averaged where corners meet, weighted by area), so the shells
    /// grow without opening at the folds; the tangent, unlike a custom value, turns with the bones.
    /// The custom value is the rest position (metres), where the strands are rooted so they stay put
    /// as the cat moves, and whether fur grows there.
    /// </summary>
    private (float[] Tangents, float[] Custom) FurData()
    {
        int count = _vertices.Count;
        var sums = new Dictionary<(int, int, int), Vector3>();
        (int, int, int) Key(Vector3 p) => (Mathf.RoundToInt(p.X * 2e4f), Mathf.RoundToInt(p.Y * 2e4f), Mathf.RoundToInt(p.Z * 2e4f));
        for (int i = 0; i + 2 < count; i += 3)
        {
            var area = (_vertices[i + 1] - _vertices[i]).Cross(_vertices[i + 2] - _vertices[i]).Length();
            for (int k = 0; k < 3; k++)
            {
                var key = Key(_vertices[i + k]);
                sums[key] = sums.GetValueOrDefault(key) + _normals[i + k] * area;
            }
        }
        var tangents = new float[count * 4];
        var custom = new float[count * 4];
        for (int i = 0; i < count; i++)
        {
            var smooth = sums[Key(_vertices[i])];
            smooth = smooth.LengthSquared() > 1e-16f ? smooth.Normalized() : _normals[i];
            // Never folded under its own facet: at least a little outward from it.
            if (smooth.Dot(_normals[i]) < 0.2f) smooth = _normals[i];
            (tangents[i * 4], tangents[i * 4 + 1], tangents[i * 4 + 2], tangents[i * 4 + 3]) = (smooth.X, smooth.Y, smooth.Z, 1f);
            var p = _vertices[i];
            (custom[i * 4], custom[i * 4 + 1], custom[i * 4 + 2], custom[i * 4 + 3]) = (p.X, p.Y, p.Z, _fur[i]);
        }
        return (tangents, custom);
    }

    /// <summary>Every vertex (metres, rest pose) with its bone: for measuring a pose.</summary>
    public IEnumerable<(Vector3 Position, int Bone)> Points()
    {
        for (int i = 0; i < _vertices.Count; i++) yield return (_vertices[i], _bones[i * 4]);
    }

    private static float Hash(int n)
    {
        uint x = (uint)n * 747796405u + 2891336453u;
        x = ((x >> (int)((x >> 28) + 4u)) ^ x) * 277803737u;
        x = (x >> 22) ^ x;
        return x / (float)uint.MaxValue;
    }
}
