using System.Collections.Generic;
using Godot;

namespace Taken.Cat;

/// <summary>
/// The papercraft kitten: a skeleton whose bones each carry one rigid faceted piece.
/// The model faces +Z, Y is up; sizes in centimetres. Kitten proportions, after the user's
/// reference pictures: a head as wide as the body is long, no visible neck, big ears on the
/// head's top corners, a short drop-shaped body (full round rump, narrowing to the chest, no
/// waist), short thick prism legs, a short thick tail ending in a point.
/// Bone rests are translations only, so every bone's local axes match the model's at rest:
/// X across the body (a rotation about X lifts or lowers), Y up, Z forward.
/// </summary>
public partial class PaperCat : Node3D
{
    private static readonly Color Paper = new(0.93f, 0.92f, 0.9f);
    private static readonly Color Ink = new(0.07f, 0.07f, 0.075f);
    private static readonly Color Nose = new(0.09f, 0.08f, 0.08f);
    private static readonly Color InnerEar = new(0.86f, 0.8f, 0.8f);

    private const float FrontX = 1.75f; // front legs' distance from the middle
    private const float HindX = 2.3f;   // hind legs'
    private static readonly Vector3 HeadCentre = new(0f, 11.6f, 5.9f);

    // Bone: name, parent, joint position at rest (cm, standing on all fours).
    private static readonly (string Name, string? Parent, Vector3 At)[] Bones =
    [
        ("root", null, Vector3.Zero),
        ("hips", "root", new(0f, 6.8f, -3.0f)),
        ("spine", "hips", new(0f, 6.8f, -0.8f)),
        ("neck", "spine", new(0f, 8.0f, 3.6f)),
        ("head", "neck", new(0f, 8.9f, 5.0f)),
        ("ear.L", "head", HeadCentre + new Vector3(3.4f, 3.4f, -0.4f)),
        ("ear.R", "head", HeadCentre + new Vector3(-3.4f, 3.4f, -0.4f)),
        ("arm.L", "spine", new(FrontX, 6.0f, 3.0f)),
        ("forearm.L", "arm.L", new(FrontX, 3.4f, 3.2f)),
        ("hand.L", "forearm.L", new(FrontX, 0.9f, 3.3f)),
        ("arm.R", "spine", new(-FrontX, 6.0f, 3.0f)),
        ("forearm.R", "arm.R", new(-FrontX, 3.4f, 3.2f)),
        ("hand.R", "forearm.R", new(-FrontX, 0.9f, 3.3f)),
        ("thigh.L", "hips", new(HindX, 7.0f, -3.0f)),
        ("shin.L", "thigh.L", new(HindX, 3.7f, -2.6f)),
        ("foot.L", "shin.L", new(HindX, 1.1f, -3.3f)),
        ("thigh.R", "hips", new(-HindX, 7.0f, -3.0f)),
        ("shin.R", "thigh.R", new(-HindX, 3.7f, -2.6f)),
        ("foot.R", "shin.R", new(-HindX, 1.1f, -3.3f)),
        ("tail.0", "hips", new(0f, 8.8f, -5.4f)),
        ("tail.1", "tail.0", new(0f, 8.8f, -7.3f)),
        ("tail.2", "tail.1", new(0f, 8.8f, -9.2f)),
        ("tail.3", "tail.2", new(0f, 8.8f, -11.1f)),
    ];

    private readonly Dictionary<string, int> _index = [];
    private Skeleton3D _skeleton = null!;

