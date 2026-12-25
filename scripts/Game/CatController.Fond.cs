using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// The paw key near another cat: the two are fond of each other (<see cref="Cuddle"/>), until the kitten is steered off,
/// or Space. One frightened of it it only shuts its eyes at, slowly, which goes some way to making friends.
/// </summary>
public partial class CatController
{
    /// <summary>The other cats about.</summary>
    public readonly System.Collections.Generic.List<Companion> Companions = [];

    /// <summary>One of the others, taken up with the kitten: whoever holds it moves it.</summary>
    public bool Held
    {
        get => _isHeld;
        set
        {
            if (value) Idle.Wake();
            (_isHeld, _rung, _spin, Velocity) = (value, -1, 0f, Vector3.Zero);
        }
    }

    private const float FondFrom = 0.75f; // how near the other must be
    private bool _isHeld;
    private Cuddle? _cuddle, _leaving;
    private Hearts? _hearts;
    private Vector2? _fondHeld; // the way held as it began, and still

    /// <summary>With another cat now.</summary>
    public bool Cuddling => _cuddle is not null;

    /// <summary>The nearest of the others it could go to, and how far it is; one behind it counts as further.</summary>
    private (Companion? Who, float Far) CompanionNear(float? from = null)
    {
        (Companion? Who, float Far) best = (null, float.MaxValue);
        foreach (var one in Companions)
        {
            if (!GodotObject.IsInstanceValid(one.Body) || _leaving?.With == one || _romped?.With == one) continue;
            var to = one.Body.GlobalPosition - GlobalPosition;
            float far = Level(to).Length(), turn = Mathf.Abs(Mathf.AngleDifference(Rotation.Y, Mathf.Atan2(to.X, to.Z)));
            // (One it may be frightened of it can speak to from further off.)
            if (far > (one.Willing() ? from ?? FondFrom : 1.9f) || Mathf.Abs(to.Y) > SmallStep + 0.02f) continue;
            var eyes = GlobalPosition + Vector3.Up * 0.1f;
            if (Ray(eyes, eyes + Level(to), solid: true) is { Count: > 0 } hit && (Node)hit["collider"] != one.Body) continue;
            float cost = (one.Willing() ? 0f : 0.6f) + Mathf.Max(0f, far - 0.2f) + 0.08f * turn;
            if (cost < best.Far) best = (one, cost);
        }
        return best;
    }

    /// <summary>Goes to it, if there is room.</summary>
    private bool BeFond(Companion one)
    {
        if (Cuddle.Of(this, Cat, one) is not { } it) return false;
        if (_leaving is { } was) { was.With.Held(false); _leaving = null; }
        if (_hearts is null) AddChild(_hearts = new Hearts { Name = "Hearts" });
        it.Heart = _hearts.Give;
        Idle.Wake();
        (_cuddle, _low, _runUp, _rung, _fondHeld) = (it, false, 0f, -1, new Vector2(9f, 9f)); // (which way is held: seen at the first frame)
        return true;
    }

    /// <summary>A frame of it; false once it is over (the controls take over from there).</summary>
    private bool BeingFond(float dt, Vector2 way, Vector3 wanted, bool leap)
    {
        bool held = way.LengthSquared() > 0.01f;
        if (_fondHeld is { X: 9f }) _fondHeld = held ? way.Normalized() : null;
        // Still going the way it went as it began, that is no steering off (unless it is away from the other).
        if (!held || way.Normalized().Dot(_fondHeld ?? Vector2.Zero) < 0.8f) _fondHeld = null;
        bool off = held && (_fondHeld is null || (_cuddle!.Coming && wanted.Normalized().Dot(_cuddle.To.Normalized()) < 0.3f));
        // Face to face there is no going on through it.
        if (!_cuddle!.Coming && held && wanted.Normalized().Dot(_cuddle.To.Normalized()) > 0.6f) off = false;
        if (off || leap || !IsOnFloor() || _cuddle!.Step(dt) is not { } move)
        {
            EndFond();
            return false;
        }
        Velocity = move;
        if (move.LengthSquared() > 1e-6f) StepOnto(move, dt);
        Slide();
        return true;
    }

    private void EndFond()
    {
        if (_cuddle is null) return;
        _cuddle.Over();
        (_leaving, _cuddle) = (_cuddle, null);
        (_rung, _spin) = (-1, 0f);
    }
}
