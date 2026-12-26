using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// Come right up to a drawing not taken yet, the view goes close to it, all else dark and out of focus: a click,
/// anywhere, or the paw key takes it. No pointer is shown. Walking off, it is let be.
/// </summary>
public partial class Memory
{
    private const float LookFrom = 0.8f; // how far before the drawing the view stops (metres)

    private (Drawing Drawing, Node3D On)? _looking;
    private readonly ColorRect _dark = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private ShaderMaterial _darkLook = null!;
    private float _look;                 // how far into it the view is (0 to 1)
    private float _lookFor;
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
            Input.MouseMode = Input.MouseModeEnum.Captured; // no arrow of the system's over it
        }
        else if (_looking is not null && at is null) Input.MouseMode = _mouseWas;
        (_looking, _lookFor) = (at, 0f);
        if (Shot.Args.ContainsKey("jumplog")) GD.Print($"LOOK {at?.Drawing.Id ?? "away"} cat={Player.GlobalPosition:0.00}");
        if (at is not { } it)
        {
            View.Study = null;
            return;
        }
        var front = it.On.GlobalBasis.Z.Normalized();
        View.AsideBy = front;
        View.Study = new Transform3D(Basis.LookingAt(-front), it.On.GlobalPosition + front * LookFrom * it.On.GlobalBasis.Y.Length());
    }

    /// <summary>Where on the screen the drawing is that it looks at: its middle, and pixels a metre (of the drawing itself, which may hang there larger).</summary>
    private (Vector2 At, float Scale) OnScreen(Node3D on)
    {
        var camera = GetViewport().GetCamera3D();
        var at = camera.UnprojectPosition(on.GlobalPosition);
        return (at, at.DistanceTo(camera.UnprojectPosition(on.GlobalPosition + on.GlobalBasis.Y * 0.1f)) / 0.1f);
    }

    /// <summary>A click, or the paw key: it takes the drawing. True if it was meant for that.</summary>
    private bool LookInput(InputEvent e)
    {
        if (_looking is not { } it || !(e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } || e.IsActionPressed(Controls.Paw))) return false;
        if (_look < 0.5f || _flying is not null) return true; // not before it is seen close
        Remember(it.Drawing);
        (_flying, _flown) = (it.Drawing, 0f);
        (_from, _fromScale) = OnScreen(it.On);
        if (Shot.Args.ContainsKey("jumplog")) GD.Print($"SEEN {it.Drawing.Id} cat={Player.GlobalPosition:0.00}");
        Look(null);
        return true;
    }

    private void StepLook(float dt)
    {
        _look = Mathf.MoveToward(_look, _looking is null ? 0f : 1f, dt / 0.7f);
        _dark.Visible = _look > 0f;
        Player.Beholding = _look > 0f; // the same key press is not for its paw too (the bowl is near)
        _darkLook.SetShaderParameter("much", Mathf.SmoothStep(0f, 1f, _look));
        if (_looking is not { } it) return;
        _lookFor += dt;
        var size = GetViewport().GetVisibleRect().Size;
        var (at, scale) = OnScreen(it.On);
        _darkLook.SetShaderParameter("at", at / size);
        _darkLook.SetShaderParameter("room", Drawing.Size * scale / 2f / size.Y);
        // For checking: click=<s> clicks, takekey=<s> presses E, so long after the view has begun to go close.
        if (Due("click")) foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down });
        if (Due("takekey")) foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.E, Keycode = Key.E, Pressed = down });

        bool Due(string key) => Shot.Args.ContainsKey(key) && _lookFor >= Shot.Number(key, 1f) && _lookFor - dt < Shot.Number(key, 1f);
    }
}
