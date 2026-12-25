using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// Come right up to a drawing not taken yet, the view goes close to it, all else dark and out of focus, and a paw of
/// paper is the pointer: a click on the drawing takes it. Walking off, it is let be.
/// </summary>
public partial class Memory
{
    private const float LookFrom = 0.8f; // how far before the drawing the view stops (metres)
    private const float TapFor = 0.38f, TakenAt = 0.15f; // a tap of the paw (seconds), and when in it the drawing comes off

    private (Drawing Drawing, Node3D On)? _looking;
    private readonly ColorRect _dark = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private ShaderMaterial _darkLook = null!;
    private float _look;                 // how far into it the view is (0 to 1)
    private float _lookFor;
    private Vector2 _paw, _pawWent;      // where the paw is on the screen, and which way it goes
    private float _tap = -1f;            // how far through a tap (seconds; negative: none)
    private bool _takes;                 // and whether it takes the drawing
    private Input.MouseModeEnum _mouseWas;

    private void ReadyLook()
    {
        _darkLook = new ShaderMaterial { Shader = GD.Load<Shader>("res://scenes/alley/look.gdshader") };
        _dark.Material = _darkLook;
        _dark.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _dark.Visible = false;
        AddChild(_dark);
    }

    private void Look((Drawing Drawing, Node3D On)? at)
    {
        if (_looking is null && at is not null)
        {
            _mouseWas = Input.MouseMode;
            Input.MouseMode = Input.MouseModeEnum.Captured; // no arrow of the system's: only the paw
            var size = GetViewport().GetVisibleRect().Size;
            (_paw, _pawWent) = (new Vector2(size.X * 0.6f, size.Y * 0.68f), Vector2.Zero);
        }
        else if (_looking is not null && at is null) Input.MouseMode = _mouseWas;
        (_looking, _lookFor, Player.Beholding) = (at, 0f, at is not null);
        if (Shot.Args.ContainsKey("jumplog")) GD.Print($"LOOK {at?.Drawing.Id ?? "away"} cat={Player.GlobalPosition:0.00}");
        if (at is not { } it)
        {
            View.Study = null;
            return;
        }
        var front = it.On.GlobalBasis.Z.Normalized();
        View.AsideBy = front;
        View.Study = new Transform3D(Basis.LookingAt(-front), it.On.GlobalPosition + front * LookFrom);
    }

    /// <summary>Where on the screen the drawing is that it looks at: its middle, and pixels a metre.</summary>
    private (Vector2 At, float Scale) OnScreen(Node3D on)
    {
        var camera = GetViewport().GetCamera3D();
        var at = camera.UnprojectPosition(on.GlobalPosition);
        return (at, at.DistanceTo(camera.UnprojectPosition(on.GlobalPosition + Vector3.Up * 0.1f)) / 0.1f);
    }

    /// <summary>What is meant for the paw; true if it was.</summary>
    private bool LookInput(InputEvent e)
    {
        if (_looking is null) return false;
        if (e is InputEventMouseMotion m) MovePaw(m.Relative);
        else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Tap(OverIt());
        else if (e.IsActionPressed(Controls.Paw)) Tap(true); // the paw key takes it wherever the pointer is
        else return false;
        return true;
    }

    private void MovePaw(Vector2 by)
    {
        var size = GetViewport().GetVisibleRect().Size;
        _paw = (_paw + by).Clamp(Vector2.Zero, size);
        _pawWent += by;
    }

    private bool OverIt()
    {
        if (_looking is not { } it) return false;
        var (at, scale) = OnScreen(it.On);
        var off = (_paw - at).Abs();
        return off.X < Drawing.Size.X * scale * 0.52f && off.Y < Drawing.Size.Y * scale * 0.52f;
    }

    private void Tap(bool takes)
    {
        if (_look < 0.5f || (_tap >= 0f && _takes)) return;
        (_tap, _takes) = (0f, takes);
        if (Shot.Args.ContainsKey("jumplog")) GD.Print($"TAP {(takes ? "on it" : "beside it")}");
    }

    private void StepLook(float dt)
    {
        _look = Mathf.MoveToward(_look, _looking is null ? 0f : 1f, dt / 0.7f);
        _pawWent *= Mathf.Exp(-dt * 9f);
        _dark.Visible = _look > 0f;
        if (_looking is { } it)
        {
            _lookFor += dt;
            LookPress(dt);
            var size = GetViewport().GetVisibleRect().Size;
            MovePaw(Input.GetVector(Controls.LookLeft, Controls.LookRight, Controls.LookUp, Controls.LookDown) * size.Y * dt);
            var (at, scale) = OnScreen(it.On);
            _darkLook.SetShaderParameter("at", at / size);
            _darkLook.SetShaderParameter("room", Drawing.Size * scale / 2f / size.Y);
        }
        _darkLook.SetShaderParameter("much", Mathf.SmoothStep(0f, 1f, _look));
        if (_tap < 0f) return;
        float was = _tap;
        _tap += dt;
        if (_takes && was < TakenAt && _tap >= TakenAt && _looking is { } taken)
        {
            Remember(taken.Drawing);
            (_flying, _flown) = (taken.Drawing, 0f);
            (_from, _fromScale) = OnScreen(taken.On);
            if (Shot.Args.ContainsKey("jumplog")) GD.Print($"SEEN {taken.Drawing.Id} cat={Player.GlobalPosition:0.00}");
        }
        if (_tap < TapFor) return;
        _tap = -1f;
        if (_takes) Look(null);
        _takes = false;
    }

