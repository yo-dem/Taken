using Godot;

namespace Taken.Game;

/// <summary>
/// Something the cat pushes with its front paws, along one line only and between two ends (a cart on rails,
/// a pot along a shelf): so it can never be pushed where it would spoil the puzzle. CatController does the pushing.
/// </summary>
public partial class Pushable : StaticBody3D
{
    /// <summary>The line it goes along (level, length 1; as its parent lies), and how far along it from where it began (metres).</summary>
    public Vector3 Axis = Vector3.Forward;
    public float Least, Most = 1f;

    /// <summary>The same line in the world: what it is pushed by.</summary>
    public Vector3 Line => GetParent() is Node3D into ? into.GlobalBasis * Axis : Axis;

    /// <summary>How far it has gone; and what to do when it moves.</summary>
    public float At { get; private set; }
    public System.Action? Moved;

    /// <summary>No longer to be pushed (fallen, or fixed).</summary>
    public bool Done;

    /// <summary>On wheels: let go of, it rolls on, losing this much speed a second (metres a second); 0: it stops at once.</summary>
    public float Rolls;

    /// <summary>So near its far end (metres), it rolls the rest of the way by itself.</summary>
    public float Drawn;

    /// <summary>Whether it can roll on that way: nothing (the cat) stands before it.</summary>
    public System.Func<Vector3, bool>? Clear;

    /// <summary>How fast it goes (metres a second along its line).</summary>
    public float Speed { get; private set; }

    /// <summary>The face it is pushed by, to line the cat up with it: how far from its middle, and half its width (metres).</summary>
    public (float Out, float Wide) Face;

    /// <summary>The middle of the face it is pushed by to go this way (world), on the floor it stands on.</summary>
    public Vector3 FaceFor(Vector3 way) => GlobalPosition - way * Face.Out;

    private Vector3? _home;
    private bool _pushed; // by the cat, since the last step

    /// <summary>Something is about to jump up onto it: it soon stands still.</summary>
    public void Brake() => _braked = true;

    private bool _braked;

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        bool pushed = _pushed;
        _pushed = false;
        if (pushed) return;
        Speed = Mathf.MoveToward(Speed, 0f, dt * (_braked ? 3f : Rolls > 0f ? Rolls : 99f));
        if (Drawn > 0f && At > Most - Drawn && At < Most) Speed = Mathf.Max(Speed, 0.2f);
        if (Speed == 0f) { _braked = false; return; }
        var way = Line * Mathf.Sign(Speed);
        if (Clear?.Invoke(way) == false || Go(way, Mathf.Abs(Speed) * dt) <= 0f) Speed = 0f;
    }

    /// <summary>The way it would go, pushed this way; none if it would not (across its line, or at its end).</summary>
    public Vector3? WayFor(Vector3 push)
    {
        float along = push.Dot(Line);
        if (Done || Mathf.Abs(along) < 0.85f) return null;
        return along > 0f ? At < Most - 0.001f ? Line : null : At > Least + 0.001f ? -Line : null;
    }

    /// <summary>Pushes it on that way; gives how far it went.</summary>
    public float Push(Vector3 way, float by)
    {
        float went = Go(way, by);
        _pushed = true;
        _braked = false;
        Speed = At >= Most || At <= Least ? 0f : Mathf.Sign(way.Dot(Line)) * Mathf.Min(went / (float)GetPhysicsProcessDeltaTime(), 0.6f);
        return went;
    }

    private float Go(Vector3 way, float by)
    {
        _home ??= Position;
        float to = Mathf.Clamp(At + Mathf.Sign(way.Dot(Line)) * by, Least, Most), went = Mathf.Abs(to - At);
        At = to;
        Position = _home.Value + Axis * At;
        ForceUpdateTransform(); // at once, for the cat's next look at how far it is (or it goes by jerks)
        Moved?.Invoke();
        return went;
    }
}
