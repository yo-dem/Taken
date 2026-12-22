using Godot;

namespace Taken.Game;

/// <summary>
/// A camera behind the cat, a little above it. The mouse (click in the window to take it, Esc to let
/// it go) or the right stick turn it round the cat; the wheel brings it nearer or further. It never
/// goes through a wall: when something comes between it and the cat (the edge of a block the cat is
/// climbing onto or jumping off, a wall) it rises, smoothly, to look over it, and only if that is not
/// enough does it come in front of it. When the game starts it comes in from far off and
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
        // The arm's own collision is off: how far out it reaches is worked out here (Reach).
        _arm = new SpringArm3D { SpringLength = Distance, Margin = 0.03f, CollisionMask = 0 };
        _arm.Shape = new SphereShape3D { Radius = 0.03f };
        AddChild(_arm);
        _camera = new Camera3D { Fov = 55f, Near = 0.02f, Far = 80f };
        _arm.AddChild(_camera);
        _camera.MakeCurrent();
        if (Target is not null) GlobalPosition = Aim();
        if (Intro) _intro = 0f;
        Place();
    }

    /// <summary>The camera does not come in front of this (the cat itself, or what vanishes when in the way), or does again.</summary>
    public void Ignore(CollisionObject3D body, bool ignore = true)
    {
        if (ignore) _ignored.Add(body.GetRid());
        else _ignored.Remove(body.GetRid());
    }

    private readonly Godot.Collections.Array<Rid> _ignored = [];
    private float _rise;                        // radians: how much higher it looks from, to see over what is in the way
    private readonly SphereShape3D _probe = new() { Radius = 0.03f };

    /// <summary>
    /// Where the view is looked along from: the camera's pivot, but never lower than where it aims,
    /// just above the cat (lagging behind as the cat climbs, it would graze the edge the cat is on).
    /// </summary>
    private Vector3 From()
    {
        var from = GlobalPosition;
        if (Target is not null) from.Y = Mathf.Max(from.Y, Aim().Y);
        return from;
    }

    /// <summary>How far along the arm, at this pitch, the view is clear (a share of its length).</summary>
    private float Clear(float pitch, float yaw, float length)
    {
        var along = Basis.FromEuler(new Vector3(pitch, yaw, 0f)) * Vector3.Back * length;
        var query = new PhysicsShapeQueryParameters3D
        {
            Shape = _probe,
            Transform = new Transform3D(Basis.Identity, From()),
            Motion = along,
            Exclude = _ignored,
        };
        var hit = GetWorld3D().DirectSpaceState.CastMotion(query);
        return hit.Length > 0 ? hit[0] : 1f;
    }

    /// <summary>
    /// How much higher to look from: none if the view is clear, else the least rise (in steps) that
    /// sees past what is in the way, or the most there is. Rising is quick, settling back slow.
    /// </summary>
    private void Rise(float dt, float pitch, float yaw, float length)
    {
        float most = Mathf.DegToRad(-75f), step = Mathf.DegToRad(6f), want = 0f;
        for (int k = 0; k <= 10; k++)
        {
            float p = Mathf.Max(pitch - step * k, most);
            want = pitch - p;
            if (Clear(p, yaw, length) >= 0.85f || p <= most) break;
        }
        // Rising is quick, and quicker still when the view is nearly shut (else the camera is pushed
        // right up against the cat); settling back is slow.
        float now = Clear(Mathf.Max(pitch - _rise, most), yaw, length);
        float rate = want <= _rise ? 2f : now < 0.5f ? 10f : 5f;
        _rise += (want - _rise) * (1f - Mathf.Exp(-dt * rate));
    }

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
        _dt = dt;
        var look = Input.GetVector(Controls.LookLeft, Controls.LookRight, Controls.LookUp, Controls.LookDown);
        Yaw -= look.X * 2.5f * dt;
        Pitch -= look.Y * 1.8f * dt;
        if (_intro >= 0f && (_intro += dt) >= IntroSeconds) _intro = -1f;
        if (Target is not null) GlobalPosition = GlobalPosition.Lerp(Aim(), 1f - Mathf.Exp(-dt * 10f));
        Pitch = Mathf.Clamp(Pitch, Mathf.DegToRad(-70f), Mathf.DegToRad(MaxPitch));
        if (_intro < 0f && IsInsideTree()) Rise(dt, Mathf.Min(Pitch, 0f), Yaw, Distance * Closer());
        Place();
    }

    // A point just above the cat's back; looking up, lower, nearly at the ground (the camera goes down
    // with it, behind the cat, to look up at the sky).
    private Vector3 Aim() => Target!.GlobalPosition + new Vector3(0f, 0.09f - LookUpDrop * Mathf.SmoothStep(0f, Mathf.DegToRad(17f), Mathf.Max(Pitch, 0f)), 0f);

    // Looking up (as Roads does): past level the camera does not go round under the cat; it comes down
    // nearly to the ground, closer, and tilts its view up, so the sky fills the screen.
    // How much lower it goes (metres): down to 4.5 cm off the ground, no lower: the spheres that feel
    // for walls round the view must not touch the floor (they did, and the camera shook, rising and
    // falling back).
    private const float LookUpDrop = 0.045f;
    private const float LookUpCloser = 0.45f; // how much nearer, looking right up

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
        Pitch = Mathf.Clamp(Pitch, Mathf.DegToRad(-70f), Mathf.DegToRad(MaxPitch));
        var (distance, rise, turn) = _intro >= 0f ? Glide() : (Distance, 0f, 0f);
        distance *= Closer();
        Rotation = new Vector3(Mathf.Max(Mathf.Min(Pitch, 0f) - rise - _rise, Mathf.DegToRad(-80f)), Yaw + turn, 0f);
        _camera.Rotation = new Vector3(Mathf.Max(Pitch, 0f), 0f, 0f); // the view tilted up, from where the camera is
        if (_intro >= 0f || !IsInsideTree()) _reach = distance;
        else
        {
            // In quickly (a wall), out again slowly: never a jump.
            float want = Reach(distance);
            var dir = Basis.FromEuler(new Vector3(Rotation.X, Rotation.Y, 0f)) * Vector3.Back;
            if (want < _reach && !Free(GlobalPosition + dir * _reach, 0.03f)) _reach = want; // never inside a wall, not for a frame
            else _reach += (want - _reach) * (1f - Mathf.Exp(-_dt * (want < _reach ? 25f : 4f)));
        }
        _arm.SpringLength = _reach;
        FadeCat();
    }

    /// <summary>
    /// How far out the camera goes. Something in the way right by the cat (the edge it is on, as it
    /// climbs up or jumps down) only hides it a moment, while the camera rises to look over it: the
    /// camera stays where it is, if that place is free, rather than be pushed up against the cat.
    /// Anything else in the way (a wall behind the camera) brings it in, in front of it.
    /// </summary>
    private float Reach(float distance)
    {
        float clear = Clear(Rotation.X, Rotation.Y, distance);
        if (clear >= 1f) return distance;
        var at = GlobalPosition + Basis.FromEuler(new Vector3(Rotation.X, Rotation.Y, 0f)) * Vector3.Back * distance;
        if (clear * distance < 0.4f && Free(at)) return distance;
        return Mathf.Max(distance * clear - 0.03f, 0.05f);
    }

    /// <summary>Whether a camera could stand here, inside nothing.</summary>
    private bool Free(Vector3 at, float radius = 0.06f)
    {
        _spot.Radius = radius;
        var query = new PhysicsShapeQueryParameters3D
        {
            Shape = _spot,
            Transform = new Transform3D(Basis.Identity, at),
            Exclude = _ignored,
        };
        return GetWorld3D().DirectSpaceState.IntersectShape(query, 1).Count == 0;
    }

    /// <summary>How far up the camera may look (degrees).</summary>
    private const float MaxPitch = 82f;

    private float Closer() => 1f - LookUpCloser * Mathf.SmoothStep(0f, Mathf.DegToRad(MaxPitch), Mathf.Max(Pitch, 0f));

    /// <summary>
    /// The cat turns to a ghost of itself (its facets' edges, as Roads draws what hides its player) only
    /// when it is truly in the way of what is looked at: big on the screen and over its middle (looking
    /// up, the camera low behind it, before it drops out of the view), or with the camera right on it.
    /// Seen as usual, small in the middle, it is what is looked at, and stays whole.
    /// </summary>
    private void FadeCat()
    {
        if (Target is not CatController player) return;
        var cat = player.GlobalPosition + Vector3.Up * 0.08f;
        float fade = 1f;
        float far = _camera.GlobalPosition.DistanceTo(cat);
        if (!_camera.IsPositionBehind(cat))
        {
            var size = GetViewport().GetVisibleRect().Size;
            float focal = size.Y * 0.5f / Mathf.Tan(Mathf.DegToRad(_camera.Fov * 0.5f));
            float half = 0.12f / Mathf.Max(far, 0.01f) * focal;                      // the cat's half size on the screen (pixels)
            float off = (_camera.UnprojectPosition(cat) - size * 0.5f).Length();     // how far from the middle
            float over = 1f - Mathf.SmoothStep(half * 0.5f + size.Y * 0.05f, half + size.Y * 0.15f, off);
            float big = Mathf.SmoothStep(size.Y * 0.14f, size.Y * 0.3f, half);
            // Only looking up: seen from above, it stands on the ground it is in front of, hiding nothing.
            float up = Mathf.SmoothStep(Mathf.DegToRad(4f), Mathf.DegToRad(14f), Pitch);
            fade = 1f - over * big * up;
        }
        fade = Mathf.Min(fade, Mathf.SmoothStep(0.07f, 0.16f, far));
        // Not at once: over a fifth of a second or so, either way.
        player.Cat.Fade += (fade - player.Cat.Fade) * (1f - Mathf.Exp(-_dt * 10f));
    }

    private readonly SphereShape3D _spot = new() { Radius = 0.06f };
    private float _reach = 1f, _dt;
}
