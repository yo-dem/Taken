using System.Collections.Generic;
using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// Behind the drawing of the ship, that stands on the garage's floor: a small door made for a cat, and past it the hollow of
/// the house's walls. A crawl passage goes in, bends, and opens into a small place high enough to stand in, where a third
/// drawing waits in the cold light; beyond it the passage goes on as far as a grating, for now shut.
/// Built in the end's own space (see Alley.Shutter.cs), the wall at z = RoomBack, the passage toward -z, then toward +x.
/// Seen from the side, cut open: what is on the near side is drawn only from within, and round the cut all is black.
/// </summary>
public partial class Alley
{
    private const float HoleX = 1.3f, HoleWide = 0.24f, HoleHigh = 0.215f;
    private const float LowWide = 0.17f, LowHigh = 0.25f;                       // the passage: half as wide, and how high
    private const float HollowZ = RoomBack - 1.2f, Round = 0.22f;               // its second stretch's middle; how it bends
    private const float NookFrom = 2.15f, NookTo = 3.1f, NookBack = HollowZ - 0.52f, NookHigh = 0.64f, GrateX = 3.86f;

    private Propped _propped = null!;
    private Node3D _hollow = null!, _flap = null!;
    private OmniLight3D _leak = null!;
    private readonly List<CatController.Crawlway> _hidden = []; // ways in, once the picture is down
    private Vector3[] _spine = [];                              // the middle of it all, from the door to the grating
    private float _flapTurn, _flapTurning, _flapWay;
    private bool _within;

    private void BehindPicture(Node3D room)
    {
        const float Scale = 1.4f;
        _propped = new Propped { Name = "Propped", Of = Drawing.Leaving, Wide = Drawing.Size.X * Scale, High = Drawing.Size.Y * Scale, Slides = -0.74f, Position = new Vector3(HoleX, 0f, RoomBack + 0.006f) };
        room.AddChild(_propped);
        var drawing = Picture(_propped.Board, Vector3.Zero, Drawing.Leaving);
        drawing.Wide = _propped.Wide / 2f - 0.1f;
        (drawing.Stand, drawing.Out) = (_propped, _propped.High / 2f * Mathf.Sin(Propped.Leans));
        drawing.Taken += _propped.Shove;
        drawing.Transform = Transform3D.Identity.ScaledLocal(new Vector3(Scale, Scale, 0.6f));
        // Fallen plaster by it, and a cold light round its edges.
        var random = new RandomNumberGenerator { Seed = 5 };
        for (int i = 0; i < 13; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f, s = random.RandfRange(0.007f, 0.02f);
            Part(room, new Vector3(HoleX + side * random.RandfRange(0.37f, 0.5f), s * 0.3f, RoomBack + random.RandfRange(0.03f, 0.2f)), new Vector3(s * 1.5f, s * 0.7f, s),
                i % 3 == 0 ? new Color(0.5f, 0.3f, 0.24f) : new Color(0.66f, 0.58f, 0.52f), new Vector3(0f, random.RandfRange(0f, 180f), 0f));
        }
        room.AddChild(_leak = new OmniLight3D { Position = new Vector3(HoleX, 0.16f, RoomBack + 0.05f), LightColor = Cold, LightEnergy = 0.75f, OmniRange = 0.75f, OmniAttenuation = 1f, LightVolumetricFogEnergy = 0.3f });
        SmallDoor(room);

        _hollow = new Node3D { Name = "Hollow", Visible = false };
        room.AddChild(_hollow);
        InHollow();
    }

