using Godot;

namespace Taken.Cat;

/// <summary>
/// Up onto something, a kitten barely makes it: the jump takes it just high enough for the front paws
/// to reach over the edge, the body against the face, nose up. There it hangs a moment, the front
/// paws holding the top; then a little hop off the face, both hind legs pushing together while the front
/// legs pull, and the body comes up and over the edge, levelling, the front paws step on to make room, and the hind
/// paws come up onto the top after it.
/// </summary>
public partial class PaperCat
{
    // All in cm and seconds, in the jump's own axes (up, ahead). Where the body is at the top of the
    // arc, against the face; how long it takes to haul itself up; where it ends, standing on the top.
    private float _hangUp, _hangZ, _haul, _hangEnd;
    // Asked to go on as it jumped: up and over in one go, quicker, to run straight on.
    private bool _goOn;

    private const float HangSettle = 0.28f;
    // When, through the haul, the hind legs push it up off the face together, and when the hind paws
    // leave it: the legs straighten first.
    private const float HopFrom = 0.04f, HopTo = 0.5f, HindOff = 0.2f;
    // How much higher the arc would have gone (cm): it catches the edge still rising, and goes on up
    // with what is left of its speed, never stopping.
    private const float StillRising = 2.5f;
    // The furthest a hind paw goes from its hip (cm): as far as in the push off the floor.
    private const float HindReach = 7.4f;
    // How far below the top the body (its paws' level) is as the chest comes over the edge (cm).
    private const float LowOver = 3f;
    // And a front paw from its shoulder: standing it is 5.1 cm.
    private const float FrontReach = 6.5f;

    /// <summary>Over the edge, the hind paws coming up onto it: from here it can run straight on.</summary>
    public bool JumpSettling => Jumping && (_over ? OverSettling : Hangs ? _jumpT >= Before + _flight + GoOnAt * _haul
        : Descends && _jumpT >= DescOff + _descFall + DescLand * DescSettle * 0.8f); // down: the hind paws landing

    // How far through the haul the hind paws reach the edge, the body coming over it.
    private const float GoOnAt = 0.6f;

    /// <summary>
    /// Runs straight on from the haul, never stopping to stand: the hind paws, reaching the edge, push
    /// it off into its stride, the run gathering speed from a trot's in a moment; or it slows into the gait asked for.
    /// </summary>
    public void EndJump(Gait to)
    {
        if (!JumpSettling) return;
        _jumpT = -1f;
        // From the pose it is in, a quick blend into the stride.
        for (int i = 0; i < _fromPosition.Length; i++)
            (_fromPosition[i], _fromRotation[i]) = (_skeleton.GetBonePosePosition(i), _skeleton.GetBonePoseRotation(i));
        ReadPaws(_fromPaws);
        _blend = 0f;
        _blendSeconds = 0.18f;
        _plan.Clear();
        (_fromGait, _toGait, _gaitBlend, _gaitSeconds) = (Trot(), Run(), 0f, 0.25f);
        // Down in its stride: on from the speed it lands with, not from a trot's.
        if (_over) _gaitBlend = 0.95f;
        else if (Descends && InStride)
            while (_gaitBlend < 0.95f && Gait.Mix(_fromGait, _toGait, Mathf.SmoothStep(0f, 1f, _gaitBlend)).Speed < _descOut * DescTempo) _gaitBlend += 0.02f;
        _gait = Gait.Mix(_fromGait, _toGait, Mathf.SmoothStep(0f, 1f, _gaitBlend));
        if (to.Rung != 3) (_fromGait, _toGait, _gaitBlend, _gaitSeconds) = (_gait, Now(to), 0f, 0.25f);
    }

    /// <summary>Up onto something with a face to it: the jump that barely makes it.</summary>
    private bool Hangs => _jumpUp > 0f && _jumpFace >= 0f;

    // The standing paws' places ahead of the body (cm): the hind ones and the front ones. The hind paws
    // end just over the edge.
    private const float HindAt = -3.3f, FrontAt = 3.3f, OverEdge = 2f;

