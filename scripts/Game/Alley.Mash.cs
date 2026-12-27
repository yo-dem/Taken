using System.Collections.Generic;
using Godot;
using Taken.Cat;
using Taken.Tools;

namespace Taken.Game;

public partial class Alley
{
    /// <summary>
    /// drive=mash (seed=, only=&lt;n&gt;, on=bed|roof|lane|garage): the keys pressed any way, quickly, as a player in a hurry does: woken on its bed, then about the roof, the lane
    /// and the garage, a new place every few seconds. TREADS: its legs going and its body not, for longer than a moment, however the keys change; RUNSON: going on with nothing held.
    /// </summary>
    private void MashKeys() // (RoomFor: not inside a carton)
    {
        const float Each = 7f, Dt = 1f / 60f;
        const int Over = 24; // frames looked at together
        _player.View = null;
        int seed = (int)Shot.Number("seed", 1f), only = (int)Shot.Number("only", -1f), shown = -1, spells = 0;
        string on = Shot.Args.GetValueOrDefault("on", "bed");
        var random = new RandomNumberGenerator();
        var seen = new Queue<(float Legs, float Went)>();
        var (held, until, gait, free, was, start) = (Vector2.Zero, 0f, 3, 0f, Vector3.Zero, Vector3.Zero);
        float round = 0f, legs = 0f, quiet = 0f, spot = 0f, worst = 0f;
        var (began, one, from, busy) = (Vector3.Zero, Vector2.Down, Vector3.Zero, 0f);
        void Told(float t)
        {
            if (spot > 0f)
            {
                spells++;
                GD.Print($"TREADS seed={seed} try={shown} {t % Each:0.00}s for={spot:0.00}s legs={worst:0.00} at={(on is "bed" or "roof" ? _first.ToLocal(began) : began):0.00} faces={Mathf.RadToDeg(_player.Rotation.Y):0}");
            }
            (spot, worst) = (0f, 0f);
        }
        _player.Driver = t =>
        {
            int n = only >= 0 ? only : (int)(t / Each);
            var at = _player.GlobalPosition;
            if (n != shown)
            {
                Told(t);
                shown = n;
                random.Seed = (ulong)(seed * 100003 + n);
                start = on switch
                {
                    "bed" => _first.ToGlobal(RoofBed),
                    "roof" => _first.ToGlobal(new Vector3(random.RandfRange(0.1f, 2.7f), RoofHigh, random.RandfRange(-5.9f, -1.6f))),
                    "garage" => _end.ToGlobal(new Vector3(random.RandfRange(0.4f, 2.6f), 0.012f, random.RandfRange(-4.2f, -1.4f))),
                    _ => new Vector3(random.RandfRange(0.4f, 2.6f), 0f, random.RandfRange(1f, 23f)),
                };
                if (on == "lane") for (int i = 0; i < 400 && !RoomFor(start); i++) start = new Vector3(random.RandfRange(0.3f, 2.7f), 0f, random.RandfRange(1f, 23f));
                (_player.Position, _player.Velocity) = (start + Vector3.Up * 0.004f, Vector3.Zero);
                _player.Rotation = new Vector3(0f, on == "bed" ? Mathf.Pi / 2f : random.Randf() * Mathf.Tau, 0f);
                if (on == "bed" && t > 0.1f) { _player.Cat.Transition(CatPose.Curled, null, 0.1f); _player.Cat.Doze(); _player.Idle.Sleep(); }
                (was, legs, until, held, quiet) = (start, 0f, 0f, Vector2.Zero, 0f);
                one = Vector2.Down.Rotated(random.RandiRange(0, 7) * Mathf.Pi / 4f);
                (busy, from) = (0f, start);
                seen.Clear();
                return (Vector2.Zero, 0, false);
            }
            float into = t % Each;
            bool plain = _player.Settled && !_player.Cat.Turning && _player.Crawling is null && !_player.Pushing;
            float went = (at - was).Length();
            if (into > 0.3f && plain && went < 0.1f) seen.Enqueue((legs * Dt, went)); else seen.Clear();
            while (seen.Count > Over) seen.Dequeue();
            float a = 0f, b = 0f;
            foreach (var (l, w) in seen) (a, b) = (a + l, b + w);
            if (seen.Count == Over && a > 0.13f * Over * Dt && b < 0.5f * a)
            {
                if (spot == 0f) began = at;
                spot += Dt;
                worst = Mathf.Max(worst, legs);
            }
            else Told(t);
            quiet = held == Vector2.Zero ? quiet + Dt : 0f;
            if (quiet > 1.6f && legs > 0.05f && plain && free <= 0f) { free = 1f; GD.Print($"RUNSON seed={seed} try={n} {into:0.00}s legs={legs:0.00} at={at:0.00}"); }
            free -= Dt;
            // Whatever it is doing: busy on its legs all the while, and still about the same place.
            var (rate, _) = _player.Cat.Stride;
            if (into < 0.4f || (rate < 0.8f && !_player.Cat.Turning) || (at - from).Length() > 0.12f) { if (busy > 1f) GD.Print($"BUSY seed={seed} try={n} {into:0.00}s for={busy:0.00}s turning={round / busy:0.00} at={(on is "bed" or "roof" ? _first.ToLocal(from) : from):0.00} faces={Mathf.RadToDeg(_player.Rotation.Y):0} pose={_player.Cat.CurrentPose.Name}"); (busy, round, from) = (0f, 0f, at); }
            else (busy, round) = (busy + Dt, round + (_player.Cat.Turning ? Dt : 0f));
            (was, legs) = (at, _player.Cat.Speed);
            if (into < 0.4f) return (Vector2.Zero, 0, false);
            if (t > until)
            {
                // Mostly quick changes, one now and then kept; two keys at once, or none.
                bool kept = random.Randf() < 0.18f;
                until = t + (kept ? random.RandfRange(0.5f, 1.8f) : random.RandfRange(0.02f, 0.28f));
                if (n % 3 == 1) held = held == Vector2.Zero ? one : Vector2.Zero;                          // one key, again and again
                else if (n % 3 == 2) held = random.Randf() < 0.15f ? Vector2.Zero : held == one ? -one : one; // to and fro
                else held = random.Randf() < 0.2f ? Vector2.Zero : Vector2.Down.Rotated(random.RandiRange(0, 7) * Mathf.Pi / 4f);
                gait = random.Randf() < 0.12f ? 2 : 3;
            }
            return (held, held == Vector2.Zero ? 0 : gait, Shot.Args.ContainsKey("space") && random.Randf() < 0.02f);
        };
    }

    private bool RoomFor(Vector3 at)
    {
        using var room = new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = 0.13f }, Transform = new Transform3D(Basis.Identity, at + Vector3.Up * 0.2f), CollisionMask = uint.MaxValue ^ CatController.SlopeLayer, Exclude = [_player.GetRid()] };
        return GetWorld3D().DirectSpaceState.IntersectShape(room, 1).Count == 0;
    }
}
