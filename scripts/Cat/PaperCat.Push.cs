using Godot;

namespace Taken.Cat;

/// <summary>
/// Pushing something along: up on its hind legs, leaning on it, both front paws flat against its face,
/// the hind legs going on with the gait. Laid over the gait; whoever moves the cat says how much of it
/// shows, and how far ahead the face is.
/// </summary>
public partial class PaperCat
{
    /// <summary>How near the face it stands, pushing (metres, from its middle): nearer than on all fours.</summary>
    public const float PushNear = 0.1f;

    private const float PushRear = 40f, PushDown = 1.2f, PushLean = 2.7f; // nose up (degrees); the hips lower, and ahead (cm)

    private float _push, _pushFace;   // how much shows (0 to 1); the face ahead (cm)
    private float _pushOff, _pushBack; // coming down off it: how far through (0 to 1), how far back it steps (cm)

    /// <summary>
    /// Pushing, a share from 0 (on all fours) to 1; the face <paramref name="face"/> metres ahead. Coming
    /// down off it (<paramref name="back"/> metres to step back) its hind paws step back one after the other.
    /// </summary>
    public void PushOn(float share, float face, float back = 0f)
    {
        _push = share;
        _pushFace = face / PaperMesh.Cm;
        _pushBack = back / PaperMesh.Cm;
        _pushOff = back > 0f ? 1f - share : 0f;
    }

    /// <summary>How far back it has gone, coming down (a share of the whole).</summary>
    public static float PushGone(float share) => Mathf.SmoothStep(0f, 1f, 1f - share);

    private float PushShown => Mathf.SmoothStep(0f, 1f, _push);

    /// <summary>The body reared up, turning on its hips, over the gait's own pose.</summary>
    private void PushBody()
    {
        float p = PushShown;
        int hips = B("hips");
        _skeleton.SetBonePosePosition(hips, _skeleton.GetBonePosePosition(hips) + new Vector3(0f, -PushDown, PushLean) * p * PaperMesh.Cm);
        // The hind legs go on under it, but the body is held firm: hardly any of the gait's swing in it.
        foreach (int b in new[] { hips, B("spine") })
            _skeleton.SetBonePoseRotation(b, Quaternion.Identity.Slerp(_skeleton.GetBonePoseRotation(b), 1f - 0.75f * p));
        _skeleton.SetBonePoseRotation(hips, Euler(-PushRear * p, 0f, 0f) * _skeleton.GetBonePoseRotation(hips));
        void Turn(string bone, float x) => _skeleton.SetBonePoseRotation(B(bone), Euler(x * p, 0f, 0f) * _skeleton.GetBonePoseRotation(B(bone)));
        // Its chest drawn in: seen from the side, bulging out under its arms it looked puffed up.
        var chest = new Vector3(0f, 2f, -0.4f) * p;
        Move("breast", chest);
        Move("breast.low", chest);
        Turn("neck", -4f);
        Turn("head", 16f); // looking up over its paws
        Turn("tail.0", 20f);
    }

    /// <summary>Where a hind paw is while it steps back: where it stood, the body going back from over it, then after it.</summary>
    private Vector3 PushStep(bool right)
    {
        if (_pushOff <= 0f) return Vector3.Zero;
        float u = Mathf.Clamp((_pushOff - (right ? 0.5f : 0.1f)) / 0.4f, 0f, 1f);
        return new Vector3(0f, 0.9f * Mathf.Sin(Mathf.Pi * u), _pushBack * (PushGone(_push) - Mathf.SmoothStep(0f, 1f, u)));
    }

    /// <summary>The front paws, from where the gait has them up onto the face, the right a little after the left.</summary>
    private void PushPaws()
    {
        var body = _skeleton.GetBoneGlobalPose(B("spine")).Basis.GetRotationQuaternion();
        foreach (int i in new[] { 1, 3 })
        {
            var (upper, lower, paw) = Legs[i];
            bool right = i == 3;
            float u = Mathf.SmoothStep(right ? 0.15f : 0f, right ? 1f : 0.93f, _push);
            var was = _skeleton.GetBoneGlobalPose(B(paw)).Basis.GetRotationQuaternion();
            int arm = B(upper); // its shoulder blade at rest: it does not walk
            _skeleton.SetBonePosePosition(arm, _skeleton.GetBonePosePosition(arm).Lerp(_skeleton.GetBoneRest(arm).Origin, u));
            Move(lower, Vector3.Zero); // no longer drawn out to reach the floor
            Move(paw, Vector3.Zero);
            var rest = Rest(paw);
            var on = new Vector3(rest.X * 0.95f, right ? 11.7f : 11f, _pushFace - rest.Y);
            var target = _pawWas[i].Lerp(on, u) + new Vector3(0f, 1f, -0.6f) * Mathf.Sin(Mathf.Pi * u);
            var root = _skeleton.GetBoneGlobalPose(B(upper)).Origin / PaperMesh.Cm;
            var way = target - root;
            if (way.Length() is var most && most > 5.9f && u < 1f) target = root + way.Normalized() * Mathf.Lerp(5.9f, most, Mathf.SmoothStep(0.9f, 1f, u)); // once on it, they do not move from there
            PlacePaw(i, target * PaperMesh.Cm, was.Slerp(Euler(-84f, 0f, 0f), u), steady: true, body: body);
            // The chest stays the body's, drawn in, whatever the arm does.
            int breast = B("breast");
            var chest = _skeleton.GetBoneGlobalPose(breast) * _skeleton.GetBoneGlobalRest(breast).AffineInverse();
            foreach (var (bone, holds) in new[] { (B(right ? "pec.R" : "pec.L"), arm), (B(right ? "pecs.R" : "pecs.L"), B(lower)) })
            {
                var from = _skeleton.GetBoneRest(bone);
                var to = _skeleton.GetBoneGlobalPose(holds).AffineInverse() * chest * _skeleton.GetBoneGlobalRest(bone);
                _skeleton.SetBonePosePosition(bone, from.Origin.Lerp(to.Origin, PushShown));
                _skeleton.SetBonePoseRotation(bone, from.Basis.GetRotationQuaternion().Slerp(to.Basis.GetRotationQuaternion(), PushShown));
            }
        }
    }
}
