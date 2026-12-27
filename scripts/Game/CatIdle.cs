using System.Collections.Generic;
using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// What the kitten does by itself while the player leaves it alone: a little story, never the same twice,
/// more settled the longer it goes on.
/// <list type="number">
/// <item>Alert, standing (skipped when it is already sitting, as when the game starts): it breathes, looks round, perhaps shakes its head (in either order).</item>
/// <item>Settling: perhaps a stretch, then it sits down, perhaps looks round.</item>
/// <item>Washing, sitting: a bout on one side (licks that paw, wipes it over its head), perhaps a second
/// on the other side.</item>
/// <item>Resting: it sits on, perhaps looks round once more.</item>
/// <item>Going to sleep: straight down from sitting, or first up for a last stretch; then it curls up and
/// sleeps until woken.</item>
/// </list>
/// Never a tic: each kind of gesture comes once, and at most two kinds come a second time; then the
/// story goes on.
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

    /// <summary>
    /// Whether there is floor round it for something that reaches out: half as wide, as far ahead and
    /// as far behind as given (metres). Near an edge it neither stretches nor curls up: it would hang
    /// over it.
    /// </summary>
    public System.Func<float, float, float, bool>? Room;

    private bool RoomToStretch => Room?.Invoke(0.03f, 0.11f, 0.10f) ?? true;
    private bool RoomToCurl => Room?.Invoke(0.06f, 0.07f, 0.08f) ?? true;

    /// <summary>Curled up, until woken.</summary>
    public bool Asleep => _asleep;

    /// <summary>It only washes, bout after bout, sitting: it never goes to sleep.</summary>
    public bool Washes;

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

    /// <summary>Put to bed: it sleeps from now on, until woken.</summary>
    public void Sleep()
    {
        _story.Clear();
        (_wasBusy, _asleep, Doing) = (false, true, "dorme sul cuscino");
    }

    /// <summary>Up from its sleep, and nobody moving it: a good stretch, if there is room.</summary>
    public void Stretches()
    {
        if (RoomToStretch) cat.Play(Gesture.Stretch);
    }

    /// <summary>A frame with nobody moving it.</summary>
    public void Step(float dt)
    {
        _clock += dt;
        if (_asleep) return; // curled up: it sleeps until woken
        if (_story.Count == 0 && (Doing == "" || Washes)) Tell();
        if (cat.Gesturing) { _wasBusy = true; return; }
        if (_wasBusy)
        {
            _wasBusy = false; // a gesture just ended: a breath before the next thing
            _wait = Mathf.Max(_wait, _rng.RandfRange(1.2f, 2.5f));
        }
        _wait -= dt;
        if (_wait > 0f || _story.Count == 0) return;

        var beat = _story.Dequeue();
        // Near an edge it neither stretches nor curls up (it would hang over it): looked at as it comes.
        if (beat.Gesture == Gesture.Stretch && !RoomToStretch) return;
        if (beat.Pose == CatPose.Curled && !RoomToCurl)
        {
            Doing = "resta seduto (sul bordo non si acciambella)";
            if (Log) GD.Print($"IDLE {_clock:0.0}s: {Doing}");
            return;
        }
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

    // How many times each kind of gesture has come in this story, and how many kinds came twice.
    private readonly Dictionary<string, int> _done = new();
    private int _twice;

    /// <summary>Whether a kind of gesture may come (again): once each, a second time for two kinds at most.</summary>
    private bool Can(string kind) => _done.GetValueOrDefault(kind) switch { 0 => true, 1 => _twice < 2, _ => false };

    /// <summary>The gesture, if its kind may still come.</summary>
    private bool Try(string kind, Gesture g)
    {
        if (!Can(kind)) return false;
        int n = _done.GetValueOrDefault(kind);
        if (n == 1) _twice++;
        _done[kind] = n + 1;
        Do(g);
        return true;
    }

    private void Tell()
    {
        _done.Clear();
        _twice = 0;
        if (Washes)
        {
            if (cat.CurrentPose != CatPose.Sitting) Go("si siede", CatPose.Sitting, 0.8f);
            bool side = Chance(0.5f);
            Bout(side);
            Bout(!side);
            if (Chance(0.4f)) Do(Gesture.LookAround);
            Pause("sta seduto", 1.5f, 3.5f);
            return;
        }

        // Alert, then settling: it looks round, perhaps shakes its head, perhaps stretches, in any order;
        // then it sits down. Already sitting (as when the game starts), it goes straight on from there.
        if (cat.CurrentPose != CatPose.Sitting) Settle();
        Pause("sta seduto", 2f, 4f);
        if (Chance(0.4f) && Try("look", Gesture.LookAround)) Pause("sta seduto", 2f, 4f);
        WashAndSleep();
        if (Log) GD.Print("IDLE STORY: " + string.Join(" > ", System.Linq.Enumerable.Select(_story, b => b.Doing)));
    }

    /// <summary>Standing: alert, then settling down to sit.</summary>
    private void Settle()
    {
        Pause("sta fermo", 2f, 4f);
        var standing = new List<(string Kind, Gesture Gesture)> { ("look", Gesture.LookAround) };
        if (Chance(0.5f)) standing.Add(("shake", Gesture.Shake));
        if (Chance(0.55f)) standing.Add(("stretch", Gesture.Stretch));
        for (int i = standing.Count - 1; i > 0; i--)
        {
            int j = _rng.RandiRange(0, i);
            (standing[i], standing[j]) = (standing[j], standing[i]);
        }
        foreach (var (kind, gesture) in standing)
            if (Try(kind, gesture)) Pause("sta fermo", 2f, 5f);
        Go("si siede", CatPose.Sitting, 0.8f);
    }

    /// <summary>Sitting: washing, resting, then off to sleep.</summary>
    private void WashAndSleep()
    {
        // Washing: a bout on one side, perhaps a second on the other.
        bool left = Chance(0.5f);
        Bout(left);
        if (Chance(0.5f) && Can("wash"))
        {
            if (Chance(0.3f) && Try("shake", Gesture.Shake)) Pause("sta seduto", 1.5f, 3f); // to settle the fur
            Bout(!left);
        }

        // Resting, perhaps a last look round.
        Pause("sta seduto", 3f, 6f);
        if (Try("look", Gesture.LookAround)) Pause("sta seduto", 3f, 7f);

        // Off to sleep: from sitting, or up for a last stretch first.
        if (Chance(0.4f) && Can("stretch"))
        {
            Go("si alza", CatPose.Standing, 0.8f);
            Try("stretch", Gesture.Stretch);
            Pause("sta fermo", 0.5f, 1.2f);
        }
        Go("si acciambella e dorme", CatPose.Curled, 2.2f); // lies down slowly, and falls asleep
    }

    /// <summary>A washing bout on one side, one thing in the story: licks the paw, then wipes it over its head.</summary>
    private void Bout(bool left)
    {
        if (!Try("wash", left ? Gesture.LickLeft : Gesture.Lick)) return;
        Do(left ? Gesture.WashLeft : Gesture.Wash);
        Pause("sta seduto", 1.5f, 3f);
    }

    private bool Chance(float p) => _rng.Randf() < p;

    private void Do(Gesture g) => _story.Enqueue(new Beat(g.Name, Gesture: g));

    private void Go(string doing, CatPose pose, float seconds) =>
        _story.Enqueue(new Beat(doing, Pose: pose, Seconds: seconds + 0.4f));

    private void Pause(string doing, float min, float max) =>
        _story.Enqueue(new Beat(doing, Seconds: _rng.RandfRange(min, max)));
}
