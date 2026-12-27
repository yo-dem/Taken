using Godot;

namespace Taken.Cat;

/// <summary>
/// The kitten going on its legs. Each paw has a path: back along the floor at the floor's own speed
/// while it carries weight, then up and forward. The body moves over the paws, and the legs are worked
/// out from both every frame, so a planted paw neither slides nor sinks.
/// </summary>
public partial class PaperCat
{
    private Gait _gait = Gait.Still, _fromGait = Gait.Still, _toGait = Gait.Still;
    private float _gaitBlend = 1f, _gaitSeconds = 0.5f;
    private float _phase;

    // The gaits still to go through on the way to the one wanted, when the next is due, and a pose
    // to take once stopped.
    private readonly System.Collections.Generic.Queue<Gait> _plan = new();
    private float _nextAt;
    private CatPose? _thenPose;

    // The ladder of gaits: from one to another the cat goes through each between.
    private static int Rung(Gait g) => g.Rung;

    /// <summary>The gait on a step of the ladder; the trot as its sliders have it.</summary>
    private Gait Step(int rung) => rung switch { 0 => Gait.Still, 1 => Gait.Walk, 2 => Trot(), _ => Run() };

    /// <summary>A gait as it is now: the trot and the run are read from their sliders, the others are fixed.</summary>
    private Gait Now(Gait g) => g.Between ? g : g.Rung switch { 2 => Trot(), 3 => Run(), _ => g };

    /// <summary>The run, with its front paws a little out of step as its sliders have them.</summary>
    private Gait Run()
    {
        var f = Face;
        float gap = f["runFrontGap"], hindGap = f["runHindGap"];
        return Gait.Run with
        {
            Rate = f["runRate"], Duty = f["runDuty"], Sweep = f["runSweep"],
            Lands = Gait.Run.Lands with { Y = 0.5f - gap * 0.5f, W = 0.5f + gap * 0.5f, Z = hindGap },
            Lead = new(f["runLeadReach"], f["runLeadLift"]),
            HindLead = new(f["runHindReach"], f["runHindLift"]),
        };
    }

    /// <summary>The trot, from its settings.</summary>
    private Gait Trot()
    {
        var f = Face;
        float delay = f["trotDelay"], lift = f["trotLift"], roll = f["trotRoll"];
        return Gait.Trot with
        {
            Rate = f["trotRate"], Duty = f["trotDuty"], Lands = new(0f, 0.5f + delay, 0.5f, 1f + delay),
            Sweep = f["trotSweep"], Lift = new(lift, lift * 0.78f), Roll = new(roll * 0.75f, roll),
            Crouch = f["trotCrouch"], Bob = new(f["trotBob"], 0f), Sway = f["trotSway"], Twist = f["trotTwist"],
            Tip = f["trotTip"], Scapula = f["trotScapula"], Hike = f["trotHike"], NeckDown = f["trotNeck"],
            Nod = f["trotNod"], Bounce = f["trotBounce"], TailSwing = f["trotTailSwing"],
        };
    }

    /// <summary>
    /// The gaits to go through from one to another, the last being the one wanted. Speeding up, straight
    /// into it (a cat runs off at once, to get away); slowing down, every one between, and from a run
    /// to a stop a walk (no trot).
    /// </summary>
    private System.Collections.Generic.List<Gait> Way(Gait from, Gait to)
    {
        to = Now(to);
        int a = Rung(from), b = Rung(to);
        if (a == b) return to == from ? [] : [to];
        if (b > a) return [to];
        if (a == 3 && b == 0) return [Gait.Walk, Gait.Still];
        var way = new System.Collections.Generic.List<Gait>();
        for (int r = a + System.Math.Sign(b - a); ; r += System.Math.Sign(b - a))
        {
            way.Add(r == b ? to : Step(r));
            if (r == b) return way;
        }
    }

