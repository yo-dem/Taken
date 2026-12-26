using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// Come near a drawing not taken yet, the view goes close to it, all else dark and out of focus: a click,
/// anywhere, or the paw key takes it. No pointer is shown. Walking off, it is let be.
/// </summary>
public partial class Memory
{
    private const float LookFrom = 0.8f; // how far before the drawing the view stops (metres)

    private Hung? _looking;
    private bool _wanted;                // the key pressed already, as the view was still going there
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

    private void Look(Hung? at)
    {
        if (_looking is null && at is not null)
        {
            _mouseWas = Input.MouseMode;
            Input.MouseMode = Input.MouseModeEnum.Captured; // no arrow of the system's over it
        }
        else if (_looking is not null && at is null) Input.MouseMode = _mouseWas;
        (_looking, _lookFor, _wanted) = (at, 0f, false);
        if (Shot.Args.ContainsKey("jumplog")) GD.Print($"LOOK {at?.Of.Id ?? "away"} cat={Player.GlobalPosition:0.00}");
        if (at is not { } it)
        {
            View.Study = null;
            return;
        }
        var front = it.GlobalBasis.Z.Normalized();
        View.AsideBy = front;
        View.Study = new Transform3D(Basis.LookingAt(-front), it.GlobalPosition + front * LookFrom * it.GlobalBasis.Y.Length());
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
        if (_looking is null || !(e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } || e.IsActionPressed(Controls.Paw))) return false;
        _wanted = true;
        return true;
    }

    private void Take(Hung it)
    {
        Remember(it.Of);
        (_flying, _flown) = (it.Of, 0f);
        (_from, _fromScale) = OnScreen(it);
        if (Shot.Args.ContainsKey("jumplog")) GD.Print($"SEEN {it.Of.Id} cat={Player.GlobalPosition:0.00}");
        Look(null);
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
        var (at, scale) = OnScreen(it);
        _darkLook.SetShaderParameter("at", at / size);
        _darkLook.SetShaderParameter("room", Drawing.Size * scale / 2f / size.Y);
        // Not before it is seen close, and the one before it is away.
        if (_wanted && _look > 0.5f && _lookFor > 0.35f && (_flying is null || _flown > 0.8f)) { Take(it); return; }
        // For checking: click=<s> clicks, takekey=<s> presses E, so long after the view has begun to go close.
        if (Due("click")) foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down });
        if (Due("takekey")) foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.E, Keycode = Key.E, Pressed = down });

        bool Due(string key) => Shot.Args.ContainsKey(key) && _lookFor >= Shot.Number(key, 1f) && _lookFor - dt < Shot.Number(key, 1f);
    }
}
