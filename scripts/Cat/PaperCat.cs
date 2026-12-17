using System.Collections.Generic;
using Godot;

namespace Taken.Cat;

/// <summary>
/// The papercraft kitten: a skeleton whose bones each carry one rigid faceted piece.
/// The model faces +Z, Y is up; sizes in centimetres (a kitten about 22 cm tall sitting).
/// Bone rests are translations only, so every bone's local axes match the model's at rest:
/// X across the body (a rotation about X lifts or lowers), Y up, Z forward.
/// </summary>
public partial class PaperCat : Node3D
{
    private static readonly Color Paper = new(0.93f, 0.915f, 0.885f);
    private static readonly Color Ink = new(0.05f, 0.045f, 0.05f);
    private static readonly Color Nose = new(0.16f, 0.11f, 0.11f);
    private static readonly Color InnerEar = new(0.86f, 0.8f, 0.78f);

    private const float FrontX = 2.4f;  // front legs' distance from the middle
    private const float HindX = 3.0f;   // hind legs'
    private const float HeadScale = 1.18f;
    private static readonly Vector3 HeadCentre = new(0f, 13.6f, 7.6f); // centre of the skull

    // Bone: name, parent, joint position at rest (cm, standing on all fours).
    private static readonly (string Name, string? Parent, Vector3 At)[] Bones =
    [
        ("root", null, Vector3.Zero),
        ("hips", "root", new(0f, 8.6f, -4.5f)),
        ("spine", "hips", new(0f, 8.6f, -1f)),
        ("neck", "spine", new(0f, 9.8f, 4.2f)),
        ("head", "neck", new(0f, 11.8f, 6.2f)),
        ("ear.L", "head", new(3.4f, 17.4f, 7.1f)),
        ("ear.R", "head", new(-3.4f, 17.4f, 7.1f)),
        ("arm.L", "spine", new(FrontX, 8.4f, 3.8f)),
        ("forearm.L", "arm.L", new(FrontX, 4.9f, 4.0f)),
        ("hand.L", "forearm.L", new(FrontX, 1.4f, 4.2f)),
        ("arm.R", "spine", new(-FrontX, 8.4f, 3.8f)),
        ("forearm.R", "arm.R", new(-FrontX, 4.9f, 4.0f)),
        ("hand.R", "forearm.R", new(-FrontX, 1.4f, 4.2f)),
        ("thigh.L", "hips", new(HindX, 8.2f, -4.2f)),
        ("shin.L", "thigh.L", new(HindX, 5.0f, -3.0f)),
        ("foot.L", "shin.L", new(HindX, 2.5f, -5.4f)),
        ("thigh.R", "hips", new(-HindX, 8.2f, -4.2f)),
        ("shin.R", "thigh.R", new(-HindX, 5.0f, -3.0f)),
        ("foot.R", "shin.R", new(-HindX, 2.5f, -5.4f)),
        ("tail.0", "hips", new(0f, 9.2f, -7.4f)),
        ("tail.1", "tail.0", new(0f, 9.2f, -10.2f)),
        ("tail.2", "tail.1", new(0f, 9.2f, -13.0f)),
        ("tail.3", "tail.2", new(0f, 9.2f, -15.8f)),
        ("tail.4", "tail.3", new(0f, 9.2f, -18.6f)),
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
    }

    private int B(string name) => _index[name];

