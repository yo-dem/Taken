using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// The paw key: near a potted plant the cat goes up to it, squarely, and bats at it with a front paw, a few
/// quick taps that send it along; held, or pressed again, it goes on after it. With nothing near it bats at the air.
/// Near another cat they are fond of each other (<see cref="Cuddle"/>); lying low, it pounces on it (<see cref="Scuffle"/>).
/// Near a bowl with milk in it, it goes up to that instead and drinks. Steered away, or Space, and it lets it be.
/// </summary>
public partial class CatController
{
    /// <summary>What it can bat at.</summary>
    public readonly System.Collections.Generic.List<Plant> Plants = [];

    /// <summary>What it can drink from.</summary>
    public readonly System.Collections.Generic.List<Bowl> Bowls = [];

    /// <summary>The key is held down.</summary>
    public bool PawHeld;

    private const float BatFrom = 0.6f;                       // how near a plant must be (its middle to the cat's)
    private const float BatNear = 0.105f, BatFar = 0.12f;     // how far before its face it stands; no further
    private const float DrinkNear = 0.106f, DrinkFar = 0.116f; // the same before a bowl's middle
    private bool _batting, _tapping, _batAgain, _batLeft;     // at it; the paw going; asked again meanwhile; which paw next
    private Plant? _plant;
    private Bowl? _bowl;
    private float _batFor;
    private int _hits;
    private float _drinkFor;

    /// <summary>Before a drawing the player looks at closely: the paw key is for taking it.</summary>
    public bool Beholding;

    /// <summary>The paw key pressed.</summary>
    public void Paw()
    {
        if (Beholding) return;
        if (Cat.Jumping || _jumped || Cat.Turning || _turned || Crawling is not null || _backing || _pushing || !IsOnFloor()) return;
        if (_scuffle is not null) return;
        if (_cuddle is not null) { _cuddle.Again(); return; }
        if (_batting) { _batAgain = true; return; }
        // Low, by another cat: a pounce.
        if (_low && !_batting && _bed is null && CompanionNear(PounceFrom) is { Who: { } prey } && Pounce(prey)) return;
        if (_bed is not null || Idle.Asleep && CushionNear(0.13f) is not null) return;
        (_plant, _bowl) = (null, null);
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
        foreach (var bowl in Bowls)
        {
            var to = Level(bowl.GlobalPosition - GlobalPosition);
            float far = to.Length(), turn = Mathf.Abs(Mathf.AngleDifference(Rotation.Y, Mathf.Atan2(to.X, to.Z)));
            if (bowl.Milk <= 0f || Life.Food > Life.Most - 0.1f || far > BatFrom || turn > 2f || Mathf.Abs(bowl.GlobalPosition.Y - GlobalPosition.Y) > SmallStep) continue;
            if (far + 0.15f * turn < best) (best, _plant, _bowl) = (far + 0.15f * turn, null, bowl);
        }
        foreach (var cushion in Cushions)
        {
            var to = Level(cushion - GlobalPosition);
            float far = to.Length(), turn = far < 0.1f ? 0f : Mathf.Abs(Mathf.AngleDifference(Rotation.Y, Mathf.Atan2(to.X, to.Z)));
            if (far > BatFrom || (turn > 2f && far > 0.35f) || (Mathf.Abs(cushion.Y - GlobalPosition.Y) > SmallStep && !CanGetUp(cushion))) continue;
            // (It is wide: from its edge, not its middle.)
            if (Mathf.Max(0f, far - 0.15f) + 0.15f * turn < best) (best, _plant, _bowl, _bed, _bedFor) = (Mathf.Max(0f, far - 0.15f) + 0.15f * turn, null, null, cushion, 0f);
        }
        // Another cat, before anything else as near.
        if (CompanionNear() is { Who: { } friend } near && near.Far < best && BeFond(friend))
        {
            (_plant, _bowl, _bed) = (null, null, null);
            return;
        }
        if (_bed is not null)
        {
            Idle.Wake();
            (_low, _runUp, _rung) = (false, 0f, -1);
            return;
        }
        if (_plant is null && _bowl is null && (Cat.Speed > 0.05f || Cat.CurrentPose == CatPose.Curled)) return;
        Idle.Wake();
        (_low, _runUp) = (false, 0f);
        (_batting, _tapping, _batAgain, _batFor) = (true, false, false, 0f);
        _rung = -1;
    }