    private void StartHang()
    {
        if (!Hangs) return;
        _hangUp = Mathf.Max(4f, _jumpUp - Face["jumpHang"]);
        _hangZ = Mathf.Max(Slide, _jumpFace - Face["jumpHangGap"] - 1.5f * Mathf.Abs(_jumpSkew)); // (aslant, a shoulder comes to it first)
        // It reaches the edge a little before the top of its arc.
        float rise = Mathf.Sqrt(2f * Gravity * (_hangUp + StillRising));
        _flight = (rise - Mathf.Sqrt(rise * rise - 2f * Gravity * _hangUp)) / Gravity;
        _haul = Face["jumpHaulTime"] * (_goOn ? 0.65f : 1f);
        _hangEnd = _jumpFace + OverEdge + 2f * Mathf.Abs(_jumpSkew) - HindAt;
    }

    /// <summary>Where the hang has carried it, at seconds since it left the floor (cm, up and ahead).</summary>
    private Vector3 HangCarry(float t)
    {
        if (t < _flight)
        {
            // Up the face on a true arc, slowing as the front paws reach the edge.
            float rise = Mathf.Sqrt(2f * Gravity * (_hangUp + StillRising));
            return new Vector3(0f, rise * t - Gravity * t * t * 0.5f, Slide + (_hangZ - Slide) * t / _flight);
        }
        float h = Mathf.Min(1f, (t - _flight) / _haul);
        if (_goOn) return GoingOver(h);
        // Caught still rising, it goes straight on up: the hind legs drive, the front ones pull, the
        // speed it came with carried on into the pull and easing off as the chest reaches the edge.
        // Not up above the edge: the chest slides over it low, close to the top, and only as the hind
        // paws come up does the body rise onto it.
        float u = Mathf.Clamp(h / HopTo, 0f, 1f);
        float gain = _jumpUp - LowOver - _hangUp;
        float speed = Mathf.Sqrt(2f * Gravity * StillRising) * HopTo * _haul; // cm per the whole pull
        speed = Mathf.Clamp(speed, 0f, 2.5f * Mathf.Max(0f, gain));     // never past the edge and back
        float y = _hangUp + (u * u * u - 2f * u * u + u) * speed + (-2f * u * u * u + 3f * u * u) * gain // Hermite: on with its speed, to rest
            + LowOver * Mathf.SmoothStep(0.35f, 0.95f, h);
        float z = _hangZ + (_hangEnd - _hangZ) * Mathf.SmoothStep(0.08f, 1f, h); // on over the edge from the first
        return new Vector3(0f, y, z);
    }

    /// <summary>
    /// Up and over in one go, to run on: the body rises straight to the top, never slowing to hang
    /// there, and comes forward over the edge faster and faster, into its stride as the hind paws
    /// reach the edge. Let go of before that, it slows to stand on the top.
    /// </summary>
    private Vector3 GoingOver(float h)
    {
        const float from = 0.08f;
        float zAt = _hangZ + (_hangEnd - _hangZ) * 0.7f; // as the hind paws reach the edge
        float z;
        if (h < GoOnAt)
        {
            float u = Mathf.Clamp((h - from) / (GoOnAt - from), 0f, 1f);
            z = _hangZ + (zAt - _hangZ) * u * u;
        }
        else
        {
            float u = (h - GoOnAt) / (1f - GoOnAt), left = _hangEnd - zAt;
            float m = Mathf.Min(2f * (zAt - _hangZ) * (1f - GoOnAt) / (GoOnAt - from), 3f * left);
            z = zAt + (u * u * u - 2f * u * u + u) * m + (-2f * u * u * u + 3f * u * u) * left;
        }
        float w = Mathf.Min(1f, h / GoOnAt), gain = _jumpUp - _hangUp;
        float speed = Mathf.Clamp(Mathf.Sqrt(2f * Gravity * StillRising) * GoOnAt * _haul, 0f, 2.5f * gain);
        float y = _hangUp + (w * w * w - 2f * w * w + w) * speed + (-2f * w * w * w + 3f * w * w) * gain;
        return new Vector3(0f, y, z);
    }

    /// <summary>A paw moving from one place to another over a stretch of time, lifted on the way.</summary>
    private static Vector3 Stepping(Vector3 from, Vector3 to, float h, float start, float end, float lift)
    {
        float m = Mathf.Clamp((h - start) / (end - start), 0f, 1f);
        return from.Lerp(to, Mathf.SmoothStep(0f, 1f, m)) + Vector3.Up * lift * Mathf.Sin(Mathf.Pi * m);
    }