    /// <summary>Someone made it with care: a frame with a little gable, a board hung in it, a white paw on it.</summary>
    private void SmallDoor(Node3D room)
    {
        Color frame = new(0.78f, 0.68f, 0.5f), board = OldTeal;
        const float T = 0.026f;
        foreach (float s in new[] { -1f, 1f })
        {
            Part(room, new Vector3(HoleX + s * (HoleWide / 2f + T / 2f), HoleHigh / 2f, RoomBack + 0.01f), new Vector3(T, HoleHigh, 0.018f), frame);
            Part(room, new Vector3(HoleX + s * 0.078f, HoleHigh + 0.052f, RoomBack + 0.011f), new Vector3(0.178f, T, 0.022f), frame * 0.92f, new Vector3(0f, 0f, -s * 24f));
        }
        Part(room, new Vector3(HoleX, HoleHigh + 0.009f, RoomBack + 0.009f), new Vector3(HoleWide + 2f * T, 0.018f, 0.016f), frame);
        Part(room, new Vector3(HoleX, HoleHigh + 0.045f, RoomBack + 0.004f), new Vector3(0.15f, 0.06f, 0.004f), board * 0.8f);
        room.AddChild(_flap = new Node3D { Position = new Vector3(HoleX, HoleHigh - 0.004f, RoomBack - 0.05f) });
        const float High = 0.196f;
        for (int i = 0; i < 3; i++) Part(_flap, new Vector3((i - 1) * 0.075f, -High / 2f, 0f), new Vector3(0.0735f, High - (i == 1 ? 0.003f : 0f), 0.009f), board * (1f - 0.07f * i));
        foreach (float side in new[] { -1f, 1f })
        {
            var white = new Color(0.93f, 0.91f, 0.85f);
            Vector3 On(float x, float y) => new(x, y - 0.105f, side * 0.006f);
            Part(_flap, On(0f, -0.012f), new Vector3(0.034f, 0.026f, 0.002f), white);
            foreach (var (x, y, turn) in new[] { (-0.027f, 0.01f, 24f), (-0.01f, 0.024f, 8f), (0.011f, 0.024f, -8f), (0.028f, 0.01f, -24f) })
                Part(_flap, On(x, y), new Vector3(0.0125f, 0.017f, 0.002f), white, new Vector3(0f, 0f, turn));
        }
    }

