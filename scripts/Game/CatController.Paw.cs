using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// The paw key: near a potted plant the cat goes up to it, squarely, and bats at it with a front paw, a few
/// quick taps that send it along; held, or pressed again, it goes on after it. With nothing near it bats at the air.
/// Steered away, or Space, and it lets it be.
/// </summary>
public partial class CatController
{
    /// <summary>What it can bat at.</summary>
    public readonly System.Collections.Generic.List<Plant> Plants = [];

    /// <summary>The key is held down.</summary>
    public bool PawHeld;

    private const float BatFrom = 0.6f;                       // how near a plant must be (its middle to the cat's)
    private const float BatNear = 0.105f, BatFar = 0.12f;     // how far before its face it stands; no further
    private bool _batting, _tapping, _batAgain, _batLeft;     // at it; the paw going; asked again meanwhile; which paw next
    private Plant? _plant;
    private float _batFor;
    private int _hits;

    /// <summary>The paw key pressed.</summary>
    public void Paw()
    {
        if (Cat.Jumping || _jumped || Cat.Turning || _turned || Crawling is not null || _backing || _pushing || !IsOnFloor()) return;
        if (_batting) { _batAgain = true; return; }
        _plant = null;
        float best = float.MaxValue;
        foreach (var plant in Plants)
        {
            var to = Level(plant.GlobalPosition - GlobalPosition);
            float far = to.Length(), turn = Mathf.Abs(Mathf.AngleDifference(Rotation.Y, Mathf.Atan2(to.X, to.Z)));
            if (!plant.Stands || far > BatFrom || turn > 2f || Mathf.Abs(plant.GlobalPosition.Y - GlobalPosition.Y) > SmallStep) continue;
            var eyes = GlobalPosition + Vector3.Up * 0.09f;
            if (Ray(eyes, eyes + to, solid: true) is { Count: > 0 } hit && (Node)hit["collider"] != plant) continue;
            if (far + 0.15f * turn < best) (best, _plant) = (far + 0.15f * turn, plant);
        }
        if (_plant is null && (Cat.Speed > 0.05f || Cat.CurrentPose == CatPose.Curled)) return;
        Idle.Wake();
        (_sitWanted, _sitHold, _runUp) = (false, false, 0f);
        (_batting, _tapping, _batAgain, _batFor) = (true, false, false, 0f);
        _rung = -1;
    }

    /// <summary>A frame of it; false once it has let it be (the controls take over from there).</summary>
    private bool Bat(float dt, Vector3 wanted, bool leap)
    {
        var to = _plant is null ? Flat(GlobalBasis.Z) : Level(_plant.GlobalPosition - GlobalPosition);
        bool away = wanted.LengthSquared() > 0.01f && (_plant is null || wanted.Normalized().Dot(to.Normalized()) < 0.5f);
        _batFor += dt;
        if (leap || away || !IsOnFloor() || _batFor > 4f) return LetBe();

        float yaw = Mathf.Atan2(to.X, to.Z), turn = Mathf.AngleDifference(Rotation.Y, yaw);
        float face = _plant is null ? BatNear : to.Length() - Plant.Radius;
        (Cat.LookYaw, Cat.LookPitch, Cat.Alert) = (yaw, -8f, true);
        var ahead = Vector3.Zero;
        if (_tapping)
        {
            for (; _hits < Gesture.BatHits.Length && Cat.GestureAt >= Gesture.BatHits[_hits].At; _hits++)
                if (_plant is { Stands: true } && face < BatFar + 0.03f)
                {
                    _plant.Hit(Flat(to), Gesture.BatHits[_hits].Sends / 100f);
                    if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"PAW {_time:0.00}s tap {_hits} face={face:0.000} cat={GlobalPosition:0.000} plant={_plant.GlobalPosition:0.000}");
                }
            if (!Cat.Gesturing)
            {
                if (_plant is not { Stands: true } || !(_batAgain || PawHeld)) return LetBe();
                (_tapping, _batAgain, _batFor) = (false, false, 0f); // after it
            }
        }
        else
        {
            // Up to it, turning first if it is beside it, and stopping a paw's reach short.
            float speed = Cat.Speed;
            int rung = Mathf.Abs(turn) > 0.12f || face > (_rung == 1 ? BatNear + speed * 0.06f : BatFar) ? 1 : 0;
            if (rung == 1 && face > (_rung == 2 ? 0.2f : 0.25f) && Mathf.Abs(turn) < 0.5f) rung = 2; // a walk is very slow
            if (rung != _rung)
            {
                if (rung > 0 || Cat.CurrentPose != CatPose.Standing || _rung < 0) Cat.Transition(CatPose.Standing, Asked(rung), 0.3f);
                else Cat.SlowTo(Gait.Still, 0.15f);
                _rung = rung;
            }
            if (Mathf.Abs(turn) < 0.5f && face > BatNear) ahead = GlobalBasis.Z * speed;
            float spin = speed > 0.005f ? Mathf.Clamp(turn * 5f, -2.2f, 2.2f) : 0f;
            _spin += (spin - _spin) * (1f - Mathf.Exp(-dt * 10f));
            if (Supported(GlobalPosition, Rotation.Y + _spin * dt)) Rotation = Rotation with { Y = Rotation.Y + _spin * dt };
            else _spin = 0f;
            if (!Supported(GlobalPosition + ahead * dt, Rotation.Y)) ahead = Vector3.Zero;
            if (rung == 0 && speed < 0.02f && Cat.CurrentPose == CatPose.Standing)
            {
                Cat.Play(Gesture.BatOf(face / PaperMesh.Cm, _batLeft));
                (_tapping, _hits, _spin, _batFor) = (true, 0, 0f, 0f);
                _batLeft = !_batLeft;
            }
        }
        Velocity = new Vector3(ahead.X, 0f, ahead.Z);
        if (ahead != Vector3.Zero) StepOnto(ahead, dt);
        Slide();
        return true;
    }

    private bool LetBe()
    {
        if (Cat.Gesturing) Cat.Interrupt(0.2f);
        // It has gone over: it looks after it a moment.
        if (_plant is { Stands: false } gone) (_noticed, _noticing, _noticePitch) = (gone.GlobalPosition, 0f, -8f);
        (_batting, _plant) = (false, null);
        return false;
    }
}
