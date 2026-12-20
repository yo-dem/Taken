using Godot;

namespace Taken.Cat;

/// <summary>
/// The about-turn: asked to go back the way it came, the cat turns on the spot instead of running
/// round a wide curve. Its front paws stay where they are, pattering round on the spot, and the
/// hindquarters swing round them in quick little steps. Nothing turns all of a piece: the head goes
/// first, the chest after it, the hindquarters last, the body curving between them, the tail sweeping
/// out behind like a rudder.
/// Coming at speed it skids first: the body drops, the front legs brace ahead and the speed runs out
/// in a short slide, then it swings round. Whoever carries the cat reads <see cref="AboutCarry"/>.
/// </summary>
public partial class PaperCat
{
    // Seconds since the turn began (negative: none); how far it turns (radians, + as the yaw goes);
    // the speed it came in with (cm a second); how long the skid and the whole turn last; how much of
    // a skid it is (0 to 1).
    private float _aboutT = -1f, _aboutAngle, _aboutComing, _aboutSlide, _aboutLength, _aboutSkid;

    private const float AboutSwing = 0.4f;  // seconds the swing round takes
    private const float AboutPivot = 3.3f;  // cm ahead of the middle: the front paws, it turns round them
    private const float AboutLift = 1.2f;   // cm a paw lifts as it steps

    // Each paw's steps, in shares of the swing: hind left, front left, hind right, front right.
    private static readonly (float From, float To)[][] AboutSteps =
    [
        [(0.10f, 0.25f), (0.27f, 0.42f), (0.44f, 0.59f), (0.61f, 0.76f), (0.79f, 0.96f)],
        [(0.00f, 0.17f), (0.28f, 0.45f), (0.58f, 0.76f)],
        [(0.18f, 0.33f), (0.35f, 0.50f), (0.52f, 0.67f), (0.69f, 0.84f), (0.87f, 1.00f)],
        [(0.13f, 0.30f), (0.43f, 0.60f), (0.73f, 0.90f)],
    ];

    /// <summary>An about-turn under way.</summary>
    public bool Turning => _aboutT >= 0f;