    private void InHollow()
    {
        const float X0 = HoleX - LowWide, X1 = HoleX + LowWide, Far = HollowZ - LowWide, Near = HollowZ + LowWide, Start = RoomBack - 0.1f, On = GrateX + 0.45f;
        const float Deep = Near - Start;
        var brick = Night.Rough(new Color(0.42f, 0.3f, 0.27f), 0.07f, 0.16f, 3f, 0.2f, 0.003f);
        brick.SetShaderParameter("brick", new Vector2(0.13f, 0.042f));
        brick.SetShaderParameter("mortar", 0.007f);
        brick.SetShaderParameter("brick_vary", 0.16f);
        var plaster = Night.Rough(new Color(0.42f, 0.4f, 0.44f), 0.1f, 0.14f, 1.6f, 0.25f, 0.0015f);

        // Drawn from within only: four corners, the way it faces.
        void Face(Material look, Vector3 facing, params Vector3[] corners)
        {
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            var way = (corners[1] - corners[0]).Cross(corners[2] - corners[0]);
            if (way.Dot(facing) > 0f) System.Array.Reverse(corners); // (its front is where they go round clockwise)
            for (int i = 2; i < corners.Length; i++)
                foreach (int k in new[] { 0, i - 1, i })
                {
                    st.SetNormal(facing);
                    st.AddVertex(corners[k]);
                }
            _hollow.AddChild(new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = look, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        void Upright(Material look, Vector3 facing, float xa, float za, float xb, float zb, float y0, float y1) =>
            Face(look, facing, new Vector3(xa, y0, za), new Vector3(xb, y0, zb), new Vector3(xb, y1, zb), new Vector3(xa, y1, za));
        void Over(Material look, float x0, float x1, float z0, float z1, float y) =>
            Face(look, Vector3.Down, new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1));

        Upright(brick, Vector3.Right, X0, Start, X0, Near, 0f, LowHigh);
        Upright(brick, new Vector3(1f, 0f, 1f).Normalized(), X0, Near, X1, Far, 0f, LowHigh);
        Upright(brick, Vector3.Back, X1, Far, NookFrom, Far, 0f, LowHigh);
        Upright(brick, Vector3.Back, NookTo, Far, On, Far, 0f, LowHigh);
        Upright(brick, Vector3.Left, X1, Start, X1, Near, 0f, LowHigh);
        var wood = Plain(Oak * 0.7f);
        Over(wood, X0, X1, Far, Start, LowHigh);
        Over(wood, X1, NookFrom, Far, Near, LowHigh);
        Over(wood, NookTo, On, Far, Near, LowHigh);
        // The small place: plaster on its back wall.
        Upright(plaster, Vector3.Back, NookFrom, NookBack, NookTo, NookBack, 0f, NookHigh);
        foreach (var (x, way) in new[] { (NookFrom, Vector3.Right), (NookTo, Vector3.Left) })
        {
            Upright(brick, way, x, NookBack, x, Far, 0f, NookHigh);
            Upright(brick, way, x, Far, x, Near, LowHigh, NookHigh);
        }
        Over(wood, NookFrom, NookTo, NookBack, Near, NookHigh);

        // The floor, old boards; posts and laths against the bricks, a pipe that goes all along.
        var tones = new[] { 0.62f, 0.7f, 0.56f, 0.66f };
        for (int i = 0; i < 12; i++) Part(_hollow, new Vector3(HoleX, -0.005f, RoomBack - 0.0605f - i * 0.12f), new Vector3(2f * LowWide, 0.01f, 0.117f), Oak * tones[i % 4]);
        for (int i = 0; X1 + i * 0.12f < On; i++)
        {
            float x = X1 + (i + 0.5f) * 0.12f, back = x > NookFrom && x < NookTo ? NookBack : Far;
            Part(_hollow, new Vector3(x, -0.005f, (Near + back) / 2f), new Vector3(0.117f, 0.01f, Near - back), Oak * tones[(i * 3 + 1) % 4]);
        }
        Color post = Oak * 0.95f;
        foreach (float z in new[] { Start - 0.03f, Start - 0.5f, Near + 0.02f }) Part(_hollow, new Vector3(X0 + 0.009f, LowHigh / 2f, z), new Vector3(0.018f, LowHigh, 0.04f), post);
        foreach (float x in new[] { X1 + 0.02f, X1 + 0.38f, NookTo + 0.36f }) Part(_hollow, new Vector3(x, LowHigh / 2f, Far + 0.009f), new Vector3(0.04f, LowHigh, 0.018f), post);
        foreach (float x in new[] { NookFrom + 0.022f, NookTo - 0.022f }) Part(_hollow, new Vector3(x, NookHigh / 2f, NookBack + 0.022f), new Vector3(0.044f, NookHigh, 0.044f), post);
        Part(_hollow, new Vector3((NookFrom + NookTo) / 2f, NookHigh - 0.025f, NookBack + 0.02f), new Vector3(NookTo - NookFrom, 0.05f, 0.04f), post * 0.9f);
        foreach (float x in new[] { NookFrom, NookTo }) Part(_hollow, new Vector3(x, LowHigh + 0.02f, HollowZ), new Vector3(0.03f, 0.04f, 2f * LowWide), post * 0.85f);
        var pipes = new Pieces();
        var copper = new Color(0.6f, 0.36f, 0.24f);
        const float Py = 0.205f, Off = 0.016f;
        pipes.Bent(0.009f, copper, new Vector3(X0 + Off, Py, Start), new Vector3(X0 + Off, Py, Near), new Vector3(X1, Py, Far + Off), new Vector3(NookFrom - 0.03f, Py, Far + Off), new Vector3(NookFrom - 0.03f, LowHigh, Far + Off));
        pipes.Into(_hollow, Plain);

        // What is here: a blanket worn thin, a ball of wool gone lost long ago, a mouse of cloth.
        var blanket = new Color(0.62f, 0.3f, 0.28f);
        Part(_hollow, new Vector3(NookTo - 0.2f, 0.004f, NookBack + 0.17f), new Vector3(0.27f, 0.008f, 0.2f), blanket, new Vector3(0f, 9f, 0f));
        Part(_hollow, new Vector3(NookTo - 0.17f, 0.011f, NookBack + 0.14f), new Vector3(0.17f, 0.007f, 0.12f), blanket * 1.15f, new Vector3(0f, -7f, 0f));
        for (int i = 0; i < 3; i++) Part(_hollow, new Vector3(NookTo - 0.3f + i * 0.085f, 0.0085f, NookBack + 0.175f - i * 0.013f), new Vector3(0.014f, 0.002f, 0.19f), Cream, new Vector3(0f, 9f, 0f));
        var small = new Pieces();
        for (int i = 0; i < 4; i++) small.Ring(new Transform3D(Basis.FromEuler(new Vector3(i * 0.8f, i * 1.3f, 0.4f)), new Vector3(NookFrom + 0.13f, 0.032f, NookBack + 0.13f)), 0.02f, 0.012f, 0.012f, 12, Mustard * (0.85f + 0.08f * i));
        small.Bent(0.0022f, Mustard, new Vector3(NookFrom + 0.15f, 0.004f, NookBack + 0.15f), new Vector3(NookFrom + 0.24f, 0.003f, NookBack + 0.2f), new Vector3(NookFrom + 0.3f, 0.003f, NookBack + 0.14f), new Vector3(NookFrom + 0.38f, 0.003f, NookBack + 0.19f));
        small.Into(_hollow, Plain);
        Picture(_hollow, new Vector3((NookFrom + NookTo) / 2f, 0.345f, NookBack + 0.004f), Drawing.Way);

        // The grating.
        var bars = new Pieces();
        foreach (float y in new[] { 0.012f, LowHigh - 0.012f }) bars.Rod(new Vector3(GrateX, y, Far), new Vector3(GrateX, y, Near), 0.009f, Iron, 6);
        for (int i = 0; i < 6; i++) bars.Rod(new Vector3(GrateX, 0f, Far + 0.025f + i * 0.05f), new Vector3(GrateX, LowHigh, Far + 0.025f + i * 0.05f), 0.006f, Iron * 1.2f, 6);
        bars.Into(_hollow, Plain);

        // Light: cold, from a crack over the small place, and from beyond the grating.
        void Light(Vector3 at, float energy, float range) => _hollow.AddChild(new OmniLight3D { Position = at, LightColor = Cold, LightEnergy = energy, OmniRange = range, OmniAttenuation = 1f, LightVolumetricFogEnergy = 0f });
        Night.Panel(_hollow, new Vector3((NookFrom + NookTo) / 2f, NookHigh - 0.003f, HollowZ - 0.12f), new Vector3(0.36f, 0.004f, 0.012f), Cold, 2.5f);
        Light(new Vector3((NookFrom + NookTo) / 2f, 0.53f, HollowZ - 0.08f), 1.1f, 1.2f);
        Light(new Vector3(On - 0.05f, 0.14f, HollowZ), 1.2f, 1.1f);
        Light(new Vector3(HoleX + 0.05f, 0.17f, HollowZ + 0.1f), 0.5f, 1.2f);

        // Round the cut: black, seen from the near side only; along the cut a thin pale line.
        var ink = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(0.012f, 0.01f, 0.014f), DisableFog = true };
        var pale = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(0.17f, 0.125f, 0.1f), DisableFog = true };
        const float Up = 2.2f, Under = -1.5f, E = 0.002f, End_ = On + 2.5f, Line = 0.006f;
        void InkZ(float x0, float x1, float y0, float y1) => Upright(ink, Vector3.Back, x0, Near + E, x1, Near + E, y0, y1);
        void InkX(float y0, float y1) => Upright(ink, Vector3.Right, X1 + E, Start, X1 + E, Near + E, y0, y1);
        InkX(LowHigh, Up); InkX(Under, -0.01f);
        InkZ(X1 + E, NookFrom, LowHigh, Up); InkZ(NookFrom, NookTo, NookHigh, Up); InkZ(NookTo, On, LowHigh, Up); InkZ(On, End_, Under, Up);
        InkZ(X1 + E, On, Under, -0.01f);
        Upright(ink, Vector3.Forward, X1 + E, Start - E, End_, Start - E, Under, Up); // the garage's wall from behind
        Upright(ink, Vector3.Left, On, Far, On, Near, 0f, LowHigh);                   // where the passage is lost in the dark
        void Mark(float x0, float x1, float y0, float y1) => Upright(pale, Vector3.Back, x0, Near + 2f * E, x1, Near + 2f * E, y0, y1);
        Upright(pale, Vector3.Right, X1 + 2f * E, Start, X1 + 2f * E, Near + 2f * E, LowHigh, LowHigh + Line);
        Mark(X1, NookFrom, LowHigh, LowHigh + Line); Mark(NookTo, On, LowHigh, LowHigh + Line);
        Mark(NookFrom - Line, NookFrom, LowHigh, NookHigh + Line); Mark(NookTo, NookTo + Line, LowHigh, NookHigh + Line);
        Mark(NookFrom, NookTo, NookHigh, NookHigh + Line);

