using System.Collections.Generic;
using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// What the kitten remembers: the drawings it has seen. One it comes right up to, and the player takes (Memory.Look.cs),
/// flies off the wall (a copy: the drawing stays there) into the corner of the screen; TAB or I opens them all, one after the other, the game
/// standing still meanwhile.
/// </summary>
public partial class Memory : CanvasLayer
{
    public required CatController Player;
    public required FollowCamera View;
    public required IReadOnlyList<Hung> Hung;

    /// <summary>Something is going on that is to be seen: no going close to a drawing now.</summary>
    public System.Func<bool>? Busy;

    /// <summary>Seen so far, in the story's order; kept from one place to the next.</summary>
    public static readonly List<Drawing> Seen = [];
    private static Drawing? _last;

    // How near the cat must come to the wall it hangs on (metres), and for how long it must be there.
    public const float SeenFrom = 1.2f, Looking = 0.05f;
    private const float FlyFor = 1.6f;

    /// <summary>One just taken is out of the way so long after, and the view back behind the cat (seconds).</summary>
    public const float Shows = 1.7f;

    private readonly Page _page = new();
    private readonly CanvasGroup _whole = new(); // it fades as one, never a piece showing through another
    private float _looked;
    private bool _open;
    private float _shown;             // how far open it is (0 to 1)
    private int _at;                  // which one is in the middle
    private float _slid;              // and where the row is, on its way there
    private Drawing? _flying;
    private float _flown;
    private Vector2 _from;            // where on the screen it left the wall, and how big
    private float _fromScale;
    private float _corner;            // how long the corner's sign still shows

    public override void _Ready()
    {
        Layer = 10;
        ProcessMode = ProcessModeEnum.Always; // it goes on while the game stands still
        _page.Draws = Draw;
        _page.MouseFilter = Control.MouseFilterEnum.Ignore;
        ReadyLook();
        Player.Drawings = Waiting;
        AddChild(_whole);
        _whole.AddChild(_page);
        // For checking: gallery=<n> has the first n in it already, and opens it.
        if (!Shot.Args.ContainsKey("gallery")) return;
        for (int i = 0; i < (int)Shot.Number("gallery", 0f); i++) Remember(Drawing.All[i % Drawing.All.Count]);
        Open(true);
        _at = (int)Shot.Number("page", _at);
    }

    /// <summary>Those not taken yet, for the cat to turn its head to.</summary>
    private IEnumerable<(Vector3 At, Vector3 Front)> Waiting()
    {
        foreach (var hung in Hung)
            if (!Seen.Contains(hung.Of)) yield return (hung.GlobalPosition, hung.GlobalBasis.Z);
    }

    /// <summary>Leaving the scene, the game never stays stopped.</summary>
    public override void _ExitTree()
    {
        if (_open) GetTree().Paused = false;
        if (_looking is not null) Input.MouseMode = _mouseWas;
    }

    private static void Remember(Drawing drawing)
    {
        if (Seen.Contains(drawing)) return;
        Seen.Add(drawing);
        Seen.Sort((a, b) => IndexOf(a).CompareTo(IndexOf(b)));
        _last = drawing;
    }

    private void Open(bool open)
    {
        _open = open;
        GetTree().Paused = open;
        if (!open) return;
        _at = _last is null ? 0 : Mathf.Max(0, Seen.IndexOf(_last)); // at the last one found
        _slid = _at;
        _corner = 0f;
    }

