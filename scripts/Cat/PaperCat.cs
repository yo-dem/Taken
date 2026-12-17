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
    private static readonly Color InnerEar = new(0.88f, 0.86f, 0.85f);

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
        ("tail.1", "tail.0", new(0f, 8.8f, -6.9f)),
        ("tail.2", "tail.1", new(0f, 8.8f, -8.4f)),
        ("tail.3", "tail.2", new(0f, 8.8f, -9.9f)),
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
        BuildBody(paper);
        BuildHead(paper);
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

    private void BuildBody(PaperMesh p)
    {
        // One drop-shaped profile from the rump to the chest, cut in two rigid pieces that share the
        // ring where the back bends: full and round behind, narrowing smoothly under the head.
        PaperMesh.Ring[] body =
        [
            new(new(0f, 6.9f, -5.9f), 2.0f, 2.0f),
            new(new(0f, 6.8f, -4.9f), 3.3f, 3.2f),
            new(new(0f, 6.7f, -3.1f), 3.6f, 3.45f),
            new(new(0f, 6.7f, -0.8f), 3.4f, 3.3f),
            new(new(0f, 6.8f, 1.4f), 3.0f, 3.1f),
            new(new(0f, 7.0f, 3.3f), 2.55f, 2.8f),
            new(new(0f, 7.3f, 4.8f), 1.9f, 2.2f),
        ];
        p.Loft(B("hips"), Paper, 8, body[..4], capBulge: 0.45f);
        p.Loft(B("spine"), Paper, 8, body[3..], capBulge: 0.3f);
        p.Loft(B("neck"), Paper, 8,
        [
            new(new(0f, 7.6f, 3.4f), 2.1f, 2.1f),
            new(new(0f, 9.4f, 5.0f), 2.0f, 2.0f),
        ]);

        foreach (var (s, side) in new[] { ("L", 1f), ("R", -1f) })
        {
            // Front legs: straight thick prisms from inside the chest, a small wedge of a paw.
            float x = FrontX * side;
            p.Loft(B("arm." + s), Paper, 6,
            [
                new(new(x, 7.0f, 2.9f), 1.45f, 1.6f),
                new(new(x, 5.0f, 3.1f), 1.35f, 1.45f),
                new(new(x, 3.2f, 3.2f), 1.25f, 1.35f),
            ]);
            p.Loft(B("forearm." + s), Paper, 6,
            [
                new(new(x, 3.6f, 3.2f), 1.25f, 1.3f),
                new(new(x, 0.9f, 3.3f), 1.15f, 1.2f),
            ]);
            p.Loft(B("hand." + s), Paper, 6,
            [
                new(new(x, 0.6f, 2.4f), 1.15f, 0.6f),
                new(new(x, 0.6f, 3.4f), 1.3f, 0.62f),
                new(new(x, 0.5f, 4.3f), 1.0f, 0.45f),
            ], capBulge: 0.6f);

            // Hind legs: a big haunch that bulges out of the rump, a short shin, a flat foot.
            float hx = HindX * side;
            p.Loft(B("thigh." + s), Paper, 6,
            [
                new(new(hx, 8.2f, -3.4f), 1.7f, 2.3f),
                new(new(hx, 6.2f, -3.0f), 2.1f, 2.7f),
                new(new(hx, 3.8f, -2.6f), 1.35f, 1.5f),
            ], capBulge: 0.5f);
            p.Loft(B("shin." + s), Paper, 6,
            [
                new(new(hx, 4.0f, -2.6f), 1.3f, 1.35f),
                new(new(hx, 1.0f, -3.3f), 1.15f, 1.2f),
            ]);
            p.Loft(B("foot." + s), Paper, 6,
            [
                new(new(hx, 0.6f, -4.1f), 1.15f, 0.6f),
                new(new(hx, 0.6f, -3.1f), 1.3f, 0.62f),
                new(new(hx, 0.5f, -2.2f), 1.0f, 0.45f),
            ], capBulge: 0.6f);
        }

        // The tail: short and thick at the root, four pieces narrowing to a point.
        float[] radius = [1.0f, 0.85f, 0.68f, 0.5f];
        for (int i = 0; i < radius.Length; i++)
        {
            float z = -5.4f - 1.5f * i;
            bool tip = i == radius.Length - 1;
            p.Loft(B("tail." + i), Paper, 6,
            [
                new(new(0f, 8.8f, z + 0.3f), radius[i], radius[i]),
                new(new(0f, 8.8f, z - 1.6f), radius[i] * 0.86f, radius[i] * 0.86f),
            ], capBulge: tip ? 2.6f : 0.2f);
        }
    }

    private void BuildHead(PaperMesh p)
    {
        int head = B("head");
        var c = HeadCentre;

        // A big round head, widest at the cheeks, the crown a little narrower, the face sloping to a
        // blunt point at the nose: rings from the back of the skull to the face.
        int first = p.Triangles;
        p.Loft(head, Paper, 10,
        [
            new(c + new Vector3(0f, 0.4f, -4.1f), 2.6f, 2.8f),
            new(c + new Vector3(0f, 0.3f, -2.8f), 4.3f, 4.3f),
            new(c + new Vector3(0f, 0.1f, -0.8f), 5.0f, 4.8f),
            new(c + new Vector3(0f, -0.3f, 1.4f), 5.1f, 4.5f),
            new(c + new Vector3(0f, -0.6f, 3.0f), 4.5f, 3.9f),
            new(c + new Vector3(0f, -0.9f, 3.9f), 3.1f, 2.7f),
        ], capBulge: 0.45f);
        int last = p.Triangles;

        // Eyes: tall black ovals laid on the face where rays from the front meet it; a nose under them.
        foreach (float side in new[] { 1f, -1f })
        {
            var from = c + new Vector3(2.05f * side, -0.5f, 12f);
            if (p.Project(from, new Vector3(-0.12f * side, 0f, -1f), first, last, out var at, out var normal))
                p.Disc(head, Ink, at, normal, Vector3.Up, 0.55f, 0.85f, 10, lift: 0.05f);
        }
        if (p.Project(c + new Vector3(0f, -2.3f, 12f), Vector3.Forward, first, last, out var nose, out var noseNormal))
            p.Disc(head, Nose, nose, noseNormal, Vector3.Down, 0.42f, 0.36f, 3, lift: 0.05f);

        // Ears: big three-sided pyramids on the head's top corners, the base running from the crown
        // down the side, the tip just over the crown; the front face a shade darker.
        foreach (var (e, side) in new[] { ("L", 1f), ("R", -1f) })
        {
            var apex = c + new Vector3(4.9f * side, 7.0f, 0.0f);
            Vector3[] baseRing =
            [
                c + new Vector3(5.2f * side, 1.0f, 0.9f),  // front, outer (down the side)
                c + new Vector3(1.2f * side, 4.9f, 0.7f),  // front, inner (on the crown)
                c + new Vector3(3.8f * side, 3.6f, -2.4f), // back
            ];
            p.Pyramid(B("ear." + e), Paper, apex, baseRing, InnerEar, frontFace: 0);
        }
    }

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