        // What is solid of it (in the end's space, not the room's).
        const float Floor = 0.012f, T = 0.3f;
        void Block(float x0, float x1, float z0, float z1, float y0, float y1) => Solid(new Vector3(x0, y0, z0), new Vector3(x1 - x0, y1 - y0, z1 - z0));
        const float High = Floor + LowHigh, Roof = Floor + NookHigh, L = X0 - T, R = On + T, B = NookBack - T;
        Box(new Vector3(L, -0.4f, B), new Vector3(R - L, 0.4f + Floor, RoomBack - B), null);
        Block(L, X0, Far, Start, 0f, 1f);
        Block(L, NookFrom, B, Far, 0f, 1f);
        Block(NookTo, R, B, Far, 0f, 1f);
        Block(NookFrom, NookTo, B, NookBack, 0f, 1f);
        Block(X1, R, Near, Start, 0f, 1f);
        Block(GrateX - 0.01f, R, Far, Near, 0f, 1f);
        Block(X0, X1, Far, Start, High, 1f);
        Block(X1, NookFrom, Far, Near, High, 1f);
        Block(NookTo, GrateX, Far, Near, High, 1f);
        Block(NookFrom, NookTo, NookBack, Near, Roof, 1f);

        // The ways through, for the cat.
        var bend = new List<Vector3>();
        for (int i = 0; i <= 8; i++)
        {
            float a = i / 8f * Mathf.Pi / 2f;
            bend.Add(new Vector3(HoleX + Round * (1f - Mathf.Cos(a)), Floor, HollowZ + Round * (1f - Mathf.Sin(a))));
        }
        Vector3 G(Vector3 v) => _end.ToGlobal(v);
        Vector3 door = new(HoleX, Floor, RoomBack), nook0 = new(NookFrom, Floor, HollowZ), nook1 = new(NookTo, Floor, HollowZ), last = new(GrateX, Floor, HollowZ);
        _hidden.Add(new CatController.Crawlway(G(door), G(nook0), _end.GlobalBasis * Vector3.Forward) { Bends = bend.ConvertAll(G).ToArray() });
        _hidden.Add(new CatController.Crawlway(G(nook1), G(last), _end.GlobalBasis * Vector3.Right) { Closed = true });
        _spine = [door, .. bend, nook0, nook1, last];
    }

    /// <summary>The picture slides away: the way is there.</summary>
    private void OpenHollow()
    {
        _hollow.Visible = true;
        _flapTurning = -3f; // the air it moves sets the small door swinging
        GetTree().CreateTimer(0.9f).Timeout += () => _player.Crawlways.AddRange(_hidden);
    }

    /// <summary>The cat in there: seen from the side, all the way along, round the bend with it; and the small door it pushes open.</summary>
    private void Hollow(float dt)
    {
        if (!_hollow.Visible) return;
        var cat = _end.ToLocal(_player.GlobalPosition);
        _leak.LightEnergy = Mathf.MoveToward(_leak.LightEnergy, 0.1f, dt * 0.6f);

        // The door lies on its back as it passes, then swings to and fro.
        float past = cat.Z - (RoomBack - 0.05f);
        bool under = Mathf.Abs(cat.X - HoleX) < 0.14f && Mathf.Abs(past) < 0.21f;
        if (!under) _flapWay = 0f;
        else if (_flapWay == 0f) _flapWay = past > 0f ? 1f : -1f;
        float want = _flapWay * 1.2f;
        _flapTurning += ((want - _flapTurn) * (under ? 260f : 45f) - _flapTurning * (under ? 26f : 1.9f)) * Mathf.Min(dt, 0.03f);
        _flapTurn = Mathf.Clamp(_flapTurn + _flapTurning * Mathf.Min(dt, 0.03f), -1.3f, 1.3f);
        _flap.Rotation = new Vector3(_flapTurn, 0f, 0f);

        bool was = _within;
        _within = cat.Z < RoomBack - (was ? -0.02f : 0.1f);
        if (!_within) return;
        // How far along it all; then the view from its near side, evened out over a stretch so that it goes round the bend smoothly.
        float along = 0f, best = float.MaxValue, before = 0f;
        for (int i = 1; i < _spine.Length; i++)
        {
            Vector3 a = _spine[i - 1], to = _spine[i] - a;
            float t = Mathf.Clamp((cat - a).Dot(to) / to.LengthSquared(), 0f, 1f), far = (cat - a - to * t).Length();
            if (far < best) (best, along) = (far, before + t * to.Length());
            before += to.Length();
        }
        along = Mathf.Max(along, 0.24f);
        float open = Mathf.SmoothStep(NookFrom - 0.25f, NookFrom + 0.2f, cat.X) * (1f - Mathf.SmoothStep(NookTo, NookTo + 0.35f, cat.X));
        Vector3 eye = Vector3.Zero, look = Vector3.Zero;
        const int Each = 9;
        for (int i = 0; i < Each; i++)
        {
            var (at, way) = CatController.Crawlway.On(_spine, along + (i - Each / 2) * 0.07f);
            var side = way.Cross(Vector3.Up);
            eye += (at + side * Mathf.Lerp(0.6f, 0.98f, open)) / Each;
            look += side / Each;
        }
        eye.Y = Mathf.Lerp(0.17f, 0.36f, open);
        var down = -look.Normalized() + Vector3.Down * Mathf.Lerp(0.06f, 0.09f, open);
        _view.AsideBy = _end.GlobalBasis * Vector3.Right;
        _view.Aside = _end.GlobalTransform * new Transform3D(Basis.LookingAt(down), eye);
        // Up is away from the view, there and back in the garage.
        if (_view.AsideShare >= 1f) (_view.Yaw, _view.Pitch) = (Mathf.Pi, Mathf.DegToRad(-14f));
    }

    /// <summary>
    /// drive=hollow: takes the drawing of the ship (aside= off= from there), which slides away, then in, through, to the
    /// grating, back and out: AWAY, IN, NOOK, GRATE, BACK, OUT. from=nook begins there; turn=1 turns back in the first stretch. mad=1 (seed=) any way at all from the small place, STUCK, LOST.
    /// </summary>
    private void GoIntoHollow()
    {
        _player.View = null; // (its forward is then the end's -z)
        bool turn = Shot.Args.ContainsKey("turn");
        _player.Position = _end.ToGlobal(new Vector3(HoleX + Shot.Number("aside", 0f), 0.02f, RoomBack + Shot.Number("off", 0.75f)));
        int step = 0;
        float since = 0f, said = 0f, until = 0f, moved = 0f;
        var random = new RandomNumberGenerator { Seed = (ulong)Shot.Number("seed", 1f) };
        bool mad = Shot.Args.ContainsKey("mad"), nook = mad || Shot.Args.GetValueOrDefault("from") == "nook";
        var (way, gait, spot) = (Vector2.Zero, 3, Vector3.Zero);
        void Next(string what, float t) { GD.Print($"HOLLOW {t:0.0}s {what} at={_end.ToLocal(_player.GlobalPosition):0.00}"); step++; since = t; }
        _player.Driver = t =>
        {
            var at = _end.ToLocal(_player.GlobalPosition);
            if (nook && step == 0)
            {
                if (t < 0.1f) { Memory.Seen.Add(Drawing.Leaving); _propped.Shove(); }
                if (t < 4f) return (Vector2.Zero, 0, false);
                _player.Position = _end.ToGlobal(new Vector3(2.6f, 0.02f, HollowZ - 0.1f));
                step = 3; since = t;
                return (Vector2.Zero, 0, false);
            }
            if (mad)
            {
                if (at.Y < -0.05f || at.Y > 0.5f || at.X < RoomLeft || at.X > GrateX || at.Z < NookBack) GD.Print($"LOST {t:0.0}s {at:0.00}");
                if (at.DistanceTo(spot) > 0.15f) (spot, moved) = (at, t);
                if (t - moved > 12f) { GD.Print($"STUCK {t:0.0}s {at:0.00} crawling={_player.Crawling is not null}"); moved = t; }
                if (t > said) { said = t + 5f; GD.Print($"AT {t:0} {at:0.00}"); }
                if (at.Z > RoomBack + 0.6f) { _player.Position = _end.ToGlobal(new Vector3(2.6f, 0.02f, HollowZ - 0.1f)); GD.Print("CAME OUT"); }
                if (t > until) (until, way, gait) = (t + random.RandfRange(0.4f, 2.5f), Vector2.Right.Rotated(random.RandiRange(0, 7) * Mathf.Pi / 4f), random.RandiRange(1, 3));
                return (way, gait, random.Randf() < 0.02f);
            }
            switch (step)
            {
                case 0:
                    if (t < 0.5f) return (Vector2.Zero, 0, false);
                    if (t < 0.52f) _player.Paw();
                    if (_propped.Away) Next("AWAY", t);
                    return (Vector2.Zero, 0, false);
                case 1:
                    if (_player.Crawling is not null) Next("IN", t);
                    return t < since + 1.2f ? (Vector2.Zero, 0, false) : (new Vector2(HoleX - at.X, 1f).Normalized(), 3, false);
                case 2:
                    if (_player.Crawling is null) Next(at.Z > RoomBack ? "OUT" : "NOOK", t);
                    if (turn && at.Z < RoomBack - 0.5f) moved = 1f;
                    if (moved > 0f) return (Vector2.Up, 3, false);
                    return (Vector2.Down, 3, false);
                case 3:
                    if (t < since + Shot.Number("stay", 1f)) return (Vector2.Zero, 0, false);
                    if (_player.Crawling is not null && at.X > GrateX - 0.2f) Next("GRATE", t);
                    return (Vector2.Right, 2, false);
                case 4:
                    if (t > since + 1f && _player.Crawling is null && at.X < NookTo) Next("BACK", t);
                    return (t < since + 1f ? Vector2.Zero : Vector2.Left, 2, false);
                case 5:
                    if (at.Z > RoomBack + 0.15f) Next("OUT", t);
                    return (Vector2.Left, 2, false);
                default: return (Vector2.Zero, 0, false);
            }
        };
        if (Shot.Args.ContainsKey("camlog"))
        {
            float shown = 0f;
            RenderingServer.FramePostDraw += () =>
            {
                if ((shown += (float)GetProcessDeltaTime()) < 0.2f) return;
                shown = 0f;
                GD.Print($"CAM cat={_end.ToLocal(_player.GlobalPosition):0.00} eye={_end.ToLocal(_view.Camera.GlobalPosition):0.00} looks={-(_end.GlobalBasis.Inverse() * _view.Camera.GlobalBasis.Z):0.00} share={_view.AsideShare:0.00}");
            };
        }
    }
}
