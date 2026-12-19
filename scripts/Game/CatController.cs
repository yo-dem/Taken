using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// The kitten as the player moves it. The stick (or the keys) says which way and how fast; the cat
/// picks the gait, and the body is carried over the floor at exactly the speed its paws push it,
/// so a planted paw never slides. The player only trots or runs (the walk is left to the cat, on its
/// way from standing to a run and back). Keys (or the right mouse button, ahead): run; Shift trots.
/// Stick: part way trots, all the way runs (the right shoulder trots). Space (A) leaps, while running.
/// The head looks where the player looks, or where the cat is steered. The body turns only when
/// the player moves it: turning the camera alone leaves it where it stands.
/// </summary>
public partial class CatController : CharacterBody3D
{
    /// <summary>The camera the controls are read against: forward is away from it.</summary>
    public Node3D? View;

    /// <summary>For checking without hands: a script of moves in place of the controls.</summary>
    public System.Func<float, (Vector2 Way, int Rung, bool Leap)>? Driver;

    public PaperCat Cat { get; private set; } = null!;

    /// <summary>What the cat does by itself while the player leaves it alone.</summary>
    public CatIdle Idle { get; private set; } = null!;

    /// <summary>For checking: the same idle choices every run.</summary>
    public ulong? IdleSeed;

    private int _rung; // the gait last asked for: 0 still, 1 walk, 2 trot, 3 run
    private float _time, _spin;
    private const float Gravity = 9.8f;

    public override void _Ready()
    {
        Controls.Ensure();
        Cat = new PaperCat { Name = "Cat" };
        AddChild(Cat);
        Cat.Transition(CatPose.Standing); // stands, in its pose, from the first frame
        Idle = new CatIdle(Cat, IdleSeed) { Log = Taken.Tools.Shot.Args.ContainsKey("idlelog") };

        // A capsule lying along the body, from the chest to the haunches, its bottom at the paws.
        AddChild(new CollisionShape3D
        {
            Shape = new CapsuleShape3D { Radius = 0.045f, Height = 0.17f },
            Position = new Vector3(0f, 0.046f, 0.01f),
            RotationDegrees = new Vector3(90f, 0f, 0f),
        });
        FloorSnapLength = 0.05f;
        FloorMaxAngle = Mathf.DegToRad(40f);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        var (way, rung, leap) = Driver?.Invoke(_time) ?? Read();

        // A jump carries the cat by itself, from start to landing: the controls wait.
        if (Cat.Jumping || _jumped)
        {
            Carry(dt, way.LengthSquared() > 0.01f);
            return;
        }

        // Which way, on the floor, from the camera's point of view.
        var forward = View is null ? Vector3.Back : -View.GlobalBasis.Z;
        forward = new Vector3(forward.X, 0f, forward.Z).Normalized();
        var right = forward.Cross(Vector3.Up);
        var wanted = forward * way.Y + right * way.X;
        float viewYaw = Mathf.Atan2(forward.X, forward.Z); // the model faces +Z
        bool still = wanted.LengthSquared() < 1e-4f;

        // Trotting up to a block to jump onto it, from too far to jump at once: on toward it, until
        // close enough to jump; steering away, or taking too long, gives it up (and a moment passes
        // before Space can start another).
        if (_runUp > 0f)
        {
            _runUp -= dt;
            var ahead0 = Flat(GlobalBasis.Z);
            if (_runUp <= 0f || (!still && wanted.Normalized().Dot(ahead0) < 0.5f)) _runUp = -0.3f;
            else
            {
                if (still) (wanted, still, rung) = (ahead0, false, 2);
                leap = true;
            }
        }
        else if (_runUp < 0f) _runUp = Mathf.Min(0f, _runUp + dt);
        if (still && !leap) Idle.Step(dt);
        else Idle.Wake();

        // At an edge with a drop ahead it stops rather than fall; pushing on toward it a moment, or
        // Space, jumps down. Space toward something it can reach jumps up onto it.
        var facing = Flat(GlobalBasis.Z);
        bool toward = !still && wanted.Normalized().Dot(facing) > 0.5f;
        bool edge = IsOnFloor() && Drop(0.07f + Cat.Speed * 0.45f) is not null;
        // Running at it, pushing on: no stop, it jumps down in its stride.
        bool runDown = edge && toward && rung == 3 && Cat.Speed > 0.5f && CanRunDown();
        if (runDown)
        {
            if (Drop(0.12f) is { } down)
            {
                _pressing = 0f;
                Begin(facing, down, 0f, onTheRun: true);
                return;
            }
        }
        else if (edge && toward)
        {
            rung = 0; // slows to a stop at the edge
            _pressing += dt;
        }
        else _pressing = 0f;
        if ((leap || _pressing > 0.7f) && !runDown)
        {
            if (IsOnFloor() && (edge ? TryDown(facing) : TryUp(facing)))
            {
                _pressing = 0f;
                return;
            }
            if (edge || _runUp > 0f) leap = false; // no running leap off an edge, nor on the way to a block
        }

        // The head: where it is steered, or where the player looks.
        Cat.LookYaw = still ? viewYaw : Mathf.Atan2(wanted.X, wanted.Z);
        if (View is not null) Cat.LookPitch = Mathf.RadToDeg(View.GlobalRotation.X) + 14f;

        if (rung != _rung)
        {
            _rung = rung;
            Cat.Transition(CatPose.Standing, rung switch { 0 => Gait.Still, 1 => Gait.Walk, 2 => Gait.Trot, _ => Gait.Run }, _quick ? 0.1f : 0.6f);
        }
        _quick = false;
        if (leap) Cat.Leap();

        // Turning toward the way wanted, faster when slow: a cat turns on the spot more easily. The
        // turn gathers and eases off, never a fixed rate started and stopped at once.
        float speed = Cat.Speed, spin = 0f;
        if (wanted.LengthSquared() > 1e-4f && speed > 0.005f)
        {
            float target = Mathf.Atan2(wanted.X, wanted.Z);
            float turn = Mathf.AngleDifference(Rotation.Y, target);
            float most = Mathf.Lerp(1.7f, 2.4f, Mathf.Clamp(speed / 0.9f, 0f, 1f));
            spin = Mathf.Clamp(turn * 4f, -most, most);
        }
        _spin += (spin - _spin) * (1f - Mathf.Exp(-dt * 8f));
        Rotation = Rotation with { Y = Rotation.Y + _spin * dt };

        var ahead = GlobalBasis.Z * speed;
        if (IsOnFloor() && Drop(0.05f) is not null) ahead = Vector3.Zero; // never over the edge by itself
        float fall = IsOnFloor() ? 0f : Velocity.Y - Gravity * dt;
        Velocity = new Vector3(ahead.X, fall, ahead.Z);
        MoveAndSlide();
    }

