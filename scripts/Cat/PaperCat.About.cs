using Godot;

namespace Taken.Cat;

/// <summary>
/// The about-turn: asked to go back the way it came, the cat walks round in a tight U, never quite
/// stopping. The speed it comes with dies away along the curve; the head looks round first, the chest
/// after it, the hindquarters last, the back bending in a C at the waist; it steps all the way round,
/// carrying on the steps it came with, and walks out of the turn into whatever comes next.
/// Coming at speed it skids first: the body drops, the front legs brace ahead and the speed runs out
/// in a short slide, then it goes round. Whoever carries the cat reads <see cref="AboutCarry"/>.
/// </summary>
public partial class PaperCat
{
    // Seconds since the turn began (negative: none); how far it turns (radians, + as the yaw goes);
    // the speed it came in with (cm a second); how long the skid and the whole turn last; how much of
    // a skid it is (0 to 1).
    // how long the swing round lasts and how far behind the front the hindquarters start (a share of it).
    // All but these, fixed for the turn, are read from their sliders as it goes.
    private float _aboutT = -1f, _aboutAngle, _aboutComing, _aboutSlide, _aboutLength, _aboutSkid;
    private float _aboutSwing = 0.4f, _aboutDelay = 0.25f;

    private const float AboutCarryOn = 0.22f; // seconds: how quickly the speed it came with dies away
    private const float AboutRate = 3.1f, AboutDuty = 0.56f; // its steps: cycles a second, and how long of each a paw is down
    private const float ChestShare = 0.65f; // of the bend, at the waist; the rest at the neck
    private const float AboutAfter = 0.4f; // seconds the path goes on past the turn, for its last steps to aim at
    /// <summary>What it turns round (cm ahead of its middle): its middle, as a rule; near an edge its front or hind paws.</summary>
    public const float AboutPivotFront = 3.3f, AboutPivotHind = -3.3f;

    // The way it goes, worked out as the turn starts: how far turned and where, at even moments.
    private (float Yaw, Vector3 At)[] _aboutPath = [];
    // Where each leg is in its step as it starts to go round (0 to 1, down until AboutDuty), and where
    // the paws were then.
    private readonly float[] _aboutLeg = new float[4];
    private readonly (Vector3 At, Quaternion Turn)[] _aboutPaws = new (Vector3, Quaternion)[4];

    /// <summary>An about-turn under way.</summary>
    public bool Turning => _aboutT >= 0f;

    /// <summary>
    /// Turns round on the spot by <paramref name="angle"/> (radians, as the yaw goes), coming in at
    /// <paramref name="coming"/> metres a second: from a run it skids to a stop first.
    /// </summary>
    public void AboutTurn(float angle, float coming, float pivot = 0f, float wide = 1f)
    {
        Unfoot();
        _aboutAngle = angle;
        _aboutComing = coming / PaperMesh.Cm;
        // Whoever turns it slows it to a trot first; only coming faster than that does it skid.
        _aboutSkid = Mathf.Clamp((coming - 0.5f) / 0.4f, 0f, 1f);
        _aboutSlide = Face["aboutSlide"] * _aboutSkid;
        _aboutSwing = Mathf.Max(0.1f, Face["aboutSwing"]);
        _aboutDelay = Mathf.Clamp(Face["aboutDelay"], 0f, 0.6f);
        _aboutPath = AboutPath(angle, _aboutComing, _aboutSlide, _aboutSwing, _aboutDelay, Mathf.Max(0f, Face["aboutOffset"]) * wide, pivot);
        _aboutLength = _aboutSlide + _aboutSwing;
        _aboutT = 0f;

        // Whatever it was doing stops; the body eases from where it is into the turn.
        int n = Bones.Length;
        _fromPosition = new Vector3[n];
        _fromRotation = new Quaternion[n];
        for (int i = 0; i < n; i++)
            (_fromPosition[i], _fromRotation[i]) = (_skeleton.GetBonePosePosition(i), _skeleton.GetBonePoseRotation(i));
        ReadPaws(_fromPaws);
        // Its steps go on from where they are; standing, the front paw on the side it turns to goes first.
        var walk = Gait.Walk.Lands;
        float[] order = [walk.X, walk.Y, walk.Z, walk.W];
        bool going = _gait.Going > 0.5f && _aboutSkid <= 0f;
        var lands = _gait.Lands;
        float[] now = [lands.X, lands.Y, lands.Z, lands.W];
        for (int i = 0; i < 4; i++)
        {
            _aboutPaws[i] = _fromPaws[i];
            if (going)
            {
                float p = Mathf.PosMod(_phase - now[i], 1f);
                _aboutLeg[i] = p < _gait.Duty ? p / _gait.Duty * AboutDuty : AboutDuty + (p - _gait.Duty) / (1f - _gait.Duty) * (1f - AboutDuty);
            }
            else _aboutLeg[i] = Mathf.PosMod(AboutDuty - 0.03f + order[angle > 0f ? 1 : 3] - order[i], 1f);
        }
        (_gesture, _waiting) = (null, null);
        _plan.Clear();
        _thenPose = null;
        _leapFrom = _leapTo = _leapDone = -1f;
        _gait = _fromGait = _toGait = Gait.Still;
        _gaitBlend = 1f;
        _pose = CatPose.Standing;
        _blend = 0f;
        _blendSeconds = 0.2f;
    }

