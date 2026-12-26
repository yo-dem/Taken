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
/// A thing on a bench or a shelf that the cat can send down, as cats do. Until it is struck it does not move. Struck, it goes
/// toward the nearest edge, sideways too, never into the wall; over it, it falls as things do, rolls, and lies there, no more in anyone's
/// way; from high enough glass and clay break. Alley.Things.cs draws and places them.
/// </summary>
public partial class Thing : RigidBody3D, IBatted
{
    /// <summary>What it is: a box with these half sizes, or, if round, a cylinder.</summary>
    public Vector3 Half;
    public bool Round;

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
    private const float Slide = 0.35f, Breaks = 2.1f; // its friction; how fast it must come down to break (some 25 cm)
    private float _from, _falling, _spreads = -1f, _still;
    private Shatter? _shatter;

    public override void _Ready()
    {
        SetMeta(CatController.NoClimb, true);
        AddChild(new CollisionShape3D
        {
            Shape = Round ? new CylinderShape3D { Radius = Half.X, Height = 2f * Half.Y } : new BoxShape3D { Size = 2f * Half },
            Position = new Vector3(0f, Half.Y, 0f),
        });
        Mass = 0.3f;
        PhysicsMaterialOverride = new PhysicsMaterial { Friction = Slide, Bounce = 0.12f };
        CollisionMask = uint.MaxValue ^ CatController.SlopeLayer ^ CatController.PawLayer;
        ContinuousCd = true;
        (AngularDamp, LinearDamp) = (1.5f, 0.1f);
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

    public void Hit(Vector3 way, float far)
    {
        if (!Stands) return;
        var (to, edge) = Sweep(way);
        Freeze = false;
        Sleeping = false;
        (_falling, _still) = (0f, 0f);
        // A good blow sends it well along; close to the edge, right over.
        if (far > 0.02f) far = edge < 0.15f ? edge + 0.06f : 0.1f;
        LinearVelocity = to * Mathf.Sqrt(2f * Slide * 9.8f * far) * 1.15f;
        AngularVelocity = new Vector3(0f, (GetInstanceId() % 2 == 0 ? 1f : -1f) * Mathf.Min(1.5f, far * 25f), 0f);
        SetPhysicsProcess(true);
    }

    /// <summary>The way it goes, struck that way: toward the nearest edge, aside if a wall is behind it, or even back past the cat, where nothing stands before it.</summary>
    private (Vector3 Way, float Edge) Sweep(Vector3 way)
    {
        var (best, edge, least) = (way, 9f, 9f);
        for (int k = 0; k <= 22; k++)
        {
            float turn = (k + 1) / 2 * (k % 2 == 0 ? 0.26f : -0.26f);
            var to = way.Rotated(Vector3.Up, turn);
            var from = Middle with { Y = _from + 0.03f };
            for (float d = 0.02f; d < 0.7f; d += 0.02f)
            {
                var at = from + to * d;
                if (d + 0.25f * Mathf.Abs(turn) >= least || Ray(from, at + to * Mathf.Min(0.1f, Reach(to))) is not null) break;
                if (Ray(at, at + Vector3.Down * 0.2f) is not null) continue;
                (best, edge, least) = (to, d, d + 0.25f * Mathf.Abs(turn));
                break;
            }
        }
        return (best, edge);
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
        if (Stands && Middle.Y < _from + Half.Y - 0.1f)
        {
            Stands = false;
            CollisionLayer = 0u; // in nobody's way any more; the cat's body still nudges it
            if (Shot.Args.ContainsKey("jumplog")) GD.Print($"FELL {Name} at={GlobalPosition:0.00}");
        }
        float down = -LinearVelocity.Y;
        if (!Stands && !Broken && _falling > Breaks && down < _falling * 0.5f) Land();
        _falling = down;
        // At rest: asleep, or, if still up there, as if never struck.
        _still = LinearVelocity.LengthSquared() + AngularVelocity.LengthSquared() * 0.001f < 0.0004f ? _still + dt : 0f;
        if (_still > 0.4f && Stands) { Freeze = true; SetPhysicsProcess(false); }
        else if (_still > 0.4f && _shatter is not { Flies: true } && _spreads is < 0f or >= 1f) SetPhysicsProcess(false);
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