    // ----- Jumping up and down -----

    private bool _jumped;            // a jump has just ended: one more frame to settle on the floor
    private float _pressing;         // how long the player has pushed on toward an edge
    private float _runUp;
    private bool _quick;             // just landed: off again at once, at full speed if asked            // walking up to a block to jump onto it: how long it may still take
    private Vector3 _jumpFrom;       // where the jump began
    private float _jumpYaw;

    /// <summary>The highest it jumps up onto (metres): half a block. And the furthest it jumps down.</summary>
    private const float HighestUp = 0.56f, DeepestDown = 2.2f;

    private static Vector3 Flat(Vector3 v) => new Vector3(v.X, 0f, v.Z).Normalized();

    private Godot.Collections.Dictionary Ray(Vector3 from, Vector3 to)
    {
        using var query = PhysicsRayQueryParameters3D.Create(from, to); // freed at once: many a frame
        query.Exclude = [GetRid()];
        return GetWorld3D().DirectSpaceState.IntersectRay(query);
    }

    /// <summary>
    /// How far the floor drops (metres, negative) a little ahead, along the way it faces; none if the
    /// floor goes on there (a step it can walk down is no drop), nor if something stands in the way
    /// there (a wall going up is no drop).
    /// </summary>
    private float? Drop(float ahead)
    {
        var at = GlobalPosition + Flat(GlobalBasis.Z) * ahead;
        var low = Vector3.Up * 0.04f;
        if (Ray(GlobalPosition + low, at + low).Count > 0) return null;
        var hit = Ray(at + Vector3.Up * 0.05f, at + Vector3.Down * 0.08f);
        if (hit.Count > 0) return null;
        hit = Ray(at + Vector3.Up * 0.05f, at + Vector3.Down * 3f);
        return hit.Count > 0 ? ((Vector3)hit["position"]).Y - GlobalPosition.Y : -3f;
    }

