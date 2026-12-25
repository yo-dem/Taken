using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// Staying low, by its own will and anywhere: the low key and it goes down flat, still or going; it creeps whichever way
/// it is steered, and lies there looking about when let go of. The key again, Space or the paw key, and it is up. Low, it
/// stops at edges and walls, and neither pushes nor climbs.
/// </summary>
public partial class CatController
{
    private bool _low;
    private float _upFor;   // getting up off its belly: no turning about, nor a jump, until it is on its legs
    private bool _leapUp;   // Space pressed while flat: it jumps then

    /// <summary>
    /// The low key: down flat where it is, standing, sitting or on its way; again, and it is up. In a jump, a turn or a
    /// passage it does nothing.
    /// </summary>
    public void Low()
    {
        if (_scuffle is not null) return;
        if (Cat.Jumping || _jumped || Cat.Turning || _turned || Crawling is not null || _backing || _bed is not null || _batting) return;
        EndFond();
        Idle.Wake(); // a gesture under way stops
        _low = !_low;
        if (_low && Cat.CurrentPose != CatPose.Standing) Cat.Transition(CatPose.Standing, Gait.Cower, 0.6f);
        _rung = -1;
        _upFor = _low ? 0f : 0.3f;
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"LOW {_time:0.00}s {_low} at={GlobalPosition}");
    }

    /// <summary>Up on its feet, sitting or curled up.</summary>
    public void Stand()
    {
        if (Cat.CurrentPose == CatPose.Standing) return;
        _low = false;
        Idle.Wake();
        Cat.Transition(CatPose.Standing, Gait.Still, 0.8f);
        _rung = 0;
    }

    /// <summary>What being low makes of the controls.</summary>
    private void StayLow(float dt, Vector2 way, ref int rung, ref bool leap)
    {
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

    /// <summary>Creeping, or lying there.</summary>
    private void GoLow(int rung)
    {
        var to = rung > 0 ? Gait.Crawl : Gait.Cower;
        if (Cat.CurrentPose == CatPose.Standing) Cat.SlowTo(to, 0.35f + 0.4f * Cat.Speed);
        else Cat.Transition(CatPose.Standing, to, 0.5f);
    }
}
