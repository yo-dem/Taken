using System.Collections.Generic;
using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// What one can go into: a cardboard box on its side, an open suitcase; and the shapes things are made of.
/// </summary>
public partial class Alley
{
    private static readonly Color Wood = new(0.55f, 0.4f, 0.32f), DarkWood = new(0.4f, 0.29f, 0.28f), Sheet_ = new(0.88f, 0.85f, 0.78f),
        Rust = new(0.68f, 0.38f, 0.3f), Slate = new(0.36f, 0.42f, 0.56f), Mustard = new(0.8f, 0.62f, 0.34f);

    private const float Pavement = 0.06f;

    /// <summary>On the pavement near the end: a suitcase lying open, a few things left in it.</summary>
    private void Suitcase(float z)
    {
        const float Wall = -0.2f; // the front is set back here
        const float Deep = 0.46f, Long = 0.74f, High = 0.065f, T = 0.012f, Floor = 0.028f;
        var min = new Vector3(0.02f, Pavement, z - Long / 2f);
        var case_ = new Node3D { Position = new Vector3(min.X + Deep / 2f, Pavement, z) };
        AddChild(case_);
        Part(case_, new Vector3(0f, T / 2f, 0f), new Vector3(Deep + 0.008f, T, Long + 0.008f), DarkWood);
        foreach (float x in new[] { -1f, 1f }) Part(case_, new Vector3(x * (Deep - T) / 2f, High / 2f, 0f), new Vector3(T, High, Long), Mustard);
        foreach (float s in new[] { -1f, 1f }) Part(case_, new Vector3(0f, High / 2f, s * (Long - T) / 2f), new Vector3(Deep - 2f * T, High - 0.002f, T), Mustard);
        // The lid, open, leaning back.
        var lid = new Node3D { Position = new Vector3(-Deep / 2f, High, 0f), RotationDegrees = new Vector3(0f, 0f, 14f) };
        case_.AddChild(lid);
        Part(lid, new Vector3(-0.045f, Deep / 2f, 0f), new Vector3(T, Deep, Long), Mustard);
        foreach (float s in new[] { -1f, 1f }) Part(lid, new Vector3(-0.02f, Deep / 2f, s * (Long - T) / 2f), new Vector3(0.05f, Deep - 0.002f, T), Mustard);
        Part(lid, new Vector3(-0.02f, Deep - T / 2f, 0f), new Vector3(0.05f, T, Long - 2f * T), Mustard);
        foreach (float s in new[] { -0.2f, 0.2f }) Part(case_, new Vector3(Deep / 2f + 0.003f, High / 2f, s), new Vector3(0.008f, High - 0.01f, 0.035f), DarkWood);
        Part(case_, new Vector3(Deep / 2f + 0.012f, High * 0.6f, 0f), new Vector3(0.02f, 0.016f, 0.12f), DarkWood);
        // Spread over its bottom, clothes: something soft to stand on; and letters tied together, by the lid.
        Part(case_, new Vector3(0f, Floor / 2f + 0.002f, 0f), new Vector3(Deep - 2f * T - 0.004f, Floor - 0.004f, Long - 2f * T - 0.004f), Rust);
        Part(case_, new Vector3(0.03f, Floor, -0.13f), new Vector3(0.3f, 0.006f, 0.34f), Slate, new Vector3(0f, 9f, 0f));
        Part(case_, new Vector3(0.05f, Floor + 0.001f, 0.2f), new Vector3(0.26f, 0.006f, 0.22f), Sheet_, new Vector3(0f, -13f, 0f));
        Part(case_, new Vector3(-0.15f, Floor + 0.017f, 0.24f), new Vector3(0.1f, 0.034f, 0.16f), Sheet_, new Vector3(0f, -8f, 0f));
        Part(case_, new Vector3(-0.15f, Floor + 0.018f, 0.24f), new Vector3(0.104f, 0.038f, 0.014f), Rust, new Vector3(0f, -8f, 0f));
        // One walks in over its low sides: the paws on its floor or its rim, the body carried by slopes.
        Box(min, new Vector3(Deep, Floor, Long), null);
        Rim(min + new Vector3(Deep, 0f, 0f), Vector3.Right, Vector3.Back * Long, High, Floor, T);
        Rim(min, Vector3.Forward, Vector3.Right * Deep, High, Floor, T);
        Rim(min + new Vector3(0f, 0f, Long), Vector3.Back, Vector3.Right * Deep, High, Floor, T);
        Solid(new Vector3(Wall, 0f, min.Z), new Vector3(min.X + 0.02f - Wall, Pavement + 0.5f, Long)); // the lid

    }