    /// <summary>Starts toward the first gait on the way to <paramref name="to"/>, the rest to follow.</summary>
    private void Climb(Gait to, float seconds)
    {
        // Slowing, from the gait it is really in, not from one it was only just asked for: a key pressed and let go of at once would
        // have it start walking by itself, down all the gaits it never got to; and in the less time the slower it goes.
        var from = _toGait;
        float speed = _gait.Speed;
        if (Rung(Now(to)) < Rung(from))
        {
            float meant = Now(from).Speed;
            while (Rung(from) > Rung(Now(to)) + 1 && speed < 1.05f * Step(Rung(from) - 1).Speed) from = Step(Rung(from) - 1);
            if (Rung(Now(to)) == 0 && speed < 0.9f * meant) from = Step(1);
            if (meant > 0f && speed < 0.9f * meant) seconds = Mathf.Max(Mathf.Min(seconds, 0.25f), seconds * speed / meant);
        }
        var way = Way(from, to);
        if (way.Count == 0) way.Add(to);
        (_fromGait, _toGait, _gaitBlend, _gaitSeconds) = (_gait, way[0], 0f, seconds);
        Plan(way, seconds);
    }

    // Queues all but the first gait of the way: each next once the one before has been reached and
    // gone on for one full step cycle.
    private void Plan(System.Collections.Generic.List<Gait> way, float seconds)
    {
        for (int i = 1; i < way.Count; i++) _plan.Enqueue(way[i]);
        _nextAt = _time + seconds + Cycle(way.Count > 0 ? way[0] : Gait.Still);
    }

    private static float Cycle(Gait g) => g.Rate > 0f ? 1f / g.Rate : 0f;

    /// <summary>True while the cat is still on its way to the gait, or the pose, asked for.</summary>
    private bool OnTheWay => _plan.Count > 0 || _thenPose is not null || _gaitBlend < 1f;

    /// <summary>For checking: holds the step cycle at this point (0 to 1).</summary>
    public float? HoldPhase;

    /// <summary>How far the floor has gone by under the paws (cm), for a floor that moves with them.</summary>
    public float Travelled { get; private set; }

    /// <summary>For checking: how many steps a second its legs make, and where in the step they are.</summary>
    public (float Rate, float Phase) Stride => (_pose == CatPose.Standing ? _gait.Rate : 0f, _phase);

    /// <summary>How fast the cat is going over the floor (metres a second): moved at this speed, its planted paws stay put.</summary>
    public float Speed => _pose == CatPose.Standing ? _gait.Speed * PaperMesh.Cm : 0f;

    /// <summary>Slows (or speeds) straight to a gait over some seconds, without the gaits between.</summary>
    public void SlowTo(Gait to, float seconds)
    {
        _plan.Clear();
        _thenPose = null;
        (_fromGait, _toGait, _gaitBlend, _gaitSeconds) = (_gait, Now(to), 0f, Mathf.Max(0.05f, seconds));
    }

    /// <summary>Moves the gait's numbers toward the wanted ones, and the step cycle on.</summary>
    private void StepGait(float dt)
    {
        StepJump(dt);
        StepAbout(dt);
        if (_plan.Count > 0 && _time >= _nextAt && !Leaping)
        {
            var next = Now(_plan.Dequeue());
            (_fromGait, _toGait, _gaitBlend, _gaitSeconds) = (_gait, next, 0f, 0.5f);
            _nextAt = _time + 0.5f + Cycle(next);
        }
        else if (_plan.Count == 0 && _thenPose is { } pose && _gaitBlend >= 1f)
        {
            var waiting = _waiting; // a gesture asked for waits through the stop
            Transition(pose); // stopped: now it can sit
            _waiting = waiting;
        }
        _gaitBlend = Mathf.Min(1f, _gaitBlend + dt / _gaitSeconds);
        // The trot's sliders take effect at once, even mid-step.
        if (_toGait.Rung is 2 or 3) _toGait = Now(_toGait);
        if (_fromGait.Rung is 2 or 3) _fromGait = Now(_fromGait);
        _gait = Gait.Mix(_fromGait, _toGait, Mathf.SmoothStep(0f, 1f, _gaitBlend));
        float before = _phase;
        _phase = HoldPhase ?? Mathf.PosMod(_phase + dt * _gait.Rate, 1f);
        StepLeap(dt, before);
        StepTurn(dt);
        Travelled += dt * _gait.Speed;
    }

