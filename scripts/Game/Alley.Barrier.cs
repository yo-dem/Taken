using System.Collections.Generic;
using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// Across the lane, half way: big cartons thrown in a heap from wall to wall, too high to jump. One has slid down and
/// leans on a flat one, and under it a three-cornered gap is left, just high enough for a cat flat on its belly: the
/// only way through. With the cat in there one sees it from the side, the heap cut through in front of it.
/// </summary>
public partial class Alley
{
    private const float HeapFrom = 14.7f, HeapTo = 15.6f, HeapHigh = 1.9f;
    // The gap: upright on the flat carton's side, its roof coming down from there to the ground.
    private const float GapLeft = 1.7f, GapRight = 2.17f, GapHigh = 0.21f, GapMid = 1.795f;

    private readonly List<ShaderMaterial> _heap = []; // all that can be cut through
    private bool _section;
    private readonly List<CatController.Crawlway> _crawlways = []; // given to the cat once it is there

    private void Barrier()
    {
        const float Long = HeapTo - HeapFrom, Mid = (HeapFrom + HeapTo) / 2f;
        var random = new RandomNumberGenerator { Seed = 31 }; // its own, so the rest stays as it was
        var heap = new Node3D { Name = "Heap" };
        AddChild(heap);
        Color[] cards = [new(0.62f, 0.47f, 0.34f), new(0.55f, 0.41f, 0.3f), new(0.68f, 0.54f, 0.4f), new(0.5f, 0.39f, 0.31f), new(0.6f, 0.52f, 0.44f)];
        int n = 0;

        // A carton, by its middle: turned a little; a band of tape round it, on some a label, or flaps standing open.
        void Carton(Vector3 at, Vector3 size, float yaw, float roll = 0f, int flaps = 0, bool label = false)
        {
            var carton = new Node3D { Position = at, RotationDegrees = new Vector3(0f, yaw, roll) };
            heap.AddChild(carton);
            var card = cards[n++ % cards.Length];
            Part(carton, Vector3.Zero, size, card);
            var tape = new Color(0.76f, 0.68f, 0.55f);
            float off = random.RandfRange(-0.04f, 0.04f);
            Part(carton, new Vector3(off, size.Y / 2f, 0f), new Vector3(0.05f, 0.003f, size.Z + 0.002f), tape);
            foreach (float way in new[] { -1f, 1f })
            {
                float face = way * size.Z / 2f;
                Part(carton, new Vector3(off, size.Y / 2f - 0.045f, face), new Vector3(0.05f, 0.09f, 0.003f), tape);
                if (!label) continue;
                Part(carton, new Vector3(-size.X * 0.22f, -size.Y * 0.1f, face), new Vector3(0.12f, 0.08f, 0.003f), new Color(0.8f, 0.78f, 0.72f));
                foreach (float x in new[] { 0.24f, 0.31f }) // this way up
                    Part(carton, new Vector3(size.X * x, 0f, face), new Vector3(0.012f, 0.07f, 0.003f), new Color(0.2f, 0.17f, 0.16f));
            }
            foreach (float way in new[] { -1f, 1f })
            {
                if (flaps == 0 || (flaps == 1 && way > 0f)) continue;
                var hinge = new Node3D { Position = new Vector3(0f, size.Y / 2f, way * size.Z / 2f), RotationDegrees = new Vector3(way * random.RandfRange(18f, 50f), 0f, 0f) };
                carton.AddChild(hinge);
                Part(hinge, new Vector3(0f, 0.07f, 0f), new Vector3(size.X - 0.01f, 0.14f, 0.006f), card * 1.08f);
            }
        }
        // By its corners across and up, and how far along: near the front or the back.
        void Set(float x0, float x1, float y0, float y1, float z0, float z1, float yaw, float roll = 0f, int flaps = 0, bool label = false) =>
            Carton(new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, y1 - y0, z1 - z0), yaw, roll, flaps, label);

        // The two that leave the gap: a flat one, and a long one leaning on its edge.
        Set(0.97f, GapLeft, 0.002f, GapHigh, HeapFrom, HeapTo, 0f);
        float lean = Mathf.Atan(GapHigh / (GapRight - GapLeft));
        var down = new Vector3(Mathf.Cos(lean), -Mathf.Sin(lean), 0f);
        var out_ = new Vector3(Mathf.Sin(lean), Mathf.Cos(lean), 0f);
        const float Wide = 1.0f, Thick = 0.42f;
        var foot = new Vector3(GapRight, 0.002f, Mid);
        Carton(foot - down * (Wide / 2f) + out_ * (Thick / 2f), new Vector3(Wide, Thick, Long + 0.04f), 0f, -Mathf.RadToDeg(lean), label: true);