    /// <summary>The body and the legs from the moment it leaves the floor, over the standing pose.</summary>
    private void PoseHang(float t)
    {
        ReadPaws(_standPaws);
        var carried = HangCarry(t);
        float noseUp = -Face["jumpNoseUp"], hang = -Face["jumpHangPitch"];
        float tuck = Face["jumpTuck"];
        bool flying = t < _flight;
        float s = flying ? t / _flight : 1f;
        float h = flying ? 0f : Mathf.Min(1f, (t - _flight) / _haul);
        float r = t >= _flight + _haul ? (t - _flight - _haul) / HangSettle : 0f;

        float pitch, high, gaze, arc;
        if (flying)
        {
            pitch = Mathf.Lerp(noseUp, hang, Mathf.SmoothStep(0f, 1f, s));
            high = 1.5f * (1f - s);
            gaze = -16f;
            arc = Mathf.Sin(Mathf.Pi * 0.5f * s);
        }
        else
        {
            // Hanging nose up, coming round as it pulls itself up, level over the top.
            pitch = Mathf.Lerp(hang, hang * 0.35f, Mathf.SmoothStep(HopFrom, 0.6f, h)) * (1f - Mathf.SmoothStep(0.55f, 0.95f, h));
            high = -0.8f * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, r));
            gaze = -16f * (1f - Mathf.SmoothStep(0.5f, 1f, h));
            arc = 1f - Mathf.SmoothStep(0.5f, 1f, h);
        }

        int hips = B("hips");
        var before = _skeleton.GetBoneGlobalPose(hips);
        Move("hips", new Vector3(0f, high, 0f));
        Pose("hips", Euler(pitch, 0f, 0f));
        var carry = _skeleton.GetBoneGlobalPose(hips) * before.AffineInverse();
        // In the effort of hauling itself up the head goes down low, the neck bent, the eyes still on
        // where it is going: down a little as it gathers for the hop, lowest as the legs drive, then
        // forward and up again as the body comes over. A nod as it catches the edge.
        float effort = flying ? 0f : Mathf.SmoothStep(0f, 0.25f, h) * (1f - Mathf.SmoothStep(HopTo, 0.85f, h));
        float nod = flying ? 0f : 0.35f * Mathf.Sin(Mathf.Pi * Mathf.Clamp(h / 0.15f, 0f, 1f));
        float down = Face["jumpHaulHead"] * (effort + nod); // cm
        Pose("neck", Euler(-pitch * 0.7f + gaze + down * 6f, 0f, 0f));
        int neck = B("neck"), head = B("head");
        _skeleton.SetBonePosePosition(neck, _skeleton.GetBonePosePosition(neck) + new Vector3(0f, -down, down * 0.4f) * PaperMesh.Cm);
        _skeleton.SetBonePoseRotation(head, _skeleton.GetBonePoseRotation(head) * Euler(-down * 6f + 12f * effort, 0f, 0f)); // and the eyes a little more ahead than up
        float[] lower = [30f, 12f, 6f, 6f];
        for (int i = 0; i < 4; i++)
        {
            int b = B("tail." + i);
            _skeleton.SetBonePoseRotation(b, _skeleton.GetBonePoseRotation(b) * Euler(-lower[i] * arc - (i == 0 ? pitch * 0.6f : 0f), 0f, 0f));
        }

        // The body as the hind paws left the floor, at the end of the push: the hind legs are carried on
        // stretched from there, then drawn in.
        var joint = before.Origin;
        var pushedOff = new Transform3D(Basis.Identity, joint + Vector3.Up * 1.5f * PaperMesh.Cm)
            * new Transform3D(new Basis(Euler(noseUp, 0f, 0f)), Vector3.Zero) * new Transform3D(Basis.Identity, -joint);
        var sinceOff = carry * pushedOff.AffineInverse();
        var turned = carry.Basis.GetRotationQuaternion();
        var bodyTurn = _skeleton.GetBoneGlobalPose(B("spine")).Basis.GetRotationQuaternion();
        var upright = Euler(-75f, 0f, 0f); // a hind paw against the face

        // Places on the block (cm, up and ahead): the front paws' hold just over the edge; the hind
        // paws' holds on the face, from where they meet it up to just under the edge; where all four
        // stand in the end.
        var edge = new Vector3(0f, _jumpUp, _jumpFace + 1.5f);
        float low = _hangUp + 2f;
        for (int i = 0; i < 4; i++)
        {
            bool isFront = i is 1 or 3, right = i >= 2;
            var (at, turn) = _standPaws[i];
            // Going at it aslant, the edge is nearer for the paws on one side.
            var aslant = Vector3.Back * _jumpSkew * at.X / PaperMesh.Cm;
            var end = new Vector3(0f, _jumpUp, _hangEnd + (isFront ? FrontAt : HindAt));
            // A place on the block, as the paw's target where the cat now is.
            Vector3 Model(Vector3 world) => new Vector3(at.X, at.Y, 0f) + (world - carried) * PaperMesh.Cm;
            // Carried with the body as it tilts and rises, an offset in its own axes (cm).
            Vector3 Body(Vector3 offset) => carry * at + carry.Basis * offset * PaperMesh.Cm;

            Vector3 target;
            Quaternion facing;
            float tilt;
            if (isFront)
            {
                // In the air both stretched out straight ahead of the body, flying, then down onto the
                // edge; stepping on when the body comes over.
                var held = Model(edge + aslant);
                if (flying)
                {
                    var shoulder = _skeleton.GetBoneGlobalPose(B(right ? "arm.R" : "arm.L")).Origin;
                    var flyingAhead = shoulder + bodyTurn * new Vector3(0f, 0.2f, 1f).Normalized() * 9f * PaperMesh.Cm; // beyond its reach: straight
                    target = Body(new Vector3(0f, 2.5f, 1f)).Lerp(flyingAhead, Mathf.SmoothStep(0f, 0.3f, s)).Lerp(held, Mathf.SmoothStep(0.65f, 1f, s));
                    facing = turned * turn;
                    tilt = -10f * (1f - s);
                }
                else
                {
                    float from = right ? 0.6f : 0.5f;
                    target = Model(Stepping(edge + aslant, end, h, from, from + 0.2f, 1.2f));
                    facing = turn;
                    tilt = 0f;
                }
            }
            else if (flying)
            {
                // Stretched out from the push, drawn in under the body, then onto the face.
                target = Body(new Vector3(0f, tuck * arc, 0f));
                facing = turned * turn;
                float stretched = 1f - Mathf.SmoothStep(0f, 0.55f, s);
                target = target.Lerp(sinceOff * at, stretched);
                facing = facing.Slerp(sinceOff.Basis.GetRotationQuaternion() * turn, stretched);
                float onFace = Mathf.SmoothStep(0.7f, 1f, s);
                target = target.Lerp(Model(new Vector3(0f, low, _jumpFace) + aslant), onFace);
                facing = facing.Slerp(upright * turn, onFace);
                tilt = 35f * (1f - Mathf.SmoothStep(0f, 0.4f, s));
            }
            else
            {
                // Both together: on the face until the push has straightened the legs, then drawn up it
                // as the body rises, and up over the edge onto the top.
                var hold = new Vector3(0f, low, _jumpFace) + aslant;
                var atEdge = new Vector3(0f, _jumpUp + 0.5f, _jumpFace - 0.5f) + aslant;
                float over = Mathf.Clamp((h - 0.6f) / 0.2f, 0f, 1f);
                var path = over > 0f ? Stepping(atEdge, end, h, 0.6f, 0.8f, 2f) : Stepping(hold, atEdge, h, HindOff, 0.6f, 0f);
                path.Z -= 1.5f * Mathf.Sin(Mathf.Pi * Mathf.Clamp((h - HindOff) / (0.6f - HindOff), 0f, 1f)); // off the face
                target = Model(path);
                facing = upright.Slerp(Quaternion.Identity, Mathf.SmoothStep(0f, 1f, over)) * turn;
                float push = Mathf.SmoothStep(HopFrom, HindOff, h); // onto the toes as the legs straighten
                tilt = (20f + 25f * push) * (1f - over);
            }
            {
                // No leg stretches further than a cat's does: a hind one no more than in the push off
                // the floor, a front one a little more than standing. Rather than be pulled straight,
                // the paw comes away from where it was and follows the body.
                var root = _skeleton.GetBoneGlobalPose(B(isFront ? (right ? "arm.R" : "arm.L") : (right ? "thigh.R" : "thigh.L"))).Origin;
                float most = (isFront ? FrontReach : HindReach) * PaperMesh.Cm;
                var reachOut = target - root;
                if (reachOut.Length() > most) target = root + reachOut.Normalized() * most;
            }
            PlacePaw(i, target, Euler(tilt, 0f, 0f) * facing, steady: true, body: bodyTurn);
        }
    }
}
