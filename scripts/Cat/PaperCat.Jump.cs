using Godot;

namespace Taken.Cat;

/// <summary>
/// The jump up onto something, or down from it. The cat gathers itself low over its paws, looking
/// where it is going; the hind legs drive it off, the front paws leaving first; it flies on a true arc
/// (gravity's own), and lands on the front paws, the hind ones a moment later, the body giving under the
/// weight. Up onto something (half a block at most) it barely makes it: see PaperCat.Hang.cs. Whoever
/// carries the cat about reads <see cref="JumpCarry"/>: where the jump has taken it, from where it began.
/// </summary>
public partial class PaperCat
{
    // All in cm and seconds. Seconds since the jump began (negative: none); how far up it goes and how far
    // ahead it lands; the face ahead (negative: none); the speed it came in with, run out while it
    // gathers; how long the arc lasts and how high it rises.
    private float _jumpT = -1f, _jumpUp, _jumpAhead, _jumpFace = -1f, _jumpComing, _flight, _apex;

    private const float JumpGather = 0.34f, JumpPush = 0.16f, JumpLand = 0.42f;
    private const float Gravity = 980f; // cm a second, a second

    /// <summary>A jump under way.</summary>
    public bool Jumping => _jumpT >= 0f;

    /// <summary>The jump going on, for showing what it jumps onto: how far up, and the face ahead (metres; negative: none).</summary>
    public (float Up, float Face) JumpGoal => (_jumpUp * PaperMesh.Cm, _jumpFace * PaperMesh.Cm);

    /// <summary>How fast the jump carries it on just now (metres a second).</summary>
    public float JumpComing => Jumping ? (CarryAt(_jumpT).Z - CarryAt(Mathf.Max(0f, _jumpT - 0.016f)).Z) / 0.016f * PaperMesh.Cm : 0f;

    // Going at the face aslant: how much further ahead the edge is for each cm to its left. And the turn left to do.
    private float _jumpSkew, _jumpTurn, _jumpSpin;
    private const float TurnFor = JumpGather + JumpPush * 0.6f;

    /// <summary>How far it has turned since the jump began (radians): on from the speed it was turning at, and gently to rest.</summary>
    public float JumpTurned => !Jumping ? _jumpTurn : TurnedAt(_jumpT);

    private float TurnedAt(float t)
    {
        float u = Mathf.Clamp(t / TurnFor, 0f, 1f);
        return _jumpTurn * Mathf.SmoothStep(0f, 1f, u) + _jumpSpin * TurnFor * u * (1f - u) * (1f - u);
    }

    /// <summary>A paw as the body turns over it while it gathers: it stays where it stands, then steps round to its new place, one after another.</summary>
    private void StepRound(int i, float t, ref Vector3 at, ref Quaternion turn)
    {
        if (!Hangs || Mathf.Abs(_jumpTurn) < 0.03f || t >= TurnFor) return;
        float from = i switch { 1 => 0.05f, 3 => 0.35f, 2 => 0.2f, _ => 0.5f } * JumpGather;
        float m = Mathf.Clamp((t - from) / (0.45f * JumpGather), 0f, 1f);
        var rest = new Quaternion(Vector3.Up, _jumpTurn * Mathf.SmoothStep(0f, 1f, m) - TurnedAt(t));
        at = rest * at + Vector3.Up * Mathf.Sin(Mathf.Pi * m) * Mathf.Min(1.2f, 3f * Mathf.Abs(_jumpTurn)) * PaperMesh.Cm;
        turn = rest * turn;
    }

    /// <summary>How far through the jump it is until its front paws reach the edge, 0 to 1 (1 from there on).</summary>
    public float JumpReach => Jumping ? Mathf.Min(1f, _jumpT / (Before + _flight)) : 1f;

    private float Before => JumpGather + JumpPush;
    private float JumpLength => _over ? OverLength : Descends ? DescLength : Before + _flight + (Hangs ? _haul + HangSettle : JumpLand);

