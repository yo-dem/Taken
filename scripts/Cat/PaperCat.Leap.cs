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
    public bool Leap() => Leap(null);

    /// <summary>
    /// Leap so as to be in the air <paramref name="seconds"/> from now (over a kerb that far ahead):
    /// the first stride that allows it whose flight is not over by then.
    /// </summary>
    public bool LeapOver(float seconds) => Leap(seconds);

    /// <summary>
    /// Call off a leap asked for, if it has not begun to gather for it yet; true if there is none now.
    /// </summary>
    public bool CancelLeap()
    {
        if (_leapFrom < 0f) return true;
        if (Clock >= _leapFrom - Gather - Push) return false;
        _leapDone = _leapFrom = _leapTo = -1f;
        return true;
    }

    private bool Leap(float? over)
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
            bool clear = from - Gather - Push >= now; // the gathering starts after now
            foreach (float land in Lands(g))
                if (LeapSwing(land, d, from, to) is { } swing && swing.From < now) clear = false;
            if (!clear) continue;
            // Over something ahead: not a flight that would come down before it.
            if (over is { } late && (from - now) / g.Rate > late) return false; // it would take off past it: not yet
            if (over is { } at && (to - now) / g.Rate - Settle * 0.5f / g.Rate < at) continue;
            (_leapFrom, _leapTo) = (from, to);
            _leapDone = to + Settle;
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
        if (_toGait.Rung != 3) Transition(CatPose.Standing, Run());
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

    /// <summary>Where a leg is on its long swing, as a phase of its own step (past the duty: in the air).</summary>
    private float? LeapPhase(in Gait g, float land)
    {
        if (_leapFrom < 0f || HoldPhase is not null || LeapSwing(land, g.Duty, _leapFrom, _leapTo) is not { } swing) return null;
        float now = Clock;
        if (now < swing.From || now >= swing.To) return null;
        return g.Duty + (1f - g.Duty) * (now - swing.From) / (swing.To - swing.From);
    }

    // In strides: the body gathers itself low over the last front step, the hind legs then push it up
    // and forward through their last step on the floor, and after the landing it gives under the weight.
    private const float Gather = 0.35f, Push = 0.4f, Settle = 0.4f;

    /// <summary>
    /// The body through the whole leap, from gathering to settling: how high above its running height
    /// (cm), how far the nose is up (degrees, negative), and how far into the flight (0 to 1, or none).
    /// </summary>
    private (float High, float Pitch, float Flight)? LeapBody()
    {
        if (_leapFrom < 0f || HoldPhase is not null) return null;
        float now = Clock, from = _leapFrom, to = _leapTo, flight = to - from;
        float height = Face["leapHeight"], crouch = Face["leapCrouch"], up = Face["leapPitch"];
        float pushAt = from - Push, gatherAt = pushAt - Gather;
        if (now <= gatherAt || now >= to + Settle) return null;
        if (now < pushAt)
        {
            // Gathering: lower and lower, the rump sinking a little more than the chest.
            float u = Mathf.SmoothStep(0f, 1f, (now - gatherAt) / Gather);
            return (-crouch * u, up * 0.25f * u, -1f);
        }
        if (now < from)
        {
            // The push: from the crouch the hind legs drive the body up, faster and faster, into the
            // flight's own speed as the paws leave the floor; the nose comes up.
            float u = (now - pushAt) / Push;
            return (-crouch * (1f - Mathf.Pow(u, Thrust(height, crouch, flight))),
                Mathf.Lerp(up * 0.25f, -up, Mathf.SmoothStep(0f, 1f, u)), -1f);
        }
        if (now < to)
        {
            // Flying: the arc, the nose coming down from up to down for the landing.
            float s = (now - from) / flight;
            return (Arc(s, height, crouch, flight), -up * Mathf.Cos(Mathf.Pi * s), s);
        }
        {
            // Landed on the front paws: the body gives, and the nose comes back level.
            float r = (now - to) / Settle;
            float sink = Mathf.Sin(Mathf.Pi * r);
            // Still coming down as fast as it fell, it stops in the legs.
            float speed = 4f * Top(height, Leave(height, crouch, flight)) / flight * Settle;
            float fall = (1f - r) * (1f - r);
            return (-speed * r * fall * fall - Face["leapLand"] * sink * sink,
                up * (1f - Mathf.SmoothStep(0f, 1f, r)), -1f);
        }
    }

    /// <summary>
    /// How the push speeds up: the body rises from the crouch as the crouch to this power, slowly then
    /// faster and faster; as fast as the flight wants, as far as a push can be quick.
    /// </summary>
    private static float Thrust(float height, float crouch, float flight)
    {
        if (crouch < 0.05f) return 2f;
        float leave = 4f * height / flight * Push; // the flight's own rise at takeoff, over the push
        return Mathf.Clamp(leave / crouch, 2f, 5f);
    }

    /// <summary>
    /// How high the flight carries the body (cm) at a share of it: up to the height and back down,
    /// leaving the floor as fast as the push left it.
    /// </summary>
    private static float Arc(float s, float height, float crouch, float flight)
    {
        float leave = Leave(height, crouch, flight);
        float top = Top(height, leave);
        return top * 4f * s * (1f - s) + (leave - 4f * top) * s * (1f - s) * (1f - s);
    }

    // The flight's rise as the paws leave the floor (cm over the whole flight).
    private static float Leave(float height, float crouch, float flight) =>
        crouch < 0.05f ? 4f * height : Thrust(height, crouch, flight) * crouch / Push * flight;

    /// <summary>The parabola's own height that, with a slower takeoff, still peaks at the height wanted.</summary>
    private static float Top(float height, float leave)
    {
        float low = 0f, high = 3f * height + 1f;
        for (int i = 0; i < 18; i++)
        {
            float top = (low + high) * 0.5f, peak = 0f;
            for (int k = 1; k < 32; k++)
            {
                float s = k / 32f;
                peak = Mathf.Max(peak, top * 4f * s * (1f - s) + (leave - 4f * top) * s * (1f - s) * (1f - s));
            }
            if (peak < height) low = top; else high = top;
        }
        return (low + high) * 0.5f;
    }

    /// <summary>The body in the leap: up and down, nose up then down, head kept level, tail lifting.</summary>
    private void PoseLeap(float high, float pitch, float s)
    {
        float arc = s > 0f ? Mathf.Sin(Mathf.Pi * s) : 0f;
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
        float high = Arc(s, Face["leapHeight"], Face["leapCrouch"], _leapTo - _leapFrom);
        float tuck = Face["leapTuck"] * Mathf.Sin(Mathf.Pi * s);
        float reach = front
            ? Face["leapFront"] * Mathf.Sin(Mathf.Pi * Mathf.Pow(s, 1.94f))
            : -Face["leapHind"] * Mathf.Sin(Mathf.Pi * Mathf.Sqrt(s));
        return new(0f, high + tuck, reach);
    }
}
