using Godot;

namespace Taken.Cat;

/// <summary>
/// Small steps in the floor (a kerb) under the cat: each paw stands at the height of the floor under it,
/// one, two or three of them higher or lower than the others, and the body follows softly, tipped the way
/// the paws are, the legs bending to make up the rest and the head staying nearly level. Laid over whatever
/// pose the cat is in, last of all; on a level floor nothing is touched.
/// </summary>
public partial class PaperCat
{
    /// <summary>
    /// How high the floor is (world, metres) at a point near the cat's paws, if it is within a small step
    /// of where the cat stands; none otherwise. Given by whoever moves the cat.
    /// </summary>
    public System.Func<Vector3, float?>? Ground;

    /// <summary>Whether the cat has a floor under it; falling, its paws hang as the pose has them.</summary>
    public System.Func<bool>? Grounded;

    private readonly float[] _pawAhead = new float[4]; // how far on each paw in the air will land (cm, over the floor); 0 on the floor
    private readonly float[] _footY = new float[4], _footTo = new float[4]; // each paw's floor (world, metres): now, and going to
    private readonly Vector3[] _footAt = new Vector3[4];     // where each paw was put down
    private readonly bool[] _footDown = new bool[4];
    private float _bodyFront, _bodyHind, _bodyRoll;          // the floor the body follows (world), and its left side over its right
    private float _seat;                                     // 1 sitting or lying, 0 on its legs
    private float _footing;                                  // how much of it all shows, 0 to 1
    private bool _footed;                                    // the skeleton has it on: what it was before is kept here
    private Vector3[] _bareAt = [];
    private Quaternion[] _bareTurn = [];

    /// <summary>For checking: each paw's floor over the cat's own height, the body's pitch and roll (degrees), the longest leg (1: not stretched).</summary>
    public (float[] Paws, float Pitch, float Roll, float Stretch) FootingNow { get; private set; } = (new float[4], 0f, 0f, 1f);

    /// <summary>Takes the footing off again: the skeleton as the pose has it, for whoever reads it next.</summary>
    private void Unfoot()
    {
        if (!_footed) return;
        _footed = false;
        for (int i = 0; i < _bareAt.Length; i++)
        {
            _skeleton.SetBonePosePosition(i, _bareAt[i]);
            _skeleton.SetBonePoseRotation(i, _bareTurn[i]);
        }
    }

