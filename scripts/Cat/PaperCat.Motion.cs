using Godot;

namespace Taken.Cat;

/// <summary>
/// The kitten alive: a smooth change from one pose to the next, and on
/// top of the pose a little life drawn from code every frame: breathing, the tail swaying (or only
/// its tip, on the floor), the head glancing about, an ear flicking now and then, blinks (sometimes a
/// slow, trusting one).
/// </summary>
public partial class PaperCat
{
    /// <summary>Turns the idle life on or off (off: the bare pose, for checking it).</summary>
    public bool Idle = true;

    private CatPose _pose = CatPose.Standing;

    /// <summary>The pose the cat is in, or going to.</summary>
    public CatPose CurrentPose => _pose;
    private Vector3[] _fromPosition = [], _toPosition = [];
    private Quaternion[] _fromRotation = [], _toRotation = [];
    private float _blend = 1f, _blendSeconds = 0.6f;
    private float _time;
    private readonly RandomNumberGenerator _rng = new() { Seed = 20261217 };

    // Glances: where the head is turning to, and where it is.
    private Vector2 _look, _lookTarget;
    private float _nextLook = 1.5f;

    // Events that come and go: when each started (or -1) and when the next one is due.
    private float _blinkStart = -10f, _nextBlink = 2f, _blinkClose = 0.07f, _blinkHold = 0.04f, _blinkOpen = 0.1f;
    private bool _doubleBlink;
    private readonly float[] _earStart = [-10f, -10f], _nextEar = [3f, 5.5f], _earTurn = [0f, 0f];
    private float _flickStart = -10f, _nextFlick = 4f;

    /// <summary>
    /// Moves to a pose, or to a gait over the standing pose, taking <paramref name="seconds"/> (at once
    /// the first time). Between standing and the gaits the steps themselves change, paws on the floor.
    /// </summary>
    public void Transition(CatPose pose, Gait? gait = null, float seconds = 0.6f)
    {
        Unfoot();
        // A gesture under way is let go, from wherever it has got to.
        bool fromGesture = _gesture is not null;
        (_gesture, _waiting) = (null, null);
        bool onLegs = pose == CatPose.Standing;
        _plan.Clear();
        _thenPose = null;

        // Already on its legs: change gait one step of the ladder at a time. Asked to sit (or anything
        // else) while going, it first slows down to a stop, a gait at a time.
        if (_pose == CatPose.Standing && _toPosition.Length > 0 && !fromGesture && (onLegs || _toGait.Going > 0f))
        {
            Climb(onLegs ? gait ?? Gait.Still : Gait.Still, seconds);
            if (!onLegs) _thenPose = pose;
            return;
        }

        // Getting up from another pose (or out of a gesture) to go somewhere: it stands first, quickly,
        // and only then sets off, its legs taking up the gait as the body starts to move. Going at once
        // while the body was still changing pose slid it over the floor, the paws not stepping.
        int n = Bones.Length;
        bool first = _toPosition.Length == 0;
        var way = Way(Gait.Still, onLegs ? gait ?? Gait.Still : Gait.Still);
        if (!first && onLegs && way.Count > 0 && way[0].Going > 0.2f)
        {
            seconds = Mathf.Min(seconds, 0.3f);
            _gait = _fromGait = _toGait = Gait.Still;
            _gaitBlend = 1f;
            foreach (var g in way) _plan.Enqueue(g);
            _nextAt = _time + seconds;
        }
        else
        {
            _gait = _fromGait = _toGait = way.Count > 0 ? way[0] : Gait.Still;
            _gaitBlend = 1f;
            Plan(way, seconds);
        }
        var fromPosition = new Vector3[n];
        var fromRotation = new Quaternion[n];
        if (!first)
            for (int i = 0; i < n; i++)
                (fromPosition[i], fromRotation[i]) = fromGesture
                    ? (_skeleton.GetBonePosePosition(i), _skeleton.GetBonePoseRotation(i))
                    : Base(i);

        if (!first)
        {
            // Where the paws are in the pose being left.
            for (int i = 0; i < n; i++)
            {
                _skeleton.SetBonePosePosition(i, fromPosition[i]);
                _skeleton.SetBonePoseRotation(i, fromRotation[i]);
            }
            ReadPaws(_fromPaws);
        }

        if (onLegs) PoseGait(_gait, _phase);
        else Apply(pose);
        _toPosition = new Vector3[n];
        _toRotation = new Quaternion[n];
        ReadPose();
        if (first) _toPaws.CopyTo(_fromPaws, 0);
        _fromPosition = first ? _toPosition : fromPosition;
        _fromRotation = first ? _toRotation : fromRotation;
        _blend = first ? 1f : 0f;
        _blendSeconds = Mathf.Max(seconds, 0.01f);
        _pose = pose;
    }

