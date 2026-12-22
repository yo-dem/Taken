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
    private static readonly Vector3 HeadRest = new(0f, 8.9f, 5.0f); // the head bone's joint

    // Bone: name, parent, joint position at rest (cm, standing on all fours).
    private static readonly (string Name, string? Parent, Vector3 At)[] Bones =
    [
        ("root", null, Vector3.Zero),
        ("hips", "root", new(0f, 6.8f, -3.0f)),
        ("spine", "hips", new(0f, 6.8f, -0.8f)),
        ("belly", "spine", new(0f, 3.0f, 0f)), // the belly's underside, drawn in when the cat sits
        ("neck", "spine", new(0f, 8.0f, 3.6f)),
        ("throat", "neck", new(0f, 8.0f, 3.6f)), // the neck's front, kept from swinging out when the nape tucks in
        ("head", "neck", new(0f, 8.9f, 5.0f)),
        ("ear.L", "head", HeadCentre + new Vector3(3.4f, 3.4f, -0.4f)),
        ("ear.R", "head", HeadCentre + new Vector3(-3.4f, 3.4f, -0.4f)),
        ("eye.L", "head", HeadCentre + new Vector3(2f, 0f, 4f)), // placed on the face by RebuildHead
        ("eye.R", "head", HeadCentre + new Vector3(-2f, 0f, 4f)),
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
        ("tail.1", "tail.0", new(0f, 8.8f, -7.8f)),
        ("tail.2", "tail.1", new(0f, 8.8f, -10.2f)),
        ("tail.3", "tail.2", new(0f, 8.8f, -12.6f)),
        ("haunch", "hips", new(0f, 6.7f, -3.2f)), // the rump's bulk, made fuller when the cat curls up
        ("rump", "haunch", new(0f, 3.5f, -4.5f)), // the rump's low back, let down to the floor when the cat curls up
    ];

    /// <summary>A bone's joint at rest (cm).</summary>
    internal static Vector3 Rest(string bone)
    {
        foreach (var b in Bones) if (b.Name == bone) return b.At;
        throw new KeyNotFoundException(bone);
    }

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

        _skin = skin;
        _material = new ShaderMaterial { Shader = new Shader { Code = PaperShader.Replace("//PATCHES", PatchCode) } };
        _headMaterial = new ShaderMaterial { Shader = _material.Shader }; // the same paper, its own fur
        RebuildBody();
        RebuildHead();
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
        text.Append("\njoints (cm):");
        foreach (var (name, _, _) in Bones)
        {
            var at = _skeleton.GetBoneGlobalPose(B(name)).Origin / PaperMesh.Cm;
            text.Append($"  {name} ({at.X:0.0}, {at.Y:0.0}, {at.Z:0.0})");
        }
        return text.ToString();
    }

    /// <summary>
    /// The kitten sculpted as one soft volume (standing, at rest), its surface folded down to a few
    /// hundred large facets that follow the bones: the head, body, legs and tail flow into one another
    /// like a single sheet of paper, not parts stuck together.
    /// </summary>
    private void Sculpt(PaperMesh p, Face f, float step = 0.25f, int facets = Facets)
    {
        var s = new Sculpture { Floor = 0f };
        Sculpture.Shape E(string bone, Vector3 centre, Vector3 radii) => new Sculpture.Ellipsoid(B(bone), centre, radii);
        Sculpture.Shape R(string bone, Vector3 a, Vector3 b, float ra, float rb) => new Sculpture.RoundCone(B(bone), a, b, ra, rb);

        // Body: a drop, the full round rump narrowing to the chest, the belly low.
        s.Add(E("hips", new(0f, 6.7f, -3.2f), new Vector3(3.8f, 3.8f, 3.3f) * f["rumpSize"]), 0f);
        s.Add(E("spine", new(0f, 6.3f - f["bellyDrop"], -0.4f),
            new(3.6f * f["bellyWidth"], 3.8f * f["bellyHeight"], 3.2f * f["bellyLength"])), 2.5f);
        s.Add(E("spine", new(0f, 6.4f - f["chestDrop"], 2.4f), new(3.1f * f["chestWidth"], 3.6f, 2.8f)), 2.5f);
        s.Add(E("neck", new(0f, 8.8f, 4.2f), new(2.6f, 2.6f, 2.4f)), 2.0f);

        // Legs: thick out of the body, tapering to slim ankles, small round paws.
        float arm = f["armThick"], ankle = f["armAnkle"], hand = f["handSize"], handLong = f["handLength"];
        float thigh = f["thighSize"], shin = f["shinThick"], foot = f["footSize"], footLong = f["footLength"];
        foreach (var (side, sign) in new[] { ("L", 1f), ("R", -1f) })
        {
            float x = (FrontX + f["armSpread"]) * sign, hx = (HindX + f["legSpread"]) * sign;
            s.Add(R("arm." + side, new(x, 6.4f, 2.8f), new(x, 3.4f, 3.2f), 1.75f * arm, 1.25f * Mathf.Lerp(arm, ankle, 0.5f)), 1.5f);
            s.Add(R("forearm." + side, new(x, 3.4f, 3.2f), new(x, 0.9f, 3.3f), 1.25f * Mathf.Lerp(arm, ankle, 0.5f), 0.8f * ankle), 0.6f);
            s.Add(R("hand." + side, new(x, 0.7f * hand, 2.9f), new(x, 0.6f * hand, 4.1f + handLong), 0.8f * hand, 0.68f * hand), 0.6f);
            s.Add(E("thigh." + side, new(hx, 6.0f, -3.2f), new Vector3(2.0f, 2.9f, 2.6f) * thigh), 1.5f);
            s.Add(R("shin." + side, new(hx, 4.0f, -2.7f), new(hx, 0.9f, -3.3f), 1.3f * shin, 0.8f * shin), 1.0f);
            s.Add(R("foot." + side, new(hx, 0.7f * foot, -3.7f), new(hx, 0.6f * foot, -2.4f + footLong), 0.8f * foot, 0.68f * foot), 0.6f);
        }

        // Tail: short and thick, narrowing to a point.
        float[] radius = [1.15f, 1.05f, 0.95f, 0.85f, 0.6f];
        for (int i = 0; i < 4; i++)
            s.Add(R("tail." + i, new(0f, 8.8f, -5.4f - 2.4f * i), new(0f, 8.8f, -7.8f - 2.4f * i), radius[i], radius[i + 1]),
                i == 0 ? 1.0f : 0.4f);

        var fine = Remesh.SurfaceNets(s.Distance, new Vector3(-8f, -0.6f, -16.8f), new Vector3(8f, 20f, 12f), step);
        var surface = Remesh.Simplify(fine, facets);
        var weights = new List<(int, float)[]>();
        foreach (var v in surface.Vertices) weights.Add(Throat(v, Seat(v, Haunch(Underside(v, s.Weights(v, 1.2f))))));
        p.Skinned(surface.Vertices, surface.Triangles, weights, _ => Paper);
        if (step <= 0.25f) GD.Print($"PaperCat: surface {fine.Triangles.Count / 3} -> {surface.Triangles.Count / 3} triangles.");
    }

    /// <summary>Hands the neck's hold on its front (the throat, under the chin) over to the throat bone.</summary>
    private (int Bone, float Weight)[] Throat(Vector3 v, (int Bone, float Weight)[] weights)
    {
        float share = Mathf.SmoothStep(3.4f, 4.8f, v.Z) * (1f - Mathf.SmoothStep(8.6f, 10f, v.Y));

        return Hand(weights, B("neck"), B("throat"), share);
    }

    /// <summary>Hands the spine's hold on the belly's underside over to the belly bone, more the lower the point.</summary>
    private (int Bone, float Weight)[] Underside(Vector3 v, (int Bone, float Weight)[] weights)
    {
        float share = 1f - Mathf.SmoothStep(2.8f, 4.8f, v.Y);
        return Hand(weights, B("spine"), B("belly"), share);
    }

    /// <summary>Hands all the hips' hold over to the haunch bone, which can make the rump fuller.</summary>
    private (int Bone, float Weight)[] Haunch((int Bone, float Weight)[] weights) => Hand(weights, B("hips"), B("haunch"), 1f);

    /// <summary>Hands the haunch's hold on the rump's low back over to the rump bone, more the lower and further back.</summary>
    private (int Bone, float Weight)[] Seat(Vector3 v, (int Bone, float Weight)[] weights)
    {
        float share = (1f - Mathf.SmoothStep(3.2f, 5.8f, v.Y)) * (1f - Mathf.SmoothStep(-3.4f, -1.0f, v.Z));
        return Hand(weights, B("haunch"), B("rump"), share);
    }

    /// <summary>Gives a share of one bone's hold on a point to another.</summary>
    private static (int Bone, float Weight)[] Hand((int Bone, float Weight)[] weights, int from, int to, float share)
    {
        if (share <= 0f) return weights;
        var all = new List<(int Bone, float Weight)>();
        foreach (var (bone, weight) in weights)
        {
            if (bone != from) all.Add((bone, weight));
            else
            {
                all.Add((to, weight * share));
                if (share < 1f) all.Add((from, weight * (1f - share)));
            }
        }
        all.Sort((a, b) => b.Weight.CompareTo(a.Weight));
        if (all.Count > 4) all.RemoveRange(4, all.Count - 4); // a corner follows at most four bones
        float sum = 0f;
        foreach (var (_, weight) in all) sum += weight;
        return all.ConvertAll(w => (w.Bone, w.Weight / sum)).ToArray();
    }

    /// <summary>
    /// The head as a papercraft solid: the card folded tight over a few pins (a convex hull), each pin
    /// placed by the face settings; eyes and nose laid on it, hollow pyramid ears on top. One rigid
    /// piece on the head bone, rebuilt whenever a setting changes.
    /// </summary>
    private void BuildHead(PaperMesh p, Face f)
    {
        var c = HeadCentre;
        float w = f["headWidth"], cw = f["crownWidth"], ch = f["crownHeight"], cd = f["chinDrop"];
        float chin = f["chinWidth"], jaw = f["jawWidth"], fd = f["faceDepth"], bd = f["backDepth"];
        float ny = f["noseHeight"], m = f["muzzle"], mw = f["muzzleWidth"];
        Vector3[] right =
        [
            new(0f, ch, fd * 0.35f),            // crown, front
            new(0f, ch * 0.92f, -bd * 0.55f),   // crown, back
            new(cw, ch * 0.95f, 0f),            // crown corner
            new(0f, ch * 0.55f, fd),            // forehead
            new(w * 0.55f, ch * 0.5f, fd * 0.9f),
            new(w * 0.95f, ch * 0.35f, fd * 0.25f), // temple
            new(w, -0.3f, fd * 0.35f),          // cheekbone, the widest
            new(w * 0.72f, -0.4f, fd * 0.85f),  // the face's side edge
            new(f["eyeSpacing"] * 0.45f, 0.7f, fd * 0.97f), // brow, between the eyes: a fold down the nose
            new(w * 0.85f, -1.5f, fd * 0.68f),  // mid cheek: a fold from the eye to the jaw
            new(jaw, -cd * 0.6f, fd * 0.6f),    // cheek, low
            new(jaw * 0.95f, -cd * 0.55f, -bd * 0.4f),
            new(chin, -cd, fd * 0.55f),         // chin corner
            new(0f, -cd * 1.02f, fd * 0.6f),    // chin
            new(0f, -cd * 0.85f, -bd * 0.3f),   // under the jaw
            new(0f, ch * 0.2f, -bd),            // back of the head
            new(w * 0.75f, ch * 0.15f, -bd * 0.85f),
            new(w * 0.5f, -cd * 0.3f, -bd * 0.8f),
            new(0f, ny + 0.15f, fd + m),        // muzzle: top, under the nose
            new(mw, ny - 0.6f, fd * 0.95f + m * 0.7f), // whisker pad
            new(0f, ny - 1.1f, fd * 0.95f + m * 0.7f), // mouth
        ];
        var points = new List<Vector3>();
        foreach (var r in right)
        {
            points.Add(c + r);
            if (r.X > 0f) points.Add(c + new Vector3(-r.X, r.Y, r.Z));
        }
        int head = B("head");
        var centre = c + new Vector3(0f, 0f, 0f);
        int first = p.Triangles;
        foreach (var (a, b, t) in Hull.Of(points)) p.Tri(head, Paper, a, b, t, centre);
        int last = p.Triangles;

        // Eyes: upright black ovals where rays from the front meet the face; the nose under them.
        // Each eye on its own bone, set at the eye's centre, so a blink can squash it.
        foreach (var (side, sign) in new[] { ("L", 1f), ("R", -1f) })
        {
            var from = c + new Vector3(f["eyeSpacing"] * sign, f["eyeHeight"], 12f);
            if (!p.Project(from, Vector3.Forward, first, last, out var at, out var normal)) continue;
            int eye = B("eye." + side);
            var local = (at - HeadRest) * PaperMesh.Cm;
            _skeleton.SetBoneRest(eye, new Transform3D(Basis.Identity, local));
            _skeleton.SetBonePosePosition(eye, local);
            _skin.SetBindPose(eye, new Transform3D(Basis.Identity, -at * PaperMesh.Cm));
            p.Disc(eye, Ink, at, normal, Vector3.Up, f["eyeWidth"], f["eyeTall"], 12, lift: 0.04f);
        }
        float ns = f["noseSize"];
        var noseColour = new Color(f["noseColorR"], f["noseColorG"], f["noseColorB"]);
        if (p.Project(c + new Vector3(0f, ny, 12f), Vector3.Forward, first, last, out var nose, out var noseNormal))
            p.Nose(head, noseColour, nose, noseNormal, ns, ns * 0.8f, f["noseDepth"], f["noseRound"], f["noseTop"], f["noseNostril"]);

        // The muzzle, as on a soft toy: two stuffed pads under the nose, side by side (the groove
        // between them runs down from the nose's point), the whiskers set in them; a small chin
        // below, further back. Their fur is short.
        float noseTip = ny - ns * 0.8f * 0.85f;
        int pads = p.Triangles;
        float padX = f["padSize"], padY = f["padTall"];
        if (padX > 0.01f)
            foreach (float sign in new[] { 1f, -1f })
                if (p.Project(c + new Vector3(f["padSpread"] * sign, noseTip - f["padDrop"], 12f), Vector3.Forward, first, last, out var on, out _))
                {
                    p.Puff(head, Paper, on, new Vector3(padX, padY, Mathf.Max(f["padPuff"], 0.05f)));
                    p.ShortSpots.Add(new Vector4(on.X * PaperMesh.Cm, on.Y * PaperMesh.Cm, on.Z * PaperMesh.Cm, padX * PaperMesh.Cm));
                }
        int padsEnd = p.Triangles;
        float chinR = f["chinSize"];
        if (chinR > 0.01f && p.Project(c + new Vector3(0f, noseTip - f["padDrop"] - padY - f["chinGap"] - chinR * 0.4f, 12f), Vector3.Forward, first, last, out var chinAt, out _))
        {
            chinAt += Vector3.Back * (-chinR * 0.25f); // set back
            p.Puff(head, Paper, chinAt, new Vector3(chinR, chinR * 0.7f, chinR * 0.6f));
            p.ShortSpots.Add(new Vector4(chinAt.X * PaperMesh.Cm, chinAt.Y * PaperMesh.Cm, chinAt.Z * PaperMesh.Cm, chinR * PaperMesh.Cm));
        }

        // The mouth: no line, only a little shade on the muzzle under the nose's point, in the shader.
        _mouthAt = p.Project(c + new Vector3(0f, ny - ns * 0.8f * 0.85f - f["mouthDrop"], 12f), Vector3.Forward, first, last, out var mouth, out _)
            ? mouth * PaperMesh.Cm : new Vector3(0f, -100f, 0f);

        // Whiskers: a fan each side of the muzzle, rooted beside and under the nose, reaching out
        // sideways and a little forward, bending down toward the tips.
        int whiskers = Mathf.RoundToInt(f["whiskerCount"]);
        foreach (float sign in new[] { 1f, -1f })
        {
            var from = c + new Vector3(f["whiskerSide"] * sign, ny - f["whiskerDown"], 12f);
            if (whiskers <= 0) continue;
            if (!p.Project(from, Vector3.Forward, pads, padsEnd, out var root, out _)
                && !p.Project(from, Vector3.Forward, first, last, out root, out _)) continue;
            for (int k = 0; k < whiskers; k++)
            {
                float rise = (k - (whiskers - 1) * 0.5f) * f["whiskerSpread"];
                var along = new Basis(Vector3.Up, Mathf.DegToRad(-f["whiskerForward"] * sign))
                    * new Basis(Vector3.Back, Mathf.DegToRad(rise * sign)) * new Vector3(sign, 0f, 0f);
                // Rooted a little apart, one above another, as the fan's own angle sets them.
                var at = root + new Vector3(0f, rise * 0.012f, 0f) - along * 0.05f;
                p.Whisker(head, at, along, f["whiskerLength"], f["whiskerWidth"], f["whiskerDroop"]);
            }
        }

        // Ears: hollow pyramids on the crown's corners, every corner of them set by the face settings.
        float spread = f["earSpread"], size = f["earSize"], width = f["earBase"], tilt = f["earTilt"];
        float slope = f["earSlope"], front = f["earForward"];
        foreach (var (side, sign) in new[] { ("L", 1f), ("R", -1f) })
        {
            // The base: a front edge sloping from the crown down the side, and a point behind it.
            var mid = c + new Vector3(spread * sign, ch * 0.99f - width * slope * 0.5f + f["earHeight"], front);
            var inner = mid + new Vector3(-width * 0.5f * sign, width * slope * 0.5f, 0f);
            var outer = mid + new Vector3(width * 0.5f * sign, -width * slope * 0.5f, 0f);
            var back = c + new Vector3((spread + f["earBackOut"]) * sign, ch - 0.3f + f["earBackHeight"], front - f["earDepth"]);
            var apex = mid + new Vector3(tilt * size * 0.6f * sign, size, -0.2f + f["earLean"]);

            // Turned outward about the upright through the base's middle.
            var twist = new Basis(Vector3.Up, Mathf.DegToRad(f["earTwist"] * sign));
            Vector3 Turn(Vector3 at) => mid + twist * (at - mid);
            (inner, outer, back, apex) = (Turn(inner), Turn(outer), Turn(back), Turn(apex));

            // The ear turns about the middle of its base, on the skull, so it never lifts off it.
            int ear = B("ear." + side);
            var pivot = (inner + outer + back) / 3f;
            var local = (pivot - HeadRest) * PaperMesh.Cm;
            _skeleton.SetBoneRest(ear, new Transform3D(Basis.Identity, local));
            _skeleton.SetBonePosePosition(ear, local);
            _skin.SetBindPose(ear, new Transform3D(Basis.Identity, -pivot * PaperMesh.Cm));

            // The base sinks into the head, like a tab glued inside: down, and a little inward.
            var sink = new Vector3(-f["earSinkIn"] * sign, -f["earSink"], 0f);
            p.Ear(ear, Paper, InnerEar, apex, [outer + sink, inner + sink, back + sink], f["earRim"], f["earHollow"]);
        }
    }

    /// <summary>The face settings in use; change them and call <see cref="RebuildHead"/>.</summary>
    public Face Face { get; private set; } = Face.Load();

    private MeshInstance3D? _head;
    private Skin _skin = null!;
    private ShaderMaterial _material = null!;

    // The paper: each facet its own colour, given as sRGB. (Godot's own "vertex colour is sRGB" turns
    // a skinned mesh black once it is away from the world's origin, so the conversion is done here.)
    // Patches: a second colour over the coat, where a smooth noise in the rest position (so they
    // stay put on the cat as it moves) rises above a level; the same in the paper and in the fur.
    private const string PatchCode = """
        uniform vec3 coat = vec3(1.0);       // the fur's colour, over the paper (white: as it is)
        uniform vec3 patch_colour = vec3(0.1);
        uniform float patch_cover = 0.0;     // 0 none, 1 all over
        uniform float patch_size = 0.04;     // metres
        uniform float patch_soft = 0.1;
        uniform float patch_detail = 0.35;
        uniform vec3 patch_seed = vec3(0.0);
        uniform vec3 mouth_at = vec3(0.0, -100.0, 0.0); // the mouth's shade: where (rest, metres),
        uniform vec2 mouth_size = vec2(0.006, 0.0035);  // how wide and tall (half, metres)
        uniform float mouth_shade = 0.0;                // and how dark
        float vhash(vec3 p) {
            p = fract(p * vec3(0.1031, 0.1030, 0.0973));
            p += dot(p, p.yxz + 33.33);
            return fract((p.x + p.y) * p.z);
        }
        float vnoise(vec3 p) {
            vec3 i = floor(p);
            vec3 f = fract(p);
            f = f * f * (3.0 - 2.0 * f);
            return mix(mix(mix(vhash(i), vhash(i + vec3(1, 0, 0)), f.x), mix(vhash(i + vec3(0, 1, 0)), vhash(i + vec3(1, 1, 0)), f.x), f.y),
                       mix(mix(vhash(i + vec3(0, 0, 1)), vhash(i + vec3(1, 0, 1)), f.x), mix(vhash(i + vec3(0, 1, 1)), vhash(i + vec3(1, 1, 1)), f.x), f.y), f.z);
        }
        vec3 coat_at(vec3 rest) {
            if (patch_cover <= 0.0) return coat;
            vec3 p = rest / patch_size + patch_seed;
            float n = mix(vnoise(p), 0.6 * vnoise(p) + 0.4 * vnoise(p * 3.1 + 11.7), patch_detail);
            float level = 1.0 - patch_cover;
            float soft = patch_soft * 0.25 + 0.005;
            return mix(coat, patch_colour, smoothstep(level - soft, level + soft, n));
        }
        float mouth_dark(vec3 rest) {
            vec3 d = rest - mouth_at;
            float e = length(vec2(d.x / mouth_size.x, d.y / mouth_size.y));
            float near = 1.0 - smoothstep(mouth_size.x, mouth_size.x * 2.0, abs(d.z)); // the muzzle's front only
            return mouth_shade * (1.0 - smoothstep(0.2, 1.0, e)) * near;
        }
        vec3 coat_shaded(vec3 rest) { return coat_at(rest) * (1.0 - mouth_dark(rest)); }
        """;

    private const string PaperShader = """
        shader_type spatial;
        render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;
        //PATCHES
        uniform vec3 whisker = vec3(0.3);
        varying vec3 paper;
        varying vec3 rest;
        varying float mark;                  // 0 bare (eyes, nose), 1 fur, 2 whisker
        void vertex() {
            vec3 c = COLOR.rgb;
            paper = mix(pow((c + vec3(0.055)) * (1.0 / (1.0 + 0.055)), vec3(2.4)), c * (1.0 / 12.92), lessThan(c, vec3(0.04045)));
            mark = CUSTOM0.w;
            rest = CUSTOM0.xyz;
        }
        void fragment() {
            ALBEDO = mark > 1.5 ? whisker : paper * mix(vec3(1.0), coat_shaded(rest), clamp(mark, 0.0, 1.0));
            METALLIC = 0.0;
            SPECULAR = 0.5;
            ROUGHNESS = 0.9;
        }
        """;

    // Fur, as shells: the whole cat drawn again a few times, each a little further out along its
    // smooth normal, keeping only the dots where a strand passes. The strands are rooted in the rest
    // position, so they stay put on the paper as it moves; nearer the tip, thinner, so they taper.
    // (An experiment: with no fur the cat is drawn exactly as before.)
    private const string FurShader = """
        shader_type spatial;
        render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;
        uniform float shell;          // 0 at the skin, 1 at the tips
        uniform float fur_length;     // metres
        uniform float density;        // strands per metre
        uniform float thick;
        uniform float taper;
        uniform float uneven;
        uniform float root;
        uniform float tip;
        uniform float droop;
        uniform float back;
        uniform vec4 bare[8];         // eyes and nose: no fur on them or close round them
        uniform float clear;          // how far round them (metres)
        uniform float nose_short = 0.3; // round the nose, how long the fur is (of its length)
        uniform vec4 puffs[4];          // whisker pads and chin: short fur on them
        uniform float puff_short = 0.3;
        //PATCHES
        varying vec3 paper;
        varying vec3 rooted;
        varying float grows;
        void vertex() {
            vec3 c = COLOR.rgb;
            paper = mix(pow((c + vec3(0.055)) * (1.0 / (1.0 + 0.055)), vec3(2.4)), c * (1.0 / 12.92), lessThan(c, vec3(0.04045)));
            rooted = CUSTOM0.xyz;
            grows = CUSTOM0.w;
            vec3 out_ = normalize(TANGENT);
            grows = grows > 0.5 && grows < 1.5 ? 1.0 : 0.0; // whiskers grow none
            float h = shell * fur_length * grows;
            // Out along the smooth normal; the tip bends down and back (the model faces +Z) as it grows.
            VERTEX += out_ * h;
            VERTEX += (vec3(0.0, -droop, -back) * fur_length) * shell * shell * grows;
        }
        float hash(vec3 p) {
            p = fract(p * vec3(0.1031, 0.1030, 0.0973));
            p += dot(p, p.yxz + 33.33);
            return fract((p.x + p.y) * p.z);
        }
        void fragment() {
            if (grows < 0.5) discard;
            vec3 q = rooted * density;
            vec3 cell = floor(q);
            vec3 f = fract(q) - 0.5;
            // Each strand somewhere in its cell, of its own length.
            vec3 at = vec3(hash(cell), hash(cell + 17.0), hash(cell + 41.0)) - 0.5;
            float reach = 1.0 - uneven * hash(cell + 73.0);
            // The eyes (a radius given as positive): none on them or close round them. The nose
            // (negative): none under it, and short round it, growing to full length further off.
            for (int i = 0; i < 8; i++)
            {
                float far = distance(rooted, bare[i].xyz), r = abs(bare[i].w);
                if (bare[i].w > 0.0 && far < r + clear) discard;
                if (bare[i].w < 0.0)
                {
                    if (far < r) discard;
                    reach *= mix(nose_short, 1.0, smoothstep(r, r * 2.6, far));
                }
            }
            for (int i = 0; i < 4; i++)
                if (puffs[i].w > 0.0)
                    reach *= mix(puff_short, 1.0, smoothstep(puffs[i].w * 0.9, puffs[i].w * 1.8, distance(rooted, puffs[i].xyz)));
            if (shell > reach) discard;
            float r = thick * 0.5 * (1.0 - taper * shell / reach);
            // Measured across the surface, not through it: every strand the same round dot wherever the
            // paper cuts its cell (no moire of bigger and smaller dots).
            vec3 n = normalize(cross(dFdx(rooted), dFdy(rooted)));
            vec3 d = f - at * 0.7;
            d -= n * dot(d, n);
            if (length(d) > r) discard;
            // Darker toward the root, as the fur shades itself; short fur hardly at all (there is little above it).
            ALBEDO = paper * coat_shaded(rooted) * mix(root, 1.0, max(shell, 1.0 - reach)) * (1.0 + tip * shell);
            METALLIC = 0.0;
            SPECULAR = 0.5;
            ROUGHNESS = 0.9;
        }
        """;

    private readonly System.Collections.Generic.List<ShaderMaterial> _shells = [], _headShells = [];
    private ShaderMaterial _headMaterial = null!;

    /// <summary>
    /// How much of the cat is drawn: 1 all of it; lower, a ghost of it (a camera close behind it, looking up,
    /// sees past it): its faces nearly clear, the edges of its paper facets drawn, darker, and no fur.
    /// </summary>
    public float Fade = 1f;

    private ShaderMaterial? _ghost;

    // The ghost, as Roads draws its trees when they hide the player: first the cat's depth alone (so of
    // the whole cat only the surface nearest is coloured, no faces behind showing through), then, on
    // that, its colour: the faces nearly clear, the edges marked. Each corner of a triangle is told
    // apart by its vertex number (the paper's triangles share no vertices), for how near an edge a
    // point of it is.
    private const string GhostDepthShader = """
        shader_type spatial;
        render_mode blend_mix, depth_draw_always, cull_back, unshaded;
        void fragment() { ALBEDO = vec3(0.0); ALPHA = 0.0; }
        """;

    private ShaderMaterial Ghost()
    {
        if (_ghost is not null) return _ghost;
        string code = PaperShader.Replace("//PATCHES", PatchCode)
            .Replace("render_mode blend_mix, depth_draw_opaque,", "render_mode blend_mix, depth_draw_never, depth_test_disabled_never_mind,")
            .Replace("varying float mark;", "varying float mark;\n        varying vec3 corner;\n        uniform float fade = 1.0;")
            .Replace("rest = CUSTOM0.xyz;", "rest = CUSTOM0.xyz;\n            int k = VERTEX_ID % 3;\n            corner = vec3(k == 0 ? 1.0 : 0.0, k == 1 ? 1.0 : 0.0, k == 2 ? 1.0 : 0.0);")
            .Replace("ROUGHNESS = 0.9;", """
                ROUGHNESS = 0.9;
                            vec3 near_edge = smoothstep(vec3(0.0), fwidth(corner) * 1.4, corner);
                            float edge = 1.0 - min(min(near_edge.x, near_edge.y), near_edge.z);
                            ALBEDO = mix(ALBEDO, ALBEDO * 0.55, edge);
                            ALPHA = mix(mix(0.12, 0.95, edge), 1.0, fade);
                """)
            .Replace(" depth_test_disabled_never_mind,", "");
        var colour = new ShaderMaterial { Shader = new Shader { Code = code }, RenderPriority = 1 };
        _ghost = new ShaderMaterial { Shader = new Shader { Code = GhostDepthShader }, NextPass = colour };
        return _ghost;
    }

    /// <summary>Every frame: the cat drawn whole, or its ghost (see <see cref="Fade"/>).</summary>
    private void UpdateGhost(Color coat)
    {
        Material? over = null;
        if (Fade < 0.99f)
        {
            var depth = Ghost();
            var colour = (ShaderMaterial)depth.NextPass;
            Coat(colour, coat);
            colour.SetShaderParameter("fade", Mathf.Clamp(Fade, 0f, 1f));
            over = depth;
        }
        if (_body is not null) _body.MaterialOverride = over;
        if (_head is not null) _head.MaterialOverride = over;
    }
    private Shader? _furShader;
    private Vector4[] _bare = new Vector4[8];
    private Vector4[] _puffs = new Vector4[4];
    private Vector3 _mouthAt = new(0f, -100f, 0f); // rest position (metres) of the mouth's shade

    /// <summary>
    /// Every frame: the fur follows the sliders, the body's and the face's each with their own
    /// (no shells at all with no length); its colour, and the whiskers'.
    /// </summary>
    private void UpdateFur()
    {
        if (_material is null) return;
        var coat = new Color(Face["furColorR"], Face["furColorG"], Face["furColorB"]);
        var whisker = new Color(Face["whiskerColorR"], Face["whiskerColorG"], Face["whiskerColorB"]);
        foreach (var m in new[] { _material, _headMaterial })
        {
            Coat(m, coat);
            m.SetShaderParameter("whisker", whisker.SrgbToLinear());
        }
        Shells(_material, _shells, "fur", new Vector4[8], new Vector4[4], coat);
        Shells(_headMaterial, _headShells, "furFace", _bare, _puffs, coat);
        UpdateGhost(coat);
    }

    private void Shells(ShaderMaterial skin, System.Collections.Generic.List<ShaderMaterial> shells, string prefix, Vector4[] bare, Vector4[] puffs, Color coat)
    {
        float length = Face[prefix + "Length"];
        int count = length <= 0.001f ? 0 : Mathf.Clamp(Mathf.RoundToInt(Face["furShells"]), 1, 64);
        if (count != shells.Count)
        {
            _furShader ??= new Shader { Code = FurShader.Replace("//PATCHES", PatchCode) };
            shells.Clear();
            for (int i = 0; i < count; i++)
                shells.Add(new ShaderMaterial { Shader = _furShader, RenderPriority = i + 1 });
            for (int i = 0; i < count; i++) shells[i].NextPass = i + 1 < count ? shells[i + 1] : null;
            skin.NextPass = count > 0 ? shells[0] : null;
        }
        for (int i = 0; i < count; i++)
        {
            var m = shells[i];
            m.SetShaderParameter("shell", (i + 1f) / count);
            m.SetShaderParameter("fur_length", length * PaperMesh.Cm);
            m.SetShaderParameter("density", Face[prefix + "Density"] / PaperMesh.Cm);
            m.SetShaderParameter("thick", Face[prefix + "Thick"]);
            m.SetShaderParameter("uneven", Face[prefix + "Uneven"]);
            m.SetShaderParameter("droop", Face[prefix + "Droop"]);
            m.SetShaderParameter("back", Face[prefix + "Back"]);
            m.SetShaderParameter("taper", Face["furTaper"]);
            m.SetShaderParameter("root", Face["furRoot"]);
            m.SetShaderParameter("tip", Face["furTip"]);
            m.SetShaderParameter("bare", bare);
            m.SetShaderParameter("clear", Face["furClear"] * PaperMesh.Cm);
            m.SetShaderParameter("nose_short", Face["furNoseShort"]);
            m.SetShaderParameter("puffs", puffs);
            m.SetShaderParameter("puff_short", Face["furPadShort"]);
            Coat(m, coat);
        }
    }

    /// <summary>The coat's colour and its patches, the same on the paper and in every shell.</summary>
    private void Coat(ShaderMaterial m, Color coat)
    {
        float seed = Face["patchSeed"];
        m.SetShaderParameter("coat", coat.SrgbToLinear());
        m.SetShaderParameter("patch_colour", new Color(Face["patchColorR"], Face["patchColorG"], Face["patchColorB"]).SrgbToLinear());
        m.SetShaderParameter("patch_cover", Face["patchCover"]);
        m.SetShaderParameter("patch_size", Face["patchSize"] * PaperMesh.Cm);
        m.SetShaderParameter("patch_soft", Face["patchSoft"]);
        m.SetShaderParameter("patch_detail", Face["patchDetail"]);
        m.SetShaderParameter("patch_seed", new Vector3(seed * 1.73f, seed * 2.31f, seed * 3.17f));
        m.SetShaderParameter("mouth_at", _mouthAt);
        m.SetShaderParameter("mouth_size", new Vector2(Face["mouthWidth"], Face["mouthTall"]) * (0.5f * PaperMesh.Cm));
        m.SetShaderParameter("mouth_shade", Face["mouthShade"]);
    }

    /// <summary>Sculpts the body again from the current settings, now (about a second).</summary>
    public void RebuildBody() => ShowBody(SculptBody(Face, preview: false));

    /// <summary>
    /// Sculpts the body again on another thread, so the viewer stays smooth. A preview is coarser
    /// and quick, for while a slider is being dragged. Requests made while one is running wait, and
    /// only the latest is done.
    /// </summary>
    public void RequestBody(bool preview)
    {
        _wanted = (Face.Copy(), preview);
        if (_sculpting is null) StartBody();
    }

    private (Face Face, bool Preview)? _wanted;
    private System.Threading.Tasks.Task<PaperMesh>? _sculpting;

    private void StartBody()
    {
        if (_wanted is not { } want) return;
        _wanted = null;
        _sculpting = System.Threading.Tasks.Task.Run(() => SculptBody(want.Face, want.Preview));
    }

    /// <summary>Called every frame: shows a body sculpted in the background, and starts the next.</summary>
    private void PollBody()
    {
        if (_sculpting is not { IsCompleted: true } done) return;
        _sculpting = null;
        if (done.IsCompletedSuccessfully) ShowBody(done.Result);
        else GD.PushError($"PaperCat: sculpting failed: {done.Exception}");
        StartBody();
    }

    private PaperMesh SculptBody(Face face, bool preview)
    {
        var paper = new PaperMesh();
        if (preview) Sculpt(paper, face, step: 0.5f, facets: 400);
        else Sculpt(paper, face);
        return paper;
    }

    private void ShowBody(PaperMesh paper)
    {
        _body?.QueueFree();
        _body = new MeshInstance3D { Name = "Body", Mesh = paper.Build(_material), Skin = _skin };
        _skeleton.AddChild(_body);
        _body.Skeleton = _body.GetPathTo(_skeleton);
        _paper = paper;
    }

    private MeshInstance3D? _body;

    /// <summary>Rebuilds the head (and ears) from the current face settings.</summary>
    public void RebuildHead()
    {
        var paper = new PaperMesh();
        BuildHead(paper, Face);
        _puffs = new Vector4[4];
        for (int i = 0; i < paper.ShortSpots.Count && i < 4; i++) _puffs[i] = paper.ShortSpots[i];
        _bare = new Vector4[8];
        for (int i = 0; i < paper.BareSpots.Count && i < 8; i++) _bare[i] = paper.BareSpots[i];
        _head?.QueueFree();
        _head = new MeshInstance3D { Name = "Head", Mesh = paper.Build(_headMaterial), Skin = _skin };
        _skeleton.AddChild(_head);
        _head.Skeleton = _head.GetPathTo(_skeleton);
    }

    /// <summary>How many facets the whole cat is folded into.</summary>
    private const int Facets = 560;

    /// <summary>
    /// Sets the skeleton to a pose: each bone's rotation (degrees about its X, Y, Z), joint position
    /// offsets (cm) from their rest places, and bones turned against the model's own axes.
    /// </summary>
    public void Apply(CatPose pose)
    {
        if (ReferenceEquals(pose, CatPose.Sitting)) pose = CatPose.Sit(Face); // as the sliders have it
        else if (ReferenceEquals(pose, CatPose.Curled)) pose = CatPose.Curl(Face);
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
