using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// The paw key while lying low, another cat near: a pounce, and a scuffle in play (<see cref="Scuffle"/>). Until it springs,
/// steering it, Space or the low key calls it off; once the two run apart, steering it takes it over again.
/// </summary>
public partial class CatController
{
    private const float PounceFrom = 1.1f; // how near the other must be
    private Scuffle? _scuffle, _romped;    // the one going on; the last, the other cat still on its own way out of it
    private bool _scuffleHeld;             // the way held as it began, and still

    /// <summary>At it now.</summary>
    public bool Romping => _scuffle is not null;

    private bool Pounce(Companion prey)
    {
        // (One still frightened of it is left in peace.)
        if (!prey.Willing() || Scuffle.Of(this, Cat, prey) is not { } it) return false;
        if (_leaving is { } was) { was.With.Held(false); _leaving = null; }
        Idle.Wake();
        (_scuffle, _scuffleHeld, _runUp, _rung) = (it, true, 0f, -1);
        return true;
    }

    /// <summary>A frame of it; false once it is over (the controls take over from there).</summary>
    private bool Scuffling(float dt, Vector2 way, bool leap)
    {
        bool held = way.LengthSquared() > 0.01f;
        _scuffleHeld &= held;
        var it = _scuffle!;
        if ((held && !_scuffleHeld || leap || Driver is null && Input.IsActionJustPressed(Controls.Low)) && it.CanLeave)
        {
            bool stalking = it.Stalking;
            it.Leave();
            return End(stalking);
        }
        if (it.Step(dt) is not { } move) return End(false);
        if (it.Sprang) { it.Sprang = false; _low = false; Life.Tire(Life.Leapt); }
        if (it.Carries) { Velocity = Vector3.Zero; return true; }
        Velocity = move;
        if (move.LengthSquared() > 1e-6f) StepOnto(move, dt);
        Slide();
        return true;

        bool End(bool low)
        {
            _low = low;
            (_romped, _scuffle) = (it.Stalking ? null : it, null);
            (_rung, _spin) = (-1, 0f);
            return false;
        }
    }
}
