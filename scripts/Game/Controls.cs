using Godot;

namespace Taken.Game;

/// <summary>
/// The game's input actions, made in code so they need no setting up in the editor: keyboard and
/// gamepad side by side. (They could equally live in Project Settings > Input Map.)
/// </summary>
public static class Controls
{
    public const string Forward = "move_forward", Back = "move_back", Left = "move_left", Right = "move_right";
    public const string StickForward = "stick_forward", StickBack = "stick_back", StickLeft = "stick_left", StickRight = "stick_right";
    public const string Trot = "trot", Leap = "leap", Low = "low", Paw = "paw", Memory = "memory", Zoom = "zoom";
    public const string LookLeft = "look_left", LookRight = "look_right", LookUp = "look_up", LookDown = "look_down";

    /// <summary>When a click only took the mouse into the window (milliseconds): it is not a paw's.</summary>
    public static ulong MouseTaken { private get; set; }

    /// <summary>The paw key (E, a click, X) just pressed.</summary>
    public static bool PawPressed => Input.IsActionJustPressed(Paw) && (MouseTaken == 0 || Time.GetTicksMsec() - MouseTaken > 150);

    public static void Ensure()
    {
        if (InputMap.HasAction(Forward)) return;
        Keys(Forward, Key.W, Key.Up);
        Keys(Back, Key.S, Key.Down);
        Keys(Left, Key.A, Key.Left);
        Keys(Right, Key.D, Key.Right);
        Keys(Trot, Key.Shift);
        Keys(Leap, Key.Space);
        Keys(Low, Key.C);
        Keys(Paw, Key.E);
        InputMap.ActionAddEvent(Paw, new InputEventMouseButton { ButtonIndex = MouseButton.Left });
        Keys(Memory, Key.Tab, Key.I);

        Add(Zoom);
        InputMap.ActionAddEvent(Zoom, new InputEventMouseButton { ButtonIndex = MouseButton.Right });
        Axis(Zoom, JoyAxis.TriggerLeft, 1f);
        Axis(StickForward, JoyAxis.LeftY, -1f);
        Axis(StickBack, JoyAxis.LeftY, 1f);
        Axis(StickLeft, JoyAxis.LeftX, -1f);
        Axis(StickRight, JoyAxis.LeftX, 1f);
        Axis(LookLeft, JoyAxis.RightX, -1f);
        Axis(LookRight, JoyAxis.RightX, 1f);
        Axis(LookUp, JoyAxis.RightY, -1f);
        Axis(LookDown, JoyAxis.RightY, 1f);
        Button(Leap, JoyButton.A);
        Button(Trot, JoyButton.RightShoulder);
        Button(Low, JoyButton.B);
        Button(Paw, JoyButton.X);
        Button(Memory, JoyButton.Y);
    }

    private static void Add(string action)
    {
        if (!InputMap.HasAction(action)) InputMap.AddAction(action, 0.15f);
    }

    private static void Keys(string action, params Key[] keys)
    {
        Add(action);
        foreach (var key in keys) InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = key });
    }

    private static void Axis(string action, JoyAxis axis, float sign)
    {
        Add(action);
        InputMap.ActionAddEvent(action, new InputEventJoypadMotion { Axis = axis, AxisValue = sign });
    }

    private static void Button(string action, JoyButton button)
    {
        Add(action);
        InputMap.ActionAddEvent(action, new InputEventJoypadButton { ButtonIndex = button });
    }
}
