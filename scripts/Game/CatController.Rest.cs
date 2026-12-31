using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// What wears the cat down (running, jumping, pushing, coming down from too high), and a cushion to get over it: the
/// paw key near one and it goes onto it, curls up and sleeps, its health coming back, until steered off.
/// </summary>
public partial class CatController
{
    private (Vector3 At, float Yaw, float View)? _began; // where the level began
    private (Vector3 At, float Yaw)? _slept;             // where it last slept, on a cushion
    private float _fainted = -1f;                        // since its health ran out
    private const float DarkFrom = 1.2f, DarkBy = 2.6f, WakesAt = 3.3f, LightBy = 4.5f;

    /// <summary>
    /// Its health gone: it curls up where it is, it grows dark, and it wakes on the last cushion it slept on, or where the
    /// level began. False when there is nothing of the kind.
    /// </summary>
    private bool Faint(float dt)
    {
        _began ??= (GlobalPosition, Rotation.Y, (View as FollowCamera)?.Yaw ?? 0f);
        if (_fainted < 0f)
        {
            if (Life.Health > 0f || Cat.Turning || _turned || !(Settled || Crawling is not null)) return false;
            if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"FAINT {_time:0.00}s at={GlobalPosition:0.00}");
            if (_batting) LetBe();
            EndFond();
            (_bed, _overTo, Crawling, _heldOut, _pushHeld) = (null, null, null, null, null);
            (_pushing, _backing, _leapAfter, _low, _runUp, _pushShare) = (false, false, false, false, 0f, 0f);
            Cat.PushOn(0f, PaperCat.PushNear);
            Cat.SlowTo(Gait.Still, 0.3f);
            Idle.Sleep();
            (_fainted, _rung, _spin, Cat.LookYaw, Cat.Alert) = (0f, 0, 0f, null, false);
        }
        float was = _fainted;
        _fainted += dt;
        if (_fainted < DarkBy && Cat.CurrentPose != CatPose.Curled && (Cat.Speed < 0.02f || _fainted > 0.6f)) Cat.Transition(CatPose.Curled, null, 1.2f);
        Life.Dark = Mathf.SmoothStep(DarkFrom, DarkBy, _fainted) * (1f - Mathf.SmoothStep(WakesAt, LightBy, _fainted));
        if (_fainted >= LightBy - 0.5f)
        {
            // Awake as soon as it is asked to go; the last of the dark goes by itself.
            if (_fainted >= LightBy) (_fainted, Life.Dark) = (-1f, 0f);
            return false;
        }
        if (was < DarkBy + 0.1f && _fainted >= DarkBy + 0.1f)
        {
            var (at, yaw) = _slept ?? (_began.Value.At, _began.Value.Yaw);
            GlobalPosition = at + Vector3.Up * 0.003f;
            Rotation = new Vector3(0f, yaw, 0f);
            _stoodAt = null; // (no fall, that)
            (_noticed, _drawnTo) = (null, null);
            Life.Again();
            if (View is FollowCamera view)
            {
                if (_slept is null) view.Yaw = _began.Value.View;
                view.Follow();
            }
            if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"WAKES {_time:0.00}s at={GlobalPosition:0.00} cushion={_slept is not null}");
        }
        // Losing its last speed as it goes down, never over an edge.
        var on = GlobalBasis.Z * Cat.Speed;
        if (!Supported(GlobalPosition + on * dt, Rotation.Y)) on = Vector3.Zero;
        Velocity = on with { Y = IsOnFloor() ? 0f : Velocity.Y - Gravity * dt };
        Slide();
        return true;
    }

    /// <summary>It begins asleep, curled up: this once it wakes by itself, while the opening view comes down to it: as that is there it is ready to go.</summary>
    public bool Sleeps;
    private const float WakesItself = 3.3f, FirstEyes = 0.4f; // seconds; its eyes open sooner, that once (the rest takes as long as ever: FollowCamera.IntroSeconds goes by it)
    private float _eyesFor = EyesOpen;

    private float _rousing = -1f; // since it began to wake up
    private const float EyesOpen = 1.1f, StandUp = 1.5f; // seconds: still curled up; getting on its legs
    private int _roused; // what it has done since: 1 stretched, 2 shaken its head

    /// <summary>
    /// Woken by the player (at the game's beginning by itself, too), never all at once: its eyes open slowly, it gets on its legs, stretches quickly (with room for it), shakes its head,
    /// and only then goes where it is steered. False when it is not waking.
    /// </summary>
    private bool Rousing(float dt, Vector2 way, bool leap)
    {
        if (_rousing < 0f)
        {
            if (Cat.CurrentPose != CatPose.Curled || Cat.Slumber < 0.4f || Cat.Gesturing || _startled > 0f || _boltFor > 0f) return false;
            bool key = Driver is null && (Input.IsActionJustPressed(Controls.Low) || Controls.PawPressed && CushionNear(0.13f) is null);
            if (way.LengthSquared() < 0.01f && !leap && !key && !(Sleeps && _time > WakesItself)) return false;
            _eyesFor = Sleeps ? FirstEyes : EyesOpen;
            (_rousing, Cat.Rouses, Sleeps) = (0f, true, false);
            Idle.Wake();
            if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"ROUSES {_time:0.00}s");
        }
        float was = _rousing;
        _rousing += dt;
        bool startled = _startled > 0f || _boltFor > 0f;
        if (was < _eyesFor && _rousing >= _eyesFor)
        {
            _roused = 0;
            Cat.Transition(CatPose.Standing, null, StandUp);
        }
        bool done = startled;
        if (_rousing >= _eyesFor + StandUp && !Cat.Gesturing && !startled)
        {
            if (_roused == 0 && !Idle.RoomToStretch) _roused = 1;
            if (_roused < 2) Cat.Play(_roused == 0 ? Gesture.QuickStretch : Gesture.WakeShake);
            done = _roused++ >= 2;
        }
        if (done)
        {
            (_rousing, Cat.Rouses, _rung, _spin) = (-1f, false, -1, 0f);
            if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"AWAKE {_time:0.00}s");
            return false;
        }
        Velocity = new Vector3(0f, IsOnFloor() ? 0f : Velocity.Y - Gravity * dt, 0f);
        Slide();
        return true;
    }

    /// <summary>What it can sleep on: the middle of each one's top.</summary>
    public readonly System.Collections.Generic.List<Vector3> Cushions = [];

    private const float RestFull = 16f; // seconds asleep for all of its health
    private Vector3? _bed;              // the cushion it is going to
    private float _bedFor, _offFloor;
    private bool _weak;
    private Vector3? _stoodAt;          // where it last was on its feet

    /// <summary>A frame of living.</summary>
    private void Live(float dt)
    {
        if (Settled)
        {
            if (_stoodAt is { } was)
            {
                var on = GlobalPosition - was;
                if (Cat.Speed > 0.65f && Level(on).Length() < 0.1f) Life.Tire(Level(on).Length() * Life.RunMetre);
                Life.Fell(-on.Y);
            }
            _stoodAt = GlobalPosition;
        }
        if (_pushing) Life.Tire(Life.Pushed * dt);
        if (Taken.Tools.Shot.Args.ContainsKey("lifelog") && _time % 5f < dt) GD.Print($"LIFE {_time:0}s health={Life.Health:0.0} food={Life.Food:0.0} saturation={Life.Saturation:0.0} speed={Cat.Speed:0.00} at={GlobalPosition:0.00}");
        // Grown too hungry to run, or fed again: its gait at once.
        if (Life.Weak != _weak)
        {
            _weak = Life.Weak;
            if (_rung == 3) _rung = -1;
        }
        if (Idle.Asleep && Cat.CurrentPose == CatPose.Curled && CushionNear(0.13f) is not null && Life.Health > 0f)
        {
            Life.Heal(Life.Most / RestFull * dt);
            _slept = (GlobalPosition, Rotation.Y);
        }
    }

    /// <summary>The gait for what is asked: too hungry, it only trots.</summary>
    private static Gait Able(int rung) => Asked(rung == 3 && Life.Weak ? 2 : rung);

    /// <summary>Up on something to sleep on, or on its way to it.</summary>
    public bool OnBed => _bed is not null || CushionNear(0.2f) is not null;

    private Vector3? CushionNear(float within)
    {
        foreach (var cushion in Cushions)
            if (Level(cushion - GlobalPosition).Length() < within && Mathf.Abs(cushion.Y - GlobalPosition.Y) < SmallStep) return cushion;
        return null;
    }

    /// <summary>Whether a seat over it is to be jumped up onto from here: not from right under it, nor through its back.</summary>
    private bool CanGetUp(Vector3 seat)
    {
        float up = seat.Y - GlobalPosition.Y;
        var over = GlobalPosition + Vector3.Up * (up + 0.1f);
        return up > SmallStep && up < HighestUp && Ray(GlobalPosition + Vector3.Up * 0.1f, over, solid: true).Count == 0
            && Ray(over, seat + Vector3.Up * 0.1f, solid: true).Count == 0;
    }

    /// <summary>A frame of going to lie down; false once it lies there, or has let it be.</summary>
    private bool GoToBed(Vector3 bed, float dt, Vector3 wanted, bool leap)
    {
        var to = Level(bed - GlobalPosition);
        float far = to.Length(), speed = Cat.Speed;
        _bedFor += dt;
        bool away = wanted.LengthSquared() > 0.01f && (far < 0.06f || wanted.Normalized().Dot(to.Normalized()) < 0.5f);
        _offFloor = IsOnFloor() ? 0f : _offFloor + dt; // (stepping up onto it, a moment off the floor is nothing)
        if (leap || away || _offFloor > 0.3f || _bedFor > 6f)
        {
            if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"NOBED {_time:0.00}s leap={leap} away={away} off={_offFloor:0.00} for={_bedFor:0.0} far={far:0.000}");
            _bed = null;
            return false;
        }

        float turn = far < 0.05f ? 0f : Mathf.AngleDifference(Rotation.Y, Mathf.Atan2(to.X, to.Z));
        // Up on a seat: it goes nearer, turned to it, and jumps; from its top on, as on a cushion.
        bool high = bed.Y - GlobalPosition.Y > SmallStep;
        if (high && !CanGetUp(bed)) { _bed = null; return false; }
        if (high && Mathf.Abs(turn) < 0.35f && IsOnFloor())
        {
            bool up = TryUp(GlobalBasis.Z);
            _runUp = 0f;
            if (up) { _rung = -1; return true; }
        }
        bool there = !high && (far < 0.025f + speed * 0.1f || (far < 0.09f && Mathf.Abs(turn) > 1.2f));
        int rung = there || _rung == 0 ? 0 : high ? 1 : far > (_rung == 2 ? 0.2f : 0.25f) && Mathf.Abs(turn) < 0.5f ? 2 : 1; // once stopping, it stops
        if (rung != _rung)
        {
            if (rung > 0) Cat.Transition(CatPose.Standing, Asked(rung), 0.3f);
            else Cat.SlowTo(Gait.Still, 0.2f);
            _rung = rung;
        }
        if (rung == 0 && speed < 0.02f)
        {
            // There: down it goes, and the rest is sleep.
            if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"BED {_time:0.00}s at={GlobalPosition:0.000} off={far:0.000}");
            Cat.Transition(CatPose.Curled, null, 2.2f);
            Idle.Sleep();
            _bed = null;
            _spin = 0f;
            return true;
        }
        float spin = speed > 0.005f && rung > 0 ? Mathf.Clamp(turn * 5f, -2.6f, 2.6f) : 0f;
        _spin += (spin - _spin) * (1f - Mathf.Exp(-dt * 10f));
        Rotation = Rotation with { Y = Rotation.Y + _spin * dt };
        var ahead = GlobalBasis.Z * speed * (Mathf.Abs(turn) < 0.8f ? 1f : 0.3f);
        if (!Supported(GlobalPosition + ahead * dt, Rotation.Y)) ahead = Vector3.Zero;
        Velocity = new Vector3(ahead.X, IsOnFloor() ? 0f : Velocity.Y - Gravity * dt, ahead.Z);
        if (ahead != Vector3.Zero) StepOnto(ahead, dt);
        Slide();
        (Cat.LookYaw, Cat.LookPitch, Cat.Alert) = (Rotation.Y, -8f, false);
        return true;
    }
}
