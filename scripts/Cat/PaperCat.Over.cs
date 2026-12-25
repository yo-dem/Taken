using Godot;

namespace Taken.Cat;

/// <summary>
/// Over a gap, from one top to another: a few low steps up to the edge, gathering; the hind legs drive it off,
/// the front paws leaving first; it flies stretched out on a true arc and comes down on the front paws, the hind
/// ones after, the body coming on over them. It never stops: the speed it comes with runs into the flight's,
/// and that into the run after it. All in cm and seconds, from where it stood (up, ahead).
/// </summary>
public partial class PaperCat
{
    private bool _over;
    private float _overOff, _overBefore, _overOut; // where the body leaves the edge, when, and how fast it flies

    private const float OverPush = 0.1f, OverLand = 0.36f, OverOn = 5f; // how far the body comes on over its paws, landing (cm)

    /// <summary>
    /// Jumps over a gap (metres): landing <paramref name="ahead"/> on and <paramref name="up"/> higher, leaving the
    /// floor with its body <paramref name="off"/> on, just before the edge.
    /// </summary>
    public void JumpOver(float up, float ahead, float off, float coming)
    {
        Jump(up, ahead, coming);
        _over = true;
        _overOff = Mathf.Min(off / PaperMesh.Cm, _jumpAhead - 1f);
        float far = _jumpAhead - OverOn - _overOff;
        _apex = OverApex(_jumpUp * PaperMesh.Cm, far * PaperMesh.Cm) / PaperMesh.Cm;
        _flight = Mathf.Sqrt(2f * _apex / Gravity) + Mathf.Sqrt(2f * (_apex - _jumpUp) / Gravity);
        _overOut = far / _flight;
        // As long as its speed takes it to the edge; from a stand, time to gather itself.
        _overBefore = Mathf.Clamp(2f * _overOff / (_jumpComing + _overOut * 0.6f), 0.15f, Mathf.Lerp(0.36f, 0.24f, Mathf.Clamp(_jumpComing / 60f, 0f, 1f)));
        _blendSeconds = _overBefore * 0.7f;
    }

    /// <summary>How high the arc goes, that much higher and that far on (metres).</summary>
    public static float OverApex(float up, float far) => Mathf.Max(0f, up) + 0.1f + 0.16f * far;

    public bool JumpingOver => Jumping && _over;

    /// <summary>How far through it, to where it comes down (0 to 1).</summary>
    public float OverReach => JumpingOver ? Mathf.Min(1f, _jumpT / (_overBefore + _flight)) : 1f;

    private float OverLength => _overBefore + _flight + OverLand;

    /// <summary>Come down from it far enough to run on.</summary>
    private bool OverSettling => _jumpT >= _overBefore + _flight + 0.015f;

    private Vector3 OverCarry(float t)
    {
        if (t < _overBefore)
        {
            float b = _overBefore, u = t / b;
            // (Never so fast at its end that it would first have to go back.)
            float leave = Mathf.Min(_overOut, 3f * _overOff / b);
            float on = (u * u * u - 2f * u * u + u) * Mathf.Min(_jumpComing, 3f * _overOff / b) * b + (-2f * u * u * u + 3f * u * u) * _overOff + (u * u * u - u * u) * leave * b;
            return new Vector3(0f, 0f, on);
        }
        float f = t - _overBefore;
        if (f < _flight) return new Vector3(0f, Mathf.Sqrt(2f * Gravity * _apex) * f - Gravity * f * f * 0.5f, _overOff + _overOut * f);
        float k = 1f - Mathf.Min(1f, (f - _flight) / 0.15f);
        return new Vector3(0f, _jumpUp, _jumpAhead - OverOn * k * k * k);
    }