    /// <summary>For checking: click=&lt;s&gt; moves the real mouse and clicks, so long after the view has begun to go close; miss=1 beside it first.</summary>
    private void LookPress(float dt)
    {
        if (!Shot.Args.ContainsKey("click")) return;
        float at = Shot.Number("click", 1.5f), was = _lookFor - dt;
        bool Now(float t) => was < t && _lookFor >= t;
        bool miss = Shot.Args.ContainsKey("miss");
        void Click() { foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down }); }
        if (miss && Now(at - 0.8f)) Input.ParseInputEvent(new InputEventMouseMotion { Relative = new Vector2(250f, 0f) });
        if (miss && Now(at - 0.7f)) Click();
        if (miss && Now(at - 0.1f)) Input.ParseInputEvent(new InputEventMouseMotion { Relative = new Vector2(-250f, 0f) });
        if (Now(at)) Click();
    }

    // ---- The paw ----

    private static readonly Color Fur = new(0.96f, 0.93f, 0.87f), Ginger = new(0.87f, 0.5f, 0.24f), Pad = new(0.93f, 0.6f, 0.6f);
    private static readonly Vector2[] Arm = [new(-11f, 8f), new(11f, 8f), new(13f, 30f), new(12f, 62f), new(-12f, 62f), new(-13f, 30f)];
    private static readonly Vector2[] Sock = [new(-11f, 8f), new(11f, 8f), new(12.4f, 24f), new(5f, 29f), new(0f, 24f), new(-6f, 30f), new(-12.4f, 24f)];
    private static readonly Vector2[] Palm = [new(-15f, 8f), new(-18f, -3f), new(-13f, -13f), new(0f, -17f), new(13f, -13f), new(18f, -3f), new(15f, 8f), new(8f, 14f), new(-8f, 14f)];
    private static readonly Vector2[] Middle = [new(-9f, 4f), new(-7f, -3f), new(0f, -7.5f), new(7f, -3f), new(9f, 4f), new(4.5f, 7f), new(0f, 5f), new(-4.5f, 7f)];
    private static readonly Vector2[] Toes = [new(-15f, -12f), new(-5.6f, -19f), new(5.6f, -19f), new(15f, -12f)];

    /// <summary>The kitten's paw, its pads to the screen, cut out of card; it leans the way it goes, and tapping it presses down, its toes opening.</summary>
    private void DrawPaw(Page on, float unit)
    {
        if (_look <= 0.35f || (_looking is null && _tap < 0f)) return;
        float come = Mathf.SmoothStep(0.35f, 1f, _look), t = Mathf.Clamp(_tap / TapFor, 0f, 1f);
        float press = _tap < 0f ? 0f : t < 0.35f ? Mathf.SmoothStep(0f, 0.35f, t) : Mathf.Cos((t - 0.35f) / 0.65f * Mathf.Pi * 1.5f) * (1f - (t - 0.35f) / 0.65f); // down, and back a little past
        float over = OverIt() ? 1f : 0f;
        float big = unit * (1.55f + 0.1f * over) * (1f - 0.2f * press), lean = Mathf.Clamp(_pawWent.X / unit * 0.004f, -0.35f, 0.35f) - 0.12f - 0.1f * press;
        var at = _paw + new Vector2(0f, (1f - come) * 220f * unit);

        void Cut(Vector2[] shape, Color colour, Vector2 off, float scale = 1f)
        {
            var points = new Vector2[shape.Length + 1];
            for (int i = 0; i < shape.Length; i++) points[i] = shape[i] * scale + off;
            points[^1] = points[0];
            on.DrawColoredPolygon(points[..^1], colour);
            on.DrawPolyline(points, colour.Lerp(Colors.White, 0.45f), 0.9f, true);
        }
        // A toe: six-sided, one half of it in the shade, as folded.
        void Toe(Vector2 middle, float wide, Color colour)
        {
            var round = new Vector2[6];
            for (int i = 0; i < 6; i++) round[i] = Vector2.FromAngle(Mathf.Tau * i / 6f + Mathf.Pi / 6f) * new Vector2(wide * 0.9f, wide * 1.12f);
            Cut(round, colour, middle);
            on.DrawColoredPolygon([middle + round[0], middle + round[1], middle + round[2], middle], colour * new Color(0.88f, 0.86f, 0.88f));
        }

        // Its shadow, nearer under it as it presses.
        var fall = new Vector2(5f, 7f) * unit * (1f - 0.8f * Mathf.Max(0f, press));
        on.DrawSetTransform(at + fall, lean, Vector2.One * big);
        foreach (var shape in new[] { Arm, Palm }) on.DrawColoredPolygon(shape, new Color(0f, 0f, 0f, 0.3f * come));
        foreach (var toe in Toes) on.DrawCircle(toe * (1f + 0.12f * press), 7f, new Color(0f, 0f, 0f, 0.3f * come));

        on.DrawSetTransform(at, lean, Vector2.One * big);
        Cut(Arm, Ginger, Vector2.Zero);
        on.DrawColoredPolygon([new(3f, 8f), new(11f, 8f), new(13f, 30f), new(12f, 62f), new(1f, 62f)], Ginger * new Color(0.88f, 0.84f, 0.84f));
        on.DrawColoredPolygon(Sock, Fur);
        Cut(Palm, Fur, Vector2.Zero);
        on.DrawColoredPolygon([new(0f, -17f), new(13f, -13f), new(18f, -3f), new(15f, 8f), new(8f, 14f), new(2f, 0f)], Fur * new Color(0.92f, 0.9f, 0.92f));
        float open = 1f + 0.05f * over + 0.16f * press;
        foreach (var toe in Toes)
        {
            Toe(toe * open, 6.8f, Fur);
            Toe(toe * open + new Vector2(0f, 0.8f), 3.5f, Pad);
        }
        Cut(Middle, Pad, Vector2.Zero, 1f + 0.1f * press);
        on.DrawSetTransform(Vector2.Zero);
    }
}