    /// <summary>Puts the skeleton in the gait's pose at this point of the cycle, over the standing pose.</summary>
    private void PoseGait(in Gait g, float phase)
    {
        Apply(CatPose.Standing);
        if (Jumping) { PoseJump(); return; } // the jump has the body and the legs
        if (Turning) { PoseAbout(); return; } // and so has the about-turn
        if (g.Going <= 0f && _push <= 0f) return; // standing still is the standing pose itself, untouched

        // Once a cycle, highest at `at`.
        float Wave(float at) => Mathf.Cos((phase - at) * Mathf.Tau);

        // The body. The hips turn forward with the hind leg that reaches, the shoulders with the front one.
        float twistHips = -g.Twist * Wave(g.Lands.X), twistChest = -g.Twist * 0.7f * Wave(g.Lands.Y);
        float tip = -g.Tip * Wave(g.Lands.X - (1f - g.Duty) * 0.5f);
        float rock = g.Rock * Wave(0.65f), flex = g.Flex * Wave(0.97f);
        float pelvis = rock - flex, chest = rock + flex * 0.8f;
        float bob = -g.Bob.X * Mathf.Cos((phase - g.Duty * 0.5f) * 2f * Mathf.Tau) + g.Bob.Y * Wave(0.92f);
        float sway = -g.Sway * Wave(g.Lands.X - (1f - g.Duty) * 0.5f); // away from the lifted hind leg
        Move("hips", new(sway, bob - g.Crouch, 0f));
        Pose("hips", Euler(pelvis, twistHips, tip));
        float bend = CurveBend; // into a curve: the chest, the neck and the head turn its way
        Pose("spine", Euler(chest - pelvis, twistChest - twistHips + bend, -tip * 1.4f));

        // The head keeps looking ahead, whatever the body does under it.
        // Twice a cycle, lowest a share `late` of a cycle after the body's own dip: what hangs on the
        // body follows it a moment later, so nothing moves all of a piece.
        float dip = g.Duty * 0.5f;
        float After(float late) => Mathf.Cos((phase - dip - late) * 2f * Mathf.Tau);
        float nod = g.Nod * After(0.07f);
        if (g.HeadLow != Vector2.Zero) Move("neck", new(0f, -g.HeadLow.X, g.HeadLow.Y));
        Pose("neck", Euler(g.NeckDown - chest * 0.4f + nod, -twistChest * 0.5f + bend, tip * 0.2f));
        if (g.ThroatIn != Vector3.Zero)
        {
            // (Up and back as the body lies, whatever the neck does.)
            int throat = B("throat");
            var neck = _skeleton.GetBonePoseRotation(B("neck"));
            Move("throat", neck.Inverse() * new Vector3(0f, g.ThroatIn.X, -g.ThroatIn.Y));
            _skeleton.SetBonePoseScale(throat, Vector3.One * (1f - g.ThroatIn.Z));
        }
        Pose("head", Euler(-4f - g.NeckDown - chest * 0.6f - nod * 0.5f, -twistChest * 0.5f + bend * 1.5f, tip * 0.2f));
        float flop = g.Nod * 1.2f * After(0.12f);
        foreach (var (ear, sign) in new[] { ("ear.L", -1f), ("ear.R", 1f) }) Pose(ear, Euler(-g.EarsBack + flop, 0f, g.EarsOut.X * sign));

        // The tail: raised, or streaming behind with a wave that runs down it.
        float[] raised = [52f, 16f, -4f, -30f], streaming = [20f, 4f, 0f, -8f];
        for (int i = 0; i < 4; i++)
        {
            float lag = 0.1f + 0.13f * i;
            float up = Mathf.Lerp(raised[i], streaming[i], g.TailBack) - (i == 0 ? pelvis * 0.7f : 0f)
                - g.Bounce * After(0.12f + 0.05f * i);
            float swing = g.TailSwing * (0.4f + 0.3f * i);
            Pose("tail." + i, Euler(
                up + swing * g.TailBack * Wave(lag + 0.4f), swing * (1f - g.TailBack) * Wave(lag) - 38f * Curl, 0f));
        }

        // A leap: the body flies, and the legs whose steps it skips swing long.
        float? leap = null;
        if (LeapBody() is { } body)
        {
            PoseLeap(body.High, body.Pitch, body.Flight);
            if (body.Flight >= 0f) leap = body.Flight;
        }
        if (_push > 0f) PushBody();
        Leg(g, LeapPhase(g, g.Lands.X) ?? phase - g.Lands.X, front: false, "L", 1f, leap);
        Leg(g, LeapPhase(g, g.Lands.Y) ?? phase - g.Lands.Y, front: true, "L", 1f, leap);
        Leg(g, LeapPhase(g, g.Lands.Z) ?? phase - g.Lands.Z, front: false, "R", -1f, leap);
        Leg(g, LeapPhase(g, g.Lands.W) ?? phase - g.Lands.W, front: true, "R", -1f, leap);
        if (_push > 0f) PushPaws();
    }