        // The rest, in front and behind, no two alike.
        foreach (bool back in new[] { false, true })
        {
            float a = back ? Mid : HeapFrom, b = back ? HeapTo : Mid, s = back ? -1f : 1f;
            // deep: how far in from the heap's face, or out of it (below 0), then solid there too. Low down they stand out the
            // more the nearer the walls, step by step, so that no nook is left for the cat to get stuck in.
            void Put(float x0, float x1, float y0, float y1, float deep, float yaw, float roll = 0f, int flaps = 0, bool label = false)
            {
                Set(x0, x1, y0, y1, back ? a - 0.02f : a + deep, back ? b - deep : b + 0.02f, yaw * s, roll, flaps, label);
                if (deep >= 0f) return;
                float low = y0 < 0.1f ? 0f : y0;
                float far = 0.01f - deep + (x1 - x0) / 3f * Mathf.Abs(Mathf.Sin(Mathf.DegToRad(yaw))); // turned, a corner stands out further
                Solid(new Vector3(x0, low, back ? HeapTo : HeapFrom - far), new Vector3(x1 - x0, y1 - low, far));
            }
            if (!back)
            {
                Put(-0.25f, 0.42f, 0.055f, 0.62f, -0.24f, 7f, label: true);
                Put(0.42f, 0.98f, 0.03f, 0.44f, -0.1f, -4f);
                Put(-0.22f, 0.3f, 0.62f, 1.06f, -0.1f, -11f);
                Put(0.34f, 1.02f, 0.44f, 0.95f, 0.14f, 4f, label: true);
                Put(-0.2f, 0.46f, 1.06f, 1.5f, -0.3f, 13f, flaps: 1);
                Put(0.5f, 0.98f, 0.95f, 1.27f, 0.04f, -9f);
                Put(0.98f, 1.36f, 0.215f, 0.66f, 0.06f, -3f);
                Put(1.0f, 1.44f, 0.66f, 1.12f, -0.17f, 9f, 2f);
                Put(2.36f, 2.86f, 0.002f, 0.42f, -0.08f, -3f, label: true);
                Put(2.86f, 3.25f, 0.002f, 0.62f, -0.26f, -7f);
                Put(2.34f, 2.84f, 0.42f, 0.86f, 0.18f, 8f);
                Put(2.8f, 3.22f, 0.62f, 1.18f, -0.2f, -10f);
                Put(2.25f, 2.78f, 0.86f, 1.18f, -0.12f, -13f, -4f, flaps: 2);
            }
            else
            {
                Put(-0.25f, 0.3f, 0.055f, 0.5f, -0.06f, 4f);
                Put(0.3f, 0.98f, 0.03f, 0.6f, -0.02f, -3f, label: true);
                Put(-0.22f, 0.4f, 0.5f, 1.1f, -0.14f, 9f, label: true);
                Put(0.42f, 0.98f, 0.6f, 1.02f, 0.16f, -6f);
                Put(0.0f, 0.62f, 1.1f, 1.72f, -0.14f, -12f, flaps: 1);
                Put(0.98f, 1.34f, 0.215f, 0.62f, 0.05f, 4f);
                Put(0.96f, 1.42f, 0.62f, 1.3f, -0.18f, -9f);
                Put(2.36f, 2.95f, 0.002f, 0.56f, -0.08f, 4f);
                Put(2.95f, 3.25f, 0.002f, 0.5f, -0.24f, -7f);
                Put(2.3f, 2.82f, 0.56f, 1.02f, 0.16f, -7f, label: true);
                Put(2.8f, 3.24f, 0.5f, 1.47f, -0.2f, 9f);
            }
        }
        // On the leaning one: a carton that has slid with it, and another across the dip.
        Carton(foot - down * 0.4f + out_ * (Thick + 0.155f) + Vector3.Forward * 0.27f, new Vector3(0.52f, 0.3f, 0.5f), 3f, -Mathf.RadToDeg(lean));
        Carton(new Vector3(1.8f, 1.14f, Mid + 0.24f), new Vector3(0.7f, 0.42f, 0.55f), -8f, -7f, flaps: 2);
        // Dark behind the cracks.
        var dark = new Color(0.07f, 0.06f, 0.06f);
        Part(heap, new Vector3(0.6f, 0.5f, Mid), new Vector3(1.7f, 0.8f, 0.6f), dark).SetInstanceShaderParameter("extent", Vector3.Zero);
        Part(heap, new Vector3(2.8f, 0.45f, Mid), new Vector3(0.8f, 0.8f, 0.5f), dark).SetInstanceShaderParameter("extent", Vector3.Zero);
        Part(heap, new Vector3(1.4f, 0.24f, Mid), new Vector3(0.4f, 0.05f, 0.7f), dark).SetInstanceShaderParameter("extent", Vector3.Zero);
        Part(heap, new Vector3(1.8f, 0.8f, Mid), new Vector3(1.1f, 0.36f, 0.6f), dark).SetInstanceShaderParameter("extent", Vector3.Zero);

