using System.Collections.Generic;
using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>For checking: up onto everything in the garage.</summary>
public partial class Alley
{
    /// <summary>drive=barrels (gait=): from the keg up onto the barrel, the tall one, and down again, Space pressed once for each; then the same at a run, Space held.</summary>
    private void ClimbBarrels()
    {
        Vector3[] tops = [new(-0.15f, 0.352f, -3.8f), new(-0.11f, 0.552f, -4.19f), new(-0.1f, 0.772f, -4.64f), new(-0.11f, 0.552f, -4.19f), new(-0.15f, 0.352f, -3.8f)];
        _player.View = null;
        int at = -1;
        float began = 0f;
        _player.Driver = t =>
        {
            if (at < 0)
            {
                (_player.Position, _player.Rotation, at) = (_end.ToGlobal(tops[0]) + Vector3.Up * 0.01f, new Vector3(0f, 0f, 0f), 0);
                began = t;
                return (Vector2.Zero, 0, false);
            }
            var here = _player.GlobalPosition;
            if (at + 1 >= tops.Length) return (Vector2.Zero, 0, false);
            var goal = _end.ToGlobal(tops[at + 1]);
            var to = (goal - here) with { Y = 0f };
            float into = t - began;
            if (into > 0.7f && _player.Settled && Mathf.Abs(here.Y - goal.Y) < 0.03f || into > 5f)
            {
                GD.Print($"BARREL {at + 1} {(Mathf.Abs(here.Y - goal.Y) < 0.03f ? "ON" : "NO")} after={into:0.0} off={to.Length():0.00}");
                at++;
                began = t;
                return (Vector2.Zero, 0, false);
            }
            if (into < 0.6f) return (Vector2.Zero, 0, false);
            return (new Vector2(-to.X, to.Z).Normalized(), (int)Shot.Number("gait", 3f), into % 1.2f is > 0.6f and < 0.617f);
        };
    }

    /// <summary>
    /// drive=climb: from one thing onto the next in the garage, each from a few places, standing and going (n=<which> alone): ON, or NO and where it
    /// ended; then on over it and down: DOWN how it came to the floor. mad=1 (seed=): any way at all, Space now and then, beginning on each in turn: STUCK, OUT.
    /// </summary>
    private void ClimbGarage()
    {
        var up = Vector3.Up;
        (string Name, Vector3 From, Vector3 To)[] steps =
        [
            ("chair", new(1.85f, 0f, -1.49f), new(2.28f, 0.467f, -1.49f)),
            ("chair from the room", new(2.2f, 0f, -1.95f), new(2.28f, 0.467f, -1.49f)),
            ("bench", new(2.28f, 0.467f, -1.5f), new(2.28f, 0.852f, -1.15f)),
            ("footboard", new(2.45f, 0f, -2.52f), new(2.9f, 0.257f, -2.52f)),
            ("seat", new(2.92f, 0.257f, -2.5f), new(2.91f, 0.762f, -2.9f)),
            ("trunk", new(2.45f, 0f, -3.8f), new(3.0f, 0.492f, -3.8f)),
            ("seat from trunk", new(2.95f, 0.492f, -3.8f), new(2.92f, 0.762f, -3.4f)),
            ("shelves", new(3.02f, 0.492f, -3.8f), new(3.03f, 0.992f, -4.2f)),
            ("keg", new(0.35f, 0f, -3.8f), new(-0.15f, 0.352f, -3.8f)),
            ("barrel from keg", new(-0.15f, 0.352f, -3.8f), new(-0.11f, 0.552f, -4.19f)),
            ("barrel", new(0.45f, 0f, -4.19f), new(-0.11f, 0.552f, -4.19f)),
            ("tall barrel", new(-0.11f, 0.552f, -4.19f), new(-0.1f, 0.772f, -4.64f)),
            ("tyres", new(0.5f, 0f, -1f), new(-0.06f, 0.295f, -1f)),
        ];
        const float Each = 5f;
        _player.View = null;
        if (Shot.Args.ContainsKey("mad"))
        {
            var random = new RandomNumberGenerator { Seed = (ulong)Shot.Number("seed", 1f) };
            int at = -1;
            float turn = 0f, move = 0f, since = 0f;
            var (going, spot) = (Vector2.Zero, Vector3.Zero);
            _player.Driver = t =>
            {
                if (t > move)
                {
                    move = t + 9f;
                    _player.Position = _end.ToGlobal(steps[++at % steps.Length].To + up * 0.005f);
                    (spot, since) = (_player.Position, t);
                    return (Vector2.Zero, 0, false);
                }
                var here = _player.GlobalPosition;
                var p = _end.ToLocal(here);
                if (p.Y is < -0.05f or > 1.3f || p.X < RoomLeft || p.X > RoomRight || p.Z < RoomBack) GD.Print($"OUT {t:0.0}s at={p:0.00}");
                if (here.DistanceTo(spot) > 0.1f) (spot, since) = (here, t);
                if (t > since + 5f) { GD.Print($"STUCK {t:0.0}s at={p:0.00}"); since = t; }
                if (t > turn) (turn, going) = (t + random.RandfRange(0.4f, 1.6f), Vector2.Up.Rotated(random.Randf() * Mathf.Tau));
                return (going, t % 9f < 6f ? 3 : 2, t % 0.9f < 0.017f);
            };
            return;
        }
        int shown = -1, only = (int)Shot.Number("n", -1f);
        bool told = false, on = false;
        string what = "";
        _player.Driver = t =>
        {
            int k = (int)(t / Each), n = only >= 0 ? only : k / 3, go = k % 3; // each: from a stand, at a run, a little aside
            float into = t % Each;
            if (n >= steps.Length) return (Vector2.Zero, 0, false);
            var (name, from, to) = steps[n];
            var aside = ((to - from) with { Y = 0f }).Normalized().Cross(up) * (go == 2 ? 0.06f : 0f);
            Vector3 a = _end.ToGlobal(from + aside), b = _end.ToGlobal(to), way3 = (b - a) with { Y = 0f };
            var way = new Vector2(-way3.X, way3.Z).Normalized();
            if (k != shown)
            {
                (shown, told, on, what) = (k, false, false, $"CLIMB {n} {name} go={go}");
                _player.Position = a + up * 0.01f;
                _player.Rotation = new Vector3(0f, Mathf.Atan2(way3.X, way3.Z), 0f);
                _player.Velocity = Vector3.Zero;
                return (Vector2.Zero, 0, false);
            }
            on |= _player.Settled && Mathf.Abs(_player.GlobalPosition.Y - b.Y) < 0.03f;
            if (into > 3f && !told) { told = true; GD.Print($"{what} {(on ? "ON" : "NO")} at={_end.ToLocal(_player.GlobalPosition):0.00} settled={_player.Settled}"); }
            if (into > 3.2f) return (Vector2.Up.Rotated(k * 1.3f), 3, false); // off it, any way
            if (on || into < 0.4f) return (Vector2.Zero, 0, false);
            return (way, go == 1 ? 3 : 2, into % 0.25f < 0.017f);
        };
    }
}