    /// <summary>
    /// Something it can jump up onto, ahead: the face of a block within reach, roughly the way it faces,
    /// its top no higher than half a block, with room on top. It turns square to the face and jumps.
    /// </summary>
    private bool TryUp(Vector3 facing)
    {
        var from = GlobalPosition + Vector3.Up * 0.04f;
        var hit = Ray(from, from + facing * 1.0f);
        if (hit.Count == 0) return false;
        var normal = Flat((Vector3)hit["normal"]);
        if (normal.Dot(-facing) < 0.55f) return false; // too slanting
        var way = -normal;
        var face = (Vector3)hit["position"];
        float distance = (face - GlobalPosition).Dot(way);
        var over = face + way * 0.12f;
        var top = Ray(over + Vector3.Up * (HighestUp + 0.3f), new Vector3(over.X, GlobalPosition.Y, over.Z));
        if (top.Count == 0) return false;
        float up = ((Vector3)top["position"]).Y - GlobalPosition.Y;
        if (up < 0.08f || up > HighestUp) return false;
        var landing = over + Vector3.Up * (up + 0.02f);
        if (Ray(landing, landing + Vector3.Up * 0.22f).Count > 0) return false; // no room on top

        // Too far to jump from here at the speed it goes: a cat walks up close first, it never springs
        // at a wall from afar. Coming at speed it starts further out: its speed slides it on as it gathers.
        float takeoff = Cat.Face["jumpTakeoff"] * PaperMesh.Cm;
        if (distance > takeoff + Cat.Speed * 0.25f + 0.02f)
        {
            if (_runUp == 0f) _runUp = 4f;
            return false;
        }
        _runUp = 0f;
        Begin(way, up, distance + 0.1f, distance);
        return true;
    }

    /// <summary>Down from the edge it stands at, if the floor below is no deeper than it can jump.</summary>
    /// <summary>A drop ahead it can run down: not too deep, and the floor below clear where it lands.</summary>
    private bool CanRunDown()
    {
        if (Drop(0.07f + Cat.Speed * 0.45f) is not { } down || down > -0.08f || down < -DeepestDown) return false;
        float landing = 0.12f + Cat.Speed * 0.75f;
        return Drop(landing) is { } there && Mathf.Abs(there - down) < 0.05f && Drop(landing + 0.15f) is { } past && Mathf.Abs(past - down) < 0.05f;
    }

    private bool TryDown(Vector3 facing)
    {
        if (Drop(0.3f) is not { } down || down > -0.08f || down < -DeepestDown) return false;
        Begin(facing, down, 0.3f);
        return true;
    }

    private void Begin(Vector3 way, float up, float ahead, float face = -1f, bool onTheRun = false)
    {
        _jumpFrom = GlobalPosition;
        _jumpYaw = Mathf.Atan2(way.X, way.Z);
        Idle.Wake();
        // The speed it comes with slides it on while it gathers, never closer to the face than where
        // it would take off from standing.
        float near = face >= 0f ? face - Cat.Face["jumpTakeoff"] * PaperMesh.Cm : ahead - 0.25f;
        float coming = Mathf.Min(Cat.Speed, Mathf.Max(0f, near) * 2f / 0.5f);
        if (onTheRun) coming = Cat.Speed;
        Cat.Jump(up, ahead, coming, face, onTheRun);
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"JUMP {_time:0.00}s up={up:0.00} ahead={ahead:0.00} coming={coming:0.00} from={GlobalPosition}");
        _rung = -1; // after the landing it takes up whatever gait is asked for
        _spin = 0f;
    }

    /// <summary>Carries the cat along its jump, turned square to it while it gathers.</summary>
    private void Carry(float dt, bool going)
    {
        // Up on top and asked to go on: it goes, rather than settle first.
        if (going) Cat.EndJump();
        if (!Cat.Jumping)
        {
            // Landed: on the floor again, from the next frame moved as ever, quick into its gait.
            _jumped = false;
            _quick = true;
            if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"LANDED {_time:0.00}s at={GlobalPosition}");
            Velocity = Vector3.Zero;
            MoveAndSlide();
            return;
        }
        _jumped = true;
        Rotation = Rotation with { Y = Mathf.LerpAngle(Rotation.Y, _jumpYaw, 1f - Mathf.Exp(-dt * 14f)) };
        var c = Cat.JumpCarry;
        var basis = Basis.FromEuler(new Vector3(0f, _jumpYaw, 0f));
        GlobalPosition = _jumpFrom + basis * new Vector3(0f, c.Y, c.Z);
        Velocity = Vector3.Zero;
        Cat.LookYaw = Rotation.Y;
    }

    /// <summary>The controls: a way to go (x right, y forward), the gait for it, and a leap.</summary>
    private static (Vector2 Way, int Rung, bool Leap) Read()
    {
        var keys = Input.GetVector(Controls.Left, Controls.Right, Controls.Back, Controls.Forward);
        var stick = Input.GetVector(Controls.StickLeft, Controls.StickRight, Controls.StickBack, Controls.StickForward);
        bool leap = Input.IsActionJustPressed(Controls.Leap);
        bool trot = Input.IsActionPressed(Controls.Trot);
        if (keys.LengthSquared() > 0.01f)
            return (keys.Normalized(), trot ? 2 : 3, leap);
        float push = stick.Length();
        if (push < 0.2f) return (Vector2.Zero, 0, leap);
        int rung = trot || push < 0.85f ? 2 : 3;
        return (stick / push, rung, leap);
    }
}
