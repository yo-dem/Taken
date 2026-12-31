using System.Collections.Generic;
using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>What the cat bats at with its paw: a plant (<see cref="Plant"/>), or a thing left lying about (<see cref="Thing"/>).</summary>
public interface IBatted
{
    /// <summary>Where it stands: its middle, on the floor under it.</summary>
    Vector3 Place { get; }

    /// <summary>Still where one bats at it.</summary>
    bool Stands { get; }

    /// <summary>From its middle to its side, that way (level).</summary>
    float Reach(Vector3 way);

    /// <summary>Struck that way (level, length 1), to slide so far (metres).</summary>
    void Hit(Vector3 way, float far);
}

/// <summary>
/// A thing on a bench or a shelf that the cat can send down, as cats do. Until it is struck it does not move. Struck, it glides, worked
/// out here and not by the physics (which made it tremble, rocking between the cat and the edge), toward the nearest edge, sideways too,
/// never into the wall nor into anything else. Its middle past the edge, it is let go: it tips over, falls as things do, rolls, and lies
/// there, no more in anyone's way; from high enough glass and clay break. Alley.Things.cs draws and places them.
/// </summary>
public partial class Thing : RigidBody3D, IBatted
{
    /// <summary>What it is: a box with these half sizes, or, if round, a cylinder.</summary>
    public Vector3 Half;
    public bool Round;

    /// <summary>How high something thin stands up from it (a mast), if it does: it then never comes to lie upside down.</summary>
    public float Mast;
    private CollisionShape3D? _mast;

    /// <summary>What breaks of it (hidden then; none: nothing does), and whether nothing is left of it after.</summary>
    public Node3D? Brittle;
    public bool Whole = true;

    /// <summary>What it breaks into, or spills (hidden till then); and what is left on the floor where it fell.</summary>
    public readonly List<Node3D> Bits = [];
    public Node3D? Stain;

    public bool Stands { get; private set; } = true;
    public bool Broken { get; private set; }
    public Vector3 Place => Middle with { Y = _from };

    private Vector3 Middle => GlobalTransform * new Vector3(0f, Half.Y, 0f);
    private const float Drag = 2.6f, Breaks = 2.1f; // how it slows, gliding; how fast it must come down to break (some 25 cm)
    private float _from, _falling, _spreads = -1f, _still, _speed, _turning, _fell;
    private Vector3 _way;                                 // where it glides to
    private Vector3 _anchor;                              // where it lay a moment ago: hardly moved since, it is laid to rest
    private float _lying = -1f;                           // being laid flat, 0 to 1
    private (Quaternion From, Quaternion To, Vector3 At, Vector3 On) _lies;
    private Shape3D _body = null!;
    private readonly PhysicsShapeQueryParameters3D _query = new() { Margin = 0f };
    private Shatter? _shatter;

