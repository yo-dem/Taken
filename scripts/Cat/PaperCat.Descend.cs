using Godot;

namespace Taken.Cat;

/// <summary>
/// Down off an edge, as a cat does it: it leans out over the edge and puts its front paws down the
/// face, one after the other, the hind paws holding its weight on top; it balances there a moment; then
/// the hind legs push it off and it drops, landing on the front paws first and the hind ones after,
/// the body giving under the weight. All in cm and seconds, from where the cat stood (up, ahead).
/// </summary>
public partial class PaperCat
{
    /// <summary>Down off an edge ahead (as against off the end of a leap, or with nothing to lean over).</summary>
    private bool Descends => _jumpUp < 0f && _jumpFace >= 0f;

    // The push off the top; the landing; how far the body crouches over the hind legs as it leans out,
    // and how high it is as it leaves the top.
    private const float DescPush = 0.14f, DescLand = 0.45f, DescCrouch = 1.5f, DescRise = 0.8f;

    // How long it leans out and holds there; how far ahead the body goes to lean out; how fast it goes
    // off, ahead; how long it falls; where it lands (ahead).
    private float _descLean, _descHold, _descAt, _descOut, _descFall, _descLand;

    private float DescOff => _descLean + _descHold + DescPush; // the hind paws leave the top
    private float DescLength => DescOff + _descFall + DescLand;
    private static float DescUp => 2f * (DescRise + DescCrouch) / DescPush; // speed up, leaving the top

    private void StartDescend()
    {
        if (!Descends) return;
        _descLean = Face["dropLeanTime"];
        _descHold = Face["dropHold"];
        _descOut = Face["dropOut"];
        _descAt = Mathf.Max(0f, _jumpFace - 1f); // the hind paws, under the body, just short of the edge
        float fall = DescRise - _jumpUp;
        _descFall = (DescUp + Mathf.Sqrt(DescUp * DescUp + 2f * Gravity * fall)) / Gravity;
        _descLand = _descAt + _descOut * DescPush * 0.5f + _descOut * _descFall;
    }