    private static readonly Vector3 BoxAt = new(0.02f, Pavement, 8.97f);

    /// <summary>A big cardboard box lying on its side on the pavement, open to the lane, its flaps out: one can go in.</summary>
    private void OpenBox(Vector3 min)
    {
        const float Deep = 0.46f, High = 0.44f, Wide = 0.5f, T = 0.012f, Flap = 0.17f;
        var card = Plain(new Color(0.66f, 0.5f, 0.36f));
        var inner = Plain(new Color(0.56f, 0.42f, 0.31f));
        var refuge = new Refuge(new Aabb(min, new Vector3(Deep, High, Wide)));
        _refuges.Add(refuge);
        int first = GetChildCount();
        Box(min, new Vector3(Deep, T, Wide), inner);
        Box(min + new Vector3(0f, High - T, 0f), new Vector3(Deep, T, Wide), card);
        Box(min + new Vector3(0f, T, 0f), new Vector3(T, High - 2f * T, Wide), inner);
        foreach (float z in new[] { 0f, Wide - T })
        {
            Box(min + new Vector3(T, T, z), new Vector3(Deep - T - 0.001f, High - 2f * T, T), card);
        }
        for (int k = first; k < GetChildCount(); k++)
            if (GetChild(k) is StaticBody3D side) refuge.Bodies.Add(side);
        Slopes(min, new Vector3(Deep, 0f, Wide), T, 0.05f, back: false, sides: false);
        // The flaps: one flat on the pavement, one hanging up, one each side.
        void Hinge(Vector3 at, Vector3 turn, Vector3 off, Vector3 size)
        {
            var hinge = new Node3D { Position = min + at, RotationDegrees = turn };
            AddChild(hinge);
            Part(hinge, off, size, new Color(0.66f, 0.5f, 0.36f));
        }
        const float Thin = 0.006f;
        Hinge(new Vector3(Deep, 0.007f, Wide / 2f), new Vector3(0f, 0f, -1f), new Vector3(Flap / 2f, 0f, 0f), new Vector3(Flap, Thin, Wide - 0.03f));
        Hinge(new Vector3(Deep, High - 0.004f, Wide / 2f), new Vector3(0f, 0f, 24f), new Vector3(Flap / 2f, 0f, 0f), new Vector3(Flap, Thin, Wide - 0.02f));
        Hinge(new Vector3(Deep, High / 2f, 0.004f), new Vector3(0f, 58f, 0f), new Vector3(Flap / 2f, 0f, 0f), new Vector3(Flap, High - 0.04f, Thin));
        Hinge(new Vector3(Deep, High / 2f, Wide - 0.004f), new Vector3(0f, -66f, 0f), new Vector3(Flap / 2f, 0f, 0f), new Vector3(Flap, High - 0.04f, Thin));
        // A strip of tape along its top.
        Box(min + new Vector3(0.002f, High - 0.001f, Wide / 2f - 0.03f), new Vector3(Deep - 0.004f, 0.003f, 0.06f), Plain(new Color(0.78f, 0.7f, 0.56f)), false);
    }

    /// <summary>
    /// A refuge: something the cat goes into and is safe in. It never turns transparent, so that it feels closed and
    /// safe, even if the cat is out of sight in there meanwhile. The view stays the player's: it is not turned.
    /// </summary>
    private sealed record Refuge(Aabb Room)
    {
        public readonly List<StaticBody3D> Bodies = []; // its sides: they do not push the camera in on the cat meanwhile
    }

    private readonly List<Refuge> _refuges = [];
    private Refuge? _refuge; // the one the cat is in
    private Shader? _vanishingPaper;

