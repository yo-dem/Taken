using Godot;

namespace Taken.Game;

/// <summary>
/// A camera behind the cat, a little above it. The mouse (click in the window to take it, Esc to let
/// it go) or the right stick turn it round the cat; the wheel brings it nearer or further. It never
/// goes through a wall: when something comes between it and the cat (the edge of a block the cat is
/// climbing onto or jumping off, a wall) it rises, smoothly, to look over it, and only if that is not
/// enough does it come in front of it. When the game starts it comes down from
/// high over the cat, slowing as it nears it.
/// </summary>
public partial class FollowCamera : Node3D
{
    public Node3D? Target;
    /// <summary>How it looks on behind the cat, unless turned (radians): a little down.</summary>
    public static readonly float Usual = Mathf.DegToRad(-10f);

    public float Yaw, Pitch = Usual;
    public float Distance = 1.2f;
    public bool Intro = true; // the opening glide down from above

    /// <summary>
    /// A view of its own to look from instead (a passage seen from the side); it glides over to it and back. The
    /// controls still go by where it would be behind the cat.
    /// </summary>
    public Transform3D? Aside;

    /// <summary>The open side (level) to go round by, to a view aside that lies across the cat: out of the passage it goes into.</summary>
    public Vector3 AsideBy = Vector3.Back;

    /// <summary>How far over to that view it is, 0 to 1.</summary>
    public float AsideShare => _studied ? 0f : Share;

    /// <summary>The same, close up to something the player looks at (a drawing): it goes before the other.</summary>
    public Transform3D? Study;

    private Transform3D? Other => Study ?? _shown ?? Aside;

    // What opens is shown: the view goes over to it a moment, and back.
    private const float ShowMost = 3.4f, ShowLeast = 1.2f, ShowAfter = 0.5f; // no longer than this; steered afresh it goes back, but not before this; and it stays so long after the last of it (seconds)
    private Transform3D? _shown;
    private float _showing, _unshown = 99f; // since it began; since it was last asked for
    private Vector2 _steeredWas;
    private bool _letBe;                    // enough of it: not again before it has stopped moving

    /// <summary>The way the player steers, to know when they would rather go on.</summary>
    public System.Func<Vector2>? Steered;

    /// <summary>The view is with something that opens.</summary>
    public bool Shows => _shown is not null;

