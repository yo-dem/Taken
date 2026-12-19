using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// The kitten as the player moves it. The stick (or the keys) says which way and how fast; the cat
/// picks the gait, and the body is carried over the floor at exactly the speed its paws push it,
/// so a planted paw never slides. Keys (or the right mouse button, ahead): run; Shift walks, Ctrl trots. Stick: a little walks, more
/// trots, all the way runs (the right shoulder walks). Space (A) leaps, while running.
/// The head looks where the player looks, or where the cat is steered; standing, if the player
/// looks far round, the cat turns its whole body that way with a few steps.
/// </summary>
public partial class CatController : CharacterBody3D
{
    /// <summary>The camera the controls are read against: forward is away from it.</summary>
    public Node3D? View;

    /// <summary>For checking without hands: a script of moves in place of the controls.</summary>
    public System.Func<float, (Vector2 Way, int Rung, bool Leap)>? Driver;

    public PaperCat Cat { get; private set; } = null!;

    private int _rung; // the gait last asked for: 0 still, 1 walk, 2 trot, 3 run
    private float _time, _spin, _lookedAway;
    private bool _turning; // standing, turning round to where the player looks
    private const float Gravity = 9.8f;

    public override void _Ready()
    {
        Controls.Ensure();
        Cat = new PaperCat { Name = "Cat" };
        AddChild(Cat);
        Cat.Transition(CatPose.Standing); // stands, in its pose, from the first frame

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

        // Which way, on the floor, from the camera's point of view.
        var forward = View is null ? Vector3.Back : -View.GlobalBasis.Z;
        forward = new Vector3(forward.X, 0f, forward.Z).Normalized();
        var right = forward.Cross(Vector3.Up);
        var wanted = forward * way.Y + right * way.X;
        float viewYaw = Mathf.Atan2(forward.X, forward.Z); // the model faces +Z

        // Standing, the cat looks where the player looks; looked at far round for a moment, it turns
        // its whole body there, a few steps, and stops.
        bool still = wanted.LengthSquared() < 1e-4f;
        float away = Mathf.Abs(Mathf.AngleDifference(Rotation.Y, viewYaw));
        _lookedAway = still && away > Mathf.DegToRad(80f) ? _lookedAway + dt : 0f;
        if (!still) _turning = false;
        else if (_lookedAway > 0.4f) _turning = true;
        else if (_turning && away < Mathf.DegToRad(15f)) _turning = false;
        if (_turning)
        {
            wanted = new Vector3(forward.X, 0f, forward.Z);
            rung = 1;
        }

        // The head: where it is steered, or where the player looks.
        Cat.LookYaw = still ? viewYaw : Mathf.Atan2(wanted.X, wanted.Z);
        if (View is not null) Cat.LookPitch = Mathf.RadToDeg(View.GlobalRotation.X) + 14f;

        if (rung != _rung)
        {
            _rung = rung;
            Cat.Transition(CatPose.Standing, rung switch { 0 => Gait.Still, 1 => Gait.Walk, 2 => Gait.Trot, _ => Gait.Run });
        }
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
        float fall = IsOnFloor() ? 0f : Velocity.Y - Gravity * dt;
        Velocity = new Vector3(ahead.X, fall, ahead.Z);
        MoveAndSlide();
    }

    /// <summary>The controls: a way to go (x right, y forward), the gait for it, and a leap.</summary>
    private static (Vector2 Way, int Rung, bool Leap) Read()
    {
        var keys = Input.GetVector(Controls.Left, Controls.Right, Controls.Back, Controls.Forward);
        var stick = Input.GetVector(Controls.StickLeft, Controls.StickRight, Controls.StickBack, Controls.StickForward);
        bool leap = Input.IsActionJustPressed(Controls.Leap);
        bool walk = Input.IsActionPressed(Controls.Walk), trot = Input.IsActionPressed(Controls.Trot);
        if (keys.LengthSquared() > 0.01f)
            return (keys.Normalized(), walk ? 1 : trot ? 2 : 3, leap);
        float push = stick.Length();
        if (push < 0.2f) return (Vector2.Zero, 0, leap);
        int rung = walk ? 1 : push < 0.6f ? 1 : push < 0.92f ? 2 : 3;
        return (stick / push, rung, leap);
    }
}
