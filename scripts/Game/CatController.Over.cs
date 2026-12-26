using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// Over a gap: with Space near an edge, going or standing, and another top across it within reach (a carton, a crate,
/// a bin), it goes up to the edge and jumps over onto it, landing well inside.
/// </summary>
public partial class CatController
{
    // The widest gap: three times its own length (20 cm, without the tail), and a little to spare. How much higher or lower the other top may be.
    private const float WidestGap = 0.68f, OverUp = 0.25f, OverDown = 0.36f, NarrowGap = 0.12f;
    private const float FarEdge = 0.65f; // the edge no further from it than this
    private const float OverTurn = 0.8f; // radians: how far aside of the way it faces it looks for one

    private Vector3? _overTo; // on its way to the edge to jump there
    private float _overFor;

    /// <summary>Space: whether there is somewhere to jump over to, that way; it is on its way then.</summary>
    private bool FindOver(Vector3 way)
    {
        (float Cost, Vector3 At)? best = null;
        for (int k = -8; k <= 8; k++)
        {
            float turn = OverTurn * k / 8f;
            var to = way.Rotated(Vector3.Up, turn);
            if (Across(to) is not { } at) continue;
            float cost = Level(at - GlobalPosition).Length() + 0.35f * Mathf.Abs(turn);
            if (best is null || cost < best.Value.Cost) best = (cost, at);
        }
        if (best is null) { if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"NONEOVER {_time:0.00}s way={way} at={GlobalPosition}"); return false; }
        (_overTo, _overFor, _overRuns, _overStage) = (best.Value.At, 0f, false, 0);
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"TOWARD {_time:0.00}s at={GlobalPosition} to={_overTo}");
        Idle.Wake();
        return true;
    }

    /// <summary>What is up there (height from its feet), and whether it may be stood on; none: nothing down to well below.</summary>
    private (float High, bool Good)? TopAt(Vector3 at)
    {
        var hit = Ray(at with { Y = GlobalPosition.Y + OverUp + 0.2f }, at with { Y = GlobalPosition.Y - 3f }, solid: true);
        if (hit.Count == 0) return null;
        var normal = (Vector3)hit["normal"];
        return (((Vector3)hit["position"]).Y - GlobalPosition.Y, normal.Y > 0.95f && !((Node)hit["collider"]).HasMeta(NoClimb));
    }

    /// <summary>Straight that way: where it would land, past the first gap.</summary>
    private Vector3? Across(Vector3 way)
    {
        const float Step = 0.02f;
        float yaw = Mathf.Atan2(way.X, way.Z), edge = -1f, floor = 0f;
        for (float d = 0f; d < FarEdge + WidestGap; d += Step)
        {
            var top = TopAt(GlobalPosition + way * d);
            float high = top?.High ?? -3f;
            if (edge < 0f)
            {
                if (high > SmallStep) return null; // something in the way first
                if (high > -SmallStep) { if (d > FarEdge) return null; continue; }
                (edge, floor) = (d, high);
                continue;
            }
            if (d - edge > WidestGap + Step) return null;
            floor = Mathf.Min(floor, high);
            if (high < floor + 0.1f) continue;
            if (d - edge < NarrowGap) return null; // but a slit between two that stand close (barrels): up or down as ever, no run-up for it
            // The far side: a top to stand on, no higher nor lower than it can jump, or nothing over there.
            if (!top!.Value.Good || high > OverUp || high < -OverDown) return null;
            foreach (float inside in new[] { 0.13f, 0.1f, 0.16f, 0.07f })
            {
                var at = GlobalPosition + way * (d + inside) + Vector3.Up * high;
                if (Supported(at, yaw, half: 0.04f, ahead: 0.07f, behind: 0.05f) && Clear(at, way)) return at;
            }
            if (Taken.Tools.Shot.Args.ContainsKey("overlog")) GD.Print($"NOROOM d={d:0.00} edge={edge:0.00} high={high:0.00} way={way}");
            return null;
        }
        return null;
    }

    /// <summary>Nothing in the way of its arc, nor over its head when it lands.</summary>
    private bool Clear(Vector3 to, Vector3 way)
    {
        var from = GlobalPosition;
        float far = Level(to - from).Length(), apex = PaperCat.OverApex(to.Y - from.Y, far);
        var side = way.Cross(Vector3.Up) * 0.05f;
        var mid = from.Lerp(to, 0.5f) with { Y = from.Y + apex };
        foreach (float high in new[] { 0.07f, 0.2f })
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 a = from + Vector3.Up * high + side * s, b = mid + Vector3.Up * high + side * s, c = to + Vector3.Up * high + side * s;
                if (Ray(a, b, solid: true).Count > 0 || Ray(b, c, solid: true).Count > 0) return false;
            }
        return true;
    }

    private Vector3? _stays; // the way it was sent over to something out of its reach: it does not go down there

    private const float Hurts = 0.6f; // metres: a drop deeper than this does it harm (Life.Fell)

    /// <summary>
    /// Whether that way, past an edge, there is a top one would want to be on, but that it cannot jump over to
    /// (too far, too high, no room), and going down instead would hurt.
    /// </summary>
    private bool OutOfReach(Vector3 way, float edge)
    {
        if (Drop(edge + 0.3f) is not { } down || down > -Hurts) return false;
        for (int k = -2; k <= 2; k++)
        {
            var to = way.Rotated(Vector3.Up, 0.2f * k);
            bool gone = false;
            for (float d = 0f; d < edge + 1.2f; d += 0.03f)
            {
                var at = GlobalPosition + to * d;
                var hit = Ray(at + Vector3.Up * 0.7f, at + Vector3.Down * 0.5f, solid: true);
                if (hit.Count == 0) { gone = true; continue; }
                if (!gone) continue;
                // (Begun inside it: a wall. Nor onto what is not to be climbed.)
                if (((Vector3)hit["normal"]).Y > 0.95f && !((Node)hit["collider"]).HasMeta(NoClimb))
                {
                    if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"STAYS {_time:0.00}s at={GlobalPosition} other={(Vector3)hit["position"]}");
                    return true;
                }
                break;
            }
        }
        return false;
    }

    private const float RunUp = 0.36f; // how far before the edge it starts its run from, if there is room

    /// <summary>Steered away from it, or too long about it, it lets it be; else that way is where it is going.</summary>
    private void KeepOver(ref Vector3 wanted, ref int rung, ref bool still, float dt)
    {
        if (_overTo is not { } to) return;
        var way = Level(to - GlobalPosition).Normalized();
        _overFor += dt;
        if (_overFor > 3.5f || Level(to - GlobalPosition).Length() > 2f || !IsOnFloor() || (!still && wanted.Normalized().Dot(way) < 0f)) { if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"NOTOVER {_time:0.00}s for={_overFor:0.00} floor={IsOnFloor()} at={GlobalPosition}"); _overTo = null; return; }
        (wanted, rung, still) = (way, 3, false);
    }

    /// <summary>
    /// The run-up: turning to it, it steps back from the edge, low, as far as there is room; then off it goes, faster and
    /// faster, and near the edge it jumps. Already running at it, it only runs on.
    /// </summary>
    private void GoOver(Vector3 to, float dt)
    {
        var way = Level(to - GlobalPosition).Normalized();
        float toward = Flat(GlobalBasis.Z).Dot(way), edge = EdgeOver(to);

        float yaw = Mathf.Atan2(way.X, way.Z), turn = Mathf.AngleDifference(Rotation.Y, yaw);
        if (!_overRuns)
        {
            bool room = edge < RunUp && Supported(GlobalPosition - way * 0.015f, Rotation.Y, half: 0.03f, ahead: 0f, behind: 0.05f);
            bool running = Cat.Speed > 0.5f && toward > 0.8f;
            _overRuns = running || (toward > 0.97f && (!room || edge > RunUp - 0.08f)) || _overFor > 2f;
            var gait = _overRuns ? Asked(3) : room ? BackUp : Gait.Still;
            int stage = _overRuns ? 3 : room ? 2 : 1;
            if (stage != _overStage && !running) Cat.SlowTo(gait, _overRuns ? 0.16f : 0.12f);
            _overStage = stage;
        }
        if (_overRuns && toward > 0.9f && edge < 0.07f + Mathf.Max(0f, Cat.Speed) * 0.15f) { SpringOver(to, way, edge, dt); return; }

        float spin = Mathf.Clamp(turn * 9f, -5f, 5f);
        _spin += (spin - _spin) * (1f - Mathf.Exp(-dt * 14f));
        Rotation = Rotation with { Y = Rotation.Y + _spin * dt };
        var step = Flat(GlobalBasis.Z) * Cat.Speed;
        if (!Supported(GlobalPosition + step * dt, Rotation.Y, half: 0.03f, ahead: 0f, behind: 0.02f)) step = Vector3.Zero;
        Velocity = step;
        Slide();
        Cat.LookYaw = yaw;
        Cat.LookPitch = 0f;
        Cat.Alert = true;
    }

    private const float RunsOut = 0.2f; // how far its way carries it on once landed, at most

    /// <summary>Landed: how long it takes to run out (seconds), in the room there is before an edge or a wall; none if there is hardly any.</summary>
    private float? RunOut()
    {
        var on = new Vector3(Mathf.Sin(_jumpYaw), 0f, Mathf.Cos(_jumpYaw));
        float room = Mathf.Min(EdgeOver(GlobalPosition + on) - 0.1f, NearestAhead(on, 0.1f) - Nose - 0.03f);
        return room < 0.05f ? null : 2f * Mathf.Min(room, RunsOut) / Asked(3).Speed / PaperMesh.Cm;
    }

    private bool _overRuns;
    private int _overStage;
    private static readonly Gait BackUp = Gait.Trot with { Rung = 1, Rate = -2.6f, Crouch = 1.5f, Twist = 5f };

    /// <summary>Space a moment late, going down off an edge already but its hind paws still on it: over instead, if there is a top across.</summary>
    private bool OverInstead(float dt)
    {
        if (Cat.JumpGoal is not { Up: < 0f, Face: >= 0f } || Cat.JumpCarry.Y < -0.03f || TopAt(GlobalPosition) is not { High: > -SmallStep }) return false;
        var way = new Vector3(Mathf.Sin(_jumpYaw), 0f, Mathf.Cos(_jumpYaw));
        if (!FindOver(way)) return false;
        SpringOver(_overTo!.Value, Level(_overTo!.Value - GlobalPosition).Normalized(), EdgeOver(_overTo!.Value), dt, Cat.JumpComing);
        return true;
    }

    private float EdgeOver(Vector3 to)
    {
        var way = Level(to - GlobalPosition).Normalized();
        float edge = 0f;
        while (edge < 0.8f && TopAt(GlobalPosition + way * edge) is { High: > -SmallStep }) edge += 0.01f;
        return edge;
    }

    private void SpringOver(Vector3 to, Vector3 way, float edge, float dt, float? coming = null)
    {
        _overTo = null;
        float speed = coming ?? Mathf.Max(0f, Cat.Speed);
        // (This frame's stride first: never a frame standing still.)
        float stride = Mathf.Min(speed * dt, Mathf.Max(0f, edge - 0.03f));
        GlobalPosition += way * stride;
        edge -= stride;
        if (Ray(to + Vector3.Up * 0.05f, to + Vector3.Down * 0.1f, solid: true) is { Count: > 0 } under && (Node)under["collider"] is Pushable rolling) rolling.Brake();
        float off = Mathf.Max(0.01f, edge - 0.035f); // its hind paws well on the edge
        _jumpFrom = GlobalPosition;
        _jumpYaw = Mathf.Atan2(way.X, way.Z);
        _jumpAside = Vector3.Zero;
        float up = to.Y - GlobalPosition.Y, ahead = Level(to - GlobalPosition).Length();
        Cat.JumpOver(up, ahead, off, speed);
        Life.Tire(Life.Leapt);
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"OVER {_time:0.00}s up={up:0.00} ahead={ahead:0.00} edge={edge:0.00} coming={speed:0.00} from={GlobalPosition} to={to}");
        (_rung, _spin, _runUp, _runOff, _edgeBraking) = (-1, 0f, 0f, false, false);
    }
}