    private void BuildBody(PaperMesh p)
    {
        // Pelvis and belly, then the chest: two rigid pieces that overlap where the back bends.
        p.Loft(B("hips"), Paper, 8,
        [
            new(new(0f, 9.0f, -7.6f), 2.0f, 2.0f),
            new(new(0f, 8.8f, -6.4f), 3.6f, 3.4f),
            new(new(0f, 8.5f, -4.0f), 4.1f, 3.7f),
            new(new(0f, 8.5f, -1.2f), 3.6f, 3.4f),
        ]);
        p.Loft(B("spine"), Paper, 8,
        [
            new(new(0f, 8.5f, -2.0f), 3.5f, 3.3f),
            new(new(0f, 8.7f, 0.8f), 3.4f, 3.5f),
            new(new(0f, 9.2f, 3.3f), 3.3f, 3.5f),
            new(new(0f, 10.0f, 5.0f), 2.6f, 2.7f),
        ]);
        p.Loft(B("neck"), Paper, 8,
        [
            new(new(0f, 9.8f, 4.0f), 2.5f, 2.5f),
            new(new(0f, 11.6f, 6.0f), 2.4f, 2.4f),
        ]);

        foreach (var (s, side) in new[] { ("L", 1f), ("R", -1f) })
        {
            float x = FrontX * side;
            p.Loft(B("arm." + s), Paper, 6,
            [
                new(new(x, 8.8f, 3.7f), 1.8f, 2.0f),
                new(new(x, 6.6f, 3.9f), 1.55f, 1.65f),
                new(new(x, 4.7f, 4.0f), 1.35f, 1.4f),
            ]);
            p.Loft(B("forearm." + s), Paper, 6,
            [
                new(new(x, 5.2f, 4.0f), 1.35f, 1.35f),
                new(new(x, 1.3f, 4.2f), 1.2f, 1.2f),
            ]);
            p.Loft(B("hand." + s), Paper, 6,
            [
                new(new(x, 0.75f, 3.5f), 1.1f, 0.75f),
                new(new(x, 0.8f, 4.6f), 1.35f, 0.9f),
                new(new(x, 0.7f, 5.6f), 1.1f, 0.65f),
            ], capBulge: 0.5f);

            float hx = HindX * side;
            p.Loft(B("thigh." + s), Paper, 6,
            [
                new(new(hx, 8.8f, -4.4f), 2.8f, 3.3f),
                new(new(hx, 6.6f, -3.7f), 2.4f, 2.7f),
                new(new(hx, 4.8f, -3.0f), 1.5f, 1.6f),
            ]);
            p.Loft(B("shin." + s), Paper, 6,
            [
                new(new(hx, 5.2f, -2.9f), 1.35f, 1.4f),
                new(new(hx, 2.4f, -5.3f), 1.1f, 1.15f),
            ]);
            p.Loft(B("foot." + s), Paper, 6,
            [
                new(new(hx, 2.7f, -5.6f), 1.1f, 1.1f),
                new(new(hx, 0.8f, -5.0f), 1.15f, 0.85f),
                new(new(hx, 0.75f, -3.8f), 1.35f, 0.9f),
                new(new(hx, 0.7f, -2.9f), 1.1f, 0.65f),
            ], capBulge: 0.5f);
        }

        // The tail: five pieces that thin toward a rounded tip.
        float[] radius = [1.2f, 1.1f, 1.0f, 0.9f, 0.8f];
        for (int i = 0; i < 5; i++)
        {
            float z = -7.4f - 2.8f * i;
            p.Loft(B("tail." + i), Paper, 6,
            [
                new(new(0f, 9.2f, z + 0.4f), radius[i], radius[i]),
                new(new(0f, 9.2f, z - 3.1f), radius[i] * 0.92f, radius[i] * 0.92f),
            ], capBulge: i == 4 ? 0.9f : 0.2f);
        }
    }

    private void BuildHead(PaperMesh p)
    {
        int head = B("head");
        var c = HeadCentre;
        const float s = HeadScale;

        // A broad, slightly flattened head, wider at the cheeks than at the crown: rings from back to face.
        p.Loft(head, Paper, 8,
        [
            new(c + s * new Vector3(0f, 0.3f, -4.0f), 2.6f * s, 2.4f * s),
            new(c + s * new Vector3(0f, 0.1f, -2.6f), 4.3f * s, 3.8f * s),
            new(c + s * new Vector3(0f, -0.1f, -0.6f), 4.9f * s, 4.1f * s),
            new(c + s * new Vector3(0f, -0.4f, 1.4f), 4.8f * s, 3.8f * s),
            new(c + s * new Vector3(0f, -0.5f, 2.9f), 4.0f * s, 3.0f * s),
        ], capBulge: 0.12f);

        // Muzzle: a small block under the eyes.
        p.Loft(head, Paper, 6,
        [
            new(c + s * new Vector3(0f, -1.7f, 2.8f), 1.6f * s, 1.0f * s),
            new(c + s * new Vector3(0f, -1.8f, 3.75f), 1.25f * s, 0.8f * s),
        ], capBulge: 0.15f);

        // Eyes: big black ovals on the face, turned a little outward; a small dark nose.
        foreach (float side in new[] { 1f, -1f })
        {
            var eye = c + s * new Vector3(1.95f * side, -0.2f, 3.2f);
            var normal = new Vector3(0.28f * side, 0.05f, 1f);
            p.Disc(head, Ink, eye, normal, Vector3.Up, 0.7f * s, 0.9f * s, 10, lift: 0.08f);
        }
        p.Disc(head, Nose, c + s * new Vector3(0f, -1.15f, 3.85f), new Vector3(0f, 0.35f, 1f), Vector3.Up,
            0.42f * s, 0.3f * s, 3, lift: 0.05f);

        // Ears: three-sided pyramids leaning out, their front face a shade darker.
        foreach (var (e, side) in new[] { ("L", 1f), ("R", -1f) })
        {
            var apex = c + s * new Vector3(3.9f * side, 7.0f, 0f);
            Vector3[] baseRing =
            [
                c + s * new Vector3(4.4f * side, 3.0f, 0.6f),  // front, outer
                c + s * new Vector3(1.3f * side, 4.0f, 0.3f),  // front, inner
                c + s * new Vector3(2.9f * side, 3.8f, -2.1f), // back
            ];
            p.Pyramid(B("ear." + e), Paper, apex, baseRing, InnerEar, frontFace: 0);
        }
    }

    /// <summary>
    /// Sets the skeleton to a pose: each bone's rotation (degrees about its X, Y, Z) and,
    /// optionally, a joint's position offset (cm) from its rest place. Bones not named rest.
    /// </summary>
    public void Apply(CatPose pose)
    {
        _skeleton.ResetBonePoses();
        foreach (var (name, euler) in pose.Rotations)
        {
            var radians = new Vector3(Mathf.DegToRad(euler.X), Mathf.DegToRad(euler.Y), Mathf.DegToRad(euler.Z));
            _skeleton.SetBonePoseRotation(B(name), Quaternion.FromEuler(radians));
        }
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
