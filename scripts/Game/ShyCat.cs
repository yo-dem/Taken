using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// A frightened cat by its refuge. It sits before it; the kitten coming near, it creeps backwards into it, to one side,
/// its eyes on the kitten, and lies there shivering; the kitten gone, it comes out again. With the kitten staying quietly by it
/// for a while it gets used to it: it comes out, and from then on stays out and washes.
/// It goes along one line, from <see cref="Outside"/> to <see cref="Inside"/>, facing out.
/// </summary>
public partial class ShyCat : StaticBody3D
{
    public required CatController Watched;
    public required PaperCat Cat;
    public required Vector3 Outside, Inside;

    private const float Sees = 4f, Fears = 1.8f, Calm = 2.4f;
    private const float Stays = 1.9f, Quiet = 0.3f, Trusts = 10f; // metres, metres a second, seconds: how near and how still the kitten, for how long
    private static readonly Gait Flees = Gait.CrawlBack with { Rate = -3.4f }, Strolls = Gait.Walk with { Rate = 2.4f };

    private enum Doing { Sits, Cowers, In, Out }

    private Doing _doing = Doing.Sits;
    private CatIdle _idle = null!;
    private float _in, _long;     // how far in it is, of how far it can be (metres)
    private float _trust, _clear; // seconds spent together; seconds its way has been free
    private float _time, _shiver;
    private bool _afraid;

    /// <summary>Used to the kitten.</summary>
    public bool Tame => _trust >= Trusts;

    /// <summary>The kitten has shut its eyes at it, slowly: that much more used to it.</summary>
    public void Reassure()
    {
        bool was = Tame;
        _trust = Mathf.Min(Trusts, _trust + 3.5f);
        Say(Tame && !was ? "used to it" : "reassured");
    }

    private bool _held;
    private Walker? _home; // on its way back to its place

    /// <summary>Taken up with the kitten: whoever holds it moves it. Left again, it goes back to its place.</summary>
    public bool Held
    {
        set
        {
            _idle.Wake();
            _held = value;
            if (value) CollisionLayer = 0;
            _home = value ? null : new Walker(this, Cat);
        }
    }

    private void GoHome(float dt, Vector3 to)
    {
        var way = Outside - Inside;
        float yaw = Mathf.Atan2(way.X, way.Z);
        // The kitten in its way: it waits.
        var on = (Outside - GlobalPosition) with { Y = 0f };
        if (on.Length() > 0.03f && to.Length() < 0.24f && to.Normalized().Dot(on.Normalized()) > 0.3f) { _home!.Legs(0); return; }
        Walker.Carry(this, _home!.Go(Outside, yaw, dt) * dt, Watched.GetRid());
        (Cat.LookYaw, Cat.LookPitch) = (GlobalRotation.Y, 0f);
        if (!_home.Stands) return;
        _home = null;
        (Position, Rotation) = (Outside, new Vector3(0f, yaw, 0f));
        Cat.Transition(CatPose.Sitting, null, 0.8f);
        Say("home");
    }

