using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// Over a gap: with Space near an edge, going or standing, and another top across it within reach (a carton, a crate,
/// a bin), it goes up to the edge and jumps over onto it, landing well inside.
/// </summary>
public partial class CatController
{
    // The widest gap: three times its own length (20 cm, without the tail). How much higher or lower the other top may be.
    private const float WidestGap = 0.6f, OverUp = 0.25f, OverDown = 0.36f;
    private const float OverTurn = 0.6f; // radians: how far aside of the way it faces it looks for one

    private Vector3? _overTo; // on its way to the edge to jump there
    private float _overFor;

    /// <summary>Space: whether there is somewhere to jump over to, that way; it is on its way then.</summary>
    private bool FindOver(Vector3 way)
    {
        (float Cost, Vector3 At)? best = null;
        for (int k = -6; k <= 6; k++)
        {
            float turn = OverTurn * k / 6f;
            var to = way.Rotated(Vector3.Up, turn);
            if (Across(to) is not { } at) continue;
            float cost = Level(at - GlobalPosition).Length() + 0.35f * Mathf.Abs(turn);
            if (best is null || cost < best.Value.Cost) best = (cost, at);
        }
        if (best is null) return false;
        (_overTo, _overFor) = (best.Value.At, 0f);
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
        for (float d = 0f; d < 0.45f + WidestGap; d += Step)
        {
            var top = TopAt(GlobalPosition + way * d);
            float high = top?.High ?? -3f;
            if (edge < 0f)
            {
                if (high > SmallStep) return null; // something in the way first
                if (high > -SmallStep) { if (d > 0.45f) return null; continue; }
                (edge, floor) = (d, high);
                continue;
            }
            if (d - edge > WidestGap + Step) return null;
            floor = Mathf.Min(floor, high);
            if (high < floor + 0.1f) continue;
            // The far side: a top to stand on, no higher nor lower than it can jump, or nothing over there.
            if (!top!.Value.Good || high > OverUp || high < -OverDown) return null;
            foreach (float inside in new[] { 0.13f, 0.1f, 0.16f, 0.07f })
            {
                var at = GlobalPosition + way * (d + inside) + Vector3.Up * high;
                if (Supported(at, yaw, half: 0.04f, ahead: 0.07f, behind: 0.05f) && Clear(at, way)) return at;
            }
            return null;
        }
        return null;
    }

    /// <summary>Nothing in the way of its arc, nor over its head when it lands.</summary>
    private bool Clear(Vector3 to, Vector3 way)
    {
        var from = GlobalPosition;
        float far = Level(to - from).Length(), apex = Mathf.Max(0f, to.Y - from.Y) + 0.06f + 0.14f * far;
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

    /// <summary>On its way to the edge: true once it has jumped; steered away, or too long about it, it lets it be.</summary>
    private bool GoOver(ref Vector3 wanted, ref int rung, float dt)
    {
        if (_overTo is not { } to) return false;
        var way = Level(to - GlobalPosition).Normalized();
        var facing = Flat(GlobalBasis.Z);
        _overFor += dt;
        if (_overFor > 2.5f || !IsOnFloor() || (wanted.LengthSquared() > 0.01f && wanted.Normalized().Dot(way) < 0.4f)) { _overTo = null; return false; }
        float edge = 0f;
        while (edge < 0.5f && TopAt(GlobalPosition + way * edge) is { High: > -SmallStep }) edge += 0.01f;
        // Close enough, and all but facing it, whatever is left it turns as it gathers.
        if (edge > 0.07f + Cat.Speed * 0.08f || facing.Dot(way) < 0.8f)
        {
            (wanted, rung) = (way, Cat.Speed > 0.4f ? 3 : 2);
            // At the very edge there is no room to walk round: it turns as it gathers.
            if (edge > 0.07f || facing.Dot(way) < 0.5f) return false;
        }
        _overTo = null;
        if (Ray(to + Vector3.Up * 0.05f, to + Vector3.Down * 0.1f, solid: true) is { Count: > 0 } under && (Node)under["collider"] is Pushable rolling) rolling.Brake();
        // (This frame's stride first: never a frame standing still.)
        float stride = Mathf.Min(Cat.Speed * dt, Mathf.Max(0f, edge - 0.03f));
        GlobalPosition += way * stride;
        edge -= stride;
        float off = Mathf.Max(0.01f, edge - 0.035f); // its hind paws well on the edge
        _jumpFrom = GlobalPosition;
        _jumpYaw = Mathf.Atan2(way.X, way.Z);
        _jumpAside = Vector3.Zero;
        Idle.Wake();
        float up = to.Y - GlobalPosition.Y, ahead = Level(to - GlobalPosition).Length();
        Cat.JumpOver(up, ahead, off, Cat.Speed * Mathf.Max(0f, facing.Dot(way)));
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"OVER {_time:0.00}s up={up:0.00} ahead={ahead:0.00} edge={edge:0.00} from={GlobalPosition} to={to}");
        (_rung, _spin, _runUp, _runOff, _edgeBraking) = (-1, 0f, 0f, false, false);
        return true;
    }
}
