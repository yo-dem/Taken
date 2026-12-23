using Godot;

namespace Taken.Game;

/// <summary>
/// Something the cat pushes with its front paws, along one line only and between two ends (a cart on rails,
/// a pot along a shelf): so it can never be pushed where it would spoil the puzzle. CatController does the pushing.
/// </summary>
public partial class Pushable : StaticBody3D
{
    /// <summary>The line it goes along (level, length 1), and how far along it from where it began (metres).</summary>
    public Vector3 Axis = Vector3.Forward;
    public float Least, Most = 1f;

    /// <summary>How far it has gone; and what to do when it moves.</summary>
    public float At { get; private set; }
    public System.Action? Moved;

    /// <summary>No longer to be pushed (fallen, or fixed).</summary>
    public bool Done;

    private Vector3? _home;

    /// <summary>The way it would go, pushed this way; none if it would not (across its line, or at its end).</summary>
    public Vector3? WayFor(Vector3 push)
    {
        float along = push.Dot(Axis);
        if (Done || Mathf.Abs(along) < 0.85f) return null;
        return along > 0f ? At < Most - 0.001f ? Axis : null : At > Least + 0.001f ? -Axis : null;
    }

    /// <summary>Pushes it on that way; gives how far it went.</summary>
    public float Push(Vector3 way, float by)
    {
        _home ??= Position;
        float to = Mathf.Clamp(At + Mathf.Sign(way.Dot(Axis)) * by, Least, Most), went = Mathf.Abs(to - At);
        At = to;
        Position = _home.Value + Axis * At;
        Moved?.Invoke();
        return went;
    }
}
