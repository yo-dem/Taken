using Godot;

namespace Taken.Game;

/// <summary>
/// A camera behind the cat, a little above it. The mouse (click in the window to take it, Esc to let
/// it go) or the right stick turn it round the cat; the wheel brings it nearer or further. It never
/// goes through a wall: it comes in front of it. When the game starts it comes in from far off and
/// high up, slowing as it nears the cat.
/// </summary>
public partial class FollowCamera : Node3D
{
    public Node3D? Target;
    public float Yaw, Pitch = Mathf.DegToRad(-14f);
    public float Distance = 1f;
    public bool Intro = true; // the opening glide in from far off

    // The opening glide: from this far off, this much higher and turned this much aside (seconds,
    // metres, degrees); turning the wheel or the view takes over at once.
    private const float IntroSeconds = 4f, IntroDistance = 6f, IntroRise = 32f, IntroTurn = 50f;
    private float _intro = -1f;

    private SpringArm3D _arm = null!;
    private Camera3D _camera = null!;

    public Camera3D Camera => _camera;

    public override void _Ready()
    {
        _arm = new SpringArm3D { SpringLength = Distance, Margin = 0.03f };
        _arm.Shape = new SphereShape3D { Radius = 0.03f };
        AddChild(_arm);
        _camera = new Camera3D { Fov = 55f, Near = 0.02f, Far = 80f };
        _arm.AddChild(_camera);
        _camera.MakeCurrent();
        if (Target is not null) GlobalPosition = Aim();
        if (Intro) _intro = 0f;
        Place();
    }

    /// <summary>The camera does not come in front of this (the cat itself).</summary>
    public void Ignore(CollisionObject3D body) => _arm.AddExcludedObject(body.GetRid());

    public override void _UnhandledInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }:
                Input.MouseMode = Input.MouseModeEnum.Captured;
                break;
            case InputEventKey { PhysicalKeycode: Key.Escape, Pressed: true }:
                Input.MouseMode = Input.MouseModeEnum.Visible;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true } when _intro >= 0f:
                Distance = Glide().distance; // takes over from where the glide is
                _intro = -1f;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true }:
                Distance = Mathf.Max(0.3f, Distance * 0.9f);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true }:
                Distance = Mathf.Min(3f, Distance / 0.9f);
                break;
            case InputEventMouseMotion m when Input.MouseMode == Input.MouseModeEnum.Captured:
                Yaw -= m.Relative.X * 0.004f;
                Pitch -= m.Relative.Y * 0.003f;
                break;
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        var look = Input.GetVector(Controls.LookLeft, Controls.LookRight, Controls.LookUp, Controls.LookDown);
        Yaw -= look.X * 2.5f * dt;
        Pitch -= look.Y * 1.8f * dt;
        if (_intro >= 0f && (_intro += dt) >= IntroSeconds) _intro = -1f;
        if (Target is not null) GlobalPosition = GlobalPosition.Lerp(Aim(), 1f - Mathf.Exp(-dt * 10f));
        Place();
    }

    // A point just above the cat's back.
    private Vector3 Aim() => Target!.GlobalPosition + new Vector3(0f, 0.09f, 0f);

    // Where the opening glide has got to: how far, how much higher and how much aside. It slows to
    // a stop on arrival, never ending with a jolt.
    private (float distance, float rise, float turn) Glide()
    {
        float left = 1f - Mathf.Clamp(_intro / IntroSeconds, 0f, 1f);
        float k = left * left * left; // what is left of the way, easing out
        return (Distance + (IntroDistance - Distance) * k, Mathf.DegToRad(IntroRise) * k, Mathf.DegToRad(IntroTurn) * k);
    }

    private void Place()
    {
        Pitch = Mathf.Clamp(Pitch, Mathf.DegToRad(-70f), Mathf.DegToRad(20f));
        var (distance, rise, turn) = _intro >= 0f ? Glide() : (Distance, 0f, 0f);
        Rotation = new Vector3(Mathf.Max(Pitch - rise, Mathf.DegToRad(-80f)), Yaw + turn, 0f);
        _arm.SpringLength = distance;
    }
}