    private void Foot(float dt)
    {
        float own = _skeleton.GlobalPosition.Y;
        bool on = Ground is not null && Grounded?.Invoke() != false && !Jumping;
        // Sitting or lying it rests on its rump, not on its legs.
        bool sat = _pose != CatPose.Standing;
        _seat = _footing <= 0f ? (sat ? 1f : 0f) : Mathf.MoveToward(_seat, sat ? 1f : 0f, dt / 0.4f);
        if (_footing <= 0f)
        {
            // Not in use: from here, as if the floor were level.
            for (int i = 0; i < 4; i++) (_footY[i], _footTo[i], _footDown[i]) = (own, own, false);
            (_bodyFront, _bodyHind, _bodyRoll, _bodyGive) = (own, own, 0f, 0f);
        }
        _footing = Mathf.MoveToward(_footing, on ? 1f : 0f, dt / 0.15f);
        if (_footing <= 0f) return;

        var to = _skeleton.GlobalTransform;
        var ahead = to.Basis.Z.Normalized();
        float going = Mathf.Clamp(Speed / 0.9f, 0f, 1f);
        var paws = new (Vector3 At, Quaternion Turn)[4];
        ReadPaws(paws);

        // The floor under a point; level with the cat where there is none near.
        float Floor(Vector3 at) => Ground?.Invoke(at) ?? own;

        float quick = 1f - Mathf.Exp(-dt * Mathf.Lerp(13f, 34f, going));
        float most = 0f;
        for (int i = 0; i < 4; i++)
        {
            bool front = i is 1 or 3;
            var at = to * paws[i].At + ahead * (front ? 0.003f : 0.002f); // the middle of its sole
            float left = _pawAhead[i] * PaperMesh.Cm;
            if (left <= 0f)
            {
                // Down: it stays at the height it was put down at, unless it is moved from there.
                if (!on || !_footDown[i] || Mathf.Abs(_footTo[i] - own) > 0.09f || new Vector2(at.X - _footAt[i].X, at.Z - _footAt[i].Z).Length() > 0.012f)
                {
                    _footTo[i] = Mathf.Max(Floor(at), Floor(at + ahead * 0.01f)); // toes over an edge hold on to it
                    _footAt[i] = at;
                }
            }
            else
            {
                // In the air: over whatever it will pass before it lands, and not down before it is clear.
                float high = Mathf.Max(Floor(at), Floor(at - ahead * 0.015f));
                float far = Mathf.Min(left + 0.01f, 0.03f + 0.09f * Speed);
                for (float d = 0.02f; d < far; d += 0.025f) high = Mathf.Max(high, Floor(at + ahead * d));
                _footTo[i] = Mathf.Max(high, Floor(at + ahead * far));
            }
            _footDown[i] = left <= 0f;
        }
        // Seated, a side of it over a step rests at the height of the other; curled up, all of it.
        var go = new float[4];
        for (int i = 0; i < 4; i++)
            go[i] = _pose == CatPose.Curled ? Mathf.Max(Mathf.Max(_footTo[0], _footTo[1]), Mathf.Max(_footTo[2], _footTo[3]))
                : sat ? Mathf.Max(_footTo[i], _footTo[(i + 2) % 4]) : _footTo[i];
        // All four level with the cat, or all but: level, whatever hair's breadth the body rides at.
        bool level = true;
        for (int i = 0; i < 4; i++) level &= Mathf.Abs(go[i] - own) < 0.004f;
        for (int i = 0; i < 4; i++)
        {
            _footY[i] += ((level ? own : go[i]) - _footY[i]) * quick;
            most = Mathf.Max(most, Mathf.Abs(_footY[i] - own));
        }

        // The body, softly after the paws.
        float soft = 1f - Mathf.Exp(-dt * Mathf.Lerp(8f, 18f, going));
        _bodyFront += ((_footY[1] + _footY[3]) * 0.5f - _bodyFront) * soft;
        _bodyHind += ((_footY[0] + _footY[2]) * 0.5f - _bodyHind) * soft;
        _bodyRoll += ((_footY[0] + _footY[1] - _footY[2] - _footY[3]) * 0.5f - _bodyRoll) * soft;
        most = Mathf.Max(most, Mathf.Max(Mathf.Abs(_bodyFront - own), Mathf.Abs(_bodyHind - own)));
        FootingNow = (new float[4], 0f, 0f, 1f);
        if (most < 0.0003f) { _bodyGive = 0f; return; } // level: the pose as it is

        int n = Bones.Length;
        if (_bareAt.Length != n) (_bareAt, _bareTurn) = (new Vector3[n], new Quaternion[n]);
        for (int i = 0; i < n; i++) (_bareAt[i], _bareTurn[i]) = (_skeleton.GetBonePosePosition(i), _skeleton.GetBonePoseRotation(i));
        _footed = true;

        // Tipped a good part of the way the paws are, not all of it: the legs bend for the rest, so the
        // body sinks a little, or the lower paws would not reach.
        const float Pitched = 0.62f, Rolled = 0.3f;
        float fore = _bodyFront - _bodyHind;
        float pitch = Mathf.Atan(fore * Pitched / (6.3f * PaperMesh.Cm)) * _footing;
        float roll = Mathf.Atan(_bodyRoll * Rolled / (4f * PaperMesh.Cm)) * _footing;
        float sink = (Mathf.Abs(fore) * (1f - Pitched) + Mathf.Abs(_bodyRoll) * (1f - Rolled)) * 0.5f;
        float rise = Mathf.Lerp((_bodyFront + _bodyHind) * 0.5f - sink, _bodyHind, _seat);
        rise = (rise - own) * _footing;

        int hips = B("hips");
        var hipsAt = _skeleton.GetBonePosePosition(hips);
        // Half the tip in the hips, more in the chest: the back curves over the step.
        var tip = Quaternion.FromEuler(new Vector3(-pitch * 0.85f * (1f - _seat), 0f, roll * (1f - _seat)));
        var pivot = new Vector3(0f, hipsAt.Y, 0.15f * PaperMesh.Cm);
        _skeleton.SetBonePosePosition(hips, pivot + tip * (hipsAt - pivot) + Vector3.Up * rise);
        _skeleton.SetBonePoseRotation(hips, (tip * _skeleton.GetBonePoseRotation(hips)).Normalized());
        Tip("spine", -pitch * Mathf.Lerp(0.3f, 0.8f, _seat), 0f);
        Tip("neck", pitch * 0.45f, -roll * 0.4f);
        Tip("head", pitch * 0.4f, -roll * 0.4f);

        // A paw on the floor out of its leg's reach (stepping down in a run): the body gives a little more.
        float Full(int i) => Mathf.Max(1f, LegNow(i)) * ((Rest(Legs[i].Lower) - Rest(Legs[i].Upper)).Length() + (Rest(Legs[i].Paw) - Rest(Legs[i].Lower)).Length()) * PaperMesh.Cm;
        float give = 0f;
        for (int i = 0; i < 4; i++)
        {
            if (!_footDown[i]) continue;
            var way = paws[i].At + Vector3.Up * (_footY[i] - own) * _footing - _skeleton.GetBoneGlobalPose(B(Legs[i].Upper)).Origin;
            float full = Full(i), across = new Vector2(way.X, way.Z).Length();
            float can = Mathf.Sqrt(Mathf.Max(0f, full * full - across * across));
            give = Mathf.Max(give, Mathf.Min(-way.Y - can, 0.03f));
        }
        _bodyGive += (give - _bodyGive) * (1f - Mathf.Exp(-dt * 30f));
        _skeleton.SetBonePosePosition(hips, _skeleton.GetBonePosePosition(hips) + Vector3.Down * _bodyGive * (1f - _seat));

        float longest = 1f;
        var shown = new float[4];
        for (int i = 0; i < 4; i++)
        {
            shown[i] = (_footY[i] - own) * _footing;
            // On its legs both joints bend a cat's way; sitting, the folded hind legs keep the way they are.
            var target = paws[i].At + Vector3.Up * shown[i];
            if (!_footDown[i] || (sat && (i is 1 or 3) && shown[i] < 0f))
            {
                // In the air it only comes down as far as its leg reaches: the rest as the body follows.
                var top = _skeleton.GetBoneGlobalPose(B(Legs[i].Upper)).Origin;
                float full = Full(i), across = new Vector2(target.X - top.X, target.Z - top.Z).Length();
                float low = top.Y - Mathf.Sqrt(Mathf.Max(0f, full * full - across * across));
                if (target.Y < low) target.Y = Mathf.Min(low, paws[i].At.Y + Mathf.Max(0f, shown[i]));
            }
            PlacePaw(i, target, paws[i].Turn, steady: i is 1 or 3 || _pose == CatPose.Standing);
            var (upper, lower, paw) = Legs[i];
            Vector3 a = _skeleton.GetBoneGlobalPose(B(upper)).Origin, b = _skeleton.GetBoneGlobalPose(B(lower)).Origin, c = _skeleton.GetBoneGlobalPose(B(paw)).Origin;
            longest = Mathf.Max(longest, ((b - a).Length() + (c - b).Length()) / ((Rest(lower) - Rest(upper)).Length() + (Rest(paw) - Rest(lower)).Length()) / PaperMesh.Cm);
        }
        FootingNow = (shown, Mathf.RadToDeg(pitch), Mathf.RadToDeg(roll), longest);
    }

    /// <summary>How long the leg is in the pose, footing aside (1: its bones' own length).</summary>
    private float LegNow(int i)
    {
        var (_, lower, paw) = Legs[i];
        return (_bareAt[B(lower)].Length() + _bareAt[B(paw)].Length())
            / ((Rest(lower) - Rest(Legs[i].Upper)).Length() + (Rest(paw) - Rest(lower)).Length()) / PaperMesh.Cm;
    }

    private float _bodyGive;

    private void Tip(string bone, float pitch, float roll)
    {
        int i = B(bone);
        _skeleton.SetBonePoseRotation(i, (_skeleton.GetBonePoseRotation(i) * Quaternion.FromEuler(new Vector3(pitch, 0f, roll))).Normalized());
    }
}
