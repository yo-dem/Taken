using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// What the kitten does by itself while the player leaves it alone, more settled the longer it is
/// left. First it only stands and breathes; then now and then it looks round or shakes its head;
/// after a while it stretches (or not) and sits down, and sitting it licks a paw, looks round,
/// shakes its head, or just sits. The player moving it stops all this at once, gently.
/// </summary>
public sealed class CatIdle(PaperCat cat, ulong? seed = null)
{
    private readonly RandomNumberGenerator _rng = MakeRng(seed);
    private float _idle, _next = 2.5f, _sitAt = 20f;
    private bool _sitting, _sitNext, _wasBusy;

    /// <summary>What it chose last, for checking.</summary>
    public string Doing { get; private set; } = "";

    private static RandomNumberGenerator MakeRng(ulong? seed)
    {
        var rng = new RandomNumberGenerator();
        if (seed is { } s) rng.Seed = s; else rng.Randomize();
        return rng;
    }

    /// <summary>The player has moved it: whatever it was doing stops, and the waiting starts over.</summary>
    public void Wake()
    {
        if (_idle > 0f && cat.Gesturing) cat.Interrupt();
        _idle = 0f;
        _next = _rng.RandfRange(2f, 4f);
        _sitAt = _rng.RandfRange(16f, 28f);
        (_sitting, _sitNext, _wasBusy) = (false, false, false);
        Doing = "";
    }

    /// <summary>A frame with nobody moving it.</summary>
    public void Step(float dt)
    {
        _idle += dt;
        bool busy = cat.Gesturing;
        if (busy) { _wasBusy = true; return; }
        if (_wasBusy)
        {
            // A gesture just ended: a pause before the next thing.
            _wasBusy = false;
            _next = _idle + _rng.RandfRange(2.5f, 6f);
        }
        if (_sitNext)
        {
            _sitNext = false;
            Sit();
            return;
        }
        if (_idle < _next) return;
        _next = _idle + _rng.RandfRange(3f, 7f);

        float roll = _rng.Randf();
        if (!_sitting)
        {
            if (_idle >= _sitAt)
            {
                if (roll < 0.6f) { Do(Gesture.Stretch); _sitNext = true; }
                else Sit();
            }
            else if (roll < 0.45f) Do(Gesture.LookAround);
            else if (roll < 0.75f) Do(Gesture.Shake);
            else Doing = "sta fermo";
        }
        else if (roll < 0.4f) Do(Gesture.Lick);
        else if (roll < 0.65f) Do(Gesture.LookAround);
        else if (roll < 0.85f) Do(Gesture.Shake);
        else Doing = "sta seduto";
    }

    private void Do(Gesture g)
    {
        cat.Play(g);
        Doing = g.Name;
    }

    private void Sit()
    {
        cat.Transition(CatPose.Sitting);
        _sitting = true;
        _next = _idle + _rng.RandfRange(3f, 6f);
        Doing = "si siede";
    }
}