        // Solid all through, but for the gap; its roof a slope of its own.
        const float Out = 0.03f;
        void Block(float x0, float x1, float y0) => Solid(new Vector3(x0, y0, HeapFrom - Out), new Vector3(x1 - x0, HeapHigh - y0, Long + 2f * Out));
        Block(-0.25f, GapLeft, 0f);
        Block(GapRight, Width + 0.25f, 0f);
        Block(GapLeft, GapRight, GapHigh);
        var roof = new StaticBody3D { Position = foot - down * 0.26f + out_ * 0.1f, RotationDegrees = new Vector3(0f, 0f, -Mathf.RadToDeg(lean)) };
        roof.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.52f, 0.2f, Long + 2f * Out) } });
        roof.SetMeta(CatController.NoClimb, true);
        AddChild(roof);
        _crawlways.Add(new CatController.Crawlway(new Vector3(GapMid, 0f, HeapFrom), new Vector3(GapMid, 0f, HeapTo), Vector3.Back));

        // What shows where to go, from either side: a gleam round the gap's edges, and a little light within.
        // (Kept for passages: nothing else in the game gleams so.)
        const float QuadWide = 0.8f, QuadHigh = 0.42f;
        var middle = new Vector2((GapLeft + GapRight) / 2f, QuadHigh / 2f - 0.06f);
        foreach (float z in new[] { HeapFrom - 0.024f, HeapTo + 0.024f })
        {
            _gleam.SetShaderParameter("a", new Vector2(GapLeft, 0.004f) - middle);
            _gleam.SetShaderParameter("b", new Vector2(GapLeft, GapHigh) - middle);
            _gleam.SetShaderParameter("c", new Vector2(GapRight, 0.004f) - middle);
            AddChild(new MeshInstance3D
            {
                Mesh = new QuadMesh { Size = new Vector2(QuadWide, QuadHigh) }, MaterialOverride = _gleam,
                Position = new Vector3(middle.X, middle.Y, z), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
        Night.Lamp(this, new Vector3(GapMid - 0.03f, 0.06f, Mid), Warm, 0.3f, 0.9f);
        _gapGlow = (OmniLight3D)GetChild(GetChildCount() - 1);

        // The cut itself, shown only with the cat in there: plain dark, as the heap were solid, the cartons' walls
        // pale lines in it; and dark where the flat carton stood.
        AddChild(_cutFace = new Node3D { Visible = false });
        void Face(Vector3 at, Vector3 size, Color colour)
        {
            var look = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = colour, DisableFog = true };
            _cutFace.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = look, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        const float X = GapLeft + 0.016f, High = 1.36f;
        float low = (GapRight - X) * GapHigh / (GapRight - GapLeft);
        var ink = new Color(0.012f, 0.01f, 0.014f);
        Face(new Vector3(X, (low + High) / 2f, Mid), new Vector3(0.004f, High - low, Long + 0.04f), ink);
        Face(new Vector3((X + 0.9f) / 2f, 0.004f, Mid), new Vector3(X - 0.9f, 0.006f, Long), ink);
        void Line(float y0, float y1, float z0, float z1, float pale) =>
            Face(new Vector3(X - 0.003f, (y0 + y1) / 2f, (z0 + z1) / 2f), new Vector3(0.002f, y1 - y0, z1 - z0), new Color(0.3f, 0.22f, 0.16f) * pale);
        const float A = HeapFrom - 0.02f, B = HeapTo + 0.02f, Card = 0.007f;
        Line(low, low + Card, A, B, 1f);
        Line(low, 0.66f, A, A + Card, 0.6f);
        Line(low, 0.66f, B - Card, B, 0.6f);
        Line(0.66f - Card, 0.66f, A, B, 0.45f);

        // All of it can be cut through: what is on the near side of the cut is not drawn (it still casts its shadow), and
        // the insides the cut lays open are plain dark, as if solid. A shader of its own, as holes cost a little everywhere.
        Shader? cut = null;
        foreach (var node in heap.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mesh = (MeshInstance3D)node;
            var look = (ShaderMaterial)mesh.MaterialOverride.Duplicate();
            cut ??= new Shader
            {
                Code = look.Shader.Code
                    .Replace("render_mode ", "render_mode cull_disabled, ")
                    .Replace("void fragment() {", "uniform float section = -9.0;\nvoid fragment() {\n\tif (!IN_SHADOW_PASS && world.x < section) discard;")
                    .TrimEnd().TrimEnd('}') + "\tif (!FRONT_FACING) { ALBEDO = vec3(0.006, 0.005, 0.007); ROUGHNESS = 1.0; SPECULAR = 0.0; }\n}\n",
            };
            look.Shader = cut;
            mesh.MaterialOverride = look;
            _heap.Add(look);
        }
    }

    /// <summary>
    /// The cat in the gap seen from the side: the view glides over there, and the heap is cut through just in front of
    /// the cat, all behind the cut staying as it is; back behind the cat once it is well out.
    /// </summary>
    private void Section(float dt)
    {
        // Dimmed while one looks into it from the side.
        _gapGlow.LightEnergy = Mathf.Lerp(0.3f, 0.12f, _view.AsideShare);
        // Stronger as the cat comes near.
        float away = new Vector2(_player.GlobalPosition.X - GapMid, Mathf.Max(0f, Mathf.Max(HeapFrom - _player.GlobalPosition.Z, _player.GlobalPosition.Z - HeapTo))).Length();
        _gleam.SetShaderParameter("strength", Gleam * Mathf.Lerp(1f, 0.45f, Mathf.SmoothStep(1f, 5f, away)) * (1f - _view.AsideShare));
        var cat = _player.GlobalPosition;
        if (_player.Crawling is not null)
        {
            if (!_section) _view.AsideBy = cat.Z < (HeapFrom + HeapTo) / 2f ? Vector3.Forward : Vector3.Back;
            _section = true;
            // Meanwhile the view it will go back to is turned the way the cat goes.
            if (_view.AsideShare >= 1f) (_view.Yaw, _view.Pitch) = (Mathf.Atan2(-_player.CrawlWay.X, -_player.CrawlWay.Z), Mathf.DegToRad(-14f));
        }
        else if (_section && (cat.Z < HeapFrom - 0.4f || cat.Z > HeapTo + 0.35f || Mathf.Abs(cat.X - GapMid) > 0.3f)) _section = false;
        if (_section)
        {
            var at = new Vector3(GapMid - 0.6f, 0.14f, Mathf.Clamp(cat.Z, HeapFrom + 0.05f, HeapTo - 0.05f));
            _view.Aside = new Transform3D(Basis.LookingAt(new Vector3(0.6f, -0.02f, (cat.Z - at.Z) * 0.6f)), at);
        }
        else _view.Aside = null;
        // The cut runs ahead of the camera, which never sees the inside of a carton.
        float now = Mathf.Lerp(-0.5f, GapLeft + 0.015f, Mathf.Clamp(_view.AsideShare * 2f, 0f, 1f));
        if (_view.AsideShare <= 0f) now = -9f;
        _cutFace.Visible = _view.AsideShare > 0.5f;
        foreach (var node in _cutFace.GetChildren()) ((MeshInstance3D)node).Transparency = 1f - Mathf.Clamp(_view.AsideShare * 2.5f - 1.4f, 0f, 1f);
        if (now == _cutAt) return;
        _cutAt = now;
        foreach (var look in _heap) look.SetShaderParameter("section", now);
    }

    private float _cutAt = -9f;
    private Node3D _cutFace = null!;
    private readonly ShaderMaterial _gleam = new() { Shader = GD.Load<Shader>("res://scenes/alley/gleam.gdshader") };
    private OmniLight3D _gapGlow = null!;
    private static readonly float Gleam = Shot.Number("gleam", 1f); // gleam=<how strong>

    /// <summary>
    /// drive=drain: runs up the lane at the heap and through (x= from there across, gait=, turn=1 turns back inside,
    /// hop=1 with Space all the way, led=<z> only forward held from there (far=1: from beyond it, back), stop=1 lies still inside a while, view=1 with the controls read against the camera
    /// as when playing; with stop=1 key=d it goes on holding D).
    /// </summary>
    private void ThroughDrain()
    {
        float x = Shot.Number("x", GapMid);
        int gait = (int)Shot.Number("gait", 3f);
        bool view = Shot.Args.ContainsKey("view");
        if (!view) _player.View = null;
        _player.Position = new Vector3(x, x < 0.8f ? 0.1f : 0.01f, 12.6f);
        if (Shot.Args.ContainsKey("led"))
        {
            // Only forward held, from x= z=: it must find its own way in.
            float way = Shot.Args.ContainsKey("far") ? -1f : 1f;
            _player.Position = new Vector3(x, x < 0.8f ? 0.1f : 0.01f, Shot.Number("led", 13.6f));
            _player.Rotation = new Vector3(0f, way > 0f ? 0f : Mathf.Pi, 0f);
            // seen=<degrees>: with the view from that far round the cat (90: from its right), the key held that leads in from there.
            float seen = Mathf.DegToRad(Shot.Number("seen", 0f));
            var held = Vector2.Down.Rotated(-seen);
            if (view) _view.Yaw = (way > 0f ? Mathf.Pi : 0f) + seen;
            if (view) _view.Intro = false;
            _player.Driver = t => t < 0.6f || (_player.GlobalPosition.Z - (HeapFrom + HeapTo) / 2f) * way > 1.4f ? (Vector2.Zero, 0, false) : (view ? held : new Vector2(0f, way), gait, false);
            if (Shot.Args.ContainsKey("camlog"))
                RenderingServer.FramePostDraw += () => GD.Print($"CAM {_player.GlobalPosition:0.00} from={_view.Camera.GlobalPosition - _player.GlobalPosition:0.00} looks={-_view.Camera.GlobalBasis.Z:0.00} up={_view.Camera.GlobalBasis.Y.Y:0.00} share={_view.AsideShare:0.00} {(_player.Crawling is null ? "" : "IN")}");
            return;
        }
        bool back = false;
        float lain = 0f, last = 0f;
        _player.Driver = t =>
        {
            float dt = t - last;
            last = t;
            var at = _player.GlobalPosition;
            if (t < 0.6f) return (Vector2.Zero, 0, false);
            if (_player.Crawling is not null && Shot.Args.ContainsKey("pawlog"))
            {
                // For checking: how deep any of it is in the cartons (cm).
                float into = -1f;
                string what = "";
                foreach (var (p, bone) in _player.Cat.PosedPoints())
                    if (p.Z > HeapFrom && p.Z < HeapTo && Mathf.Max(p.Y - (GapRight - p.X) * GapHigh / (GapRight - GapLeft), GapLeft - p.X) is var deep && deep > into) (into, what) = (deep, bone);
                GD.Print($"INTO {into * 100f:0.0} {what}");
            }
            bool hop = Shot.Args.ContainsKey("hop") && t % 0.5f < 0.02f;
            if (Shot.Args.ContainsKey("turn") && at.Z > HeapFrom + 0.4f) back = true;
            if (back) return at.Z < 13.4f ? (Vector2.Zero, 0, false) : (Vector2.Up, gait, hop);
            if (Shot.Args.ContainsKey("stop") && at.Z > HeapFrom + 0.4f && (lain += dt) < 2f) return (Vector2.Zero, 0, false);
            if (at.Z > 17f) return (Vector2.Zero, 0, false);
            if (view) return (_player.Crawling is not null && lain > 0f && Shot.Args.TryGetValue("key", out var key) && key == "d" ? Vector2.Right : Vector2.Down, gait, hop);
            // At the mouth first, then straight on.
            var to = at.Z < HeapFrom - 0.35f ? new Vector3(GapMid, 0f, HeapFrom - 0.2f) : new Vector3(at.X, 0f, at.Z + 1f);
            if (Shot.Args.ContainsKey("straight")) to = at + Vector3.Back; // straight=1: does not aim at it
            return (new Vector2(at.X - to.X, to.Z - at.Z).Normalized(), gait, hop);
        };
    }
}