    /// <summary>
    /// Turns round on the spot by <paramref name="angle"/> (radians, as the yaw goes), coming in at
    /// <paramref name="coming"/> metres a second: from a run it skids to a stop first.
    /// </summary>
    public void AboutTurn(float angle, float coming)
    {
        _aboutAngle = angle;
        _aboutComing = coming / PaperMesh.Cm;
        _aboutSkid = Mathf.Clamp((coming - 0.15f) / 0.75f, 0f, 1f);
        _aboutSlide = 0.22f * _aboutSkid;
        _aboutLength = _aboutSlide + AboutSwing;
        _aboutT = 0f;

        // Whatever it was doing stops; the body eases from where it is into the turn.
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
        _blendSeconds = 0.08f;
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
    private float SwingShare(float t) => Mathf.Clamp((t - _aboutSlide) / AboutSwing, 0f, 1f);

    /// <summary>How far turned and where the middle is (cm, the axes it started in), at a moment.</summary>
    private (float Yaw, Vector3 At) AboutAt(float t)
    {
        float s = Mathf.Min(t, _aboutSlide);
        float slid = _aboutSlide > 0f ? _aboutComing * (s - s * s / (2f * _aboutSlide)) : 0f;
        float yaw = _aboutAngle * Front(SwingShare(t));
        // Round the front paws: the middle swings round a point ahead of it.
        var pivot = new Vector3(0f, 0f, AboutPivot);
        var at = new Vector3(0f, 0f, slid) + pivot - new Basis(Vector3.Up, yaw) * pivot;
        return (yaw, at);
    }

    // How far round the front of the body has come (it leads), and the hindquarters (they follow), at
    // a share of the swing.
    private static float Front(float k) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp(k / 0.75f, 0f, 1f));
    private static float Rear(float k) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp((k - 0.25f) / 0.75f, 0f, 1f));

    /// <summary>How far the hindquarters lag behind the front (radians, as the yaw goes): the body's curve.</summary>
    private float Lag(float k) => _aboutAngle * (Front(k) - Rear(k)) * AboutCurve;

    private const float AboutCurve = 0.6f; // how much of the lag the spine takes up as a curve

    private void StepAbout(float dt)
    {
        if (!Turning) return;
        _aboutT += dt;
        if (_aboutT >= _aboutLength) _aboutT = -1f;
    }

    /// <summary>The body and the legs through the turn, over the standing pose.</summary>
    private void PoseAbout()
    {
        ReadPaws(_standPaws); // where the paws stand, under the body
        var hipJoint = _skeleton.GetBoneGlobalPose(B("hips")).Origin;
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
        float low = (0.8f * swing + 1.6f * braced) * Mathf.SmoothStep(0f, 0.1f, t);
        float lag = Mathf.RadToDeg(Lag(k));
        Move("hips", new Vector3(0f, -low, 0f));
        Pose("hips", Euler(-7f * braced, 0f, 0f) * Euler(0f, -lag, 0f));
        float lead = sign * 42f * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, k * 1.5f + 0.08f * _aboutSkid)) * Mathf.SmoothStep(0f, 0.12f, t);
        float lean = sign * 6f * swing; // leaning into the turn
        Turn("spine", Euler(0f, lag * 0.65f, -lean));
        Turn("neck", Euler(5f * braced, lag * 0.35f + lead * 0.45f, 0f));
        Turn("head", Euler(3f * braced, lead * 0.55f, -lead * 0.1f));
        for (int i = 0; i < 4; i++)
        {
            float wave = Mathf.Sin(Mathf.Pi * Mathf.Clamp((k - 0.08f * i) / 0.76f, 0f, 1f));
            Turn("tail." + i, Euler(-8f * wave, -sign * (12f + 8f * i) * wave, 0f));
        }

        var bodyTurn = _skeleton.GetBoneGlobalPose(B("spine")).Basis.GetRotationQuaternion();
        for (int i = 0; i < 4; i++)
        {
            bool isFront = i is 1 or 3;
            var (stand, turn) = _standPaws[i];
            // Braced ahead while skidding: the front paws reach out in front, the hind ones a little.
            var brace = Vector3.Back * (isFront ? 2.4f : 0.8f) * _aboutSkid * PaperMesh.Cm;

            Vector3 target;
            float facingYaw;
            if (t < _aboutSlide)
            {
                // Skidding: the paws slide on with the body, reaching out to brace.
                target = stand + brace * Mathf.SmoothStep(0f, 0.3f, sliding);
                facingYaw = 0f;
            }
            else
            {
                // Swinging round: each paw stays where it was put down, in the world, until it steps;
                // it steps to where it will stand halfway through its next rest, so it is never left
                // far behind, and its last step puts it exactly on its place.
                var steps = AboutSteps[i];
                // The hind paws stand under the hindquarters, turned behind the front by the lag.
                Vector3 Spot(float share, Vector3 extra)
                {
                    var (y, a) = AboutAt(_aboutSlide + share * AboutSwing);
                    var place = stand + extra;
                    if (!isFront) place = hipJoint + new Basis(Vector3.Up, -Lag(share)) * (place - hipJoint);
                    return a * PaperMesh.Cm + new Basis(Vector3.Up, y) * place;
                }
                float YawAt(float share) => _aboutAngle * Front(share) - (isFront ? 0f : Lag(share));
                float Aim(int j) => j + 1 < steps.Length ? Mathf.Min(1f, steps[j].To + 0.5f * (steps[j + 1].To - steps[j].To)) : 1f;

                var placed = Spot(0f, brace); // where it was put down as the skid ended
                float placedYaw = 0f;
                target = placed;
                facingYaw = placedYaw;
                for (int j = 0; j < steps.Length; j++)
                {
                    var (from, to) = steps[j];
                    var next = Spot(Aim(j), Vector3.Zero);
                    float nextYaw = YawAt(Aim(j));
                    if (k >= to) { (placed, placedYaw) = (next, nextYaw); (target, facingYaw) = (placed, placedYaw); continue; }
                    if (k > from)
                    {
                        float u = Mathf.SmoothStep(0f, 1f, (k - from) / (to - from));
                        target = placed.Lerp(next, u) + Vector3.Up * AboutLift * Mathf.Sin(Mathf.Pi * u) * PaperMesh.Cm;
                        facingYaw = Mathf.Lerp(placedYaw, nextYaw, u);
                    }
                    break;
                }
                target = back * (target - atM); // from the world to the body as it is now
                facingYaw -= yaw;
            }

            var facing = new Quaternion(Vector3.Up, facingYaw) * turn;
            // Never beyond what the leg reaches.
            var root = _skeleton.GetBoneGlobalPose(B(Legs[i].Upper)).Origin;
            float most = (isFront ? FrontReach : HindReach) * PaperMesh.Cm;
            if ((target - root).Length() > most) target = root + (target - root).Normalized() * most;
            PlacePaw(i, target, facing, steady: true, body: bodyTurn);
        }
    }

    /// <summary>Turns a bone further from the way it is posed (in its own axes).</summary>
    private void Turn(string bone, Quaternion turn)
    {
        int b = B(bone);
        _skeleton.SetBonePoseRotation(b, _skeleton.GetBonePoseRotation(b) * turn);
    }
}