    /// <summary>Where the turn has carried the cat from where it began: how far turned (radians) and moved (metres, its first axes).</summary>
    public (float Yaw, Vector3 At) AboutCarry
    {
        get
        {
            if (!Turning) return (0f, Vector3.Zero);
            var (yaw, at) = AboutAt(_aboutT);
            return (yaw, at * PaperMesh.Cm);
        }
    }

    // How far into the swing round (0 to 1), at a moment.
    private float SwingShare(float t) => Mathf.Clamp((t - _aboutSlide) / _aboutSwing, 0f, 1f);

    /// <summary>How far turned and where the middle is (cm, the axes it started in), at a moment.</summary>
    private (float Yaw, Vector3 At) AboutAt(float t)
    {
        float x = Mathf.Clamp(t / (_aboutLength + AboutAfter), 0f, 1f) * (_aboutPath.Length - 1);
        int i = Mathf.Min((int)x, _aboutPath.Length - 2);
        var (a, b) = (_aboutPath[i], _aboutPath[i + 1]);
        return (Mathf.Lerp(a.Yaw, b.Yaw, x - i), a.At.Lerp(b.At, x - i));
    }

    /// <summary>
    /// Where an about-turn would take it, before it starts: how far turned (radians) and moved (metres,
    /// its first axes), at moments through it, so that whoever turns it can see it keeps its paws on
    /// the floor.
    /// </summary>
    public System.Collections.Generic.IEnumerable<(float Yaw, Vector3 At)> AboutPreview(float angle, float coming, float pivot, float wide = 1f)
    {
        float skid = Mathf.Clamp((coming - 0.5f) / 0.4f, 0f, 1f);
        var path = AboutPath(angle, coming / PaperMesh.Cm, Face["aboutSlide"] * skid, Mathf.Max(0.1f, Face["aboutSwing"]),
            Mathf.Clamp(Face["aboutDelay"], 0f, 0.6f), Mathf.Max(0f, Face["aboutOffset"]) * wide, pivot);
        for (int i = 0; i < path.Length; i += 5) yield return (path[i].Yaw, path[i].At * PaperMesh.Cm);
    }