    /// <summary>A frame of it; false once it has let it be (the controls take over from there).</summary>
    private bool Bat(float dt, Vector3 wanted, bool leap)
    {
        Node3D? goal = _bowl is null ? _plant : _bowl;
        var to = goal is null ? Flat(GlobalBasis.Z) : Level(goal.GlobalPosition - GlobalPosition);
        bool away = wanted.LengthSquared() > 0.01f && (goal is null || wanted.Normalized().Dot(to.Normalized()) < 0.5f);
        _batFor += dt;
        if (leap || away || !IsOnFloor() || _batFor > 4f) return LetBe();

        float yaw = Mathf.Atan2(to.X, to.Z), turn = Mathf.AngleDifference(Rotation.Y, yaw);
        var (near, most) = _bowl is null ? (BatNear, BatFar) : (DrinkNear, DrinkFar);
        float face = goal is null ? near : to.Length() - (_bowl is null ? Plant.Radius : 0f);
        (Cat.LookYaw, Cat.LookPitch, Cat.Alert) = (yaw, -8f, true);
        var ahead = Vector3.Zero;
        if (_tapping && _bowl is not null)
        {
            // Drinking, for as long as there is milk.
            _batFor = 0f;
            if (Cat.GestureAt > Gesture.DrinkDown && Cat.GestureAt < _drinkFor + Gesture.DrinkDown) Feed(_bowl.Drink(dt));
            if (!Cat.Gesturing) return LetBe();
        }
        else if (_tapping)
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
            bool back = false;
            int rung = Mathf.Abs(turn) > 0.12f || face > (_rung == 1 ? near + speed * 0.06f : most) ? 1 : 0;
            if (rung == 1 && face > (_rung == 2 ? 0.2f : 0.25f) && Mathf.Abs(turn) < 0.5f) rung = 2; // a walk is very slow
            if (rung != _rung)
            {
                if (rung > 0 || Cat.CurrentPose != CatPose.Standing || _rung < 0) Cat.Transition(CatPose.Standing, Asked(rung), 0.3f);
                else Cat.SlowTo(Gait.Still, 0.15f);
                _rung = rung;
            }
            if (_bowl is not null && face < near - 0.012f && Mathf.Abs(turn) < 0.5f) back = true; // right over it: a little back first
            if (Mathf.Abs(turn) < 0.5f && face > near) ahead = GlobalBasis.Z * speed;
            if (back) ahead = -Flat(to) * 0.06f;
            float spin = speed > 0.005f ? Mathf.Clamp(turn * 5f, -2.2f, 2.2f) : 0f;
            _spin += (spin - _spin) * (1f - Mathf.Exp(-dt * 10f));
            if (Supported(GlobalPosition, Rotation.Y + _spin * dt)) Rotation = Rotation with { Y = Rotation.Y + _spin * dt };
            else _spin = 0f;
            if (!Supported(GlobalPosition + ahead * dt, Rotation.Y)) ahead = Vector3.Zero;
            if (rung == 0 && !back && speed < 0.02f && Cat.CurrentPose == CatPose.Standing)
            {
                if (_bowl is not null) _drinkFor = Mathf.Max(1f, Mathf.Min(_bowl.Milk, (Life.Most - Life.Food) / Bowl.Food) * Bowl.Lasts); // as much as it has room for
                Cat.Play(_bowl is not null ? Gesture.DrinkOf(_drinkFor) : Gesture.BatOf(face / PaperMesh.Cm, _batLeft));
                (_tapping, _hits, _spin, _batFor) = (true, 0, 0f, 0f);
                _batLeft = !_batLeft;
            }
        }
        Velocity = new Vector3(ahead.X, 0f, ahead.Z);
        if (ahead != Vector3.Zero) StepOnto(ahead, dt);
        Slide();
        return true;
    }

    private static void Feed(float share) => Life.Feed(share * Bowl.Food, share * Bowl.Saturation);

    private bool LetBe()
    {
        if (Cat.Gesturing) Cat.Interrupt(0.2f);
        // It has gone over: it looks after it a moment.
        if (_plant is { Stands: false } gone) (_noticed, _noticing, _noticePitch) = (gone.GlobalPosition, 0f, -8f);
        (_batting, _plant, _bowl) = (false, null, null);
        return false;
    }
}
