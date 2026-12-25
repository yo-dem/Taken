using System.Collections.Generic;
using Godot;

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

    /// <summary>A big cardboard box lying on its side on the pavement, open to the lane, its flaps out: one can go in.</summary>
    private void OpenBox(Vector3 min)
    {
        const float Deep = 0.46f, High = 0.44f, Wide = 0.5f, T = 0.012f, Flap = 0.17f;
        var card = Plain(new Color(0.66f, 0.5f, 0.36f));
        var inner = Plain(new Color(0.56f, 0.42f, 0.31f));
        _dens.Add(_den = new Den(new Aabb(min, new Vector3(Deep, High, Wide))));
        // (A hair larger than its sides, not to flicker with those that stay.)
        var whole = new Vector3(Deep, High, Wide) + Vector3.One * 0.004f;
        AddChild(_den.Edges = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = whole }, Position = _den.Room.GetCenter(), Visible = false,
            MaterialOverride = Veil(whole, new Color(0.66f, 0.5f, 0.36f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        Box(min, new Vector3(Deep, T, Wide), inner);
        Box(min + new Vector3(0f, High - T, 0f), new Vector3(Deep, T, Wide), card);
        Vanishes(Vector3.Up);
        Box(min + new Vector3(0f, T, 0f), new Vector3(T, High - 2f * T, Wide), inner);
        Vanishes(Vector3.Left);
        foreach (float z in new[] { 0f, Wide - T })
        {
            Box(min + new Vector3(T, T, z), new Vector3(Deep - T - 0.001f, High - 2f * T, T), card);
            Vanishes(z > 0f ? Vector3.Back : Vector3.Forward);
        }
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
        Vanishes(Vector3.Up);
        Hinge(new Vector3(Deep, High / 2f, 0.004f), new Vector3(0f, 58f, 0f), new Vector3(Flap / 2f, 0f, 0f), new Vector3(Flap, High - 0.04f, Thin));
        Vanishes(Vector3.Forward);
        Hinge(new Vector3(Deep, High / 2f, Wide - 0.004f), new Vector3(0f, -66f, 0f), new Vector3(Flap / 2f, 0f, 0f), new Vector3(Flap, High - 0.04f, Thin));
        Vanishes(Vector3.Back);
        // A strip of tape along its top.
        Box(min + new Vector3(0.002f, High - 0.001f, Wide / 2f - 0.03f), new Vector3(Deep - 0.004f, 0.003f, 0.06f), Plain(new Color(0.78f, 0.7f, 0.56f)), false);
        Vanishes(Vector3.Up);
    }

    /// <summary>
    /// Something one goes into: its room, and its sides, each with the way it faces. With the cat inside, those between
    /// it and the camera vanish, as in a doll's house, and the camera takes no notice of its bodies.
    /// </summary>
    private sealed record Den(Aabb Room)
    {
        public readonly List<(ShaderMaterial Look, Vector3 Out)> Sides = [];
        public readonly List<StaticBody3D> Bodies = [];
        public bool Open;
        public MeshInstance3D? Edges; // drawn when a side is gone
    }

    private readonly List<Den> _dens = [];
    private Den _den = null!; // the one being built
    private Shader? _vanishingPaper;

    /// <summary>What was added last is a side of what is being built to go into, facing this way.</summary>
    private void Vanishes(Vector3 out_)
    {
        var last = GetChild(GetChildCount() - 1);
        var mesh = last as MeshInstance3D ?? (MeshInstance3D)last.GetChild(last.GetChildCount() - 1);
        _den.Sides.Add((Vanishing(mesh, edges: false), out_)); // its edges are drawn all at once, as one box
        if (last is StaticBody3D body) _den.Bodies.Add(body);
    }

    /// <summary>Gives a piece of paper a look of its own that can go (its "gone", 0 to 1).</summary>
    private ShaderMaterial Vanishing(MeshInstance3D mesh, bool edges = true)
    {
        var look = (ShaderMaterial)mesh.MaterialOverride.Duplicate();
        // The paper, with holes in it as it goes; a shader of its own, as holes cost a little everywhere.
        _vanishingPaper ??= new Shader
        {
            Code = look.Shader.Code.Replace("void fragment() {", "uniform float gone = 0.0;\nvoid fragment() {\n\tif (!IN_SHADOW_PASS && fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715)))) < gone) discard;"),
        };
        look.Shader = _vanishingPaper;
        mesh.MaterialOverride = look;
        // Tape, labels and flaps go for good; of the box itself the edges stay.
        var size = mesh.Mesh.GetAabb().Size;
        if (edges && size[(int)size.MinAxisIndex()] > 0.1f) _veils[look] = Veil(size, look.GetShaderParameter("colour"));
        return look;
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
        if (!_veils.TryGetValue(look, out var veil)) return;
        veil.SetShaderParameter("gone", now);
        look.NextPass = now > 0f ? veil : null;
    }

    private void OpenUp(float dt)
    {
        var cat = _player.GlobalPosition + Vector3.Up * 0.08f;
        var eye = _view.Camera.GlobalPosition;
        foreach (var den in _dens)
        {
            bool open = den.Room.Grow(den.Open ? 0.03f : -0.02f).HasPoint(cat);
            if (open != den.Open)
            {
                den.Open = open;
                foreach (var body in den.Bodies) _view.Ignore(body, open);
            }
            float most = 0f;
            foreach (var (look, out_) in den.Sides)
            {
                // Between them: the camera on one side of it and the cat on the other, or the camera all but in it.
                float side = den.Room.GetCenter().Dot(out_) + Mathf.Abs(den.Room.Size.Dot(out_)) / 2f;
                bool beyond = cat.Dot(out_) > side, hides = beyond ? eye.Dot(out_) < side + 0.06f : eye.Dot(out_) > side - 0.06f;
                Gone(look, open && hides, dt);
                most = Mathf.Max(most, (float)look.GetShaderParameter("gone").AsDouble());
            }
            if (den.Edges is null) continue;
            den.Edges.Visible = most > 0f;
            ((ShaderMaterial)den.Edges.MaterialOverride).SetShaderParameter("gone", most);
        }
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

    /// <summary>Unseen and solid, and nothing to climb: round things too slight to stand on.</summary>
    private void Solid(Vector3 min, Vector3 size)
    {
        var body = new StaticBody3D { Position = min + size / 2f };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        body.SetMeta(CatController.NoClimb, true);
        _into.AddChild(body);
    }
}