    /// <summary>The longest a leg's bones were stretched to reach the floor (1: not at all), for checking.</summary>
    private float _stretch;

    private void Leg(in Gait g, float phase, bool front, string side, float sign, float? leap = null)
    {
        phase = Mathf.PosMod(phase, 1f);
        string upper = (front ? "arm." : "thigh.") + side, lower = (front ? "forearm." : "shin.") + side;
        string paw = (front ? "hand." : "foot.") + side;
        var (travel, lift, pitch) = PawPath(g, phase, front, lead: sign < 0f);

        // The paw's sole touches the floor with a round heel and round toes (side view: height, forward,
        // from the paw's joint). Tilted, it rolls on one of them; the joint goes where that puts it.
        var rest = Rest(paw);
        float size = Face[front ? "handSize" : "footSize"], longer = Face[front ? "handLength" : "footLength"];
        var heel = front ? new Vector2(0.7f * size, 2.9f) : new Vector2(0.7f * size, -3.7f);
        var toes = front ? new Vector2(0.6f * size, 4.1f + longer) : new Vector2(0.6f * size, -2.4f + longer);
        float heelRadius = heel.X, toeRadius = toes.X; // the sole is cut flat at the floor
        var joint = new Vector2(rest.Y, rest.Z);
        float turn = Mathf.DegToRad(pitch);
        var turnedHeel = (heel - joint).Rotated(turn);
        var turnedToes = (toes - joint).Rotated(turn);
        float height = lift + Mathf.Max(heelRadius - turnedHeel.X, toeRadius - turnedToes.X);
        float forward = travel + (turn >= 0f
            ? toes.Y + toeRadius * turn - turnedToes.Y
            : heel.Y + heelRadius * turn - turnedHeel.Y);
        var target = new Vector3(rest.X + (front ? g.Out.X : g.Out.Y) * sign, height, forward);
        int leg = (front ? 1 : 0) + (sign < 0f ? 2 : 0);
        if (!front) target += PushStep(right: sign < 0f);
        _pawWas[leg] = target;
        // In the air: how far on over the floor it comes down, the body going on meanwhile.
        _pawAhead[leg] = phase < g.Duty || g.Going <= 0f ? 0f
            : Mathf.Max(0.01f, (front ? g.Reach.X : g.Reach.Y) + g.Sweep * 0.5f - travel + g.Sweep / g.Duty * (1f - phase));
        target += _slip[leg]; // turning: where the turn has left it
        if (leap is { } s) target += LeapPaw(s, front);


        // The shoulder blade slides along the chest with its leg, as a cat's does, and rides up over the
        // back while the leg carries the weight; the hip slides hardly, and rises a little.
        float carry = phase < g.Duty
            ? Mathf.Sin(Mathf.Pi * phase / g.Duty)
            : -0.4f * Mathf.Sin(Mathf.Pi * (phase - g.Duty) / (1f - g.Duty));
        Move(upper, new(0f, carry * (front ? g.Scapula : g.Hike),
            (travel - (front ? g.Reach.X : g.Reach.Y)) * (front ? 0.22f : 0.08f)));
        var top = _skeleton.GetBoneGlobalPose(B(upper)).Origin / PaperMesh.Cm;

        // Two bones from the joint at the body to the paw: elbows bend back, knees forward.
        var first = Rest(lower) - Rest(upper);
        var second = rest - Rest(lower);
        float a = first.Length(), b = second.Length();
        var way = target - top;
        float distance = way.Length();
        float stretch = Mathf.Max(1f, distance / ((a + b) * 0.9995f));
        _stretch = Mathf.Max(_stretch, stretch);
        (a, b) = (a * stretch, b * stretch);
        var along = way / distance;
        float reach = (a * a - b * b + distance * distance) / (2f * distance);
        float bend = Mathf.Sqrt(Mathf.Max(0f, a * a - reach * reach));
        var side3 = front ? Vector3.Forward : Vector3.Back; // Godot's forward is the cat's back
        var pole = (side3 - along * side3.Dot(along)).Normalized();
        var middle = top + along * reach + pole * bend;

        Aim(upper, first, middle - top);
        Move(lower, first * (stretch - 1f));
        Aim(lower, second, target - middle);
        Move(paw, second * (stretch - 1f));
        Level(paw, Euler(pitch, 0f, 0f));

        // Coming to a stop, the last of the step melts into the standing pose's own legs.
        float own = (1f - Mathf.SmoothStep(0f, 0.15f, g.Going)) * (1f - Mathf.SmoothStep(0f, 0.3f, _push));
        if (own <= 0f) return;
        foreach (var bone in new[] { upper, lower, paw })
        {
            int i = B(bone);
            _skeleton.SetBonePoseRotation(i, _skeleton.GetBonePoseRotation(i).Slerp(Quaternion.Identity, own));
        }
    }

