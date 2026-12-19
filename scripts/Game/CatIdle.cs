using System.Collections.Generic;
using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// What the kitten does by itself while the player leaves it alone: a little story, never the same twice,
/// more settled the longer it goes on.
/// <list type="number">
/// <item>Alert, standing: it breathes, looks round, perhaps shakes its head, looks round again.</item>
/// <item>Settling: perhaps a stretch, then it sits down.</item>
/// <item>Washing, sitting: one to three bouts, each on one side (licks that paw, wipes it over its head,
/// licks it again), the next bout on the other side; between bouts it looks round, shakes its head, or
/// just sits.</item>
/// <item>Resting: it sits on, and looks round once more.</item>
/// <item>Going to sleep: straight down from sitting, or first up for a last stretch; then it curls up and
/// sleeps until woken.</item>
/// </list>
/// The player moving it stops all this at once, gently, and the story starts over next time.
/// </summary>
public sealed class CatIdle(PaperCat cat, ulong? seed = null)
{
    /// <summary>One thing in the story: a gesture, a pose to go to (over <see cref="Seconds"/>), or a pause.</summary>
    private sealed record Beat(string Doing, Gesture? Gesture = null, CatPose? Pose = null, float Seconds = 0f);

    private readonly RandomNumberGenerator _rng = MakeRng(seed);
    private readonly Queue<Beat> _story = new();
    private float _wait;      // seconds before the next beat
    private bool _wasBusy;    // a gesture was playing last frame
    private bool _asleep;
    private float _clock;     // seconds left alone, for the log

    /// <summary>Prints each beat as it starts, for checking.</summary>
    public bool Log;

    /// <summary>What it is doing, for checking.</summary>
    public string Doing { get; private set; } = "";

    private static RandomNumberGenerator MakeRng(ulong? seed)
    {
        var rng = new RandomNumberGenerator();
        if (seed is { } s) rng.Seed = s; else rng.Randomize();
        return rng;
    }

    /// <summary>The player has moved it: whatever it was doing stops, and the story starts over.</summary>
    public void Wake()
    {
        if (_story.Count > 0 || _asleep || _wasBusy)
            if (cat.Gesturing) cat.Interrupt();
        _story.Clear();
        (_wait, _wasBusy, _asleep) = (0f, false, false);
        _clock = 0f;
        Doing = "";
    }

    /// <summary>A frame with nobody moving it.</summary>
    public void Step(float dt)
    {
        _clock += dt;
        if (_asleep) return; // curled up: it sleeps until woken
        if (_story.Count == 0 && Doing == "") Tell();
        if (cat.Gesturing) { _wasBusy = true; return; }
        if (_wasBusy)
        {
            _wasBusy = false; // a gesture just ended: a breath before the next thing
            _wait = Mathf.Max(_wait, _rng.RandfRange(1.2f, 2.5f));
        }
        _wait -= dt;
        if (_wait > 0f || _story.Count == 0) return;

        var beat = _story.Dequeue();
        Doing = beat.Doing;
        if (Log) GD.Print($"IDLE {_clock:0.0}s: {Doing}");
        if (beat.Gesture is { } g) cat.Play(g);
        else if (beat.Pose is { } pose)
        {
            cat.Transition(pose, null, beat.Seconds);
            if (pose == CatPose.Curled) _asleep = true;
        }
        _wait = beat.Seconds;
    }

    // ----- The story -----

    private void Tell()
    {
        // Alert: a few beats standing.
        Pause("sta fermo", 2f, 4f);
        int beats = _rng.RandiRange(2, 4);
        bool shook = false;
        int looks = 0; // looking round three times running would look like a tic
        for (int i = 0; i < beats; i++)
        {
            float roll = _rng.Randf();
            if (!shook && i > 0 && roll < 0.35f) { Do(Gesture.Shake); shook = true; looks = 0; }
            else if (roll < 0.75f && looks < 2) { Do(Gesture.LookAround); looks++; }
            Pause("sta fermo", 2.5f, 6f);
        }

        // Settling down.
        if (Chance(0.55f)) { Do(Gesture.Stretch); Pause("sta fermo", 1f, 2f); }
        Go("si siede", CatPose.Sitting, 0.8f);
        Pause("sta seduto", 2f, 4f);
        if (Chance(0.5f)) { Do(Gesture.LookAround); Pause("sta seduto", 2f, 4f); }

        // Washing: one or two bouts, now and then three, side after side.
        bool left = Chance(0.5f);
        int bouts = Chance(0.2f) ? 3 : _rng.RandiRange(1, 2);
        for (int b = 0; b < bouts; b++)
        {
            Bout(left);
            left = !left;
            if (b == bouts - 1) break;
            float roll = _rng.Randf();
            if (roll < 0.35f) Do(Gesture.LookAround);
            else if (roll < 0.55f) Do(Gesture.Shake); // a shake after washing, to settle the fur
            Pause("sta seduto", 2f, 5f);
        }

        // Resting, and a last look round.
        Pause("sta seduto", 3f, 6f);
        Do(Gesture.LookAround);
        Pause("sta seduto", 3f, 7f);

        // Off to sleep: from sitting, or up for a last stretch first.
        if (Chance(0.4f))
        {
            Go("si alza", CatPose.Standing, 0.8f);
            Do(Gesture.Stretch);
            Pause("sta fermo", 0.5f, 1.2f);
        }
        Go("si acciambella e dorme", CatPose.Curled, 2.2f); // lies down slowly, and falls asleep
        if (Log) GD.Print("IDLE STORY: " + string.Join(" > ", System.Linq.Enumerable.Select(_story, b => b.Doing)));
    }

    /// <summary>A washing bout on one side: licks the paw, wipes it over its head, maybe licks it once more.</summary>
    private void Bout(bool left)
    {
        var lick = left ? Gesture.LickLeft : Gesture.Lick;
        var wash = left ? Gesture.WashLeft : Gesture.Wash;
        Do(lick);
        if (Chance(0.35f)) Do(lick); // a second go
        Do(wash);
        if (Chance(0.3f)) Do(lick); // and a last lick to finish
        Pause("sta seduto", 1.5f, 3f);
    }

    private bool Chance(float p) => _rng.Randf() < p;

    private void Do(Gesture g) => _story.Enqueue(new Beat(g.Name, Gesture: g));

    private void Go(string doing, CatPose pose, float seconds) =>
        _story.Enqueue(new Beat(doing, Pose: pose, Seconds: seconds + 0.4f));

    private void Pause(string doing, float min, float max) =>
        _story.Enqueue(new Beat(doing, Seconds: _rng.RandfRange(min, max)));
}