    /// <summary>
    /// A door opens, by whatever cause: told so every frame while it moves, the view goes to look at it, from an eye toward a point (in the world), then back
    /// to the cat. The way held from before does not count; steered another way, it goes back at once. The cat is free meanwhile.
    /// </summary>
    public void Show(Vector3 eye, Vector3 at)
    {
        _unshown = 0f;
        if (_letBe || _shown is not null) return;
        (_shown, _showing, _steeredWas) = (new Transform3D(Basis.LookingAt(at - eye), eye), 0f, Steered?.Invoke() ?? Vector2.Zero);
        AsideBy = ((eye - at) with { Y = 0f }).Normalized();
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"SHOWS {at:0.00}");
    }

    private void StepShow(float dt)
    {
        _unshown += dt;
        if (_unshown > ShowAfter) _letBe = false;
        if (_shown is null) return;
        _showing += dt;
        var way = Steered?.Invoke() ?? Vector2.Zero;
        if (way == Vector2.Zero) _steeredWas = way; // let go of: from now on any way counts
        bool afresh = way != Vector2.Zero && (_steeredWas == Vector2.Zero || way.Dot(_steeredWas) < 0.7f);
        if (_unshown <= ShowAfter && _showing < ShowMost && !(afresh && _showing > ShowLeast)) return;
        (_shown, _letBe) = (null, _unshown <= ShowAfter);
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"SHOWN {_showing:0.0}s");
    }
    private bool _studied; // the view it glides to, or back from, is that one
    private float Share => Mathf.SmoothStep(0f, 1f, _aside);

    // Zoomed in, while the right button is held: from this many times, the wheel then nearer or further; the next time
    // it begins afresh. The view rises a little then, so that the cat is not in the way of what is looked at.
    private const float ZoomFirst = 2f, ZoomLeast = 1.3f, ZoomMost = 8f, ZoomRise = 0.15f;
    // How wide the view is (degrees): wide, to see what is about the cat (from further back only, the walls behind it push
    // the view up, to look at the floor); what has a view of its own, a drawing or a passage, was framed with the other.
    private static readonly float Wide = Taken.Tools.Shot.Number("fov", 70f);
    private const float Framed = 55f;
    private float _times = 1f; // how many times nearer it is now, zoomed in
    private float _zoom = ZoomFirst, _near; // how many times, and how far into it the view is (0 to 1)
    private bool _zooming;

    private float _aside;
    private Transform3D _asideAt;
    private Vector3 _ownLook, _ownOff; // the view gliding over from, or back to: where it looks, and its place from the pivot, unturned
    private float _asideTurn; // how far round it is from the view behind the cat to the one aside, and which way

    // The opening glide: down from this much higher, turned this much aside (seconds, metres, degrees). It is never further
    // back from the cat than it ends up: a wall may stand close behind it, as at the lane's beginning.
    private const float IntroSeconds = 9.4f, IntroHigh = 5.2f, IntroTurn = 80f;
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
        _camera = new Camera3D { Fov = Wide, Near = 0.02f, Far = 80f };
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

    /// <summary>On a stair between walls: the view follows more softly, and rather comes nearer than looks down from right over the cat.</summary>
    public bool OnStair;
    private float _stair; // how far that is so by now, 0 to 1

    // What only the paws feel (a stair's slabs one by one, a cushion's rim) the view does not: on a stair it goes along the unseen incline the body goes on.
    private const uint Feels = uint.MaxValue & ~(CatController.SlabLayer | CatController.PawLayer);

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
            CollisionMask = Feels,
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
        float most = Mathf.DegToRad(Mathf.Lerp(-75f, -38f, _stair)), step = Mathf.DegToRad(6f), want = 0f;
        for (int k = 0; k <= 10; k++)
        {
            float p = Mathf.Max(pitch - step * k, most);
            want = pitch - p;
            if (Clear(p, yaw, length) >= 0.85f || p <= most) break;
        }
        // Rising is quick, and quicker still when the view is nearly shut (else the camera is pushed
        // right up against the cat); settling back is slow.
        float now = Clear(Mathf.Max(pitch - _rise, most), yaw, length);
        float rate = Mathf.Lerp(want <= _rise ? 2f : now < 0.5f ? 10f : 5f, 2.5f, _stair);
        _rise += (want - _rise) * (1f - Mathf.Exp(-dt * rate));
    }

    public override void _UnhandledInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }:
                if (Input.MouseMode != Input.MouseModeEnum.Captured) Controls.MouseTaken = Time.GetTicksMsec();
                Input.MouseMode = Input.MouseModeEnum.Captured;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true }:
                Input.MouseMode = Input.MouseModeEnum.Captured; // (it looks about, zoomed in)
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true } wheel when _zooming:
                _zoom = Mathf.Clamp(_zoom * (wheel.ButtonIndex == MouseButton.WheelUp ? 1.15f : 1f / 1.15f), ZoomLeast, ZoomMost);
                break;
            case InputEventKey { PhysicalKeycode: Key.Escape, Pressed: true }:
                Input.MouseMode = Input.MouseModeEnum.Visible;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true }:
                Distance = Mathf.Max(0.3f, Distance * 0.9f);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true }:
                Distance = Mathf.Min(3f, Distance / 0.9f);
                break;
            case InputEventMouseMotion m when Input.MouseMode == Input.MouseModeEnum.Captured:
                if (Other is not null) break;
                Yaw -= m.Relative.X * 0.004f * Finer;
                Pitch -= m.Relative.Y * 0.003f * Finer;
                break;
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _dt = dt;
        StepShow(dt);
        var look = Input.GetVector(Controls.LookLeft, Controls.LookRight, Controls.LookUp, Controls.LookDown);
        if (Other is not null) look = Vector2.Zero;
        Zoom(dt);
        Yaw -= look.X * 2.5f * dt * Finer;
        Pitch -= look.Y * 1.8f * dt * Finer;
        if (_intro >= 0f && (_intro += dt) >= IntroSeconds) _intro = -1f;
        _stair = Mathf.MoveToward(_stair, OnStair ? 1f : 0f, dt * 1.5f);
        if (Target is not null)
        {
            // (Up and down more slowly on a stair: each landing begins and ends softly.)
            Vector3 aim = Aim(), at0 = GlobalPosition;
            float soon = 1f - Mathf.Exp(-dt * 10f), upDown = 1f - Mathf.Exp(-dt * Mathf.Lerp(10f, 5f, _stair));
            GlobalPosition = new Vector3(Mathf.Lerp(at0.X, aim.X, soon), Mathf.Lerp(at0.Y, aim.Y, upDown), Mathf.Lerp(at0.Z, aim.Z, soon));
        }
        Pitch = Mathf.Clamp(Pitch, Mathf.DegToRad(-70f), Mathf.DegToRad(MaxPitch));
        if (_intro < 0f && IsInsideTree()) Rise(dt, Mathf.Min(Pitch, 0f), Yaw, Distance * Closer());
        Place();
        // Aside: over from behind the cat, or back, in an even glide; the arm goes on meanwhile where it would be.
        if (Other is { } at) _asideAt = _aside <= 0f ? at : _asideAt.InterpolateWith(at, 1f - Mathf.Exp(-dt * 9f));
        bool was = _aside > 0f;
        if (Study is not null || _shown is not null) _studied = true;
        else if (!was || Aside is not null) _studied = false;
        if (!was && Other is null) return;
        var own = GlobalTransform * new Transform3D(Basis.FromEuler(_camera.Rotation), Vector3.Back * _reach);
        // Round the cat, never straight across: from its other side the view would pass right over its back, looking away.
        Basis Round(float yaw) => Basis.FromEuler(new Vector3(0f, yaw, 0f));
        var pivot = GlobalPosition;
        Vector3 look0 = own.Basis.GetEuler(), look1 = _asideAt.Basis.GetEuler(), off0 = Round(-look0.Y) * (own.Origin - pivot);
        // Gliding over, it goes from where it was: whatever now comes behind the cat (the cartons it goes in under)
        // must not make it jump; gliding back, it is soon where it would be again.
        if (!was || _aside >= 1f) (_ownLook, _ownOff) = (look0, off0);
        else if (Other is null)
        {
            float soon = 1f - Mathf.Exp(-dt * 4f / Mathf.Max(_aside, 0.01f)); // all the way there as the glide ends
            _ownLook += new Vector3(look0.X - _ownLook.X, Mathf.AngleDifference(_ownLook.Y, look0.Y), 0f) * soon;
            _ownOff = _ownOff.Lerp(off0, soon);
        }
        float turn = Mathf.AngleDifference(_ownLook.Y, look1.Y);
        if (!was || _aside >= 1f)
        {
            // The short way; from nearly opposite, by the open side.
            var half = Basis.FromEuler(new Vector3(0f, _ownLook.Y + turn / 2f, 0f)) * Vector3.Back;
            _asideTurn = Mathf.Abs(turn) > 2f && half.Dot(AsideBy) < 0f ? turn - Mathf.Sign(turn) * Mathf.Tau : turn;
        }
        else _asideTurn += Mathf.AngleDifference(_asideTurn, turn); // on the same way round
        _aside = Mathf.MoveToward(_aside, Other is null ? 0f : 1f, dt / (AsideSeconds + 0.2f * Mathf.Max(0f, Mathf.Abs(_asideTurn) - Mathf.Pi / 2f)));
        float share = Share;
        var off = _ownOff.Lerp(Round(-look1.Y) * (_asideAt.Origin - pivot), share);
        float at1 = _ownLook.Y + _asideTurn * share;
        _camera.GlobalTransform = _aside <= 0f ? own : new Transform3D(Basis.FromEuler(new Vector3(Mathf.Lerp(_ownLook.X, look1.X, share), at1, 0f)), pivot + Round(at1) * off);
    }

    /// <summary>The cat is somewhere else all at once: the view with it, no gliding over there.</summary>
    public void Follow()
    {
        GlobalPosition = Aim();
        (_rise, _aside) = (0f, 0f);
    }

    private const float AsideSeconds = 0.8f;

    /// <summary>Zoomed in, the view turns as much slower as it is nearer.</summary>
    private float Finer => 1f / _times;

    private void Zoom(float dt)
    {
        bool held = Input.IsActionPressed(Controls.Zoom) || Taken.Tools.Shot.Args.ContainsKey("zoom"); // (zoom=<times> holds it, for checking)
        if (held && !_zooming) _zoom = Taken.Tools.Shot.Number("zoom", ZoomFirst);
        _zooming = held;
        float soon = 1f - Mathf.Exp(-dt * 12f);
        _near += ((held ? 1f : 0f) - _near) * soon;
        if (!held && _near < 0.001f) _near = 0f;
        float want = held ? _zoom : 1f, wide = Mathf.Lerp(Wide, Framed, Share);
        _times = Mathf.Abs(want - _times) < 0.001f ? want : _times * Mathf.Pow(want / _times, soon);
        _camera.Fov = _times == 1f ? wide : 2f * Mathf.RadToDeg(Mathf.Atan(Mathf.Tan(Mathf.DegToRad(wide / 2f)) / _times));
    }

    // How high over the cat's feet the view is held (metres): more, and the cat is lower in it, with more to see ahead.
    private static readonly float High = Taken.Tools.Shot.Number("camhigh", 0.3f);

    // A point above the cat; looking up, lower, nearly at the ground (the camera goes down
    // with it, behind the cat, to look up at the sky).
    private Vector3 Aim() => Target!.GlobalPosition + new Vector3(0f, High + ZoomRise * _near - LookUpDrop * Mathf.SmoothStep(0f, Mathf.DegToRad(17f), Mathf.Max(Pitch, 0f)), 0f);

    // Looking up (as Roads does): past level the camera does not go round under the cat; it comes down
    // nearly to the ground, closer, and tilts its view up, so the sky fills the screen.
    // How much lower it goes: down to 4.5 cm off the ground, no lower: the spheres that feel
    // for walls round the view must not touch the floor (they did, and the camera shook, rising and
    // falling back).
    private static readonly float LookUpDrop = High - 0.045f;
    private const float LookUpCloser = 0.45f; // how much nearer, looking right up

    // Where the opening glide has got to: how far, how much higher and how much aside. It slows to
    // a stop on arrival, never ending with a jolt.
    private (float distance, float rise, float turn) Glide()
    {
        float left = 1f - Mathf.Clamp(_intro / IntroSeconds, 0f, 1f);
        float k = left * left * left; // what is left of the way, easing out
        float low = Mathf.Min(Pitch, 0f);
        // (While high up closer over the cat: further back it would come down through the pergola and its vine.)
        float over = 1f - 0.42f * Mathf.SmoothStep(0.4f, 1.1f, IntroHigh * k);
        var at = new Vector2(Distance * over * Mathf.Cos(low), -Distance * Mathf.Sin(low) + IntroHigh * k); // back, and up
        return (at.Length(), at.Angle() + low, Mathf.DegToRad(IntroTurn) * k);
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
            // Nor going out again, through what it would look over.
            if (!Free(GlobalPosition + dir * _reach, 0.03f)) _reach = Mathf.Min(_reach, Mathf.Max(distance * Clear(Rotation.X, Rotation.Y, distance) - 0.03f, 0.05f));
        }
        _arm.SpringLength = _reach;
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
        // (Not from beyond a wall: what goes on up, higher than anything it climbs, does not only hide it a moment.)
        if (clear * distance < 0.4f && Free(at) && !Beyond(at)) return distance;
        return Mathf.Max(distance * clear - 0.03f, 0.05f);
    }

    private bool Beyond(Vector3 at)
    {
        var up = Vector3.Up * 0.5f; // (a little more than the highest it goes up onto, from its back)
        using var query = PhysicsRayQueryParameters3D.Create(From() + up, at + up);
        query.Exclude = _ignored;
        query.CollisionMask = Feels;
        return GetWorld3D().DirectSpaceState.IntersectRay(query).Count > 0;
    }

    /// <summary>Whether a camera could stand here, inside nothing.</summary>
    private bool Free(Vector3 at, float radius = 0.06f)
    {
        _spot.Radius = radius;
        var query = new PhysicsShapeQueryParameters3D
        {
            Shape = _spot,
            Transform = new Transform3D(Basis.Identity, at),
            CollisionMask = Feels,
            Exclude = _ignored,
        };
        return GetWorld3D().DirectSpaceState.IntersectShape(query, 1).Count == 0;
    }

    /// <summary>How far up the camera may look (degrees).</summary>
    private const float MaxPitch = 82f;

    private float Closer() => 1f - LookUpCloser * Mathf.SmoothStep(0f, Mathf.DegToRad(MaxPitch), Mathf.Max(Pitch, 0f));

    private readonly SphereShape3D _spot = new() { Radius = 0.06f };
    private float _reach = 1f, _dt;
}
