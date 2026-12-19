using Godot;

namespace Taken.Cat;

/// <summary>
/// The jump up onto something, or down from it. The cat gathers itself low over its paws, looking
/// where it is going; the hind legs drive it off, the front paws leaving first; it flies on true arcs
/// (gravity's own), and lands on the front paws, the hind ones a moment later, the body giving under the
/// weight. Onto something high (a whole block) it goes up the face: a first jump to about half its
/// height, where its paws meet the wall; two bounds up it, the front paws reaching up to a new hold and
/// the hind ones driving the body up and hopping up after; then a kick off it, the front paws reaching
/// up for the edge, and a last jump over it. Whoever carries the cat about reads <see cref="JumpCarry"/>: where the
/// jump has taken it, from where it began.
/// </summary>
public partial class PaperCat
{
    // All in cm and seconds. Seconds since the jump began (negative: none); how far up it goes and how far
    // ahead it lands; the wall's face ahead (negative: none); the speed it came in with, run out while it
    // gathers.
    private float _jumpT = -1f, _jumpUp, _jumpAhead, _jumpFace = -1f, _jumpComing;
    // With a kick off the wall: where the body meets it (up, ahead). The arcs' lengths: up the wall (none
    // without a kick), the kick, and the last one, to the landing; and how high that one rises.
    private float _wallUp, _wallAhead, _flight1, _kick, _flight2, _apex;
    // Climbing the wall in bounds before the kick: how long it takes, how far up each bound goes, and
    // where the body is when it kicks off (cm up).
    private float _climb, _stepRise, _kickUp;
    private const int ClimbSteps = 2;
    private float StepTime => _climb / ClimbSteps;

    private const float JumpGather = 0.34f, JumpPush = 0.16f, JumpLand = 0.42f, JumpKick = 0.2f;
    // How far the hind legs push the body up the wall as they straighten, before it flies (cm).
    private const float WallRise = 4.5f;
    /// <summary>Where the last arc starts: off the wall, or off the floor (cm up).</summary>
    private float Start2 => Kicks ? _kickUp + WallRise : 0f;
    private const float KickGive = 0.4f; // the share of the kick spent giving into the legs
    private const float Gravity = 980f; // cm a second, a second

    /// <summary>A jump under way.</summary>
    public bool Jumping => _jumpT >= 0f;

    /// <summary>The jump going on, for showing what it jumps onto: how far up, and the face ahead (metres; negative: none).</summary>
    public (float Up, float Face) JumpGoal => (_jumpUp * PaperMesh.Cm, _jumpFace * PaperMesh.Cm);

    /// <summary>A kick off the wall on the way up.</summary>
    private bool Kicks => _kick > 0f;

    private float Before => JumpGather + JumpPush;
    private float JumpLength => Before + _flight1 + _climb + _kick + _flight2 + JumpLand;