    /// <summary>Takes up changed pose settings at once, without a blend.</summary>
    public void RefreshPose()
    {
        bool settled = _blend >= 1f;
        if (_pose == CatPose.Standing) PoseGait(_gait, _phase);
        else Apply(_pose);
        ReadPose();
        if (settled) (_fromPosition, _fromRotation) = (_toPosition, _toRotation);
    }

    /// <summary>Takes the skeleton's present pose as the one to go to.</summary>
    private void ReadPose()
    {
        for (int i = 0; i < _toPosition.Length; i++)
        {
            _toPosition[i] = _skeleton.GetBonePosePosition(i);
            _toRotation[i] = _skeleton.GetBonePoseRotation(i);
        }
        ReadPaws(_toPaws);
    }

    /// <summary>A bone's place and turn in the pose being blended to, before the idle life.</summary>
    private (Vector3, Quaternion) Base(int i)
    {
        float s = Mathf.SmoothStep(0f, 1f, _blend);
        return (_fromPosition[i].Lerp(_toPosition[i], s), _fromRotation[i].Slerp(_toRotation[i], s));
    }

    public override void _Process(double delta)
    {
        PollBody();
        if (Like is null || _dressed < 3) { UpdateFur(); _dressed++; } // (one that stays as it is, once)
        if (_toPosition.Length == 0) return;
        Unfoot();
        System.Array.Clear(_pawAhead);
        float dt = (float)delta;
        _time += dt;
        _blend = Mathf.Min(1f, _blend + dt / _blendSeconds);
        StepGait(dt);
        if (_pose == CatPose.Standing)
        {
            PoseGait(_gait, _phase);
            ReadPose();
        }

        int n = Bones.Length;
        var extra = new Quaternion[n];
        for (int i = 0; i < n; i++) extra[i] = Quaternion.Identity;
        float blink = 0f;
        // Asleep once curled up: the eyes close slowly, and open again as it gets up.
        bool curled = _pose == CatPose.Curled && _blend >= 1f && !Rouses;
        _sleep = curled ? Mathf.Min(1f, _sleep + dt / 2.5f) : Mathf.Max(0f, _sleep - dt / (Rouses ? 1.3f : 0.4f));
        if (Idle)
        {
            Breathe(extra);
            if (_sleep <= 0f) Glance(extra, dt);
            Tail(extra);
            Ears(extra, dt);
            blink = Mathf.Max(Blink(), Mathf.SmoothStep(0f, 1f, _sleep));
        }
        Look(extra, dt);
        Fondle(extra, dt);
        blink = Mathf.Max(blink, Mathf.Max(_gestureShut, FondShut));

        for (int i = 0; i < n; i++)
        {
            var (position, rotation) = Base(i);
            _skeleton.SetBonePosePosition(i, position);
            _skeleton.SetBonePoseRotation(i, rotation);
        }
        // Only on the way from one pose to another; a pose that has been reached is left exactly as it is.
        if (_blend < 1f) HoldPaws(Turning ? 1f : Mathf.SmoothStep(0f, 1f, _blend)); // (turning round, its steps start from where the paws are)
        StepGesture(dt);
        if (Romp is { } romp) PoseGesture(Romping, romp, 0f, reared: true);

        // The breath and the glances move the chest and the head, never the legs: the front legs hang
        // from the chest, so they are put back exactly where they were.
        var arms = new[] { B("arm.L"), B("arm.R") };
        var armsAt = System.Array.ConvertAll(arms, _skeleton.GetBoneGlobalPose);
        for (int i = 0; i < n; i++)
            _skeleton.SetBonePoseRotation(i, (_skeleton.GetBonePoseRotation(i) * extra[i]).Normalized());
        for (int k = 0; k < arms.Length; k++)
        {
            var local = _skeleton.GetBoneGlobalPose(_skeleton.GetBoneParent(arms[k])).AffineInverse() * armsAt[k];
            _skeleton.SetBonePosePosition(arms[k], local.Origin);
            _skeleton.SetBonePoseRotation(arms[k], local.Basis.GetRotationQuaternion());
        }
        foreach (var eye in new[] { B("eye.L"), B("eye.R") })
        {
            _skeleton.SetBonePosePosition(eye, _skeleton.GetBoneRest(eye).Origin);
            _skeleton.SetBonePoseScale(eye, new Vector3(1f, Mathf.Max(0.06f, 1f - blink), 1f));
        }
        // Curled up the rump is fuller (a slider), grown in as the cat lies down and shrunk as it gets up.
        _haunch = _pose == CatPose.Curled
            ? Mathf.Lerp(Mathf.Min(_haunch, 1f), Face["curlRumpSize"], Mathf.SmoothStep(0f, 1f, _blend))
            : Mathf.MoveToward(_haunch, 1f, dt / 0.4f);
        if (_pose == CatPose.Curled && _blend >= 1f) _haunch = Face["curlRumpSize"];
        _skeleton.SetBonePoseScale(B("haunch"), Vector3.One * _haunch);
        // Eyes and ears are placed by the face settings, which can change while the cat moves.
        foreach (var ear in new[] { B("ear.L"), B("ear.R") })
            _skeleton.SetBonePosePosition(ear, _skeleton.GetBoneRest(ear).Origin + Vector3.Down * ((_pose == CatPose.Standing ? _gait.EarsOut.Y : 0f) + FondEars) * PaperMesh.Cm);
        Foot(dt); // last: the paws and the body to the floor under them, where it is not level
    }

