using System.Collections.Generic;
using Godot;

namespace Taken.Game;

/// <summary>
/// A little plant in a clay pot, for the cat's paw: struck, it slides a little way, wobbling, and stops at
/// whatever stands there; past an edge it tips over it and falls, and from high enough it breaks. It never bars
/// a way for good, nor does any puzzle need it. Alley.Plants.cs draws it.
/// </summary>
public partial class Plant : StaticBody3D
{
    /// <summary>The pot: how wide (half) and how high, in metres.</summary>
    public const float Radius = 0.05f, High = 0.095f;

    /// <summary>What is seen: the pot, and in it what grows, by its root.</summary>
    public Node3D Pot = null!, Green = null!;

    /// <summary>What it leaves when it breaks: pieces of clay, and its soil (in the world, hidden till then).</summary>
    public readonly List<Node3D> Shards = [];
    public Node3D Soil = null!;

    /// <summary>Still on its foot: it can be batted at.</summary>
    public bool Stands => _state == State.Standing;

    private enum State { Standing, Tipping, Falling, Done }
    private State _state;
    private Vector3 _way = Vector3.Back, _falls;
    private float _speed, _lean, _leaning, _tip, _tipping, _from;
    private readonly List<(Node3D Piece, Vector3 Speed, Vector3 Spin)> _flying = [];
    private const float Drag = 2.6f;

    public override void _Ready()
    {
        SetMeta(CatController.NoClimb, true);
        AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = Radius, Height = 0.16f }, Position = new Vector3(0f, 0.08f, 0f) });
        SetPhysicsProcess(false);
    }

    /// <summary>Struck that way (level, length 1), to slide so far (metres).</summary>
    public void Hit(Vector3 way, float far)
    {
        if (!Stands) return;
        _way = way;
        _speed = Mathf.Sqrt(2f * Drag * far);
        _leaning += 1.2f + 2.5f * _speed;
        SetPhysicsProcess(true);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        switch (_state)
        {
            case State.Standing: Glide(dt); break;
            case State.Tipping: Tip(dt); break;
            case State.Falling: Fall(dt); break;
            default: Scatter(dt); break;
        }
    }

    private void Glide(float dt)
    {
        float step = _speed * dt;
        var side = _way.Cross(Vector3.Up) * Radius * 0.7f;
        foreach (var off in new[] { Vector3.Zero, side, -side })
            if (step > 0f && Hits(GlobalPosition + Vector3.Up * 0.04f + off, _way * (Radius + step + 0.004f)) is not null) _speed = step = 0f;
        GlobalPosition += _way * step;
        _speed = Mathf.Max(0f, _speed - Drag * dt);
        // It rocks on its foot, and comes to rest.
        _leaning += (-260f * _lean - 9f * _leaning) * dt;
        _lean += _leaning * dt;
        Pot.Quaternion = new Quaternion(Vector3.Up.Cross(_way).Normalized(), _lean);
        if (Hits(GlobalPosition + Vector3.Up * 0.03f, Vector3.Down * 0.06f) is { } floor) GlobalPosition = GlobalPosition with { Y = floor.Y };
        else if (Hits(GlobalPosition + Vector3.Up * 0.03f, Vector3.Down * 4f) is not null)
        {
            // Its middle past the edge: over it goes.
            (_state, _tip, _tipping, _from) = (State.Tipping, Mathf.Max(0.05f, _lean), 2f, GlobalPosition.Y);
            foreach (var node in GetChildren()) if (node is CollisionShape3D shape) shape.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);
            return;
        }
        if (_speed > 0f || Mathf.Abs(_lean) > 0.002f || Mathf.Abs(_leaning) > 0.03f) return;
        (_lean, _leaning) = (0f, 0f);
        Pot.Quaternion = Quaternion.Identity;
        SetPhysicsProcess(false);
    }

    private void Tip(float dt)
    {
        _tipping = Mathf.Min(9f, _tipping + 90f * Mathf.Sin(_tip) * dt);
        _tip += _tipping * dt;
        Turn();
        if (_tip < 1.15f) return;
        (_state, _falls) = (State.Falling, _way * 0.4f + Vector3.Down * 0.35f);
        _tipping = 5f;
    }

    private void Turn() => Pot.Quaternion = new Quaternion(Vector3.Up.Cross(_way).Normalized(), _tip);

    private void Fall(float dt)
    {
        _falls += Vector3.Down * 9.8f * dt;
        var middle = Pot.GlobalTransform * new Vector3(0f, High / 2f, 0f);
        if (Hits(middle, _way * (Radius + 0.02f)) is not null) (_falls.X, _falls.Z) = (0f, 0f);
        bool low = _from - middle.Y < 0.12f && _tip > Mathf.Pi / 2f; // a kerb: only over on its side
        _tip += (low ? 0f : _tipping) * dt;
        Turn();
        var step = _falls * dt;
        if (Hits(middle, Vector3.Down * (Radius + Mathf.Max(0f, -step.Y))) is not { } floor) { GlobalPosition += step; return; }
        _state = State.Done;
        if (_from - floor.Y < 0.2f)
        {
            _tip = Mathf.Pi / 2f;
            Turn();
            GlobalPosition = GlobalPosition with { Y = floor.Y + Radius };
            SetPhysicsProcess(false);
            return;
        }
        Break(floor);
    }

    /// <summary>The pot in pieces, its soil in a heap, the plant lying in it.</summary>
    private void Break(Vector3 floor)
    {
        var random = new RandomNumberGenerator { Seed = GetInstanceId() };
        Green.Reparent(Soil);
        Pot.Visible = false;
        Soil.GlobalPosition = floor;
        Soil.Visible = true;
        Green.Transform = new Transform3D(new Basis(Vector3.Up.Cross(_way).Normalized(), 1.35f), new Vector3(0f, 0.018f, 0f));
        for (int i = 0; i < Shards.Count; i++)
        {
            var out_ = _way.Rotated(Vector3.Up, i * Mathf.Tau / Shards.Count + random.RandfRange(-0.3f, 0.3f));
            Shards[i].Visible = true;
            Shards[i].GlobalPosition = floor + out_ * 0.03f + Vector3.Up * 0.03f;
            _flying.Add((Shards[i], out_ * random.RandfRange(0.25f, 0.75f) + Vector3.Up * random.RandfRange(0.5f, 1.3f), new Vector3(random.RandfRange(-9f, 9f), random.RandfRange(-6f, 6f), random.RandfRange(-9f, 9f))));
        }
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"BROKEN {floor:0.000}");
    }

    private void Scatter(float dt)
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
        if (_flying.Count == 0) SetPhysicsProcess(false);
    }

    /// <summary>Where something solid is met on the way, if anything (not the unseen slopes, nor the paws' thin edges).</summary>
    private Vector3? Hits(Vector3 from, Vector3 way)
    {
        using var query = PhysicsRayQueryParameters3D.Create(from, from + way, uint.MaxValue ^ CatController.SlopeLayer ^ CatController.PawLayer);
        query.Exclude = [GetRid()];
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
        return hit.Count > 0 ? (Vector3)hit["position"] : null;
    }
}