    /// <summary>Gives a piece of paper a look of its own that can go (its "gone", 0 to 1).</summary>
    private ShaderMaterial Vanishing(MeshInstance3D mesh)
    {
        var look = VanishingPaper((ShaderMaterial)mesh.MaterialOverride);
        mesh.MaterialOverride = look;
        // Tape, labels and flaps go for good; of the box itself the edges stay.
        var size = mesh.Mesh.GetAabb().Size;
        if (size[(int)size.MinAxisIndex()] > 0.1f) _veils[look] = Veil(size, look.GetShaderParameter("colour"));
        return look;
    }

    private ShaderMaterial VanishingPaper(ShaderMaterial paper)
    {
        var look = (ShaderMaterial)paper.Duplicate();
        // The paper, with holes in it as it goes; a shader of its own, as holes cost a little everywhere.
        _vanishingPaper ??= new Shader
        {
            Code = look.Shader.Code.Replace("void fragment() {", "uniform float gone = 0.0;\nvoid fragment() {\n\tif (!IN_SHADOW_PASS && fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715)))) < gone) discard;"),
        };
        look.Shader = _vanishingPaper;
        return look;
    }

    /// <summary>
    /// A large thing of many parts that vanishes when it hides the cat, as the cartons do: what it is made of, the few lines
    /// that are left of it, and what is solid of it (the camera takes no notice of that).
    /// </summary>
    private void Vanishes(Node3D into, Pieces made, Pieces lines, StaticBody3D body, Vector3 size, Color colour) =>
        _screens.Add(new Screen(body, new Aabb(-size / 2f, size), Outlined(into, made, lines, colour)) { Furniture = true });

