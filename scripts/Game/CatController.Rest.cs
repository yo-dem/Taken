using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// What wears the cat down (running, jumping, pushing, coming down from too high), and a cushion to get over it: the
/// paw key near one and it goes onto it, curls up and sleeps, its health coming back, until steered off.
/// </summary>
public partial class CatController
{
    /// <summary>What it can sleep on: the middle of each one's top.</summary>
    public readonly System.Collections.Generic.List<Vector3> Cushions = [];

    private const float RestFull = 16f; // seconds asleep for all of its health
    private Vector3? _bed;              // the cushion it is going to
    private float _bedFor, _offFloor;
    private bool _weak;
    private Vector3? _stoodAt;          // where it last was on its feet

    /// <summary>A frame of living.</summary>
    private void Live(float dt)
    {
        if (Settled)
        {
            if (_stoodAt is { } was)
            {
                var on = GlobalPosition - was;
                if (Cat.Speed > 0.65f && Level(on).Length() < 0.1f) Life.Tire(Level(on).Length() * Life.RunMetre);
                Life.Fell(-on.Y);
            }
            _stoodAt = GlobalPosition;
        }
        if (_pushing) Life.Tire(Life.Pushed * dt);
        if (Taken.Tools.Shot.Args.ContainsKey("lifelog") && _time % 5f < dt) GD.Print($"LIFE {_time:0}s health={Life.Health:0.0} food={Life.Food:0.0} saturation={Life.Saturation:0.0} speed={Cat.Speed:0.00} at={GlobalPosition:0.00}");
        // Grown too hungry to run, or fed again: its gait at once.
        if (Life.Weak != _weak)
        {
            _weak = Life.Weak;
            if (_rung == 3) _rung = -1;
        }
        if (Idle.Asleep && Cat.CurrentPose == CatPose.Curled && CushionNear(0.13f) is not null) Life.Heal(Life.Most / RestFull * dt);
    }

    /// <summary>The gait for what is asked: too hungry, it only trots.</summary>
    private static Gait Able(int rung) => Asked(rung == 3 && Life.Weak ? 2 : rung);

    private Vector3? CushionNear(float within)
    {
        foreach (var cushion in Cushions)
            if (Level(cushion - GlobalPosition).Length() < within && Mathf.Abs(cushion.Y - GlobalPosition.Y) < SmallStep) return cushion;
        return null;
    }

    /// <summary>A frame of going to lie down; false once it lies there, or has let it be.</summary>
    private bool GoToBed(Vector3 bed, float dt, Vector3 wanted, bool leap)
    {
        var to = Level(bed - GlobalPosition);
        float far = to.Length(), speed = Cat.Speed;
        _bedFor += dt;
        bool away = wanted.LengthSquared() > 0.01f && (far < 0.06f || wanted.Normalized().Dot(to.Normalized()) < 0.5f);
        _offFloor = IsOnFloor() ? 0f : _offFloor + dt; // (stepping up onto it, a moment off the floor is nothing)
        if (leap || away || _offFloor > 0.3f || _bedFor > 6f)
        {
            if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"NOBED {_time:0.00}s leap={leap} away={away} off={_offFloor:0.00} for={_bedFor:0.0} far={far:0.000}");
            _bed = null;
            return false;
        }

        float turn = far < 0.05f ? 0f : Mathf.AngleDifference(Rotation.Y, Mathf.Atan2(to.X, to.Z));
        bool there = far < 0.025f + speed * 0.1f || (far < 0.09f && Mathf.Abs(turn) > 1.2f);
        int rung = there || _rung == 0 ? 0 : far > (_rung == 2 ? 0.2f : 0.25f) && Mathf.Abs(turn) < 0.5f ? 2 : 1; // once stopping, it stops
        if (rung != _rung)
        {
            if (rung > 0) Cat.Transition(CatPose.Standing, Asked(rung), 0.3f);
            else Cat.SlowTo(Gait.Still, 0.2f);
            _rung = rung;
        }
        if (rung == 0 && speed < 0.02f)
        {
            // There: down it goes, and the rest is sleep.
            if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"BED {_time:0.00}s at={GlobalPosition:0.000} off={far:0.000}");
            Cat.Transition(CatPose.Curled, null, 2.2f);
            Idle.Sleep();
            _bed = null;
            _spin = 0f;
            return true;
        }
        float spin = speed > 0.005f && rung > 0 ? Mathf.Clamp(turn * 5f, -2.6f, 2.6f) : 0f;
        _spin += (spin - _spin) * (1f - Mathf.Exp(-dt * 10f));
        Rotation = Rotation with { Y = Rotation.Y + _spin * dt };
        var ahead = GlobalBasis.Z * speed * (Mathf.Abs(turn) < 0.8f ? 1f : 0.3f);
        if (!Supported(GlobalPosition + ahead * dt, Rotation.Y)) ahead = Vector3.Zero;
        Velocity = new Vector3(ahead.X, IsOnFloor() ? 0f : Velocity.Y - Gravity * dt, ahead.Z);
        if (ahead != Vector3.Zero) StepOnto(ahead, dt);
        Slide();
        (Cat.LookYaw, Cat.LookPitch, Cat.Alert) = (Rotation.Y, -8f, false);
        return true;
    }
}
