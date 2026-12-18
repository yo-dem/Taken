using Godot;

namespace Taken.Cat;

/// <summary>
/// The leap while running: the hind legs push off as in any stride, but the front paws do not come
/// down where they would; the body flies on, rising and nose up, then nose down, and lands on the front
/// paws a stride later. The strides skipped become one long swing of each leg, so every paw leaves and
/// meets the floor exactly as the run has it, and the run goes on as if nothing had happened.
/// </summary>
public partial class PaperCat
{
    // The run's clock in whole strides plus the phase, and the leap on it: takeoff, landing, and when
    // the last leg is back in its stride.
    private int _laps;
    private float _leapFrom = -1f, _leapTo = -1f, _leapDone = -1f;
    private float _leapTuning;

    private float Clock => _laps + _phase;

    /// <summary>A leap under way, or asked for and not yet taken off.</summary>
    public bool Leaping => _leapDone >= 0f && Clock < _leapDone;

    /// <summary>
    /// Leap at the next stride that allows it. Only while running, not changing gait; false if it can't.
    /// </summary>
    public bool Leap()
    {
        if (_toGait.Rung != 3 || _plan.Count > 0 || _gaitBlend < 1f || Leaping || _pose != CatPose.Standing) return false;
        var g = _gait;
        float d = g.Duty, now = Clock;
        // It takes off as the last hind paw leaves the floor; the first stride whose every changed swing
        // starts after now, so no paw jumps.
        float push = Mathf.PosMod(Mathf.Max(g.Lands.X, g.Lands.Z) + d, 1f);
        for (float from = Mathf.Floor(now) + push; ; from += 1f)
        {
            float to = Mathf.Ceil(from - g.Lands.Y) + g.Lands.Y; // the first front paw down after takeoff...
            to = Mathf.Min(to, Mathf.Ceil(from - g.Lands.W) + g.Lands.W) + 1f; // ...a stride later
            bool clear = true;
            foreach (float land in Lands(g))
                if (LeapSwing(land, d, from, to) is { } swing && swing.From < now) clear = false;
            if (!clear) continue;
            (_leapFrom, _leapTo) = (from, to);
            _leapDone = from;
            foreach (float land in Lands(g))
                if (LeapSwing(land, d, from, to) is { } swing) _leapDone = Mathf.Max(_leapDone, swing.To);
            return true;
        }
    }

    /// <summary>
    /// A slider of the leap moved: run if need be, and keep leaping while the sliders keep moving.
    /// </summary>
    public void TuneLeap()
    {
        _leapTuning = 2.5f;
        if (_toGait.Rung != 3) Transition(CatPose.Standing, Gait.Run);
    }

    private void StepLeap(float dt, float before)
    {
        if (HoldPhase is null && _phase < before) _laps++;
        _leapTuning = Mathf.Max(0f, _leapTuning - dt);
        if (_leapTuning > 0f && !Leaping) Leap();
        if (_leapDone >= 0f && Clock >= _leapDone) _leapDone = _leapFrom = _leapTo = -1f;
    }

    private static float[] Lands(in Gait g) => [g.Lands.X, g.Lands.Y, g.Lands.Z, g.Lands.W];

    /// <summary>
    /// The long swing of a leg whose steps between takeoff and landing are skipped: from its last
    /// lift-off before to its next touchdown after, in strides; none if it skips no step.
    /// </summary>
    private static (float From, float To)? LeapSwing(float land, float duty, float from, float to)
    {
        float before = Mathf.Ceil(from - land) - 1f + land; // its last touchdown before takeoff
        float after = Mathf.Ceil(to - land - 1e-4f) + land; // its first touchdown from the landing on
        if (after - before < 1.5f) return null;
        return (before + duty, after);
    }

    /// <summary>
    /// How far into the leap's flight it is (0 to 1), or none; and for a leg, where on its long swing
    /// (as a phase of its own step: past the duty, in the air).
    /// </summary>
    private float? LeapShare()
    {
        if (_leapFrom < 0f || HoldPhase is not null) return null;
        float s = (Clock - _leapFrom) / (_leapTo - _leapFrom);
        return s is > 0f and < 1f ? s : null;
    }

    private float? LeapPhase(in Gait g, float land)
    {
        if (_leapFrom < 0f || HoldPhase is not null || LeapSwing(land, g.Duty, _leapFrom, _leapTo) is not { } swing) return null;
        float now = Clock;
        if (now < swing.From || now >= swing.To) return null;
        return g.Duty + (1f - g.Duty) * (now - swing.From) / (swing.To - swing.From);
    }

    /// <summary>The body in the leap: up and down, nose up then down, head kept level, tail lifting.</summary>
    private void PoseLeap(float s)
    {
        float high = Face["leapHeight"] * 4f * s * (1f - s);
        float pitch = -Face["leapPitch"] * Mathf.Sin(Mathf.Tau * s); // negative lifts the front
        float arc = Mathf.Sin(Mathf.Pi * s);
        int hips = B("hips");
        _skeleton.SetBonePosePosition(hips, _skeleton.GetBonePosePosition(hips) + Vector3.Up * high * PaperMesh.Cm);
        _skeleton.SetBonePoseRotation(hips, Euler(pitch, 0f, 0f) * _skeleton.GetBonePoseRotation(hips));
        int neck = B("neck");
        _skeleton.SetBonePoseRotation(neck, _skeleton.GetBonePoseRotation(neck) * Euler(-pitch * Face["leapHead"], 0f, 0f));
        int tail = B("tail.0");
        _skeleton.SetBonePoseRotation(tail, _skeleton.GetBonePoseRotation(tail) * Euler(Face["leapTail"] * arc, 0f, 0f));
    }

    /// <summary>Where a paw is in the leap, on top of its swing (cm): carried up with the body, tucked,
    /// the front ones reaching for the landing, the hind ones stretched back after the push.</summary>
    private Vector3 LeapPaw(float s, bool front)
    {
        float high = Face["leapHeight"] * 4f * s * (1f - s);
        float tuck = Face["leapTuck"] * Mathf.Sin(Mathf.Pi * s);
        float reach = front
            ? Face["leapFront"] * Mathf.Sin(Mathf.Pi * Mathf.Pow(s, 1.94f))
            : -Face["leapHind"] * Mathf.Sin(Mathf.Pi * Mathf.Sqrt(s));
        return new(0f, high + tuck, reach);
    }
}
