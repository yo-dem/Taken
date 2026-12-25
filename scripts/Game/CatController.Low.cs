using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// Staying low, by its own will and anywhere: the low key and, standing still, it sits; going, or as soon as it goes,
/// it creeps flat to the floor, whichever way it is steered, and lies there when let go of. The key again, Space or the
/// paw key, and it is up. Low, it stops at edges and walls, and neither pushes nor climbs.
/// </summary>
public partial class CatController
{
    private bool _low;
    private float _upFor;   // getting up off its belly: no turning about, nor a jump, until it is on its legs
    private bool _leapUp;   // Space pressed while flat: it jumps then

    /// <summary>
    /// The low key. Sitting or curled up, it stands. In a jump, a turn or a passage it does nothing.
    /// </summary>
    public void Sit()
    {
        if (Cat.Jumping || _jumped || Cat.Turning || _turned || Crawling is not null || _backing || _bed is not null || _batting) return;
        if (Cat.CurrentPose != CatPose.Standing)
        {
            (_sitWanted, _low) = (false, false);
            Idle.Wake();
            Cat.Transition(CatPose.Standing, Gait.Still, 0.8f);
            _rung = 0;
            return;
        }
        Idle.Wake(); // a gesture under way stops
        _low = !_low;
        // Standing there it sits; going, down it goes as it is.
        _sitWanted = _low && !_held;
        if (!_sitWanted) _rung = -1;
        _upFor = _low ? 0f : 0.3f;
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"LOW {_time:0.00}s {_low} sits={_sitWanted} at={GlobalPosition}");
    }

    /// <summary>What being low makes of the controls.</summary>
    private void StayLow(float dt, Vector2 way, ref int rung, ref bool leap)
    {
        if (_sitWanted && (leap || way.LengthSquared() > 0.01f)) _sitWanted = false; // off before it sat: creeping
        if (_upFor > 0f)
        {
            _upFor -= dt;
            _leapUp |= leap;
            leap = _upFor <= 0f && _leapUp;
            if (_upFor <= 0f) _leapUp = false;
            return;
        }
        if (!_low) return;
        if (leap && Crawling is null)
        {
            bool flat = Cat.CurrentPose == CatPose.Standing;
            (_low, _rung) = (false, flat ? -1 : _rung);
            if (flat) (leap, _leapUp, _upFor) = (false, true, 0.3f);
            return;
        }
        rung = Mathf.Min(rung, 1);
    }

    /// <summary>Creeping, or lying there; sitting, it goes on sitting until it is to go.</summary>
    private void GoLow(int rung)
    {
        if (Cat.CurrentPose == CatPose.Standing) Cat.SlowTo(rung > 0 ? Gait.Crawl : Gait.Lie, 0.35f + 0.4f * Cat.Speed);
        else if (rung > 0) Cat.Transition(CatPose.Standing, Gait.Crawl, 0.4f);
    }
}