    /// <summary>Where the descent has carried it at a moment (cm, up and ahead).</summary>
    private Vector3 DescendCarry(float t)
    {
        float hold = t - _descLean;
        if (hold < _descHold)
        {
            // Leaning out, low over the hind legs; then balancing, rocking a little over the edge.
            float lean = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t / _descLean));
            float rock = hold > 0f ? 0.35f * Mathf.Sin(Mathf.Pi * 2f * hold / _descHold) : 0f;
            return new Vector3(0f, -DescCrouch * lean, _descAt * lean + rock);
        }
        float push = _descOut * DescPush * 0.5f; // ahead in the push, gathering speed
        if (t < DescOff)
        {
            float u = (t - _descLean - _descHold) / DescPush, e = u * u;
            return new Vector3(0f, Mathf.Lerp(-DescCrouch, DescRise, e), _descAt + push * e);
        }
        float f = Mathf.Min(t - DescOff, _descFall);
        float y = t - DescOff >= _descFall ? _jumpUp : DescRise + DescUp * f - Gravity * f * f * 0.5f;
        return new Vector3(0f, y, _descAt + push + _descOut * f);
    }

    /// <summary>The body and the legs through the descent, over the standing pose.</summary>
    private void PoseDescend(float t)
    {
        var carried = DescendCarry(t);
        float lean = Face["dropLean"], wall = Face["dropWall"];
        float hold = t - _descLean, pushed = t - _descLean - _descHold, flown = t - DescOff;
        float leaning = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t / _descLean));
        float u = Mathf.Clamp(pushed / DescPush, 0f, 1f);                  // through the push
        float s = flown > 0f ? Mathf.Min(1f, flown / _descFall) : 0f;       // through the fall
        float r = flown > _descFall ? (flown - _descFall) / DescLand : 0f; // through the landing

        // Nose down over the edge, looking where it will land; easing as it pushes off, a little nose
        // down still for the front paws to land first; level as the hind ones come down.
        float pitch, high = 0f, gaze, arc;
        if (pushed < 0f)
        {
            pitch = lean * leaning;
            gaze = 18f * leaning;
            arc = 0.5f * leaning; // the tail up a little, for balance
        }
        else if (flown < 0f)
        {
            pitch = Mathf.Lerp(lean, lean * 0.75f, u);
            gaze = 18f;
            arc = 0.5f + 0.5f * u;
        }
        else if (r <= 0f)
        {
            pitch = Mathf.Lerp(lean * 0.75f, 12f, Mathf.SmoothStep(0f, 1f, s));
            gaze = 18f * (1f - s);
            arc = 1f - 0.4f * s;
        }
        else
        {
            float give = Mathf.Sin(Mathf.Pi * Mathf.Min(1f, r * 1.2f));
            high = -Face["jumpLand"] * give * Mathf.Clamp(-_jumpUp / 50f, 0.6f, 1.4f);
            pitch = 12f * (1f - Mathf.SmoothStep(0f, 0.5f, r));
            gaze = 0f;
            arc = 0.6f * (1f - Mathf.SmoothStep(0f, 1f, r));
        }

        int hips = B("hips");
        var before = _skeleton.GetBoneGlobalPose(hips);
        Move("hips", new Vector3(0f, high, 0f));
        Pose("hips", Euler(pitch, 0f, 0f));
        var carry = _skeleton.GetBoneGlobalPose(hips) * before.AffineInverse();
        Pose("neck", Euler(-pitch * 0.35f + gaze, 0f, 0f)); // looking down where it will land
        float[] lower = [30f, 12f, 6f, 6f];
        for (int i = 0; i < 4; i++)
        {
            int b = B("tail." + i);
            _skeleton.SetBonePoseRotation(b, _skeleton.GetBonePoseRotation(b) * Euler(-lower[i] * arc - (i == 0 ? pitch * 0.6f : 0f), 0f, 0f));
        }

        var turned = carry.Basis.GetRotationQuaternion();
        var bodyTurn = _skeleton.GetBoneGlobalPose(B("spine")).Basis.GetRotationQuaternion();
        var down = Euler(70f, 0f, 0f); // a front paw against the face, toes down
        float edge = _jumpFace;
        for (int i = 0; i < 4; i++)
        {
            bool isFront = i is 1 or 3, right = i >= 2;
            var (at, turn) = _standPaws[i];
            float place = at.Z / PaperMesh.Cm; // ahead of the body, standing
            Vector3 Model(Vector3 world) => new Vector3(at.X, at.Y, 0f) + (world - carried) * PaperMesh.Cm;
            Vector3 Body(Vector3 offset) => carry * at + carry.Basis * offset * PaperMesh.Cm;
            var landing = new Vector3(0f, _jumpUp, _descLand + place);

            Vector3 target;
            Quaternion facing;
            float tilt = 0f;
            if (isFront)
            {
                // Over the edge and down the face, one paw a little after the other; off it as the hind
                // legs push; reaching down for the floor, and onto it first.
                var start = new Vector3(0f, 0f, place);
                var over = new Vector3(0f, 1f, edge + 1f);
                var onFace = new Vector3(0f, -wall, edge + 0.4f);
                float from = right ? 0.15f : 0f;
                float m = Mathf.Clamp((t / _descLean - from) / 0.55f, 0f, 1f);
                if (pushed < 0f)
                {
                    target = Model(m < 0.5f
                        ? start.Lerp(over, Mathf.SmoothStep(0f, 1f, m * 2f)) + Vector3.Up * 1f * Mathf.Sin(Mathf.Pi * m)
                        : over.Lerp(onFace, Mathf.SmoothStep(0f, 1f, m * 2f - 1f)));
                    facing = turn.Slerp(down * turn, Mathf.SmoothStep(0.4f, 1f, m));
                }
                else if (r <= 0f)
                {
                    var reaching = Body(new Vector3(0f, -2f, 2.5f));
                    target = Model(onFace).Lerp(reaching, Mathf.SmoothStep(0f, 1f, flown < 0f ? u : 1f));
                    target = target.Lerp(Model(landing), Mathf.SmoothStep(0.88f, 1f, s));
                    facing = (down * turn).Slerp(turned * turn, Mathf.SmoothStep(0f, 1f, flown < 0f ? u : 1f)).Slerp(turn, Mathf.SmoothStep(0.88f, 1f, s));
                }
                else
                {
                    target = Model(landing);
                    facing = turn;
                }
            }
            else
            {
                // Holding the weight on top: a step up toward the edge as it leans out, then put; they
                // push it off, stretch out behind, are drawn in, and come down after the front ones.
                var start = new Vector3(0f, 0f, place);
                var held = new Vector3(0f, 0f, _descAt + place);
                float from = right ? 0.5f : 0.35f;
                if (pushed < 0f)
                {
                    target = Model(Stepping(start, held, Mathf.Min(1f, t / _descLean), from, from + 0.4f, 1f));
                    facing = turn;
                }
                else if (flown < 0f)
                {
                    target = Model(held);
                    facing = turn;
                    tilt = 35f * u; // onto the toes
                }
                else if (r <= 0f)
                {
                    var tucked = Body(new Vector3(0f, 2f * Mathf.Sin(Mathf.Pi * s), -1f));
                    float trailing = 1f - Mathf.SmoothStep(0f, 0.45f, s);
                    target = tucked.Lerp(Model(held), trailing);
                    facing = (turned * turn).Slerp(turn, trailing);
                    tilt = 35f * trailing;
                }
                else
                {
                    var tucked = Body(new Vector3(0f, 1.5f, -1f));
                    float down2 = Mathf.SmoothStep(0f, 0.3f, r);
                    target = tucked.Lerp(Model(landing), down2);
                    facing = (turned * turn).Slerp(turn, down2);
                }
            }
            {
                // No leg stretched further than a cat's goes.
                var root = _skeleton.GetBoneGlobalPose(B(isFront ? (right ? "arm.R" : "arm.L") : (right ? "thigh.R" : "thigh.L"))).Origin;
                float most = (isFront ? FrontReach : HindReach) * PaperMesh.Cm;
                var reachOut = target - root;
                if (reachOut.Length() > most) target = root + reachOut.Normalized() * most;
            }
            PlacePaw(i, target, Euler(tilt, 0f, 0f) * facing, steady: true, body: bodyTurn);
        }
    }
}