    private void PoseOver(float t)
    {
        t = Mathf.Max(0f, t - _jumpStep); // as the body is carried: where it was put this frame, before the clock went on
        var carried = OverCarry(t);
        float gather = _overBefore - OverPush, crouch = Mathf.Max(3.6f, Face["jumpCrouch"]);
        float s = Mathf.Clamp((t - _overBefore) / _flight, 0f, 1f), r = Mathf.Clamp((t - _overBefore - _flight) / OverLand, 0f, 1f);
        bool flying = t >= _overBefore && s < 1f, landed = s >= 1f;
        float u = Mathf.Clamp((t - gather) / OverPush, 0f, 1f); // through the push
        const float NoseUp = -30f, NoseDown = 18f, Stretched = 2.6f;
        float high, pitch, gaze, arc = flying ? Mathf.Sin(Mathf.Pi * s) : 0f;
        if (t < _overBefore)
        {
            float g = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t / gather));
            // The hind legs open like a spring, faster and faster, up to the speed it flies off with.
            float leaving = Mathf.Min(Mathf.Sqrt(2f * Gravity * _apex) * OverPush, 3f * (crouch + Stretched));
            high = u <= 0f ? -crouch * g : Mathf.Lerp(-crouch, Stretched, u * u * (3f - 2f * u)) + leaving * (u * u * u - u * u);
            pitch = Mathf.Lerp(-3f * g, NoseUp, Mathf.SmoothStep(0f, 1f, u));
            gaze = -4f * g;
        }
        else if (flying)
        {
            high = Stretched * (1f - s);
            pitch = Mathf.Lerp(NoseUp, NoseDown, Mathf.SmoothStep(0f, 1f, s));
            gaze = -4f * (1f - s) + 8f * arc; // looking where it comes down
        }
        else
        {
            high = -Face["jumpLand"] * 0.8f * Mathf.Sin(Mathf.Pi * Mathf.Pow(r, 0.6f));
            pitch = NoseDown * (1f - Mathf.SmoothStep(0f, 0.7f, r));
            gaze = 0f;
        }

        int hips = B("hips");
        var before = _skeleton.GetBoneGlobalPose(hips);
        Move("hips", new Vector3(0f, high, 0f));
        Pose("hips", Euler(pitch, 0f, 0f));
        var carry = _skeleton.GetBoneGlobalPose(hips) * before.AffineInverse();
        Pose("neck", Euler(-pitch * 0.7f + gaze, 0f, 0f));
        float[] lower = [30f, 12f, 6f, 6f];
        for (int i = 0; i < 4; i++)
        {
            int b = B("tail." + i);
            _skeleton.SetBonePoseRotation(b, _skeleton.GetBonePoseRotation(b) * Euler(-lower[i] * arc - (i == 0 ? pitch * 0.6f : 0f), 0f, 0f));
        }

        var turned = carry.Basis.GetRotationQuaternion();
        var bodyTurn = _skeleton.GetBoneGlobalPose(B("spine")).Basis.GetRotationQuaternion();
        for (int i = 0; i < 4; i++)
        {
            bool front = i is 1 or 3, right = i >= 2;
            var (at, turn) = _standPaws[i];
            Vector3 World(Vector3 place) => at + (place - carried) * PaperMesh.Cm; // a paw put down there, seen from the body
            Vector3 Body(Vector3 offset) => carry * at + carry.Basis * offset * PaperMesh.Cm;
            Vector3 target;
            Quaternion facing;
            float tilt = 0f;
            if (t < _overBefore)
            {
                // Up to the edge in a short step each, then the front paws leave, the hind ones driving.
                float from = (front ? 0f : 0.2f) + (right ? 0.15f : 0f);
                var step = Stepping(Vector3.Zero, new Vector3(0f, 0f, _overOff), Mathf.Min(1f, t / gather), from, from + 0.65f, Mathf.Clamp(_overOff * 0.2f, 0.4f, 1.6f));
                float off = front ? Mathf.SmoothStep(0f, 1f, u) : 0f;
                target = World(step).Lerp(Body(new Vector3(0f, 2.2f, 1.5f)), off);
                facing = turn.Slerp(turned * turn, off);
                tilt = front ? -10f * off : 35f * u;
            }
            else if (flying)
            {
                // The front ones reach ahead, the hind ones stay stretched back from the push, then come under it.
                float down = front ? Mathf.SmoothStep(0.72f, 1f, s) : Mathf.SmoothStep(0.86f, 1f, s) * 0.55f;
                var air = front ? new Vector3(0f, 2.2f * (1f - s) + 1.5f * arc, 1.5f * (1f - s) + 3.6f * arc)
                    : new Vector3(0f, 2.4f * arc, -3f * Mathf.Sin(Mathf.Pi * Mathf.Sqrt(s)) * (1f - s) + 1.5f * s);
                float held = front ? 0f : 1f - Mathf.SmoothStep(0f, 0.4f, s);
                target = Body(air).Lerp(World(new Vector3(0f, 0f, _overOff)), held);
                target = target.Lerp(World(new Vector3(0f, _jumpUp, _jumpAhead)), down);
                facing = (turned * turn).Slerp(turn, Mathf.Max(down, held));
                tilt = front ? -10f * (1f - s) : 35f * held;
            }
            else
            {
                float down = front ? 1f : Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0f, 0.3f, r));
                target = Body(new Vector3(0f, 0f, 1.5f)).Lerp(World(new Vector3(0f, _jumpUp, _jumpAhead)), down);
                facing = (turned * turn).Slerp(turn, down);
            }
            var root = _skeleton.GetBoneGlobalPose(B(front ? (right ? "arm.R" : "arm.L") : (right ? "thigh.R" : "thigh.L"))).Origin;
            float most = (front ? FrontReach : HindReach) * PaperMesh.Cm;
            if ((target - root).Length() > most) target = root + (target - root).Normalized() * most;
            PlacePaw(i, target, Euler(tilt, 0f, 0f) * facing, steady: true, body: bodyTurn);
        }
    }
}