    private static Quaternion Euler(float x, float y, float z) =>
        Quaternion.FromEuler(new Vector3(x, y, z) * (Mathf.Pi / 180f));

    private void Add(Quaternion[] extra, string bone, Quaternion turn) => extra[B(bone)] *= turn;

    /// <summary>A slow breath: the chest rises and falls a little, the head with it; the legs stay put.</summary>
    /// <summary>It is waking up: its eyes open slowly, while it still lies curled up.</summary>
    public bool Rouses;

    /// <summary>How far asleep it is (0 to 1).</summary>
    public float Slumber => _sleep;

    /// <summary>Fast asleep from the first moment.</summary>
    public void Doze() => _sleep = 1f;

    private float _sleep, _sleepBreath; // how far asleep (0 to 1); the slow breath's own clock
    private float _haunch = 1f; // the rump's size, 1 but curled up

    private void Breathe(Quaternion[] extra)
    {
        if (_pose == CatPose.Curled)
        {
            // Asleep: slower and deeper, the whole flank rising and falling.
            _sleepBreath += (float)GetProcessDeltaTime() * Mathf.Lerp(0.42f, 0.24f, _sleep);
            float s = Mathf.Sin(_sleepBreath * Mathf.Tau);
            Add(extra, "spine", Euler(-1.4f * s, 0f, 0.8f * s));
            Add(extra, "neck", Euler(1.0f * s, 0f, 0f));
            return;
        }
        float b = Mathf.Sin(_time * Mathf.Tau * 0.42f) * (1f - _gait.Going);
        Add(extra, "spine", Euler(-0.9f * b, 0f, 0f));
        Add(extra, "neck", Euler(0.9f * b, 0f, 0f));
    }

    /// <summary>Every few seconds the head turns to look somewhere else, quickly, then holds.</summary>
    private void Glance(Quaternion[] extra, float dt)
    {
        if (_time >= _nextLook)
        {
            _lookTarget = _rng.Randf() < 0.3f
                ? Vector2.Zero
                : new Vector2(_rng.RandfRange(-20f, 20f), _rng.RandfRange(-9f, 6f));
            _nextLook = _time + _rng.RandfRange(2f, 6f);
        }
        _look += (_lookTarget - _look) * (1f - Mathf.Exp(-dt * 5f));
        var look = _look * (1f - 0.65f * _gait.Going) * (1f - GestureShare) * (1f - 0.7f * Looking) * (1f - _fond); // on the move it watches the way
        Add(extra, "neck", Euler(look.Y * 0.35f, look.X * 0.35f, 0f));
        Add(extra, "head", Euler(look.Y * 0.65f, look.X * 0.65f, -look.X * 0.12f));
    }

