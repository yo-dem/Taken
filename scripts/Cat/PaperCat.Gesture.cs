using Godot;

namespace Taken.Cat;

/// <summary>
/// Gestures played over a pose: the body bent and turned from the pose, the paws moved from their
/// places in it (or kept there), the legs worked out between. When the gesture ends nothing of it is
/// left: the pose is exactly as it was.
/// </summary>
public partial class PaperCat
{
    private Gesture? _gesture, _waiting;
    private float _gestureTime, _gestureShut;

    /// <summary>For checking: holds the gesture at this share (0 to 1) of its length.</summary>
    public float? HoldGesture;

    /// <summary>True from when a gesture is asked for until it has ended.</summary>
    public bool Gesturing => _gesture is not null || _waiting is not null;

    /// <summary>How long the gesture under way has been going (seconds); -1 with none begun.</summary>
    public float GestureAt => _gesture is null ? -1f : _gestureTime;

    /// <summary>
    /// Does a gesture: first goes to its pose, or stops walking, if need be. Asked while another plays,
    /// it is ignored.
    /// </summary>
    public void Play(Gesture gesture)
    {
        if (Gesturing) return;
        var pose = gesture.Pose ?? (_pose == CatPose.Sitting ? CatPose.Sitting : CatPose.Standing);
        if (_pose != pose || _toGait.Going > 0f || _toPosition.Length == 0) Transition(pose);
        _waiting = gesture;
    }

    /// <summary>How much a gesture is under way (0 to 1), to quiet the idle glances meanwhile.</summary>
    private float GestureShare => _gesture is null ? 0f
        : Mathf.Min(1f, Mathf.Min(_gestureTime, _gesture.Length - _gestureTime) / 0.3f);

    /// <summary>Called every frame once the pose is set: starts, moves on and lays on the gesture.</summary>
    private void StepGesture(float dt)
    {
        _gestureShut = 0f;
        _tuning = Mathf.Max(0f, _tuning - dt);
        if (_waiting is not null && _blend >= 1f && !OnTheWay && _gait.Going <= 0f)
            (_gesture, _waiting, _gestureTime) = (_waiting, null, 0f);
        if (_gesture is null) return;
        var g = Now(_gesture);
        _gestureTime = HoldGesture is { } hold ? hold * g.Length : _gestureTime + dt;
        // Being tuned: it goes round the middle of the gesture instead of finishing it.
        if (_tuning > 0f && g.LoopTo > g.LoopFrom && _gestureTime > g.LoopTo)
            _gestureTime = g.LoopFrom + (_gestureTime - g.LoopTo);
        if (_gestureTime >= g.Length && HoldGesture is null)
        {
            _gesture = null;
            return;
        }
        PoseGesture(g, g.At(_gestureTime), _gestureTime);
    }

    /// <summary>
    /// Stops what it is doing, gently: a gesture under way eases back to the pose in a moment from
    /// wherever it has got to, and one waiting to start is let go.
    /// </summary>
    public void Interrupt(float seconds = 0.3f)
    {
        _waiting = null;
        if (_gesture is null || HoldGesture is not null) return;
        var g = Now(_gesture);
        if (_gestureTime >= g.Length - seconds) return; // nearly done anyway
        var from = GestureKey.From(g.At(_gestureTime).Numbers());
        from.At = _gestureTime;
        // Same time running on, so the licking strokes and waggles carry on smoothly as they fade.
        _gesture = g with { Name = g.Name, Keys = [from, new GestureKey(_gestureTime + seconds)], LoopFrom = 0f, LoopTo = 0f };
    }

    /// <summary>A gesture as it is now: the lick is read from its sliders, the others are fixed.</summary>
    private Gesture Now(Gesture g) =>
        ReferenceEquals(g, Gesture.Lick) ? Gesture.LickOf(Face)
        : ReferenceEquals(g, Gesture.LickLeft) ? Gesture.LickOf(Face, left: true)
        : ReferenceEquals(g, Gesture.Wash) ? Gesture.WashOf(Face)
        : ReferenceEquals(g, Gesture.WashLeft) ? Gesture.WashOf(Face, left: true)
        : g;

    private float _tuning;

    /// <summary>
    /// A slider of the lick moved: lick (sitting down first if need be), and keep licking while the
    /// sliders keep moving.
    /// </summary>
    public void TuneLick()
    {
        _tuning = 1.5f;
        if (!Gesturing) Play(Gesture.Lick);
    }