    public override void _Ready()
    {
        SetMeta(CatController.NoClimb, true);
        AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.045f, Height = 0.17f }, Position = new Vector3(0f, 0.046f, 0.01f), RotationDegrees = new Vector3(90f, 0f, 0f) });
        var way = Outside - Inside;
        _long = way.Length();
        Position = Outside;
        Rotation = new Vector3(0f, Mathf.Atan2(way.X, way.Z), 0f);
        if (Taken.Tools.Shot.Args.ContainsKey("tame")) _trust = Trusts;
        AddChild(Cat);
        Cat.LooksSitting = true;
        Cat.Transition(CatPose.Sitting);
        _idle = new CatIdle(Cat) { Washes = true, Log = Taken.Tools.Shot.Args.ContainsKey("idlelog") };
        Cat.Grounded = () => true;
        Cat.Ground = at =>
        {
            using var query = PhysicsRayQueryParameters3D.Create(at with { Y = GlobalPosition.Y + 0.08f }, at with { Y = GlobalPosition.Y - 0.08f }, uint.MaxValue ^ CatController.SlopeLayer);
            query.Exclude = [GetRid(), Watched.GetRid()];
            var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
            return hit.Count > 0 ? ((Vector3)hit["position"]).Y : null;
        };
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        var to = Watched.GlobalPosition - GlobalPosition;
        float far = to.Length();
        if (_held) return;
        if (far > 0.28f) CollisionLayer = 1;
        if (_home is not null) { GoHome(dt, to); return; }
        if (!Tame && _in > 0.6f * _long && far < Stays && Watched.Cat.Speed < Quiet)
        {
            _trust += dt;
            if (Tame) Say("used to it");
        }
        _afraid = !Tame && far < (_afraid ? Calm : Fears);

        // Which way it wants to go, and whether the kitten is in it.
        int want = _afraid && _in < _long - 0.005f ? 1 : !_afraid && _in > 0.005f ? -1 : 0;
        var ahead = GlobalPosition - GlobalBasis.Z * (0.16f * want);
        bool held = want != 0 && new Vector2(Watched.GlobalPosition.X - ahead.X, Watched.GlobalPosition.Z - ahead.Z).Length() < 0.21f;
        _clear = held ? 0f : _clear + dt;
        if (want != 0 && _clear < (_doing is Doing.In or Doing.Out ? 0.001f : want < 0 ? 0.8f : 0.05f)) want = 0;

        Do(want > 0 ? Doing.In : want < 0 ? Doing.Out : _afraid || (!Tame && _in > 0.005f) ? Doing.Cowers : Doing.Sits);
        if (_doing == Doing.Sits && Tame) _idle.Step(dt);

        // It goes as fast as its paws carry it; Speed is below nought going back.
        if (_doing is Doing.In or Doing.Out)
        {
            _in = Mathf.Clamp(_in - Cat.Speed * dt, 0f, _long);
        }
        // Up onto the refuge's floor and down off it, the paws finding the edge by themselves.
        var at = Outside.Lerp(Inside, _in / _long);
        Position = at with { Y = Mathf.Lerp(Outside.Y, Inside.Y, Mathf.SmoothStep(0.35f, 0.65f, _in / _long)) };

        // Its eyes on the kitten; used to it, only now and then.
        bool looks = far < Sees && (!Tame || _time % 9f < 2.5f);
        (Cat.LookYaw, Cat.LookPitch) = looks ? (Mathf.Atan2(to.X, to.Z), Mathf.RadToDeg(Mathf.Atan2(to.Y, new Vector2(to.X, to.Z).Length()))) : (GlobalRotation.Y, 0f);
        // Shivering, hardly to be seen, less and less as it gets used to it.
        _shiver = Mathf.MoveToward(_shiver, _doing == Doing.Cowers && _afraid ? 1f - _trust / Trusts : 0f, dt * 2f);
        Cat.Position = new Vector3(0.0005f * _shiver * Mathf.Sin(_time * 71f), 0f, 0f);
    }

    private void Do(Doing what)
    {
        if (what == _doing) return;
        if (_doing == Doing.Sits) _idle.Wake();
        _doing = what;
        Say(what.ToString());
        if (what == Doing.Sits)
        {
            Cat.Transition(CatPose.Sitting, null, 0.8f);
            return;
        }
        var gait = what switch { Doing.In => Flees, Doing.Out => Tame ? Strolls : Gait.Crawl, _ => Gait.Cower };
        if (Cat.CurrentPose == CatPose.Standing) Cat.SlowTo(gait, 0.25f);
        else Cat.Transition(CatPose.Standing, gait, 0.35f);
    }

    private void Say(string what)
    {
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"SHY {_time:0.0}s {what} in={_in:0.00} trust={_trust:0.0} far={Watched.GlobalPosition.DistanceTo(GlobalPosition):0.00}");
    }
}