    private static (float Yaw, Vector3 At)[] AboutPath(float angle, float coming, float slide, float swing, float delay, float wide, float pivotAt)
    {
        const int Steps = 120;
        var path = new (float, Vector3)[Steps + 1];
        float dt = (slide + swing + AboutAfter) / Steps, leaving = Gait.Walk.Speed;
        var pivot = new Vector3(0f, 0f, pivotAt);
        Vector3 at = Vector3.Zero;
        float yawWas = 0f;
        for (int i = 0; i <= Steps; i++)
        {
            float t = i * dt, k = Mathf.Max(0f, t - slide) / swing;
            float yaw = angle * Round(k / (1f - delay));
            if (i > 0)
            {
                // The way it faces is the way it goes: the speed it came with, dying away; the speed of the
                // curve itself (as wide as the slider says, across); and the walk it leaves with.
                float going = slide > 0f ? (t < slide ? coming * (1f - t / slide) : 0f) : coming * Mathf.Exp(-t / AboutCarryOn);
                going += leaving * Mathf.SmoothStep(0.5f, 0.9f, k);
                float along = going * dt + (pivotAt < 0f ? 0f : wide * 0.5f * Mathf.Abs(yaw - yawWas));
                float mid = (yaw + yawWas) * 0.5f;
                at += new Vector3(Mathf.Sin(mid), 0f, Mathf.Cos(mid)) * along;
            }
            yawWas = yaw;
            // (Facing an edge it goes round its hind paws, the curve bulging back from it.)
            float r = pivotAt < 0f ? wide * 0.5f : 0f, round = Mathf.Abs(yaw);
            var arc = new Vector3(Mathf.Sign(angle) * r * (1f - Mathf.Cos(round)), 0f, -r * Mathf.Sin(round));
            path[i] = (yaw, at + arc + pivot - new Basis(Vector3.Up, yaw) * pivot);
        }
        return path;
    }

    // How a part of the body comes round: gathering, then even, then easing off (its whole time 0 to 1).
    private static float Round(float x)
    {
        const float Ease = 0.36f;
        x = Mathf.Clamp(x, 0f, 1f);
        // The integral of a rate that rises and falls smoothly at its ends.
        float Up(float y) => y - Mathf.Sin(Mathf.Pi * y) / Mathf.Pi;
        float full = x < Ease ? Ease * Up(x / Ease) * 0.5f
            : x <= 1f - Ease ? Ease * 0.5f + x - Ease
            : 1f - Ease - Ease * Up((1f - x) / Ease) * 0.5f;
        return full / (1f - Ease);
    }

    // How far round the front of the body has come (it leads), and the hindquarters (they follow), at
    // a share of the swing.
    private float Front(float k) => Round(k / (1f - _aboutDelay));
    private float Rear(float k) => Round((k - _aboutDelay) / (1f - _aboutDelay));

    /// <summary>How far the hindquarters lag behind the front (radians, as the yaw goes): the body's curve.</summary>
    private float Lag(float k) => _aboutAngle * (Front(k) - Rear(k)) * Face["aboutCurve"];

    /// <summary>
    /// Nearly round, and asked to go on: it sets off at once, rather than finish the turn standing; the
    /// little turn left is the steering's. Returns whether it did.
    /// </summary>
    public bool EndAbout(Gait to)
    {
        if (!Turning || SwingShare(_aboutT) < 0.85f) return false;
        Unfoot();
        // The walk it goes into takes its steps up where the turn leaves them.
        _phase = Mathf.PosMod(_aboutLeg[0] + (_aboutT - _aboutSlide) * AboutRate + Gait.Walk.Lands.X, 1f);
        _aboutT = -1f;
        for (int i = 0; i < _fromPosition.Length; i++)
            (_fromPosition[i], _fromRotation[i]) = (_skeleton.GetBonePosePosition(i), _skeleton.GetBonePoseRotation(i));
        ReadPaws(_fromPaws);
        _blend = 0f;
        _blendSeconds = 0.25f;
        _plan.Clear();
        (_fromGait, _toGait, _gaitBlend, _gaitSeconds) = (Gait.Walk, Now(to), 0f, 0.45f);
        _gait = _fromGait;
        return true;
    }

    private void StepAbout(float dt)
    {
        if (!Turning) return;
        _aboutT += dt;
        if (_aboutT >= _aboutLength) EndAbout(Gait.Still); // nobody took it on: it comes to a stand
    }

