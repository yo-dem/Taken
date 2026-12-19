using Godot;

namespace Taken.Cat;

/// <summary>
/// The jump up onto something, or down from it. The cat gathers itself low over its paws, looking
/// where it is going; the hind legs drive it off, the front paws leaving first; it flies on a true arc
/// (gravity's own), the front legs reaching for the edge and the hind ones trailing, then tucking; it
/// lands on the front paws, the hind ones a moment later, and the body gives under the weight. Whoever
/// carries the cat about reads <see cref="JumpCarry"/>: where the jump has taken it, from where it began.
/// </summary>
public partial class PaperCat
{
    // Seconds since the jump began (negative: none); how far up and ahead it goes (cm); the flight's
    // length (s) and how high it rises over the start (cm); the speed it came in with, run out while
    // it gathers (cm a second).
    private float _jumpT = -1f, _jumpUp, _jumpAhead, _jumpFlight, _jumpApex, _jumpComing;

    private const float JumpGather = 0.34f, JumpPush = 0.16f, JumpLand = 0.42f;
    private const float Gravity = 980f; // cm a second, a second

    /// <summary>A jump under way.</summary>
    public bool Jumping => _jumpT >= 0f;

    private float JumpLength => JumpGather + JumpPush + _jumpFlight + JumpLand;

    /// <summary>
    /// Jumps up onto something (positive <paramref name="up"/>) or down from it (negative), metres,
    /// landing <paramref name="ahead"/> metres on. <paramref name="coming"/>: the speed it is going at
    /// (metres a second), run out while it gathers, before the flight's own distance.
    /// </summary>
    public void Jump(float up, float ahead, float coming = 0f)
    {
        _jumpUp = up / PaperMesh.Cm;
        _jumpComing = coming / PaperMesh.Cm;
        _jumpAhead = ahead / PaperMesh.Cm - Slide;
        // Up: it clears the edge with room to spare; down: a little hop out, then the fall.
        _jumpApex = Mathf.Max(0f, _jumpUp) + (_jumpUp > 0f ? Face["jumpClear"] : 5f);
        _jumpFlight = Mathf.Sqrt(2f * _jumpApex / Gravity) + Mathf.Sqrt(2f * (_jumpApex - _jumpUp) / Gravity);
        _jumpT = 0f;

        // Whatever it was doing stops; the body eases from where it is into the gathering.
        int n = Bones.Length;
        _fromPosition = new Vector3[n];
        _fromRotation = new Quaternion[n];
        for (int i = 0; i < n; i++)
            (_fromPosition[i], _fromRotation[i]) = (_skeleton.GetBonePosePosition(i), _skeleton.GetBonePoseRotation(i));
        ReadPaws(_fromPaws);
        (_gesture, _waiting) = (null, null);
        _plan.Clear();
        _thenPose = null;
        _leapFrom = _leapTo = _leapDone = -1f;
        _gait = _fromGait = _toGait = Gait.Still;
        _gaitBlend = 1f;
        _pose = CatPose.Standing;
        _blend = 0f;
        _blendSeconds = JumpGather * 0.8f;
    }

    /// <summary>How far it slides on while gathering, coming in at speed (cm).</summary>
    private float Slide => _jumpComing * (JumpGather + JumpPush) * 0.5f;

    /// <summary>Where the jump has carried the cat from where it began (metres, its own axes: up, ahead).</summary>
    public Vector3 JumpCarry
    {
        get
        {
            if (!Jumping) return Vector3.Zero;
            float before = JumpGather + JumpPush;
            if (_jumpT < before)
            {
                // Running out the speed it came in with, slower and slower.
                float t = _jumpT;
                return new Vector3(0f, 0f, _jumpComing * (t - t * t / (2f * before))) * PaperMesh.Cm;
            }
            float f = Mathf.Min(_jumpT - before, _jumpFlight);
            float rise = Mathf.Sqrt(2f * Gravity * _jumpApex);
            float y = rise * f - Gravity * f * f * 0.5f;
            if (f >= _jumpFlight) y = _jumpUp;
            return new Vector3(0f, y, Slide + _jumpAhead * f / _jumpFlight) * PaperMesh.Cm;
        }
    }

    /// <summary>For checking: holds the jump at this many seconds from its start.</summary>
    public float? HoldJump;

    private void StepJump(float dt)
    {
        if (!Jumping) return;
        _jumpT = HoldJump ?? _jumpT + dt;
        if (_jumpT >= JumpLength) _jumpT = -1f;
    }

    private readonly (Vector3 At, Quaternion Turn)[] _standPaws = new (Vector3, Quaternion)[4];