    private void PoseGesture(Gesture g, GestureKey k, float t, bool reared = false)
    {
        var home = new (Vector3 At, Quaternion Turn)[4];
        ReadPaws(home);

        // The body, from the hips up.
        int hips = B("hips");
        _skeleton.SetBonePosePosition(hips, _skeleton.GetBonePosePosition(hips) + k.Lift * PaperMesh.Cm);
        float wiggle = k.Wiggle * Mathf.Sin(t * Mathf.Tau * 4.5f);
        float lick = k.Lick * Mathf.Sin(t * Mathf.Tau * g.LickRate);
        Bend("hips", k.Pelvis + new Vector3(0f, 7f * wiggle, 0f));
        Bend("spine", k.Chest + new Vector3(0f, -4f * wiggle, 0f));
        Bend("neck", k.Neck);
        Bend("head", k.Head);
        // The paw is held at the mouth as the head is between strokes: the head's stroke goes over it.
        var head = _skeleton.GetBoneGlobalPose(B("head"));
        Bend("head", new Vector3(lick, 0f, 0f));
        for (int i = 0; i < 4; i++) Bend("tail." + i, k.Tail * 0.25f + new Vector3(0f, -5f * wiggle, 0f));
        foreach (var (ear, sign) in new[] { ("ear.L", 1f), ("ear.R", -1f) })
        {
            int e = B(ear);
            _skeleton.SetBonePoseRotation(e, _skeleton.GetBonePoseRotation(e) * Euler(k.Ears.X, k.Ears.Y * sign + k.Ears.Z, 0f));
        }

        // The mouth, for a paw brought to it: the paw held a little in front, the pad toward the face.
        var mouth = HeadCentre + new Vector3(0f, Face["noseHeight"] - 1.1f, Face["faceDepth"] * 0.95f + Face["muzzle"] * 0.7f);
        // Its own stroke, up and down along the face, a little behind the head's: tongue on paw.
        float rubbing = g.Stroke > 0f ? k.Lick / g.Stroke : 0f;
        float rub = g.PawRub * rubbing * Mathf.Sin(t * Mathf.Tau * g.LickRate - Mathf.DegToRad(g.PawShift));
        var atMouth = head * ((mouth - HeadRest + g.MouthHold + k.Rub + new Vector3(0f, rub, 0f)) * PaperMesh.Cm);

        Quaternion? tilt = reared ? _skeleton.GetBoneGlobalPose(hips).Basis.GetRotationQuaternion() : null;
        for (int i = 0; i < 4; i++)
        {
            var target = home[i].At + k.Paw[i] * PaperMesh.Cm;
            target = target.Lerp(atMouth + k.Paw[i] * PaperMesh.Cm, k.Mouth[i]);
            var turn = Quaternion.FromEuler(k.Turn[i] * (Mathf.Pi / 180f)) * home[i].Turn;
            PlacePaw(i, target, turn.Normalized(), g.Steady, tilt);
        }
        _gestureShut = k.Shut;
    }

    /// <summary>Turns a bone further, about the model's own axes, from where it is.</summary>
    private void Bend(string bone, Vector3 degrees)
    {
        if (degrees == Vector3.Zero) return;
        int i = B(bone);
        var parent = _skeleton.GetBoneGlobalPose(_skeleton.GetBoneParent(i)).Basis.GetRotationQuaternion();
        var turn = Quaternion.FromEuler(degrees * (Mathf.Pi / 180f));
        _skeleton.SetBonePoseRotation(i, (parent.Inverse() * turn * parent * _skeleton.GetBonePoseRotation(i)).Normalized());
    }

    /// <summary>
    /// For checking the gestures: over each, the lowest point of each paw and of the whole cat (cm),
    /// so a paw that should stay planted can be seen to.
    /// </summary>
    public string CheckGestures()
    {
        var text = new System.Text.StringBuilder();
        var (pose, idle) = (_pose, Idle);
        Idle = false;
        string[] paws = ["foot.L", "hand.L", "foot.R", "hand.R"];
        foreach (var g in Gesture.All)
        {
            Transition(g.Pose ?? CatPose.Standing);
            _blend = 1f;
            _gesture = g;
            text.Append($"{g.Name}:");
            for (int s = 0; s <= 20; s++)
            {
                HoldGesture = s / 20f;
                _gesture = g;
                _Process(0.0);
                float low = float.MaxValue;
                foreach (var (name, _, _) in Bones) low = Mathf.Min(low, Lowest(B(name)));
                text.Append($"\n  {s / 20f * g.Length:0.00}s  all {low:0.00}  ");
                foreach (var paw in paws) text.Append($" {paw} {Lowest(B(paw)):0.00}");
            }
            text.Append('\n');
        }
        (_gesture, HoldGesture, Idle) = (null, null, idle);
        Transition(pose);
        _blend = 1f;
        return text.ToString();
    }
}