    /// <summary>
    /// Standing, a slow wave runs up the raised tail. Sitting, the tail lies still and only its tip
    /// sways, with a sudden flick now and then.
    /// </summary>
    private void Tail(Quaternion[] extra)
    {
        bool sitting = _pose == CatPose.Sitting || _pose == CatPose.Curled; // lying, the tail lies still too
        float[] sway = sitting ? [0f, 0f, 2.5f, 5f] : [2.5f, 4.5f, 6.5f, 9f];
        float speed = sitting ? 0.22f : 0.33f;
        if (_time >= _nextFlick)
        {
            _flickStart = _time;
            _nextFlick = _time + _rng.RandfRange(3f, 9f);
        }
        float flick = Envelope(_time - _flickStart, 0.12f, 0.05f, 0.45f);
        for (int k = 0; k < 4; k++)
        {
            float angle = sway[k] * Mathf.Sin(_time * Mathf.Tau * speed - k * 0.8f) * (1f - 0.8f * _gait.Going);
            if (k >= 2) angle += flick * (sitting ? 14f : 10f) * (k - 1);
            Add(extra, "tail." + k, Euler(0f, angle, 0f));
        }
    }

    /// <summary>Something has caught its eye: its ears go up.</summary>
    public bool Alert;

    private bool _wasAlert;
    private float _alert, _alertAt = -9f;

    /// <summary>Each ear swivels out and back on its own now and then, sometimes twice.</summary>
    private void Ears(Quaternion[] extra, float dt)
    {
        // Something has caught its eye: both ears up and forward, the hollows toward it, with a quick start.
        if (Alert && !_wasAlert) _alertAt = _time;
        _wasAlert = Alert;
        _alert = Mathf.MoveToward(_alert, Alert ? 1f : 0f, dt / (Alert ? 0.12f : 0.5f));
        float up = Mathf.SmoothStep(0f, 1f, _alert), start = Envelope(_time - _alertAt, 0.07f, 0.03f, 0.25f) * up;
        if (up > 0f)
            foreach (var (ear, side) in new[] { ("ear.L", 1f), ("ear.R", -1f) })
                Add(extra, ear, Euler(9f * up + 9f * start, -10f * side * up, 9f * side * up + 7f * side * start));
        for (int e = 0; e < 2; e++)
        {
            if (_time >= _nextEar[e])
            {
                _earStart[e] = _time;
                _earTurn[e] = _rng.RandfRange(18f, 32f);
                _nextEar[e] = _time + (_rng.Randf() < 0.25f ? 0.45f : _rng.RandfRange(2.5f, 8f));
            }
            float sign = e == 0 ? 1f : -1f;
            float turn = Envelope(_time - _earStart[e], 0.07f, 0.12f, 0.35f) * _earTurn[e];
            Add(extra, e == 0 ? "ear.L" : "ear.R", Euler(-turn * 0.25f, turn * sign, turn * sign * 0.3f));
        }
    }

    /// <summary>How shut the eyes are, 0 to 1. Mostly quick blinks; now and then a double one, or slow.</summary>
    private float Blink()
    {
        if (_time >= _nextBlink)
        {
            _blinkStart = _time;
            float kind = _rng.Randf();
            bool slow = kind < 0.15f;
            _doubleBlink = !slow && kind < 0.35f;
            (_blinkClose, _blinkHold, _blinkOpen) = slow ? (0.35f, 0.5f, 0.45f) : (0.06f, 0.04f, 0.1f);
            _nextBlink = _time + _rng.RandfRange(2.2f, 6f);
        }
        float t = _time - _blinkStart;
        float shut = Envelope(t, _blinkClose, _blinkHold, _blinkOpen);
        if (_doubleBlink) shut = Mathf.Max(shut, Envelope(t - 0.28f, _blinkClose, _blinkHold, _blinkOpen));
        return shut;
    }

    /// <summary>0 before, rising to 1 over <paramref name="rise"/>, held, falling back over <paramref name="fall"/>.</summary>
    private static float Envelope(float t, float rise, float hold, float fall)
    {
        if (t <= 0f) return 0f;
        if (t < rise) return Mathf.SmoothStep(0f, 1f, t / rise);
        t -= rise;
        if (t < hold) return 1f;
        t -= hold;
        return t < fall ? 1f - Mathf.SmoothStep(0f, 1f, t / fall) : 0f;
    }
}