    /// <summary>
    /// Jumps up onto something (positive <paramref name="up"/>) or down from it (negative), metres,
    /// landing <paramref name="ahead"/> metres on. <paramref name="face"/>: how far ahead the face of
    /// what it jumps onto is (metres; negative: no face, as jumping down). <paramref name="coming"/>:
    /// the speed it is going at (metres a second), run out while it gathers.
    /// </summary>
    public void Jump(float up, float ahead, float coming = 0f, float face = -1f)
    {
        _jumpUp = up / PaperMesh.Cm;
        _jumpComing = coming / PaperMesh.Cm;
        _jumpAhead = ahead / PaperMesh.Cm;
        _jumpFace = face < 0f ? -1f : face / PaperMesh.Cm;

        // High up, against a face: up the wall first, a kick off it, then over the edge.
        bool kick = _jumpFace >= 0f && _jumpUp > 60f;
        _wallUp = kick ? _jumpUp * Face["jumpWallHeight"] : 0f;
        _wallAhead = kick ? Mathf.Max(Slide, _jumpFace - Face["jumpWallGap"]) : Slide;
        _flight1 = kick ? Mathf.Sqrt(2f * _wallUp / Gravity) : 0f; // it meets the wall at the top of the arc
        _kick = kick ? JumpKick : 0f;
        // Up the wall in bounds, the front paws never above the edge.
        float room = _jumpUp - 4f - _wallUp - Face["jumpWallFoot"] - Face["jumpWallHands"];
        _stepRise = kick ? Mathf.Clamp(Face["jumpWallStep"], 0f, Mathf.Max(0f, room) / ClimbSteps) : 0f;
        _climb = kick ? ClimbSteps * Face["jumpWallStepTime"] : 0f;
        _kickUp = _wallUp + ClimbSteps * _stepRise;
        // The last arc: up, it clears the edge with room to spare; down, a little hop out, then the fall.
        _apex = Mathf.Max(_kickUp, _jumpUp) + (_jumpUp > 0f ? Face["jumpClear"] : 5f);
        _flight2 = Mathf.Sqrt(2f * (_apex - Start2) / Gravity) + Mathf.Sqrt(2f * (_apex - _jumpUp) / Gravity);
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
    private float Slide => _jumpComing * Before * 0.5f;

    /// <summary>Where the jump has carried the cat from where it began (metres, its own axes: up, ahead).</summary>
    public Vector3 JumpCarry => Jumping ? CarryAt(_jumpT) * PaperMesh.Cm : Vector3.Zero;

    /// <summary>Where the jump has carried it at a moment (cm, up and ahead).</summary>
    private Vector3 CarryAt(float t)
    {
        if (t < Before)
        {
            // Running out the speed it came in with, slower and slower.
            return new Vector3(0f, 0f, _jumpComing * (t - t * t / (2f * Before)));
        }
        t -= Before;
        if (t < _flight1)
        {
            // Up the wall: rising to the top of the arc just as it meets it, at an even speed toward
            // it, as anything thrown (from close by, mostly up: the speed is in the legs' push upward).
            float rise = Mathf.Sqrt(2f * Gravity * _wallUp);
            return new Vector3(0f, rise * t - Gravity * t * t * 0.5f, Slide + (_wallAhead - Slide) * t / _flight1);
        }
        t -= _flight1;
        if (t < _climb)
        {
            // Up the wall in bounds: each, it gives a little into its legs, then the hind legs drive
            // it up a bound's height.
            var (j, q) = Bound(t);
            float y = _wallUp + _stepRise * (j + Mathf.SmoothStep(0.1f, 0.6f, q)) - 0.8f * Mathf.Sin(Mathf.Pi * Mathf.Clamp(q / 0.14f, 0f, 1f));
            return new Vector3(0f, y, _wallAhead);
        }
        t -= _climb;
        if (t < _kick)
        {
            // Against the wall: it gives a little into its legs, then the hind legs straighten and
            // drive it up, faster and faster.
            float k = t / _kick;
            float y = k < KickGive ? _kickUp - 1f * Mathf.Sin(Mathf.Pi * k / KickGive)
                : _kickUp + WallRise * Mathf.Pow((k - KickGive) / (1f - KickGive), 2f);
            return new Vector3(0f, y, _wallAhead);
        }
        t -= _kick;
        float f = Mathf.Min(t, _flight2);
        float up = Mathf.Sqrt(2f * Gravity * (_apex - Start2));
        float y2 = f >= _flight2 ? _jumpUp : Start2 + up * f - Gravity * f * f * 0.5f;
        return new Vector3(0f, y2, _wallAhead + (_jumpAhead - _wallAhead) * f / _flight2);
    }

    /// <summary>Which bound up the wall, and how far through it (0 to 1), at seconds into the climb.</summary>
    private (int Step, float Through) Bound(float t)
    {
        float c = Mathf.Clamp(t / StepTime, 0f, ClimbSteps);
        int j = Mathf.Min((int)c, ClimbSteps - 1);
        return (j, c - j);
    }

    /// <summary>
    /// Where a paw holds on the wall (cm up) at a moment, and how far it is lifted off it: up a bound
    /// the front paws move first, reaching up to the next hold, the hind ones after the body has gone
    /// up, hopping up under it. The right ones a moment after the left.
    /// </summary>
    private (float Up, float Off) Hold(bool isFront, bool right, float t)
    {
        float first = _wallUp + Face["jumpWallFoot"] + (isFront ? Face["jumpWallHands"] : 0f);
        float c = t - Before - _flight1;
        if (c <= 0f || _climb <= 0f) return (first, 0f);
        if (c >= _climb) return (first + ClimbSteps * _stepRise, 0f);
        var (j, q) = Bound(c);
        q -= right ? 0.06f : 0f;
        float from = isFront ? 0.04f : 0.6f, to = isFront ? 0.44f : 0.92f;
        float m = Mathf.Clamp((q - from) / (to - from), 0f, 1f);
        return (first + _stepRise * (j + Mathf.SmoothStep(0f, 1f, m)), 1.5f * Mathf.Sin(Mathf.Pi * m));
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
        var carried = CarryAt(t);
        float crouch = Face["jumpCrouch"] * (rising ? 1f : 0.6f);
        float wallPitch = -Face["jumpWallPitch"];
        float noseUp = !rising ? 12f : Kicks ? wallPitch * 0.7f : -Face["jumpNoseUp"]; // at takeoff (negative: front up)
        float noseLand = rising ? 6f : 16f;                                               // coming down to land
        float gatherPitch = rising ? -7f : 8f, look = rising ? -16f : 18f;
        float reach = Face["jumpReach"], trail = Face["jumpTrail"], tuck = Face["jumpTuck"];

        // Each paw goes to a mix of places: carried with the body as it tilts and rises (offsets in the
        // body's own axes, cm), set on the wall, set on its place on the landing, or left where it stands.
        float high, pitch, gaze, frontTilt = 0f, hindTilt = 0f, arc = 0f;
        float frontBody = 0f, hindBody = 0f, frontWall = 0f, hindWall = 0f, hindLate = 0f, landing = 0f, landingHind = 0f;
        float extended = 0f; // the hind legs as they left the floor, stretched out from the push
        float offWall = 0f;  // the hind legs as they left the wall, stretched out from the kick
        float gathered = 0f; // landing up on something: all four paws close together, the body back over them
        float step = 0f;     // after it: the front paws stepping on to their place
        Vector3 front = Vector3.Zero, hind = Vector3.Zero;
        var pushed = new Vector3(0f, 2.5f, 1f); // the front paws as the hind legs start to push
        var onWall = new Vector3(0f, tuck * 0.5f, reach);
        var upReach = new Vector3(0f, tuck * 0.4f, Face["jumpWallReachUp"]); // the front legs stretched up off the wall
        float climbFrom = Before + _flight1, kickFrom = climbFrom + _climb, flightFrom = kickFrom + _kick;
        if (t < JumpGather)
        {
            // Gathering: low over the paws, the rump lowest, looking where it is going.
            float u = Mathf.SmoothStep(0f, 1f, t / JumpGather);
            high = -crouch * u;
            pitch = gatherPitch * u;
            gaze = look * u;
        }
        else if (t < Before)
        {
            // The push: the front paws leave first, the hind legs drive the body up, faster and
            // faster, the nose coming up; the hind paws roll onto their toes.
            float u = (t - JumpGather) / JumpPush;
            high = Mathf.Lerp(-crouch, 1.5f, u * u);
            pitch = Mathf.Lerp(gatherPitch, noseUp, Mathf.SmoothStep(0f, 1f, u));
            gaze = look;
            frontBody = Mathf.SmoothStep(0f, 1f, u);
            front = pushed;
            hindTilt = 35f * u;
            frontTilt = -10f * u;
        }
        else if (t < Before + _flight1)
        {
            // Up the wall: the body rears up to face it, the front legs reach up it, the hind ones
            // trail after the push and swing in under the body to meet it.
            float s = (t - Before) / _flight1;
            arc = Mathf.Sin(Mathf.Pi * 0.5f * s);
            high = 1.5f * (1f - s);
            pitch = Mathf.Lerp(noseUp, wallPitch, Mathf.SmoothStep(0f, 1f, s));
            gaze = look;
            frontBody = 1f;
            front = pushed.Lerp(onWall, Mathf.SmoothStep(0f, 1f, s));
            frontWall = Mathf.SmoothStep(0.7f, 1f, s);
            hindBody = 1f;
            hind = new Vector3(0f, tuck * arc, -trail * 0.3f * Mathf.Sin(Mathf.Pi * s));
            hindWall = Mathf.SmoothStep(0.65f, 1f, s);
            extended = 1f - Mathf.SmoothStep(0f, 0.55f, s);
            hindTilt = 35f * (1f - Mathf.SmoothStep(0f, 0.4f, s));
            frontTilt = -10f;
        }
        else if (t < kickFrom)
        {
            // Bounding up the wall: all four paws on it, each at its hold; the hind legs drive the body
            // up and the hind paws go up onto their toes, then hop up after it.
            var (_, q) = Bound(t - climbFrom);
            high = 0f;
            pitch = wallPitch;
            gaze = look;
            frontBody = hindBody = 1f;
            front = onWall;
            frontWall = hindWall = 1f;
            frontTilt = -10f;
            hindTilt = 20f + 25f * Mathf.SmoothStep(0.1f, 0.6f, q) * (1f - Mathf.SmoothStep(0.6f, 0.92f, q));
        }
        else if (t < flightFrom)
        {
            // The kick: the hind paws on the wall, the legs giving and then driving the body up off it.
            // The front paws leave it first and reach up for the edge.
            float k = (t - kickFrom) / _kick;
            high = k < KickGive ? -1.5f * Mathf.Sin(Mathf.Pi * k / KickGive) : 0f;
            pitch = wallPitch;
            gaze = look;
            frontBody = 1f;
            front = onWall.Lerp(upReach, Mathf.SmoothStep(0.15f, 1f, k));
            frontWall = 1f - Mathf.SmoothStep(0.1f, 0.6f, k);
            hindBody = 1f;
            hindWall = 1f;
            frontTilt = -10f;
            hindTilt = 20f + 25f * Mathf.SmoothStep(KickGive, 1f, k); // onto the toes as the legs straighten
        }
        else if (t < flightFrom + _flight2)
        {
            // Flying: the body comes round from the wall (or from the takeoff) to nose down for the
            // landing; the front legs reach for where they will land, the hind ones stretch back after
            // the push, then draw up under the body.
            float s = (t - flightFrom) / _flight2;
            arc = Mathf.Sin(Mathf.Pi * s);
            high = 1.5f * (1f - s);
            float from = Kicks ? wallPitch : noseUp;
            pitch = Mathf.Lerp(from, noseLand, Mathf.SmoothStep(0f, Kicks ? 0.8f : 1f, s));
            gaze = look * (1f - s);
            frontBody = 1f;
            var reaching = new Vector3(0f, tuck * arc, reach * arc);
            front = Kicks ? upReach.Lerp(reaching, Mathf.SmoothStep(0.15f, 0.7f, s)) : pushed * (1f - s) + reaching;
            offWall = Kicks ? 1f - Mathf.SmoothStep(0.05f, 0.55f, s) : 0f;
            gathered = rising ? Mathf.SmoothStep(0.6f, 1f, s) : 0f;
            hindBody = 1f;
            hind = new Vector3(0f, tuck * arc, -trail * Mathf.Sin(Mathf.Pi * Mathf.Sqrt(s)) * (1f - s));
            extended = Kicks ? 0f : 1f - Mathf.SmoothStep(0f, 0.55f, s);
            landing = Mathf.SmoothStep(0.78f, 1f, s);
            landingHind = Mathf.SmoothStep(0.85f, 1f, s);
            hindLate = 1.5f * Mathf.SmoothStep(0.6f, 1f, s);
            hindTilt = (Kicks ? 45f : 35f) * (1f - Mathf.SmoothStep(0f, 0.5f, s));
            frontTilt = -10f + 10f * Mathf.SmoothStep(0.6f, 1f, s);
        }
        else
        {
            // Landed: the front paws first, the hind ones a moment later; the body gives and settles.
            float r = (t - flightFrom - _flight2) / JumpLand;
            float give = Mathf.Sin(Mathf.Pi * Mathf.Min(1f, r * 1.2f));
            high = -Face["jumpLand"] * give;
            pitch = noseLand * (1f - Mathf.SmoothStep(0f, 1f, r));
            gaze = 0f;
            hindLate = 1.5f * (1f - Mathf.SmoothStep(0f, 0.35f, r));
            // Landed up on something: the hind paws came down just behind the front ones; now the
            // front paws step on to their place, the body coming forward over them.
            step = rising ? Mathf.SmoothStep(0.3f, 0.85f, r) : 1f;
            gathered = rising ? 1f - step : 0f;
        }

        int hips = B("hips");
        var before = _skeleton.GetBoneGlobalPose(hips);
        // How far the hind paws land ahead of their place, to come down just behind the front ones (cm).
        float close = Mathf.Max(0f, (_standPaws[1].At.Z - _standPaws[0].At.Z) / PaperMesh.Cm - Face["jumpLandGap"]);
        Move("hips", new Vector3(0f, high, -close * 0.5f * gathered));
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

        // Places fixed in the world, as seen from where the jump has now carried the cat (cm): the
        // paws' holds on the wall (see Hold) and the landing.
        var landed = new Vector3(0f, _jumpUp, _jumpAhead) - carried;
        var turned = carry.Basis.GetRotationQuaternion();
        // The body as the hind paws leave the floor, at the end of the push: from there the legs are
        // carried on as they were, stretched, and only then drawn in.
        var joint = before.Origin;
        var pushedOff = new Transform3D(Basis.Identity, joint + Vector3.Up * 1.5f * PaperMesh.Cm)
            * new Transform3D(new Basis(Euler(noseUp, 0f, 0f)), Vector3.Zero) * new Transform3D(Basis.Identity, -joint);
        var sinceOff = carry * pushedOff.AffineInverse();
        // And as all four paws leave the wall at the end of the kick.
        var kickedOff = new Transform3D(Basis.Identity, joint)
            * new Transform3D(new Basis(Euler(wallPitch, 0f, 0f)), Vector3.Zero) * new Transform3D(Basis.Identity, -joint);
        var sinceKick = carry * kickedOff.AffineInverse();
        var atKick = CarryAt(flightFrom);
        var upright = Euler(wallPitch, 0f, 0f); // a paw against the wall
        var bodyTurn = _skeleton.GetBoneGlobalPose(B("spine")).Basis.GetRotationQuaternion();
        for (int i = 0; i < 4; i++)
        {
            bool isFront = i is 1 or 3;
            var (at, turn) = _standPaws[i];
            var offset = (isFront ? front : hind) * PaperMesh.Cm;
            float body = isFront ? frontBody : hindBody;
            var target = at.Lerp(carry * at + carry.Basis * offset, body);
            var facing = turn.Slerp(turned * turn, body);
            if (!isFront && extended > 0f)
            {
                target = target.Lerp(sinceOff * at, extended);
                facing = facing.Slerp(sinceOff.Basis.GetRotationQuaternion() * turn, extended);
            }
            float wall = isFront ? frontWall : hindWall;
            if (wall > 0f)
            {
                var (holdUp, holdOff) = Hold(isFront, i >= 2, t);
                var hold = new Vector3(0f, holdUp, _jumpFace - (isFront ? 0.3f : 0f) - holdOff) - carried;
                var on = new Vector3(at.X, 0f, 0f) + hold * PaperMesh.Cm;
                target = target.Lerp(on, wall);
                facing = facing.Slerp(upright * turn, wall);
            }
            if (!isFront && offWall > 0f)
            {
                var left = new Vector3(0f, _kickUp + Face["jumpWallFoot"], _jumpFace) - atKick;
                var was = new Vector3(at.X, 0f, 0f) + left * PaperMesh.Cm;
                target = target.Lerp(sinceKick * was, offWall);
                facing = facing.Slerp(sinceKick.Basis.GetRotationQuaternion() * Euler(45f, 0f, 0f) * upright * turn, offWall);
            }
            // Up on something the front paws land short of their place, the hind ones just behind them.
            var behind = rising && isFront ? Vector3.Back * close * PaperMesh.Cm : Vector3.Zero;
            if (landing > 0f) target = target.Lerp(at - behind + landed * PaperMesh.Cm, isFront ? landing : landingHind);
            if (isFront && t >= flightFrom + _flight2 && rising)
                target = at - behind * (1f - step) + Vector3.Up * 1.2f * Mathf.Sin(Mathf.Pi * step) * PaperMesh.Cm;
            target += Vector3.Up * (isFront ? 0f : hindLate) * PaperMesh.Cm;
            PlacePaw(i, target, Euler(isFront ? frontTilt : hindTilt, 0f, 0f) * facing, steady: true, body: bodyTurn);
        }
    }
}