    /// <summary>
    /// Jumps up onto something (positive <paramref name="up"/>) or down from it (negative), metres,
    /// landing <paramref name="ahead"/> metres on. <paramref name="face"/>: how far ahead the face of
    /// what it jumps onto is (metres; negative: no face, as jumping down). <paramref name="coming"/>:
    /// the speed it is going at (metres a second), run out while it gathers.
    /// </summary>
    /// <param name="slant">How far from square to the face it goes at it (radians, toward its right).</param>
    /// <param name="turn">How far it still turns (radians), stepping round as it gathers; whoever carries it reads <see cref="JumpTurned"/>.</param>
    /// <param name="spin">How fast it was turning as it began (radians a second).</param>
    public void Jump(float up, float ahead, float coming = 0f, float face = -1f, bool goOn = false, float slant = 0f, float turn = 0f, float spin = 0f)
    {
        (_jumpSkew, _jumpTurn, _jumpSpin) = (-Mathf.Tan(slant), turn, spin);
        _goOn = goOn;
        _over = false;
        _jumpUp = up / PaperMesh.Cm;
        _jumpComing = coming / PaperMesh.Cm;
        _jumpAhead = ahead / PaperMesh.Cm;
        _jumpFace = face < 0f ? -1f : face / PaperMesh.Cm;
        // Up, it clears the edge with room to spare; down, a little hop out, then the fall.
        _apex = Mathf.Max(0f, _jumpUp) + (_jumpUp > 0f ? 14f : 5f);
        _flight = Mathf.Sqrt(2f * _apex / Gravity) + Mathf.Sqrt(2f * (_apex - _jumpUp) / Gravity);
        StartHang();
        StartDescend();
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
        _push = 0f;
        _blendSeconds = JumpGather * 0.8f / (Descends ? DescTempo : 1f);
    }

    /// <summary>How far it slides on while gathering, coming in at speed (cm).</summary>
    private float Slide => _jumpComing * Before * 0.5f;

    /// <summary>Where the jump has carried the cat from where it began (metres, its own axes: up, ahead).</summary>
    public Vector3 JumpCarry => Jumping ? CarryAt(_jumpT) * PaperMesh.Cm : Vector3.Zero;

    /// <summary>Where the jump has carried it at a moment (cm, up and ahead).</summary>
    private Vector3 CarryAt(float t)
    {
        if (_over) return OverCarry(t);
        if (Descends) return DescendCarry(t);
        if (t < Before)
        {
            // Running out the speed it came in with, slower and slower.
            return new Vector3(0f, 0f, _jumpComing * (t - t * t / (2f * Before)));
        }
        if (Hangs) return HangCarry(t - Before);
        float f = Mathf.Min(t - Before, _flight);
        float up = Mathf.Sqrt(2f * Gravity * _apex);
        float y = f >= _flight ? _jumpUp : up * f - Gravity * f * f * 0.5f;
        return new Vector3(0f, y, Slide + (_jumpAhead - Slide) * f / _flight);
    }

    /// <summary>For checking: holds the jump at this many seconds from its start.</summary>
    public float? HoldJump;

    private float _jumpStep;

    private void StepJump(float dt)
    {
        if (!Jumping) return;
        _jumpStep = HoldJump is null ? dt : 0f;
        _jumpT = HoldJump ?? _jumpT + dt * (Descends ? DescTempo : 1f);
        if (_jumpT >= JumpLength) _jumpT = -1f;
    }

    private readonly (Vector3 At, Quaternion Turn)[] _standPaws = new (Vector3, Quaternion)[4];