    /// <summary>The body and the legs through the jump, over the standing pose.</summary>
    private void PoseJump()
    {
        ReadPaws(_standPaws); // where the paws stand, under the body however it moves
        bool rising = _jumpUp > 0f;
        float t = _jumpT;
        float crouch = Face["jumpCrouch"] * (rising ? 1f : 0.6f);
        float noseUp = rising ? -Face["jumpNoseUp"] : 12f;   // the body at takeoff (negative: front up)
        float noseLand = rising ? 6f : 16f;                   // and coming down to land (front down)
        float gatherPitch = rising ? -7f : 8f, look = rising ? -16f : 18f;
        float reach = Face["jumpReach"], trail = Face["jumpTrail"];

        // The paws: on the floor where the cat stands (share 0), or carried with the body as it tilts
        // and rises (share 1), drawn up under it and reaching (cm, the body's own axes); the hind paws
        // also come down a moment after the front ones (cm, up).
        float high, pitch, gaze, frontTilt = 0f, hindTilt = 0f, arc = 0f;
        float frontShare = 0f, hindShare = 0f, hindLate = 0f;
        Vector3 front = Vector3.Zero, hind = Vector3.Zero;
        var pushed = new Vector3(0f, 2.5f, 1f); // the front paws as the hind legs start to push
        if (t < JumpGather)
        {
            // Gathering: low over the paws, the rump lowest, looking where it is going.
            float u = Mathf.SmoothStep(0f, 1f, t / JumpGather);
            high = -crouch * u;
            pitch = gatherPitch * u;
            gaze = look * u;
        }
        else if (t < JumpGather + JumpPush)
        {
            // The push: the front paws leave first, the hind legs drive the body up, faster and
            // faster, the nose coming up; the hind paws roll onto their toes.
            float u = (t - JumpGather) / JumpPush;
            high = Mathf.Lerp(-crouch, 1.5f, u * u);
            pitch = Mathf.Lerp(gatherPitch, noseUp, Mathf.SmoothStep(0f, 1f, u));
            gaze = look;
            frontShare = Mathf.SmoothStep(0f, 1f, u);
            front = pushed;
            hindTilt = 35f * u;
            frontTilt = -10f * u;
        }
        else if (t < JumpGather + JumpPush + _jumpFlight)
        {
            // Flying: nose up to nose down; the front legs reach out for where they will land, the
            // hind ones stretch back after the push, then draw up under the body for the landing.
            float s = (t - JumpGather - JumpPush) / _jumpFlight;
            arc = Mathf.Sin(Mathf.Pi * s);
            high = 1.5f * (1f - s);
            pitch = Mathf.Lerp(noseUp, noseLand, Mathf.SmoothStep(0f, 1f, s));
            gaze = look * (1f - s);
            frontShare = 1f - Mathf.SmoothStep(0.7f, 1f, s);
            hindShare = 1f - Mathf.SmoothStep(0.8f, 1f, s);
            front = pushed * (1f - s) + new Vector3(0f, Face["jumpTuck"] * arc, reach * arc);
            hind = new Vector3(0f, Face["jumpTuck"] * arc, -trail * Mathf.Sin(Mathf.Pi * Mathf.Sqrt(s)) * (1f - s));
            hindLate = 1.5f * Mathf.SmoothStep(0.6f, 1f, s);
            hindTilt = 35f * (1f - Mathf.SmoothStep(0f, 0.4f, s));
            frontTilt = -10f + 10f * Mathf.SmoothStep(0.6f, 1f, s);
        }
        else
        {
            // Landed: the front paws first, the hind ones a moment later; the body gives and settles.
            float r = (t - JumpGather - JumpPush - _jumpFlight) / JumpLand;
            float give = Mathf.Sin(Mathf.Pi * Mathf.Min(1f, r * 1.2f));
            high = -Face["jumpLand"] * give;
            pitch = noseLand * (1f - Mathf.SmoothStep(0f, 1f, r));
            gaze = 0f;
            hindLate = 1.5f * (1f - Mathf.SmoothStep(0f, 0.35f, r));
        }

        int hips = B("hips");
        var before = _skeleton.GetBoneGlobalPose(hips);
        Move("hips", new Vector3(0f, high, 0f));
        Pose("hips", Euler(pitch, 0f, 0f));
        var now = _skeleton.GetBoneGlobalPose(hips);
        var carry = now * before.AffineInverse(); // how the body has moved from standing
        // The head looks where it is going, kept nearly level whatever the body does.
        Pose("neck", Euler(-pitch * 0.7f + gaze, 0f, 0f));
        // The tail streams out behind in the air, for balance.
        float[] lower = [30f, 12f, 6f, 6f];
        for (int i = 0; i < 4; i++)
        {
            int b = B("tail." + i);
            _skeleton.SetBonePoseRotation(b, _skeleton.GetBonePoseRotation(b) * Euler(-lower[i] * arc - (i == 0 ? pitch * 0.6f : 0f), 0f, 0f));
        }

        var turned = carry.Basis.GetRotationQuaternion();
        for (int i = 0; i < 4; i++)
        {
            bool isFront = i is 1 or 3;
            var (at, turn) = _standPaws[i];
            float share = isFront ? frontShare : hindShare;
            var offset = (isFront ? front : hind) * PaperMesh.Cm;
            var carried = carry * at + carry.Basis * offset;
            var target = at.Lerp(carried, share) + Vector3.Up * (isFront ? 0f : hindLate) * PaperMesh.Cm;
            var facing = turn.Slerp(turned * turn, share);
            PlacePaw(i, target, Euler(isFront ? frontTilt : hindTilt, 0f, 0f) * facing, steady: true);
        }
    }
}