    /// <summary>
    /// Where a paw is at a point of its own cycle (0: it lands): how far forward of its standing place,
    /// how high, and how tilted (degrees, positive: heel up).
    /// </summary>
    private static (float Travel, float Lift, float Pitch) PawPath(in Gait g, float phase, bool front, bool lead = false)
    {
        var more = !lead ? Vector2.Zero : front ? g.Lead : g.HindLead; // the leading paw, on the right
        float reach = (front ? g.Reach.X : g.Reach.Y) + more.X, half = g.Sweep * 0.5f;
        float push = g.Roll.X, hang = g.Roll.Y, toesUp = -g.Roll.X * 0.25f;
        if (phase < g.Duty)
        {
            float s = phase / g.Duty;
            float pitch = toesUp * (1f - Mathf.SmoothStep(0f, 0.18f, s)) + push * Mathf.SmoothStep(0.6f, 1f, s);
            return (reach + half - g.Sweep * s, 0f, pitch);
        }

        // In the air: it trails a moment, swings through, and is already coming back as it lands.
        float u = (phase - g.Duty) / (1f - g.Duty);
        float speed = -Mathf.Min((1f - g.Duty) / g.Duty, 0.7f) * g.Sweep;
        float u2 = u * u, u3 = u2 * u;
        float travel = -half * (2f * u3 - 3f * u2 + 1f) + speed * (u3 - 2f * u2 + u)
            + half * (3f * u2 - 2f * u3) + speed * (u3 - u2);
        // (At the very end the sine may come out a hair below nothing: its power would be no number, and the leg lost.)
        float lift = ((front ? g.Lift.X : g.Lift.Y) + more.Y) * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pi * Mathf.Pow(u, 0.9f))), 1.2f);
        float tilt = u < 0.3f
            ? Mathf.Lerp(push, hang, Mathf.SmoothStep(0f, 0.3f, u))
            : Mathf.Lerp(hang, toesUp, Mathf.SmoothStep(0.3f, 0.95f, u));
        return (reach + travel, lift, tilt);
    }

    private static readonly (string Upper, string Lower, string Paw)[] Legs =
    [
        ("thigh.L", "shin.L", "foot.L"), ("arm.L", "forearm.L", "hand.L"),
        ("thigh.R", "shin.R", "foot.R"), ("arm.R", "forearm.R", "hand.R"),
    ];

    // Each paw's place and turn (model axes) in the pose being left and in the one gone to.
    private readonly (Vector3 At, Quaternion Turn)[] _fromPaws = new (Vector3, Quaternion)[4];
    private readonly (Vector3 At, Quaternion Turn)[] _toPaws = new (Vector3, Quaternion)[4];

    private void ReadPaws((Vector3, Quaternion)[] paws)
    {
        for (int i = 0; i < 4; i++)
        {
            var pose = _skeleton.GetBoneGlobalPose(B(Legs[i].Paw));
            paws[i] = (pose.Origin, pose.Basis.GetRotationQuaternion());
        }
    }

    /// <summary>
    /// Puts the paws back where they belong while the cat changes pose (never in a pose at rest): straight
    /// from their place in one pose to their place in the other, the legs bending to suit. Without it,
    /// turning every joint halfway would push the paws through the floor.
    /// </summary>
    private void HoldPaws(float share)
    {
        for (int i = 0; i < 4; i++)
            PlacePaw(i, _fromPaws[i].At.Lerp(_toPaws[i].At, share), _fromPaws[i].Turn.Slerp(_toPaws[i].Turn, share));
    }

    /// <summary>Moves a paw to a place and turn (model axes), its leg bending the way it bends now.</summary>
    private void PlacePaw(int i, Vector3 target, Quaternion turn, bool steady = false, Quaternion? body = null)
    {
        {
            var (upper, lower, paw) = Legs[i];
            var top = _skeleton.GetBoneGlobalPose(B(upper));
            var middle = _skeleton.GetBoneGlobalPose(B(lower));
            var end = _skeleton.GetBoneGlobalPose(B(paw)).Origin;
            var (first, second, way) = (middle.Origin - top.Origin, end - middle.Origin, target - top.Origin);
            float a = first.Length(), b = second.Length(), distance = way.Length();
            float stretch = Mathf.Max(1f, distance / (a + b));
            if (steady)
            {
                // Soft reach: the last tenth of the leg's length is taken up gently, so the elbow eases
                // straight instead of snapping, and a paw asked a little beyond lengthens the leg only
                // as much as it must.
                float full = a + b, easy = 0.9f * full, soft = full - easy;
                float reached = distance <= easy ? distance : easy + soft * (1f - Mathf.Exp(-(distance - easy) / soft));
                // Only as the paw leaves its place: where it stands, the leg is exactly as posed.
                float away = Mathf.SmoothStep(0f, 1f, (target - end).Length() / (1.5f * PaperMesh.Cm));
                stretch = Mathf.Lerp(stretch, distance / reached, away);
            }
            (a, b) = (a * stretch, b * stretch);
            var along = way / distance;
            float reach = Mathf.Clamp((a * a - b * b + distance * distance) / (2f * distance), -a, a);
            var pole = first - along * first.Dot(along); // bends the way it bends now
            if (steady)
            {
                // A cat's elbow bends back and its knee forward, whatever the paw does. Only while the
                // leg is all but straight (as standing) does it keep the posed bend, so the pose it
                // starts and ends in is exact; it turns the cat's way before it shows, never flipping.
                var side = i is 1 or 3 ? Vector3.Forward : Vector3.Back; // Godot's forward is the cat's back
                // Back and forward are the body's own, when it is tilted far (rearing up a wall).
                if (body is { } tilt) side = tilt * side;
                side -= along * side.Dot(along);
                float bent = Mathf.Sqrt(Mathf.Max(0f, a * a - reach * reach));
                float turnTo = Mathf.SmoothStep(0.05f * PaperMesh.Cm, 0.25f * PaperMesh.Cm, bent);
                // It turns round the leg, through the outside (away from the body), never across.
                var u = side.Normalized();
                var w = along.Cross(u);
                if (w.Dot(top.Origin with { Y = 0f, Z = 0f }) < 0f) w = -w; // outward
                // The standing front leg is all but straight, with the slightest bend forward: from
                // there the elbow comes round the outside to the back. (Which way a straight leg
                // bends cannot be read from it frame by frame: it would flicker.)
                float from = i is 1 or 3 ? Mathf.Pi : 0f;
                float angle = from * (1f - turnTo);
                if (turnTo > 0f) pole = u * Mathf.Cos(angle) + w * Mathf.Sin(angle);
            }
            var knee = top.Origin + along * reach
                + (pole.Length() > 1e-6f ? pole.Normalized() * Mathf.Sqrt(Mathf.Max(0f, a * a - reach * reach)) : Vector3.Zero);

            var lowerTurn = middle.Basis.GetRotationQuaternion();
            Level(upper, new Quaternion(first.Normalized(), (knee - top.Origin).Normalized()) * top.Basis.GetRotationQuaternion());
            Level(lower, new Quaternion(second.Normalized(), (target - knee).Normalized()) * lowerTurn);
            if (stretch > 1f)
                foreach (var bone in new[] { B(lower), B(paw) })
                    _skeleton.SetBonePosePosition(bone, _skeleton.GetBonePosePosition(bone) * stretch);
            Level(paw, turn);
        }
    }

    private void Pose(string bone, Quaternion turn) => _skeleton.SetBonePoseRotation(B(bone), turn);

    /// <summary>Shifts a joint from its rest place (cm, in its parent's axes).</summary>
    private void Move(string bone, Vector3 offset)
    {
        int i = B(bone);
        _skeleton.SetBonePosePosition(i, _skeleton.GetBoneRest(i).Origin + offset * PaperMesh.Cm);
    }

    /// <summary>Turns a bone against the model's own axes, whatever its parents do.</summary>
    private void Level(string bone, Quaternion wanted)
    {
        int i = B(bone);
        var parent = _skeleton.GetBoneGlobalPose(_skeleton.GetBoneParent(i)).Basis.GetRotationQuaternion();
        _skeleton.SetBonePoseRotation(i, (parent.Inverse() * wanted).Normalized());
    }

    /// <summary>Turns a bone so that what lay along <paramref name="rest"/> lies along <paramref name="wanted"/>.</summary>
    private void Aim(string bone, Vector3 rest, Vector3 wanted) =>
        Level(bone, new Quaternion(rest.Normalized(), wanted.Normalized()));

    /// <summary>
    /// For checking the gaits: over one cycle of each, the lowest point of every paw while it should be
    /// on the floor and while it is in the air (cm), and how far the leg bones had to stretch.
    /// </summary>
    public string CheckGaits()
    {
        var text = new System.Text.StringBuilder();
        foreach (var (name, gait) in new[] { ("still", Gait.Still), ("walk", Gait.Walk), ("trot", Gait.Trot), ("run", Run()),
            ("still-walk", Gait.Mix(Gait.Still, Gait.Walk, 0.5f)), ("walk-trot", Gait.Mix(Gait.Walk, Gait.Trot, 0.5f)),
            ("walk-run", Gait.Mix(Gait.Walk, Gait.Run, 0.5f)), ("trot-run", Gait.Mix(Gait.Trot, Gait.Run, 0.5f)) })
        {
            _stretch = 0f;
            text.Append($"{name}: {gait.Speed:0} cm/s\n");
            string[] paws = ["foot.L", "hand.L", "foot.R", "hand.R"];
            for (int p = 0; p < 4; p++)
            {
                float downLow = 99f, downHigh = -99f, airLow = 99f, airHigh = -99f;
                for (int k = 0; k < 60; k++)
                {
                    PoseGait(gait, k / 60f);
                    float low = Lowest(B(paws[p]));
                    if (Mathf.PosMod(k / 60f - gait.Lands[p], 1f) < gait.Duty)
                        (downLow, downHigh) = (Mathf.Min(downLow, low), Mathf.Max(downHigh, low));
                    else (airLow, airHigh) = (Mathf.Min(airLow, low), Mathf.Max(airHigh, low));
                }
                text.Append($"  {paws[p]}  floor {downLow:0.00}..{downHigh:0.00}  air {airLow:0.00}..{airHigh:0.00}\n");
            }
            text.Append($"  stretch {_stretch:0.000}\n");
        }

        // Sitting down and getting up: the lowest point of the whole cat on the way.
        var (pose, gait0) = (_pose, _gait);
        foreach (var (from, to) in new[] { (CatPose.Standing, CatPose.Sitting), (CatPose.Sitting, CatPose.Standing) })
        {
            Transition(from);
            _blend = 1f;
            Transition(to);
            text.Append($"{from.Name} > {to.Name}:");
            for (int k = 0; k <= 10; k++)
            {
                _blend = k / 10f;
                _Process(0.0);
                float low = float.MaxValue;
                string which = "";
                foreach (var (name, _, _) in Bones)
                    if (Lowest(B(name)) is var l && l < low) (low, which) = (l, name);
                text.Append($"  {low:0.00} {which}");
            }
            text.Append('\n');
        }
        Transition(pose, gait0);
        _blend = 1f;
        return text.ToString();
    }

    private float Lowest(int bone)
    {
        float low = float.MaxValue;
        var to = _skeleton.GetBoneGlobalPose(bone) * _skeleton.GetBoneGlobalRest(bone).AffineInverse();
        foreach (var (position, owner) in _paper!.Points())
            if (owner == bone) low = Mathf.Min(low, (to * position).Y / PaperMesh.Cm);
        return low;
    }
}