    /// <summary>Draws such a thing, and the lines that are left of it once it is gone.</summary>
    private List<ShaderMaterial> Outlined(Node3D into, Pieces made, Pieces lines, Color colour)
    {
        var looks = new List<ShaderMaterial>();
        made.Into(into, c => { var look = VanishingPaper(Plain(c)); looks.Add(look); return look; });
        var ink = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = (colour.Lerp(new Color(0.86f, 0.81f, 0.72f), 0.5f) * 0.45f) with { A = 0f } };
        var outline = lines.Into(into, _ => ink);
        (outline.Visible, outline.CastShadow) = (false, GeometryInstance3D.ShadowCastingSetting.Off);
        _outlines[looks[0]] = (outline, ink);
        return looks;
    }

    /// <summary>The same for a wooden crate.</summary>
    private void VanishingCrate(Vector3 min, Vector3 size)
    {
        var (into, own) = (_into, new Node3D { Name = "Crate" });
        into.AddChild(own);
        _into = own;
        Crate(min, size);
        _into = into;
        var looks = new List<ShaderMaterial>();
        foreach (var mesh in own.FindChildren("*", "MeshInstance3D", true, false)) looks.Add(Vanishing((MeshInstance3D)mesh));
        _screens.Add(new Screen(own.GetChild<StaticBody3D>(0), new Aabb(-size / 2f, size), looks) { Furniture = true });
    }

    private readonly Dictionary<ShaderMaterial, (MeshInstance3D Lines, StandardMaterial3D Ink)> _outlines = [];

    private const float Line = 0.0025f; // how thick the lines of what has vanished are (metres, half)

    /// <summary>The edges of a box, as lines.</summary>
    private static void Edges(Pieces lines, Vector3 min, Vector3 size, Color colour)
    {
        for (int i = 0; i < 4; i++)
        {
            float a = i % 2, b = i / 2;
            lines.Rod(min + new Vector3(0f, a * size.Y, b * size.Z), min + new Vector3(size.X, a * size.Y, b * size.Z), Line, colour, 4);
            lines.Rod(min + new Vector3(a * size.X, 0f, b * size.Z), min + new Vector3(a * size.X, size.Y, b * size.Z), Line, colour, 4);
            lines.Rod(min + new Vector3(a * size.X, b * size.Y, 0f), min + new Vector3(a * size.X, b * size.Y, size.Z), Line, colour, 4);
        }
    }

    /// <summary>Something round, as lines: rings along the axis of a frame (radius, height), and lines joining them.</summary>
    private static void Rounds(Pieces lines, Transform3D frame, Color colour, int joined, params Vector2[] rings)
    {
        foreach (var ring in rings) lines.Ring(frame.TranslatedLocal(Vector3.Up * ring.Y), ring.X, Line, Line, 24, colour, 4);
        for (int i = 0; i + 1 < rings.Length; i++)
            for (int k = 0; k < joined; k++)
            {
                Vector3 At(Vector2 ring) => frame * new Vector3(0f, ring.Y, ring.X).Rotated(Vector3.Up, (k + 0.5f) * Mathf.Tau / joined);
                lines.Rod(At(rings[i]), At(rings[i + 1]), Line, colour, 4);
            }
    }

    private static ShaderMaterial Veil(Vector3 size, Variant colour)
    {
        var veil = new ShaderMaterial { Shader = GD.Load<Shader>("res://scenes/paper/veil.gdshader") };
        veil.SetShaderParameter("extent", size / 2f);
        veil.SetShaderParameter("colour", colour);
        return veil;
    }

    private readonly Dictionary<ShaderMaterial, ShaderMaterial> _veils = [];

    /// <summary>A piece of paper that can vanish, on its way to being gone or back; its veil comes as it goes.</summary>
    private void Gone(ShaderMaterial look, bool gone, float dt)
    {
        float now = (float)look.GetShaderParameter("gone").AsDouble(), want = gone ? 1.01f : 0f;
        if (Mathf.IsEqualApprox(now, want)) return;
        now = Mathf.MoveToward(now, want, dt * 5f);
        look.SetShaderParameter("gone", now);
        if (_outlines.TryGetValue(look, out var outline))
        {
            outline.Lines.Visible = now > 0f;
            outline.Ink.AlbedoColor = outline.Ink.AlbedoColor with { A = 0.7f * Mathf.Min(now, 1f) };
        }
        if (!_veils.TryGetValue(look, out var veil)) return;
        veil.SetShaderParameter("gone", now);
        look.NextPass = now > 0f ? veil : null;
    }

    /// <summary>Which refuge the cat is in, if any: the camera takes no notice of its sides then, and stays where it is.</summary>
    private void Shelter()
    {
        if (Shot.Args.ContainsKey("camlog")) GD.Print($"REFUGECAM {_refuge is not null} yaw={Mathf.RadToDeg(_view.Yaw):0} pitch={Mathf.RadToDeg(_view.Pitch):0} cat={_player.GlobalPosition:0.00}");
        var cat = _player.GlobalPosition + Vector3.Up * 0.08f;
        var now = _refuges.Find(r => r.Room.Grow(r == _refuge ? 0.03f : -0.02f).HasPoint(cat));
        if (now == _refuge) return;
        foreach (var body in _refuge?.Bodies ?? []) _view.Ignore(body, false);
        foreach (var body in now?.Bodies ?? []) _view.Ignore(body);
        _refuge = now;
        if (Shot.Args.ContainsKey("jumplog")) GD.Print(now is null ? "REFUGE out" : "REFUGE in");
    }

    /// <summary>
    /// The low side of something one walks into: the paws may stand on its thin edge (met by no body, only
    /// looked for by the paws), while one unseen hump carries the body over it, from the ground outside to the floor inside.
    /// </summary>
    private void Rim(Vector3 at, Vector3 out_, Vector3 along, float high, float floor, float thick)
    {
        Vector3 up = Vector3.Up * high, inner = -out_ * thick;
        var edge = new StaticBody3D { CollisionLayer = CatController.PawLayer };
        edge.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = [at, at + up, at + inner, at + inner + up, at + along, at + along + up, at + along + inner, at + along + inner + up] } });
        AddChild(edge);
        Vector3 foot = out_ * 0.12f, inside = inner - out_ * 0.08f, crest = Vector3.Up * (high - 0.012f);
        var end = along.Normalized() * 0.12f; // it slopes off at its ends too: no corner to bump into
        var hump = new StaticBody3D { CollisionLayer = CatController.SlopeLayer };
        hump.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = [at + foot - end, at - end, at + crest, at + inner + crest, at + inside + Vector3.Up * floor, at + inside,
            at + along + foot + end, at + along + end, at + along + crest, at + along + inner + crest, at + along + inside + Vector3.Up * floor, at + along + inside] } });
        AddChild(hump);
    }

    /// <summary>Unseen slopes up to a low thing's edges, all round or not, that carry the cat's body over them.</summary>
    private void Slopes(Vector3 min, Vector3 size, float high, float out_, bool back = true, bool sides = true)
    {
        if (back && sides)
        {
            // All round, in one piece: no corners to bump into.
            Vector3 up = Vector3.Up * high, x = Vector3.Right * size.X, z = Vector3.Back * size.Z, dx = Vector3.Right * out_, dz = Vector3.Back * out_;
            var hump = new StaticBody3D { CollisionLayer = CatController.SlopeLayer };
            hump.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = [min - dx - dz, min + x + dx - dz, min + z - dx + dz, min + x + z + dx + dz, min + up, min + x + up, min + z + up, min + x + z + up] } });
            AddChild(hump);
            return;
        }
        Ramp(min + Vector3.Right * size.X, Vector3.Right * out_, Vector3.Back * size.Z, high);
        if (back) Ramp(min, Vector3.Left * out_, Vector3.Back * size.Z, high);
        if (!sides) return;
        Ramp(min, Vector3.Forward * out_, Vector3.Right * size.X, high);
        Ramp(min + Vector3.Back * size.Z, Vector3.Back * out_, Vector3.Right * size.X, high);
    }

    // ---- Shapes ----

    /// <summary>A flat piece of paper seen from both sides: a ring of corners, filled from the first one.</summary>
    private static ArrayMesh Folded(IReadOnlyList<Vector3> ring)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        st.SetSmoothGroup(uint.MaxValue);
        for (int i = 2; i < ring.Count; i++)
        {
            st.AddVertex(ring[0]); st.AddVertex(ring[i - 1]); st.AddVertex(ring[i]);
            st.AddVertex(ring[0]); st.AddVertex(ring[i]); st.AddVertex(ring[i - 1]);
        }
        st.GenerateNormals();
        return st.Commit();
    }

    /// <summary>A box of paper by its middle, turned (degrees); only drawn.</summary>
    private MeshInstance3D Part(Node3D into, Vector3 at, Vector3 size, Color color, Vector3 turn = default)
    {
        var part = new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = Plain(color), Position = at, RotationDegrees = turn };
        part.SetInstanceShaderParameter("extent", size / 2f);
        into.AddChild(part);
        return part;
    }

    /// <summary>A thin square rod between two points; only drawn.</summary>
    private void Stick(Node3D into, Vector3 a, Vector3 b, float thick, Color color)
    {
        var along = b - a;
        var part = Part(into, Vector3.Zero, new Vector3(thick, thick, along.Length()), color);
        part.Transform = new Transform3D(Basis.LookingAt(along, Mathf.Abs(along.Normalized().Y) > 0.98f ? Vector3.Right : Vector3.Up), (a + b) / 2f);
    }

    /// <summary>
    /// The same of several blocks, each where something is really to be seen, in the room it all takes up: where one sees a way under or
    /// between, the cat and the wool must find it (the user's wish; unseen=cellar draws a map of what bars them).
    /// </summary>
    private StaticBody3D Solids(Vector3 min, Vector3 size, params (Vector3 Min, Vector3 Size)[] blocks)
    {
        var body = new StaticBody3D { Position = min + size / 2f };
        foreach (var (from, wide) in blocks) body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = wide }, Position = from + wide / 2f - body.Position });
        body.SetMeta(CatController.NoClimb, true);
        _into.AddChild(body);
        return body;
    }

    /// <summary>One more block of such a body, round: about its middle, upright or lying along z.</summary>
    private static void Rounded(StaticBody3D body, Vector3 middle, float radius, float high, bool lying = false) =>
        body.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = radius, Height = high }, Position = middle - body.Position, RotationDegrees = new Vector3(lying ? 90f : 0f, 0f, 0f) });

    /// <summary>Something slight standing on the floor, that the cat walks round (CatController.Leg): the leg of a table, a jug.</summary>
    private void Post(Vector3 foot, float wide, float high)
    {
        var post = Solid(foot - new Vector3(wide / 2f, 0f, wide / 2f), new Vector3(wide, high, wide));
        post.SetMeta(CatController.Leg, true);
        _legs.Add(post);
    }

    /// <summary>Unseen and solid, and nothing to climb: round things too slight to stand on.</summary>
    private StaticBody3D Solid(Vector3 min, Vector3 size)
    {
        var body = new StaticBody3D { Position = min + size / 2f };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        body.SetMeta(CatController.NoClimb, true);
        _into.AddChild(body);
        return body;
    }
}