    /// <summary>The body and the legs through the jump, over the standing pose.</summary>
    private void PoseJump()
    {
        ReadPaws(_standPaws); // where the paws stand, under the body however it moves
        bool rising = _jumpUp > 0f;
        float t = _jumpT;
        if (_over)
        {
            PoseOver(t);
            return;
        }
        if (Descends)
        {
            PoseDescend(t);
            return;
        }
        if (Hangs && t >= Before)
        {
            PoseHang(t - Before);
            return;
        }
        var carried = CarryAt(t);
        float crouch = Face["jumpCrouch"] * (rising ? 1f : 0.6f);
        float noseUp = rising ? -Face["jumpNoseUp"] : 12f; // at takeoff (negative: front up)
        float noseLand = rising ? 6f : 16f;                 // coming down to land
        float gatherPitch = rising ? -7f : 8f, look = rising ? -16f : 18f;
        float reach = Face["jumpReach"], trail = Face["jumpTrail"], tuck = Face["jumpTuck"];

        // Each paw goes to a mix of places: carried with the body as it tilts and rises (offsets in the
        // body's own axes, cm), set on its place on the landing, or left where it stands.
        float high, pitch, gaze, frontTilt = 0f, hindTilt = 0f, arc = 0f;
        float frontBody = 0f, hindBody = 0f, hindLate = 0f, landing = 0f, landingHind = 0f;
        float extended = 0f; // the hind legs as they left the floor, stretched out from the push
        float gathered = 0f; // landing up on something: all four paws close together, the body back over them
        float step = 0f;     // after it: the front paws stepping on to their place
        Vector3 front = Vector3.Zero, hind = Vector3.Zero;
        var pushed = new Vector3(0f, 2.5f, 1f); // the front paws as the hind legs start to push
        float flightFrom = Before;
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
        else if (t < flightFrom + _flight)
        {
            // Flying: the body comes round from the takeoff to nose down for the landing; the front
            // legs reach for where they will land, the hind ones stretch back after the push, then
            // draw up under the body.
            float s = (t - flightFrom) / _flight;
            arc = Mathf.Sin(Mathf.Pi * s);
            high = 1.5f * (1f - s);
            pitch = Mathf.Lerp(noseUp, noseLand, Mathf.SmoothStep(0f, 1f, s));
            gaze = look * (1f - s);
            frontBody = 1f;
            var reaching = new Vector3(0f, tuck * arc, reach * arc);
            front = pushed * (1f - s) + reaching;
            gathered = rising ? Mathf.SmoothStep(0.6f, 1f, s) : 0f;
            hindBody = 1f;
            hind = new Vector3(0f, tuck * arc, -trail * Mathf.Sin(Mathf.Pi * Mathf.Sqrt(s)) * (1f - s));
            extended = 1f - Mathf.SmoothStep(0f, 0.55f, s);
            landing = Mathf.SmoothStep(0.78f, 1f, s);
            landingHind = Mathf.SmoothStep(0.85f, 1f, s);
            hindLate = 1.5f * Mathf.SmoothStep(0.6f, 1f, s);
            hindTilt = 35f * (1f - Mathf.SmoothStep(0f, 0.5f, s));
            frontTilt = -10f + 10f * Mathf.SmoothStep(0.6f, 1f, s);
        }
        else
        {
            // Landed: the front paws first, the hind ones a moment later; the body gives and settles.
            float r = (t - flightFrom - _flight) / JumpLand;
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
        float close = Mathf.Max(0f, (_standPaws[1].At.Z - _standPaws[0].At.Z) / PaperMesh.Cm - 2f);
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

        // The landing, fixed in the world, as seen from where the jump has now carried the cat (cm).
        var landed = new Vector3(0f, _jumpUp, _jumpAhead) - carried;
        var turned = carry.Basis.GetRotationQuaternion();
        // The body as the hind paws leave the floor, at the end of the push: from there the legs are
        // carried on as they were, stretched, and only then drawn in.
        var joint = before.Origin;
        var pushedOff = new Transform3D(Basis.Identity, joint + Vector3.Up * 1.5f * PaperMesh.Cm)
            * new Transform3D(new Basis(Euler(noseUp, 0f, 0f)), Vector3.Zero) * new Transform3D(Basis.Identity, -joint);
        var sinceOff = carry * pushedOff.AffineInverse();
        var bodyTurn = _skeleton.GetBoneGlobalPose(B("spine")).Basis.GetRotationQuaternion();
        for (int i = 0; i < 4; i++)
        {
            bool isFront = i is 1 or 3;
            var (at, turn) = _standPaws[i];
            StepRound(i, t, ref at, ref turn);
            var offset = (isFront ? front : hind) * PaperMesh.Cm;
            float body = isFront ? frontBody : hindBody;
            var target = at.Lerp(carry * at + carry.Basis * offset, body);
            var facing = turn.Slerp(turned * turn, body);
            if (!isFront && extended > 0f)
            {
                target = target.Lerp(sinceOff * at, extended);
                facing = facing.Slerp(sinceOff.Basis.GetRotationQuaternion() * turn, extended);
            }
            // Up on something the front paws land short of their place, the hind ones just behind them.
            var behind = rising && isFront ? Vector3.Back * close * PaperMesh.Cm : Vector3.Zero;
            if (landing > 0f) target = target.Lerp(at - behind + landed * PaperMesh.Cm, isFront ? landing : landingHind);
            if (isFront && t >= flightFrom + _flight && rising)
                target = at - behind * (1f - step) + Vector3.Up * 1.2f * Mathf.Sin(Mathf.Pi * step) * PaperMesh.Cm;
            target += Vector3.Up * (isFront ? 0f : hindLate) * PaperMesh.Cm;
            PlacePaw(i, target, Euler(isFront ? frontTilt : hindTilt, 0f, 0f) * facing, steady: true, body: bodyTurn);
        }
    }
}