    public override void _Ready()
    {
        SetMeta(CatController.NoClimb, true);
        _body = Round ? new CylinderShape3D { Radius = Half.X - 0.003f, Height = 2f * Half.Y - 0.01f } : new BoxShape3D { Size = 2f * Half - new Vector3(0.006f, 0.01f, 0.006f) };
        AddChild(new CollisionShape3D
        {
            Shape = Round ? new CylinderShape3D { Radius = Half.X, Height = 2f * Half.Y } : new BoxShape3D { Size = 2f * Half },
            Position = new Vector3(0f, Half.Y, 0f),
        });
        if (Mast > 0f) AddChild(_mast = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.03f, Mast, 0.02f) }, Position = new Vector3(0f, 2f * Half.Y + Mast / 2f, 0f), Disabled = true });
        Mass = 0.3f;
        PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.35f, Bounce = 0.12f };
        CollisionMask = uint.MaxValue ^ CatController.SlopeLayer ^ CatController.PawLayer;
        ContinuousCd = true;
        (AngularDamp, LinearDamp) = (1.5f, 0.1f);
        (_query.Shape, _query.CollisionMask) = (_body, CollisionMask);
        FreezeMode = FreezeModeEnum.Static;
        Freeze = true;
        _from = GlobalPosition.Y;
        SetPhysicsProcess(false);
    }

    public float Reach(Vector3 way)
    {
        if (Round) return Half.X;
        var d = GlobalBasis.Inverse() * way;
        return Mathf.Min(Half.X / Mathf.Max(0.001f, Mathf.Abs(d.X)), Half.Z / Mathf.Max(0.001f, Mathf.Abs(d.Z)));
    }

    /// <summary>What holds it back no more once it is over the edge: the cat's own body.</summary>
    public PhysicsBody3D? Striker;

    public void Hit(Vector3 way, float far)
    {
        if (!Stands) return;
        (_way, float edge) = Sweep(way);
        // A good blow sends it well along; close to the edge, right over.
        if (far > 0.02f) far = Mathf.Min(edge + 0.06f, 0.22f);
        _speed = Mathf.Sqrt(2f * Drag * far);
        _turning = (GetInstanceId() % 2 == 0 ? 1f : -1f) * Mathf.Min(1.2f, far * 12f);
        SetPhysicsProcess(true);
    }

    /// <summary>
    /// The way it goes, struck that way: toward the nearest edge it can get to as wide as it is, aside if a wall is behind it, or even
    /// back past the cat, where nothing stands before it; the way it went before, rather than to and fro.
    /// </summary>
    private (Vector3 Way, float Edge) Sweep(Vector3 way)
    {
        var (best, edge, least) = (way, 9f, 9f);
        // (Best with nothing in the way; else through the other things that stand there, sending them on.)
        for (int k = 0; k <= 45; k++)
        {
            if (k == 23 && edge < 9f) break;
            float turn = (k % 23 + 1) / 2 * (k % 23 % 2 == 0 ? 0.26f : -0.26f);
            var to = way.Rotated(Vector3.Up, turn);
            float cost = 0.25f * Mathf.Abs(turn) - (_way.Dot(to) > 0.95f ? 0.2f : 0f), free = -1f;
            var from = Middle with { Y = _from + 0.03f };
            for (float d = 0.02f; d < 0.7f && d + cost < least; d += 0.02f)
            {
                if (Ray(from + to * d, from + to * d + Vector3.Down * 0.2f) is not null) continue;
                if (free < 0f) free = Free(to * 0.7f, things: k < 23) * 0.7f;
                if (free >= d) (best, edge, least) = (to, d, d + cost);
                break;
            }
        }
        if (edge < 9f) return (best, edge);
        // None to be got to from here (the cat before it, the wall behind): where there is the most room, then.
        least = -9f;
        for (int k = 0; k <= 22; k++)
        {
            float turn = (k + 1) / 2 * (k % 2 == 0 ? 0.26f : -0.26f);
            var to = way.Rotated(Vector3.Up, turn);
            float room = Free(to * 0.2f, things: true) - 0.12f * Mathf.Abs(turn) + (_way.Dot(to) > 0.95f ? 0.2f : 0f);
            if (room > least) (best, least) = (to, room);
        }
        return (best, edge);
    }

    /// <summary>All there are: another in its way is no wall, it is pushed along.</summary>
    public List<Thing> Among = [];

    /// <summary>How much of that way it can go (0 to 1), as big as it is, before it meets anything (what it touches already does not count), other things too or not.</summary>
    private float Free(Vector3 way, bool things = false)
    {
        var space = GetWorld3D().DirectSpaceState;
        var past = new Godot.Collections.Array<Rid> { GetRid() };
        if (!things) foreach (var thing in Among) past.Add(thing.GetRid());
        At(Vector3.Zero, past);
        foreach (var hit in space.IntersectShape(_query, 8)) if (hit["collider"].AsGodotObject() is not Thing) past.Add((Rid)hit["rid"]);
        At(Vector3.Zero, past);
        _query.Motion = way;
        return space.CastMotion(_query)[0];
    }

    private void At(Vector3 off, Godot.Collections.Array<Rid> past) =>
        (_query.Transform, _query.Motion, _query.Exclude) = (new Transform3D(GlobalBasis, Middle + Vector3.Up * 0.003f + off), Vector3.Zero, past);

    /// <summary>Another thing in its way: sent on before it, for some of its own speed.</summary>
    private void Shove(Vector3 step)
    {
        if (_speed < 0.1f) { _speed = 0f; return; }
        At(step + _way * 0.006f, [GetRid()]);
        foreach (var hit in GetWorld3D().DirectSpaceState.IntersectShape(_query, 8))
        {
            if (hit["collider"].AsGodotObject() is not Thing { Stands: true } other || other._way == _way && other._speed >= _speed * 0.9f) continue;
            if (other.Free(_way * 0.02f) < 1f) { _speed = 0f; continue; } // held by something itself
            (other._way, other._speed) = (_way, _speed * 0.95f);
            other.SetPhysicsProcess(true);
            _speed *= 0.85f;
        }
    }

    /// <summary>Along the top, slowing; stopping at what it meets; over the edge, let go.</summary>
    private void Glide(float dt)
    {
        var step = _way * _speed * dt;
        if (step != Vector3.Zero && Free(step + _way * 0.004f, things: true) < 1f)
        {
            Shove(step);
            step = Vector3.Zero; // (from the next frame, behind it)
        }
        if (step != Vector3.Zero && Free(step + _way * 0.004f) < 1f) (_speed, _turning, step) = (0f, 0f, Vector3.Zero);
        GlobalPosition += step;
        if (_turning != 0f)
        {
            // Turning a little as it goes, if there is room.
            var was = Rotation;
            Rotation += new Vector3(0f, _turning * dt, 0f);
            At(Vector3.Zero, [GetRid()]);
            if (GetWorld3D().DirectSpaceState.IntersectShape(_query, 1).Count > 0) (Rotation, _turning) = (was, 0f);
            _turning = _speed > 0f ? _turning * Mathf.Exp(-4f * dt) : 0f;
        }
        _speed = Mathf.Max(0f, _speed - Drag * dt);
        var from = Middle with { Y = _from + 0.03f };
        if (Ray(from, from + Vector3.Down * 0.2f) is { } on)
        {
            // On the floor, down a doorstep as it goes.
            float lower = _from - on.Y;
            if (lower is > 0.001f and < 0.03f)
            {
                GlobalPosition += Vector3.Down * lower;
                _from -= lower;
            }
            if (_speed <= 0f) SetPhysicsProcess(false);
            return;
        }
        // Its middle past the edge: over it goes, tipping.
        Stands = false;
        CollisionLayer = 0u; // in nobody's way any more
        if (Striker is not null) AddCollisionExceptionWith(Striker);
        if (_mast is not null) _mast.SetDeferred(CollisionShape3D.PropertyName.Disabled, false); // (standing it is in nobody's way)
        Freeze = false;
        Sleeping = false;
        LinearVelocity = _way * Mathf.Max(0.35f, _speed);
        AngularVelocity = Vector3.Up.Cross(_way) * 2.5f + Vector3.Up * _turning;
        (_anchor, _still, _fell, _falling) = (GlobalPosition, 0f, 0f, 0f);
        if (Shot.Args.ContainsKey("jumplog")) GD.Print($"FELL {Name} at={GlobalPosition:0.00}");
    }

    private Vector3? Ray(Vector3 from, Vector3 to)
    {
        using var query = PhysicsRayQueryParameters3D.Create(from, to, CollisionMask);
        query.Exclude = [GetRid()];
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
        return hit.Count > 0 ? (Vector3)hit["position"] : null;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _shatter?.Step(dt);
        if (_spreads >= 0f && Stain is not null)
        {
            _spreads = Mathf.Min(1f, _spreads + dt * 1.4f);
            Stain.Scale = new Vector3(1f, 1f, 1f) * Mathf.Max(0.05f, 1f - (1f - _spreads) * (1f - _spreads));
        }
        if (Stands) { Glide(dt); return; }
        // Not left hanging on the edge.
        _fell += dt;
        if (!Freeze && _fell < 0.6f && Middle.Y > _from - 0.03f && LinearVelocity.Dot(_way) < 0.3f) LinearVelocity += _way * (0.3f - LinearVelocity.Dot(_way));
        float down = -LinearVelocity.Y;
        if (!Broken && _falling > Breaks && down < _falling * 0.5f) Land();
        _falling = down;
        // Come to rest, or only rocking where it lies (the physics would have it tremble there for long): laid flat, and done.
        if (GlobalPosition.DistanceTo(_anchor) > 0.015f) (_anchor, _still) = (GlobalPosition, 0f);
        else _still += dt;
        if (_lying < 0f && (_still > 0.15f && _fell > 0.4f || _fell > 3f)) LieDown();
        if (_lying is >= 0f and < 1f)
        {
            _lying = Mathf.Min(1f, _lying + dt / 0.16f);
            float s = _lying * _lying * (3f - 2f * _lying);
            var turned = new Basis(_lies.From.Slerp(_lies.To, s));
            GlobalTransform = new Transform3D(turned, _lies.At.Lerp(_lies.On, s) - turned * new Vector3(0f, Half.Y, 0f));
        }
        if (_lying >= 1f && _shatter is not { Flies: true } && _spreads is < 0f or >= 1f) SetPhysicsProcess(false);
    }

    /// <summary>From how it lies to flat on the nearest of its sides (a round one: standing, or on its round side), on the floor under it.</summary>
    private void LieDown()
    {
        Freeze = true;
        _lying = 0f;
        var now = GlobalBasis.GetRotationQuaternion();
        var up = now.Inverse() * Vector3.Up;
        var size = up.Abs();
        Vector3 side;
        float half;
        if (Round) (side, half) = size.Y > 0.7f ? (new Vector3(0f, up.Y, 0f), Half.Y) : (new Vector3(up.X, 0f, up.Z), Half.X);
        else if (_mast is not null && up.Y < 0.7f) (side, half) = (new Vector3(0f, 0f, up.Z < 0f ? -1f : 1f), Half.Z);
        else if (size.Y >= size.X && size.Y >= size.Z) (side, half) = (new Vector3(0f, up.Y, 0f), Half.Y);
        else if (size.X >= size.Z) (side, half) = (new Vector3(up.X, 0f, 0f), Half.X);
        else (side, half) = (new Vector3(0f, 0f, up.Z), Half.Z);
        var floor = Ray(Middle, Middle + Vector3.Down * 0.3f);
        var flat = floor is null ? now : (new Quaternion((now * side).Normalized(), Vector3.Up) * now).Normalized();
        _lies = (now, flat, Middle, floor is { } on ? Middle with { Y = on.Y + half } : Middle);
    }

    private void Land()
    {
        if (Bits.Count == 0 && Stain is null) return;
        Broken = true;
        var floor = Ray(Middle, Middle + Vector3.Down * 0.6f) ?? Middle;
        var way = (LinearVelocity with { Y = 0f }).LengthSquared() > 0.01f ? (LinearVelocity with { Y = 0f }).Normalized() : Vector3.Back;
        if (Brittle is not null) Brittle.Visible = false;
        _shatter = new Shatter(GetWorld3D(), GetRid(), Bits, floor, way, GetInstanceId());
        if (Stain is not null) (Stain.Visible, Stain.GlobalPosition, _spreads) = (true, floor + Vector3.Up * 0.0025f, 0f);
        if (!Whole) { Freeze = true; Visible = false; }
        if (Shot.Args.ContainsKey("jumplog")) GD.Print($"BROKEN {Name} at={floor:0.00} fell at {_falling:0.0}");
    }
}

