using Godot;

namespace Taken.Cat;

/// <summary>
/// Where the cat looks, when something outside it says so (in the game, the way the player looks or
/// steers). The head turns there first, the neck under it a little after, as far as a cat's neck goes;
/// the legs are left where they are. Unset, nothing changes: the viewer's poses stay as they were.
/// </summary>
public partial class PaperCat
{
    /// <summary>The way to look, as a turn round the world's up axis (radians), or null.</summary>
    public float? LookYaw;

    /// <summary>How far up (positive) or down to look, in degrees.</summary>
    public float LookPitch;

    /// <summary>It looks that way sitting too (else only on its legs).</summary>
    public bool LooksSitting;

    private float _lookYaw, _lookPitch, _neckYaw; // degrees, smoothed, against the body

    private void Look(Quaternion[] extra, float dt)
    {
        float want = 0f, wantPitch = 0f;
        if (LookYaw is { } yaw && (_pose == CatPose.Standing || (LooksSitting && _pose == CatPose.Sitting)))
        {
            float rel = Mathf.RadToDeg(Mathf.AngleDifference(GlobalRotation.Y, yaw));
            float most = Mathf.Lerp(75f, 35f, _gait.Going); // on the move it keeps to the way ahead
            // Behind it, it cannot turn its head that far: it gives up and looks ahead again, rather
            // than snapping from one shoulder to the other as the way to look goes round its back.
            float behind = Mathf.SmoothStep(150f, 105f, Mathf.Abs(rel));
            want = Mathf.Clamp(rel, -most, most) * behind * (1f - GestureShare);
            wantPitch = Mathf.Clamp(LookPitch, -15f, 20f) * (1f - 0.6f * _gait.Going) * (1f - GestureShare);
        }
        // The head gets there quickly, the neck follows it.
        _lookYaw += (want - _lookYaw) * (1f - Mathf.Exp(-dt * 7f));
        _neckYaw += (_lookYaw - _neckYaw) * (1f - Mathf.Exp(-dt * 3.5f));
        _lookPitch += (wantPitch - _lookPitch) * (1f - Mathf.Exp(-dt * 5f));
        if (Mathf.Abs(_lookYaw) + Mathf.Abs(_neckYaw) + Mathf.Abs(_lookPitch) < 1e-3f) return;
        Add(extra, "neck", Euler(-_lookPitch * 0.35f, _neckYaw * 0.45f, 0f));
        Add(extra, "head", Euler(-_lookPitch * 0.65f, _lookYaw - _neckYaw * 0.45f, -_lookYaw * 0.12f));
    }

    /// <summary>How much of the head the look has: the idle glances give way to it.</summary>
    private float Looking => Mathf.Clamp(Mathf.Abs(_lookYaw) / 15f, 0f, 1f);
}