    public override void _Ready()
    {
        _skeleton = new Skeleton3D { Name = "Skeleton" };
        AddChild(_skeleton);
        var skin = new Skin();
        var rest = new Dictionary<string, Vector3>();
        foreach (var (name, parent, at) in Bones)
        {
            int i = _skeleton.AddBone(name);
            _index[name] = i;
            rest[name] = at;
            var local = parent is null ? at : at - rest[parent];
            if (parent is not null) _skeleton.SetBoneParent(i, _index[parent]);
            _skeleton.SetBoneRest(i, new Transform3D(Basis.Identity, local * PaperMesh.Cm));
            skin.AddNamedBind(name, new Transform3D(Basis.Identity, -at * PaperMesh.Cm));
        }
        _skeleton.ResetBonePoses();

        var paper = new PaperMesh();
        Sculpt(paper);
        var material = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true,
            VertexColorIsSrgb = true,
            Roughness = 0.9f,
            Metallic = 0f,
        };
        var mesh = new MeshInstance3D { Name = "Body", Mesh = paper.Build(material), Skin = skin };
        _skeleton.AddChild(mesh);
        mesh.Skeleton = mesh.GetPathTo(_skeleton);
        GD.Print($"PaperCat: {paper.Triangles} triangles, {Bones.Length} bones.");
        _paper = paper;
    }

    private PaperMesh? _paper;

    private int B(string name) => _index[name];

    /// <summary>
    /// For checking a pose: each bone's lowest and highest point (cm) in the posed model, and the
    /// whole cat's height. A paw on the floor reads 0.
    /// </summary>
    public string Measure()
    {
        if (_paper is null) return "";
        var low = new Dictionary<int, float>();
        var high = new Dictionary<int, float>();
        foreach (var (position, bone) in _paper.Points())
        {
            var rest = _skeleton.GetBoneGlobalRest(bone);
            var posed = _skeleton.GetBoneGlobalPose(bone) * (rest.AffineInverse() * position);
            float y = posed.Y / PaperMesh.Cm;
            low[bone] = low.TryGetValue(bone, out var l) ? Mathf.Min(l, y) : y;
            high[bone] = high.TryGetValue(bone, out var h) ? Mathf.Max(h, y) : y;
        }
        var text = new System.Text.StringBuilder();
        foreach (var (name, _, _) in Bones)
            if (low.TryGetValue(B(name), out var l))
                text.Append($"{name} {l:0.0}..{high[B(name)]:0.0}  ");
        return text.ToString();
    }

    /// <summary>
    /// The kitten sculpted as one soft volume (standing, at rest), its surface folded down to a few
    /// hundred large facets that follow the bones: the head, body, legs and tail flow into one another
    /// like a single sheet of paper, not parts stuck together.
    /// </summary>
    private void Sculpt(PaperMesh p)
    {
        var c = HeadCentre;
        var s = new Sculpture { Floor = 0f };
        Sculpture.Shape E(string bone, Vector3 centre, Vector3 radii) => new Sculpture.Ellipsoid(B(bone), centre, radii);
        Sculpture.Shape R(string bone, Vector3 a, Vector3 b, float ra, float rb) => new Sculpture.RoundCone(B(bone), a, b, ra, rb);

        // Body: a drop, the full round rump narrowing to the chest, the belly low.
        s.Add(E("hips", new(0f, 6.7f, -3.2f), new(3.8f, 3.8f, 3.3f)), 0f);
        s.Add(E("spine", new(0f, 6.3f, -0.4f), new(3.6f, 3.8f, 3.2f)), 2.5f);
        s.Add(E("spine", new(0f, 6.4f, 2.4f), new(3.1f, 3.6f, 2.8f)), 2.5f);
        s.Add(E("neck", new(0f, 8.8f, 4.2f), new(2.6f, 2.6f, 2.4f)), 2.0f);

        // Legs: thick out of the body, tapering to slim ankles, pointed paws.
        foreach (var (side, sign) in new[] { ("L", 1f), ("R", -1f) })
        {
            float x = FrontX * sign, hx = HindX * sign;
            s.Add(R("arm." + side, new(x, 6.4f, 2.8f), new(x, 3.4f, 3.2f), 1.75f, 1.25f), 1.5f);
            s.Add(R("forearm." + side, new(x, 3.4f, 3.2f), new(x, 0.9f, 3.3f), 1.25f, 0.8f), 0.6f);
            s.Add(R("hand." + side, new(x, 0.65f, 2.9f), new(x, 0.35f, 4.6f), 0.75f, 0.35f), 0.6f);
            s.Add(E("thigh." + side, new(hx, 6.0f, -3.2f), new(2.0f, 2.9f, 2.6f)), 1.5f);
            s.Add(R("shin." + side, new(hx, 4.0f, -2.7f), new(hx, 0.9f, -3.3f), 1.3f, 0.8f), 1.0f);
            s.Add(R("foot." + side, new(hx, 0.65f, -3.7f), new(hx, 0.35f, -1.9f), 0.75f, 0.35f), 0.6f);
        }

        // Tail: short and thick, narrowing to a point.
        float[] radius = [1.15f, 1.0f, 0.85f, 0.65f, 0.25f];
        for (int i = 0; i < 4; i++)
            s.Add(R("tail." + i, new(0f, 8.8f, -5.4f - 1.9f * i), new(0f, 8.8f, -7.3f - 1.9f * i), radius[i], radius[i + 1]),
                i == 0 ? 1.0f : 0.4f);

        // Head: a round skull and full cheeks, trimmed by flat planes like folded card: a flat crown
        // with bevelled corners, flat sides, a face folded down the middle, jaws slanting to the chin.
        int headBone = B("head");
        var skull = new Sculpture();
        skull.Add(E("head", c + new Vector3(0f, 0.6f, -0.6f), new(4.8f, 4.4f, 4.3f)), 0f);
        foreach (float sign in new[] { 1f, -1f })
            skull.Add(E("head", c + new Vector3(2.5f * sign, -1.3f, 0.8f), new(2.9f, 2.6f, 3.0f)), 1.5f);
        skull.Add(E("head", c + new Vector3(0f, -3.0f, 2.2f), new(1.8f, 1.3f, 1.6f)), 1.0f);
        Sculpture.Shape Cut(Vector3 at, Vector3 normal) => new Sculpture.Plane(headBone, c + at, normal);
        skull.Trim(Cut(new(0f, 4.3f, 0f), Vector3.Up), 0.25f);
        skull.Trim(Cut(new(0f, -3.9f, 0f), new(0f, -1f, 0.15f)), 0.25f);
        skull.Trim(Cut(new(0f, 0f, -4.4f), Vector3.Forward), 0.25f);
        skull.Trim(Cut(new(0f, 3.0f, -3.0f), new(0f, 0.7f, -0.7f)), 0.25f);
        foreach (float sign in new[] { 1f, -1f })
        {
            skull.Trim(Cut(new(0f, 0f, 3.7f), new(0.35f * sign, 0f, 1f)), 0.25f);
            skull.Trim(Cut(new(5.3f * sign, 0f, 0f), new(sign, 0f, 0f)), 0.25f);
            skull.Trim(Cut(new(4.0f * sign, 3.0f, 0f), new(0.7f * sign, 0.7f, 0f)), 0.25f);
            skull.Trim(Cut(new(3.6f * sign, -2.6f, 1.5f), new(0.55f * sign, -0.75f, 0.35f)), 0.25f);
        }
        s.Add(new Sculpture.Group(headBone, skull), 1.2f);

        // The muzzle standing out of the flat face: a ridge down the nose, two whisker pads, a small chin.
        s.Add(R("head", c + new Vector3(0f, -0.3f, 3.5f), c + new Vector3(0f, -1.45f, 4.35f), 0.55f, 0.5f), 0.5f);
        foreach (float sign in new[] { 1f, -1f })
            s.Add(E("head", c + new Vector3(0.8f * sign, -2.0f, 3.7f), new(1.05f, 0.85f, 0.9f)), 0.4f);
        s.Add(E("head", c + new Vector3(0f, -3.0f, 3.3f), new(0.8f, 0.55f, 0.7f)), 0.4f);

        // Ears: big pointed pyramids on the skull's top corners, hollowed out in front.
        var hollows = new List<Sculpture.Shape>();
        foreach (var (side, sign) in new[] { ("L", 1f), ("R", -1f) })
        {
            var apex = c + new Vector3(4.8f * sign, 7.2f, 0.3f);
            var outer = c + new Vector3(5.0f * sign, 1.2f, 1.0f);
            var inner = c + new Vector3(1.4f * sign, 4.6f, 0.8f);
            var back = c + new Vector3(3.9f * sign, 3.4f, -2.8f);
            s.Add(new Sculpture.Tetra(B("ear." + side), [apex, outer, inner, back]), 0.5f);
            var middle = (apex + outer + inner) / 3f;
            var forward = (middle - back).Normalized();
            var hollow = new Sculpture.Tetra(B("ear." + side),
            [
                apex.Lerp(middle, 0.3f) + forward * 1.5f,
                outer.Lerp(middle, 0.3f) + forward * 1.5f,
                inner.Lerp(middle, 0.3f) + forward * 1.5f,
                middle.Lerp(back, 0.5f),
            ]);
            s.Carve(hollow, 0.2f);
            hollows.Add(hollow);
        }

        var fine = Remesh.SurfaceNets(s.Distance, new Vector3(-8f, -0.6f, -14.5f), new Vector3(8f, 20f, 12f), 0.25f);
        var surface = Remesh.Simplify(fine, Facets);
        var weights = new List<(int, float)[]>();
        foreach (var v in surface.Vertices) weights.Add(s.Weights(v, 1.2f));
        int first = p.Triangles;
        p.Skinned(surface.Vertices, surface.Triangles, weights, at =>
        {
            foreach (var h in hollows)
                if (h.Distance(at) < 0.25f) return InnerEar;
            return Paper;
        });
        int last = p.Triangles;
        GD.Print($"PaperCat: surface {fine.Triangles.Count / 3} -> {surface.Triangles.Count / 3} triangles.");

        // Eyes: tall black ovals laid on the face where rays from the front meet it; the nose on the muzzle.
        int head = B("head");
        foreach (float sign in new[] { 1f, -1f })
        {
            var from = c + new Vector3(2.1f * sign, -0.2f, 12f);
            if (p.Project(from, new Vector3(-0.1f * sign, 0f, -1f), first, last, out var at, out var normal))
                p.Disc(head, Ink, at, normal, Vector3.Up, 0.62f, 1.0f, 12, lift: 0.06f);
        }
        if (p.Project(c + new Vector3(0f, -1.3f, 12f), Vector3.Forward, first, last, out var nose, out var noseNormal))
            p.Disc(head, Nose, nose, noseNormal, Vector3.Down, 0.55f, 0.42f, 3, lift: 0.06f);
    }

    /// <summary>How many facets the whole cat is folded into.</summary>
    private const int Facets = 560;

    /// <summary>
    /// Sets the skeleton to a pose: each bone's rotation (degrees about its X, Y, Z), joint position
    /// offsets (cm) from their rest places, and bones turned against the model's own axes.
    /// </summary>
    public void Apply(CatPose pose)
    {
        _skeleton.ResetBonePoses();
        foreach (var (name, euler) in pose.Rotations)
            _skeleton.SetBonePoseRotation(B(name), Quaternion.FromEuler(euler * (Mathf.Pi / 180f)));
        foreach (var (name, offset) in pose.Offsets)
        {
            int i = B(name);
            _skeleton.SetBonePosePosition(i, _skeleton.GetBoneRest(i).Origin + offset * PaperMesh.Cm);
        }
        // Level bones last: their parents' poses must be settled first.
        foreach (var (name, euler) in pose.Level ?? [])
        {
            int i = B(name);
            var wanted = Quaternion.FromEuler(euler * (Mathf.Pi / 180f));
            var parent = _skeleton.GetBoneGlobalPose(_skeleton.GetBoneParent(i)).Basis.GetRotationQuaternion();
            _skeleton.SetBonePoseRotation(i, parent.Inverse() * wanted);
        }
    }
}
