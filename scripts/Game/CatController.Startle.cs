using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>Something moves all at once right before it: it shrinks back from it, low, quick steps, its eyes on it.</summary>
public partial class CatController
{
    private float _startled;      // how much longer (seconds); the controls wait
    private Vector3 _startledBy;
    private float _startledFar;   // how far from it it wants to be

    private static readonly Gait Shrink = BackUp with { Rate = -4.6f, Crouch = 2.2f };

    /// <summary>Startled by something at a point: back from it, until it is so far (metres).</summary>
    public void Startle(Vector3 by, float far)
    {
        if (Cat.Jumping || _jumped || Cat.Turning || _turned || Crawling is not null || !IsOnFloor() || _scuffle is not null || _cuddle is not null || _bed is not null) return;
        var to = Level(by - GlobalPosition);
        if (to.Length() > far || Flat(GlobalBasis.Z).Dot(to.Normalized()) < 0.4f) return;
        if (Cat.Gesturing) Cat.Interrupt(0.12f);
        Idle.Wake();
        (_batting, _plant, _bowl, _low, _runUp, _overTo) = (false, null, null, false, 0f, null);
        if (Cat.CurrentPose == CatPose.Standing) Cat.SlowTo(Shrink, 0.08f);
        else Cat.Transition(CatPose.Standing, Shrink, 0.25f);
        (_startled, _startledBy, _startledFar, _spin, _rung) = (1.1f, by, far, 0f, -1);
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"STARTLED {_time:0.00}s at={GlobalPosition:0.00}");
    }

    private float _boltFor; // it runs off so long, that way
    private Vector3 _boltWay;

    /// <summary>Frightened off from under something, that way (level): back from it if it faces it, else it runs.</summary>
    public void Bolt(Vector3 way, Vector3 from, float far)
    {
        if (_startled > 0f || _boltFor > 0f || Cat.Jumping || _jumped || Crawling is not null || !IsOnFloor() || _scuffle is not null || _cuddle is not null) return;
        if (Flat(GlobalBasis.Z).Dot(way) < -0.8f) Startle(from, far);
        if (_startled > 0f) { _startled = 1.8f; return; }
        if (_batting) LetBe();
        (_boltFor, _boltWay, _low, _bed) = (0.7f, way, false, null);
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"BOLT {_time:0.00}s at={GlobalPosition:0.00}");
    }

    /// <summary>A frame of it; false once it is over.</summary>
    private bool Startled(float dt)
    {
        _startled -= dt;
        var to = Level(_startledBy - GlobalPosition);
        var step = Flat(GlobalBasis.Z) * Cat.Speed;
        bool room = Supported(GlobalPosition + step * dt * 3f, Rotation.Y, half: 0.03f, ahead: 0f, behind: 0.09f)
            && Ray(GlobalPosition + Vector3.Up * 0.08f, GlobalPosition + Vector3.Up * 0.08f - Flat(GlobalBasis.Z) * 0.2f, solid: true).Count == 0;
        if (_startled > 0.15f && (to.Length() > _startledFar || !room))
        {
            _startled = 0.15f;
            Cat.SlowTo(Gait.Still, 0.15f);
        }
        if (_startled <= 0f || !IsOnFloor())
        {
            (_startled, _rung) = (0f, 0);
            Cat.SlowTo(Gait.Still, 0.15f);
            return false;
        }
        if (!room) step = Vector3.Zero;
        Velocity = step;
        Slide();
        (Cat.LookYaw, Cat.LookPitch, Cat.Alert) = (Mathf.Atan2(to.X, to.Z), -15f, true);
        return true;
    }
}