/// <summary>What something breaks into, flying off, hopping once, and lying flat.</summary>
public sealed class Shatter
{
    private readonly List<(Node3D Piece, Vector3 Speed, Vector3 Spin)> _flying = [];
    private readonly World3D _world;
    private readonly Rid _self;

    public bool Flies => _flying.Count > 0;

    public Shatter(World3D world, Rid self, List<Node3D> pieces, Vector3 floor, Vector3 way, ulong seed)
    {
        (_world, _self) = (world, self);
        var random = new RandomNumberGenerator { Seed = seed };
        for (int i = 0; i < pieces.Count; i++)
        {
            var out_ = way.Rotated(Vector3.Up, i * Mathf.Tau / pieces.Count + random.RandfRange(-0.3f, 0.3f));
            pieces[i].Visible = true;
            pieces[i].GlobalPosition = floor + out_ * 0.03f + Vector3.Up * 0.03f;
            _flying.Add((pieces[i], out_ * random.RandfRange(0.25f, 0.75f) + Vector3.Up * random.RandfRange(0.5f, 1.3f), new Vector3(random.RandfRange(-9f, 9f), random.RandfRange(-6f, 6f), random.RandfRange(-9f, 9f))));
        }
    }

    public void Step(float dt)
    {
        for (int i = _flying.Count - 1; i >= 0; i--)
        {
            var (piece, speed, spin) = _flying[i];
            speed += Vector3.Down * 9.8f * dt;
            var flat = speed with { Y = 0f };
            if (flat != Vector3.Zero && Hits(piece.GlobalPosition, flat.Normalized() * 0.04f) is not null) speed = new Vector3(0f, speed.Y, 0f);
            piece.Rotation += spin * dt;
            if (speed.Y < 0f && Hits(piece.GlobalPosition + Vector3.Up * 0.02f, Vector3.Down * (0.024f - speed.Y * dt)) is { } floor)
            {
                // One small hop, then it lies flat.
                piece.GlobalPosition = floor + Vector3.Up * 0.004f;
                if (speed.Y < -0.7f) { _flying[i] = (piece, new Vector3(speed.X * 0.5f, -speed.Y * 0.3f, speed.Z * 0.5f), spin * 0.6f); continue; }
                piece.Rotation = new Vector3(0f, piece.Rotation.Y, 0f);
                _flying.RemoveAt(i);
                continue;
            }
            piece.GlobalPosition += speed * dt;
            _flying[i] = (piece, speed, spin);
        }
    }

    private Vector3? Hits(Vector3 from, Vector3 way)
    {
        using var query = PhysicsRayQueryParameters3D.Create(from, from + way, uint.MaxValue ^ CatController.SlopeLayer ^ CatController.PawLayer);
        query.Exclude = [_self];
        var hit = _world.DirectSpaceState.IntersectRay(query);
        return hit.Count > 0 ? (Vector3)hit["position"] : null;
    }
}