    /// <summary>The body and the legs through the turn, over the standing pose.</summary>
    private void PoseAbout()
    {
        ReadPaws(_standPaws); // where the paws stand, under the body
        var hipJoint = _skeleton.GetBoneGlobalPose(B("hips")).Origin;
        var waist = _skeleton.GetBoneGlobalPose(B("spine")).Origin; // where the back bends
        float t = _aboutT;
        float k = SwingShare(t);
        float sign = Mathf.Sign(_aboutAngle);
        var (yaw, at) = AboutAt(t);
        var atM = at * PaperMesh.Cm;
        var now = new Basis(Vector3.Up, yaw);
        var back = now.Inverse();

        // How far into the skid (0 to 1), and how much it is still braced from it.
        float sliding = _aboutSlide > 0f ? Mathf.Clamp(t / _aboutSlide, 0f, 1f) : 1f;
        float braced = _aboutSkid * Mathf.SmoothStep(0f, 0.25f, sliding) * (1f - Mathf.SmoothStep(0.1f, 0.6f, k));

        // The body: low through the turn, lower and nose up while it skids. The hindquarters lag
        // behind the front, the spine curving between them, the neck taking the rest; the head looks
        // round first, before the body follows; the tail sweeps out after them, a wave running down it.
        float swing = Mathf.Sin(Mathf.Pi * k);
        float low = (Face["aboutLow"] * swing + Face["aboutSkidLow"] * braced) * Mathf.SmoothStep(0f, 0.1f, t);
        float lag = Mathf.RadToDeg(Lag(k));
        // The body gives a little on every step, twice a cycle.
        float steps = (t - _aboutSlide) * AboutRate + _aboutLeg[0];
        low += 0.12f * swing * (1f + Mathf.Cos(2f * Mathf.Tau * steps));
        var swung = new Basis(Vector3.Up, Mathf.DegToRad(-lag)) * (hipJoint - waist) - (hipJoint - waist);
        Move("hips", new Vector3(swung.X, 0f, swung.Z) / PaperMesh.Cm + new Vector3(0f, -low, 0f));
        Pose("hips", Euler(-Face["aboutSkidNose"] * braced, 0f, 0f) * Euler(0f, -lag, 0f));
        float lead = sign * Face["aboutLead"] * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, k * 1.5f + 0.08f * _aboutSkid)) * Mathf.SmoothStep(0f, 0.12f, t);
        float lean = sign * Face["aboutLean"] * swing; // leaning into the turn
        Turn("spine", Euler(0f, lag * ChestShare, -lean));
        Turn("neck", Euler(5f * braced, lag * (1f - ChestShare) + lead * 0.45f, 0f));
        Turn("head", Euler(3f * braced, lead * 0.55f, -lead * 0.1f));
        for (int i = 0; i < 4; i++)
        {
            float wave = Mathf.Sin(Mathf.Pi * Mathf.Clamp((k - 0.08f * i) / 0.76f, 0f, 1f));
            Turn("tail." + i, Euler(-8f * wave, -sign * Face["aboutTail"] * (1f + 0.67f * i) * wave, 0f));
        }

        var bodyTurn = _skeleton.GetBoneGlobalPose(B("spine")).Basis.GetRotationQuaternion();
        for (int i = 0; i < 4; i++)
        {
            bool isFront = i is 1 or 3;
            var (stand, turn) = _standPaws[i];
            // Braced ahead while skidding: the front paws reach out in front, the hind ones a little.
            var brace = Vector3.Back * (isFront ? Face["aboutBrace"] : Face["aboutBrace"] / 3f) * _aboutSkid * PaperMesh.Cm;

            Vector3 target;
            float facingYaw, droop = 0f;
            if (t < _aboutSlide)
            {
                // Skidding: the paws slide on with the body, reaching out to brace.
                target = stand + brace * Mathf.SmoothStep(0f, 0.3f, sliding);
                facingYaw = 0f;
            }
            else
            {
                // Going round: each paw stays where it was put down, in the world, until it steps; and it
                // steps to where it will stand halfway through its next time down, so that it is never
                // left far behind, nor put down short.
                (Vector3 At, float Yaw) Spot(float s) // s: seconds into the swing
                {
                    var (y, a) = AboutAt(_aboutSlide + s);
                    // The hind paws stand under the hindquarters, the front ones under the chest, a little behind the head.
                    float bend = Lag(s / _aboutSwing) * (isFront ? 1f - ChestShare : 1f);
                    var place = waist + new Basis(Vector3.Up, -bend) * (stand - waist);
                    return (a * PaperMesh.Cm + new Basis(Vector3.Up, y) * place, y - bend);
                }
                (Vector3 At, float Yaw) Place(int cycle)
                {
                    if (cycle > 0) return Spot((cycle + AboutDuty * 0.5f - _aboutLeg[i]) / AboutRate);
                    if (_aboutSlide > 0f) return (AboutAt(_aboutSlide).At * PaperMesh.Cm + stand + brace, 0f);
                    return (_aboutPaws[i].At, 0f); // where it was as the turn began
                }

                float c = _aboutLeg[i] + (t - _aboutSlide) * AboutRate;
                int cycle = Mathf.FloorToInt(c);
                float phase = c - cycle;
                (target, facingYaw) = Place(cycle);
                if (phase > AboutDuty)
                {
                    float from = cycle == 0 ? Mathf.Max(AboutDuty, _aboutLeg[i]) : AboutDuty; // (in the air already as it began)
                    float u = (phase - from) / Mathf.Max(0.01f, 1f - from), ease = Mathf.SmoothStep(0f, 1f, u);
                    var (next, nextYaw) = Place(cycle + 1);
                    target = target.Lerp(next, ease) + Vector3.Up * Face["aboutLift"] * Mathf.Sin(Mathf.Pi * u) * PaperMesh.Cm;
                    facingYaw = Mathf.Lerp(facingYaw, nextYaw, ease);
                    droop = 24f * Mathf.Sin(Mathf.Pi * u); // the toes hang while it is in the air
                }
                else if (cycle == 0 && _aboutSlide <= 0f)
                    target.Y = Mathf.Lerp(target.Y, stand.Y, Mathf.Clamp(t / 0.06f, 0f, 1f));
                target = back * (target - atM); // from the world to the body as it is now
                facingYaw -= yaw;
            }

            var facing = new Quaternion(Vector3.Up, facingYaw) * Euler(droop, 0f, 0f) * turn;
            // Never beyond what the leg reaches.
            var root = _skeleton.GetBoneGlobalPose(B(Legs[i].Upper)).Origin;
            float most = (isFront ? FrontReach : HindReach) * PaperMesh.Cm;
            var (upper, lower, paw) = Legs[i];
            float own = ((Rest(lower) - Rest(upper)).Length() + (Rest(paw) - Rest(lower)).Length()) * PaperMesh.Cm * 1.04f;
            if (t >= _aboutSlide)
            {
                // Put down a little nearer, never on a leg drawn long.
                var flat = new Vector2(target.X - root.X, target.Z - root.Z);
                float can = Mathf.Sqrt(Mathf.Max(0f, own * own - (root.Y - target.Y) * (root.Y - target.Y)));
                if (flat.Length() > can) target = new Vector3(root.X + flat.Normalized().X * can, target.Y, root.Z + flat.Normalized().Y * can);
            }
            if ((target - root).Length() > most) target = root + (target - root).Normalized() * most;
            PlacePaw(i, target, facing, steady: true, body: bodyTurn);
        }
    }

    /// <summary>For checking: the hips and the head as posed (world).</summary>
    public (Transform3D Hips, Transform3D Head) BodyNow() => (_skeleton.GlobalTransform * _skeleton.GetBoneGlobalPose(B("hips")), _skeleton.GlobalTransform * _skeleton.GetBoneGlobalPose(B("head")));

    /// <summary>For checking: where each paw is (world), and how long its leg is drawn (1: its own length, straight).</summary>
    public (Vector3 At, float Long)[] PawsNow()
    {
        var paws = new (Vector3, float)[4];
        for (int i = 0; i < 4; i++)
        {
            var (upper, lower, paw) = Legs[i];
            Vector3 a = _skeleton.GetBoneGlobalPose(B(upper)).Origin, b = _skeleton.GetBoneGlobalPose(B(lower)).Origin, c = _skeleton.GetBoneGlobalPose(B(paw)).Origin;
            float own = ((Rest(lower) - Rest(upper)).Length() + (Rest(paw) - Rest(lower)).Length()) * PaperMesh.Cm;
            paws[i] = (_skeleton.GlobalTransform * c, ((b - a).Length() + (c - b).Length()) / own);
        }
        return paws;
    }

    /// <summary>Turns a bone further from the way it is posed (in its own axes).</summary>
    private void Turn(string bone, Quaternion turn)
    {
        int b = B(bone);
        _skeleton.SetBonePoseRotation(b, _skeleton.GetBonePoseRotation(b) * turn);
    }
}
