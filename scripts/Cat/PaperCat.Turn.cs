using Godot;

namespace Taken.Cat;

/// <summary>
/// Turning. The gait's paw paths assume the body goes straight ahead; when the cat turns, its body
/// turns over the paws that are down, and those stay where they are on the floor: each carries an
/// offset from its straight path, grown by every turn of the body while it is down and let go
/// again while it swings through the air to its next step. The body bends into the curve, head first.
/// </summary>
public partial class PaperCat
{
    private float _yawWas = float.NaN, _turned, _turnRate;
    private readonly Vector3[] _slip = new Vector3[4], _slipLifted = new Vector3[4], _pawWas = new Vector3[4];
    private readonly bool[] _pawDown = new bool[4];

    /// <summary>Called every frame before the legs are placed: how far the cat has turned since the last.</summary>
    private void StepTurn(float dt)
    {
        float yaw = GlobalRotation.Y;
        _turned = float.IsNaN(_yawWas) ? 0f : Mathf.AngleDifference(_yawWas, yaw);
        _yawWas = yaw;
        float rate = dt > 0f ? _turned / dt : 0f;
        _turnRate += (rate - _turnRate) * (1f - Mathf.Exp(-dt * 6f));
        if (Mathf.Abs(_turnRate) < 1e-4f && _turned == 0f) _turnRate = 0f;

        var g = _gait;
        if (_pose != CatPose.Standing || g.Going <= 0f)
        {
            System.Array.Clear(_slip);
            System.Array.Clear(_slipLifted);
            return;
        }
        float[] lands = [g.Lands.X, g.Lands.Y, g.Lands.Z, g.Lands.W];
        var back = Quaternion.FromEuler(new Vector3(0f, -_turned, 0f));
        for (int i = 0; i < 4; i++)
        {
            float phase = Mathf.PosMod(LeapPhase(g, lands[i]) ?? _phase - lands[i], 1f);
            if (phase < g.Duty)
            {
                // Down: the body turned over it, so it is turned back, round the cat's middle.
                _slip[i] = back * (_pawWas[i] + _slip[i]) - _pawWas[i];
                // A paw left far behind by a sharp turn would pull its leg long: past this it pivots.
                if (_slip[i].Length() > MostSlip) _slip[i] = _slip[i].Normalized() * MostSlip;
                _slipLifted[i] = _slip[i];
                _pawDown[i] = true;
            }
            else
            {
                // In the air: the offset fades as it swings, gone before it lands.
                float u = (phase - g.Duty) / (1f - g.Duty);
                _slip[i] = _slipLifted[i] * (1f - Mathf.SmoothStep(0f, 0.8f, u));
                _pawDown[i] = false;
            }
        }
    }

    private const float MostSlip = 1.0f; // cm

    /// <summary>Bent round on itself, to turn where there is hardly room: 1 all the way to its left, -1 to its right.</summary>
    public float Curl;

    /// <summary>How far the body bends into the curve (degrees): spine, neck and head each a part.</summary>
    private float CurveBend => Mathf.RadToDeg(Mathf.Clamp(_turnRate, -2.5f, 2.5f)) * 0.06f + 24f * Curl;
}