    public override void _Input(InputEvent e)
    {
        if (e.IsActionPressed(Controls.Memory)) Open(!_open);
        else if (!_open)
        {
            if (LookInput(e)) GetViewport().SetInputAsHandled();
            return;
        }
        else if (e is InputEventKey { Pressed: true, PhysicalKeycode: Key.Escape }) Open(false);
        else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown } || Way(Controls.Right, Controls.StickRight)) Turn(1);
        else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp } || Way(Controls.Left, Controls.StickLeft)) Turn(-1);
        GetViewport().SetInputAsHandled(); // nothing of it for the game

        bool Way(string key, string stick) => e.IsActionPressed(key) || (e is InputEventJoypadMotion && e.IsAction(stick) && Input.IsActionJustPressed(stick));
        void Turn(int by) => _at = Mathf.Clamp(_at + by, 0, Mathf.Max(0, Seen.Count - 1));
    }

    public override void _Process(double delta)
    {
        Press((float)delta);
        float dt = (float)delta;
        _shown = Mathf.MoveToward(_shown, _open ? 1f : 0f, dt / 0.22f);
        _slid += (_at - _slid) * (1f - Mathf.Exp(-dt * 11f));
        if (!_open)
        {
            Watch(dt);
            StepLook(dt);
            if (_flying is not null && (_flown += dt / FlyFor) >= 1f) (_flying, _corner) = (null, 5f);
            _corner = Mathf.Max(0f, _corner - dt);
        }
        _page.Visible = _shown > 0f || _flying is not null || _corner > 0f;
        _page.Size = GetViewport().GetVisibleRect().Size; // (in a group it has no anchors to go by)
        _whole.Visible = _page.Visible;
        _whole.SelfModulate = Colors.White with { A = _shown > 0f ? Mathf.SmoothStep(0f, 1f, _shown) : 1f };
        if (_page.Visible) _page.QueueRedraw();
    }

    private float _pressing;

    /// <summary>For checking: tab=&lt;s&gt; presses real keys then: TAB, half a second later A, then D, then I to close.</summary>
    private void Press(float dt)
    {
        if (!Shot.Args.ContainsKey("tab")) return;
        float was = _pressing - Shot.Number("tab", 1f), now = was + dt;
        _pressing += dt;
        foreach (var (at, key) in new[] { (0f, Key.Tab), (0.5f, Key.A), (1f, Key.D), (1.5f, Key.I) })
        {
            if (was < at && now >= at) Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = true });
            if (was < at + 0.1f && now >= at + 0.1f)
            {
                Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key });
                GD.Print($"MEMORY {key}: open={_open} paused={GetTree().Paused} at={_at} of {Seen.Count} cat={Player.GlobalPosition:0.00}");
            }
        }
    }

    /// <summary>
    /// The cat near a drawing not taken yet, nothing between: the view goes to it. With several near, to the first of them in
    /// the story, then on to the next, and never to and fro between two. Coming along the wall will do: it must not have its
    /// back to it, or else the player look that way.
    /// </summary>
    private void Watch(float dt)
    {
        if (_flying is not null && _flown < 0.1f) return; // (the view goes straight on to the next, behind the copy flying off)
        Hung? best = null;
        int first = int.MaxValue;
        foreach (var it in Hung)
        {
            if (Seen.Contains(it.Of)) continue;
            // The one it looks at already is let go of less easily.
            bool now = _looking == it;
            float held = now ? 0.12f : 0f;
            Vector3 at = it.GlobalPosition, front = it.GlobalBasis.Z.Normalized(), to = Player.GlobalPosition - at;
            front = (front with { Y = 0f }).Normalized();
            float aside = Mathf.Abs(to.Dot((it.GlobalBasis.X with { Y = 0f }).Normalized())) - held;
            if (to.Dot(front) < 0.05f || to.Dot(front) > it.From + held || aside > it.Aside) continue;
            float cat = Player.GlobalBasis.Z.Dot(front), view = -new Vector3(Mathf.Sin(View.Yaw), 0f, Mathf.Cos(View.Yaw)).Dot(front);
            if (cat > 0.5f || (!it.Passing && cat > -0.5f && view > -0.5f) || !Clear(at + front * 0.06f, Player.GlobalPosition with { Y = at.Y })) continue;
            int order = now ? -1 : IndexOf(it.Of);
            if (order < first) (best, first) = (it, order);
        }
        // (On a chair or a cushion the key is for sleeping; flat in a passage it has no eyes for it.)
        if (Player.OnBed || Player.Crawling is not null || Busy?.Invoke() == true) best = null;
        if (best == _looking) { _looked = 0f; return; }
        if (best is null) { Look(null); _looked = 0f; return; }
        if (_looked == 0f) Player.Behold(best.GlobalPosition);
        if ((_looked += dt) < Looking) return;
        _looked = 0f;
        Look(best);
    }

    private static int IndexOf(Drawing of)
    {
        for (int i = 0; i < Drawing.All.Count; i++) if (Drawing.All[i] == of) return i;
        return int.MaxValue;
    }

    /// <summary>No wall between (what stands on the floor does not count: it is asked as high up as the drawing hangs).</summary>
    private bool Clear(Vector3 from, Vector3 to)
    {
        using var query = PhysicsRayQueryParameters3D.Create(from, to, uint.MaxValue ^ CatController.SlopeLayer ^ CatController.PawLayer);
        query.Exclude = [Player.GetRid()];
        return Player.GetWorld3D().DirectSpaceState.IntersectRay(query).Count == 0;
    }

    // ---- Drawing it all ----

    private static readonly Color Night_ = new(0.045f, 0.04f, 0.075f), Pale = new(0.86f, 0.83f, 0.74f);

    private void Draw(Page on)
    {
        var size = on.Size;
        float unit = size.Y / 648f; // as on a window that high
        var corner = new Vector2(size.X - 58f * unit, 86f * unit);
        if (_corner > 0f && _shown <= 0f) Corner(on, corner, unit, Mathf.Min(1f, Mathf.Min(_corner, 5f - _corner + 0.4f) / 0.4f));
        if (_flying is { } flying)
        {
            // Off the wall toward one, then small into the corner.
            float t = _flown, rise = Mathf.SmoothStep(0f, 0.25f, t), go = Mathf.SmoothStep(0.35f, 1f, t);
            float large = 0.62f * size.Y / Drawing.Size.Y, scale = Mathf.Lerp(Mathf.Lerp(_fromScale, large, rise), 34f * unit / Drawing.Size.X, go);
            var at = _from.Lerp(size / 2f, rise).Lerp(corner, go) + Vector2.Up * 40f * unit * Mathf.Sin(Mathf.Pi * go);
            Sheet(on, flying, at, scale, flying.Tilt * (1f - rise) + 10f * Mathf.Sin(Mathf.Pi * go), 0f);
        }
        if (_shown <= 0f) return;

        float open = Mathf.SmoothStep(0f, 1f, _shown); // (how far it has come up into its place; the fading is the whole's)
        on.DrawRect(new Rect2(Vector2.Zero, size), Night_ with { A = 0.9f });
        float each = 0.66f * size.Y / Drawing.Size.Y; // pixels a metre, for the one in the middle
        var middle = new Vector2(size.X / 2f, size.Y * 0.47f + 30f * unit * (1f - open));
        if (Seen.Count == 0)
        {
            // Nothing yet: the places of them all, waiting.
            const int Across = 4;
            for (int i = 0; i < Drawing.Whole; i++)
            {
                int row = i / Across, rows = (Drawing.Whole + Across - 1) / Across;
                var at = size / 2f + new Vector2((i % Across - (Across - 1) / 2f) * 200f, (row - (rows - 1) / 2f) * 172f + 30f * (1f - open)) * unit;
                Place(on, at, 300f * unit);
            }
            return;
        }
        // The furthest first, the middle one over them all.
        var order = new List<int>();
        for (int i = 0; i < Seen.Count; i++) if (Mathf.Abs(i - _slid) < 2.5f) order.Add(i);
        order.Sort((a, b) => Mathf.Abs(b - _slid).CompareTo(Mathf.Abs(a - _slid)));
        foreach (int i in order)
        {
            float off = i - _slid, far = Mathf.Min(1f, Mathf.Abs(off));
            float x = off * 0.5f * size.Y * 1.3f;
            Sheet(on, Seen[i], middle + new Vector2(x, 20f * unit * far), each * Mathf.Lerp(1f, 0.55f, far) * Mathf.Lerp(0.92f, 1f, open), Seen[i].Tilt * 0.6f, 0.6f * far);
        }
        // Below, the whole story small: each found in its place, the places of the others empty.
        for (int i = 0; i < Drawing.Whole; i++)
        {
            var at = new Vector2(size.X / 2f + (i - (Drawing.Whole - 1) / 2f) * 64f * unit, size.Y * 0.905f);
            var drawing = i < Drawing.All.Count && Seen.Contains(Drawing.All[i]) ? Drawing.All[i] : null;
            if (drawing is null) { Place(on, at, 96f * unit); continue; }
            bool here = Seen[_at] == drawing;
            Sheet(on, drawing, at, (here ? 118f : 96f) * unit, 0f, here ? 0f : 0.45f);
        }
        // Where there are more, a paper arrow that way.
        foreach (int way in new[] { -1, 1 })
            if (_at + way >= 0 && _at + way < Seen.Count)
            {
                var tip = new Vector2(size.X / 2f + way * (size.X / 2f - 26f * unit), size.Y * 0.47f);
                Vector2[] arrow = [tip, tip + new Vector2(-way * 20f, -17f) * unit, tip + new Vector2(-way * 14f, 0f) * unit, tip + new Vector2(-way * 20f, 17f) * unit];
                on.DrawColoredPolygon(arrow, Pale with { A = 0.7f });
                on.DrawPolyline([.. arrow, arrow[0]], Pale with { A = 0.7f }, unit, true);
            }
    }

    /// <summary>The place of a drawing not found yet: a faint sheet, its edge dashed; so many pixels a metre.</summary>
    private static void Place(Page on, Vector2 at, float scale)
    {
        var half = Drawing.Size * scale / 2f;
        on.DrawRect(new Rect2(at - half, half * 2f), Pale with { A = 0.06f });
        Vector2[] corners = [at - half, at + new Vector2(half.X, -half.Y), at + half, at + new Vector2(-half.X, half.Y)];
        for (int i = 0; i < 4; i++)
            on.DrawDashedLine(corners[i], corners[(i + 1) % 4], Pale with { A = 0.4f }, Mathf.Max(1f, half.X * 0.02f), half.X * 0.13f);
    }

    /// <summary>The corner's sign: two small sheets, under the bar of its strength.</summary>
    private static void Corner(Page on, Vector2 at, float unit, float shown)
    {
        foreach (var (turn, shade) in new[] { (-11f, 0.62f), (5f, 0.95f) })
        {
            on.DrawSetTransform(at, Mathf.DegToRad(turn));
            on.DrawRect(new Rect2(-17f * unit, -14f * unit, 34f * unit, 28f * unit), new Color(0.34f, 0.24f, 0.18f, shown));
            on.DrawRect(new Rect2(-14.5f * unit, -11.5f * unit, 29f * unit, 23f * unit), new Color(0.8f * shade, 0.76f * shade, 0.6f * shade, shown));
        }
        on.DrawSetTransform(Vector2.Zero);
    }

    /// <summary>A drawing laid flat on the screen: every piece with a little shadow under it and a paler cut edge; so many pixels a metre.</summary>
    private static void Sheet(Page on, Drawing drawing, Vector2 at, float scale, float tilt, float dim)
    {
        float turn = -Mathf.DegToRad(tilt), thin = Mathf.Max(1f, scale * 0.0011f);
        var cuts = new List<Cut>(drawing.Cuts);
        for (int layer = 0; layer <= 9; layer++)
            foreach (var c in cuts)
            {
                if (c.Layer != layer) continue;
                var place = at + new Vector2(c.X, -c.Y).Rotated(turn) * scale;
                var half = new Vector2(c.Wide, c.High) * scale / 2f;
                float own = turn - Mathf.DegToRad(c.Turn);
                if (layer != 1) // (the sheet lies in its frame)
                {
                    on.DrawSetTransform(place + new Vector2(0.0028f, 0.0036f) * scale * (layer == 0 ? 3f : 1f), own);
                    on.DrawRect(new Rect2(-half, half * 2f), new Color(0f, 0f, 0f, 0.28f * (1f - dim)));
                }
                on.DrawSetTransform(place, own);
                on.DrawRect(new Rect2(-half, half * 2f), c.Colour.Lerp(Night_, dim));
                var edge = c.Colour.Lerp(Colors.White, 0.28f).Lerp(Night_, dim);
                on.DrawPolyline([-half, new(half.X, -half.Y), half, new(-half.X, half.Y), -half], edge, thin, true);
            }
        on.DrawSetTransform(Vector2.Zero);
    }

    /// <summary>What it is all drawn on.</summary>
    private sealed partial class Page : Control
    {
        public System.Action<Page> Draws = _ => { };
        public override void _Draw() => Draws(this);
    }
}
