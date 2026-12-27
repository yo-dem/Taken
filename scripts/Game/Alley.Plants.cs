using System.Collections.Generic;
using Godot;
using Taken.Cat;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// The florist's little plants, one here and one there up the lane, set down where people had put them: on things
/// one climbs, on the kerb, and by the shop. Only for the cat to bat at (<see cref="Plant"/>).
/// </summary>
public partial class Alley
{
    private readonly List<Plant> _plants = [];

    private void Plants()
    {
        Color red = new(0.92f, 0.42f, 0.38f), white = new(0.93f, 0.9f, 0.82f), blue = new(0.5f, 0.58f, 0.86f);
        Potted(_first.ToGlobal(new Vector3(2.44f, 0.5f, 5.36f)), 0, red);        // on the crate one climbs to the bin by
        Potted(_first.ToGlobal(new Vector3(2.24f, 1f, 6.45f)), 1, default);      // on the bin
        Potted(new Vector3(0.47f, 0.56f, 9.63f), 2, white);     // on the crate by the open box
        Potted(new Vector3(0.68f, Pavement + 0.002f, 18.3f), 1, default); // on the kerb
        Potted(new Vector3(0.13f, 0f, 20.36f), 0, blue);         // by the florist's window
        Potted(new Vector3(0.12f, 0f, 20.66f), 2, red);
    }

    /// <summary>One of three kinds: 0 leaves and a flower, 1 a spiky one, 2 a low leafy one with small flowers.</summary>
    private void Potted(Vector3 at, int kind, Color flower)
    {
        var plant = new Plant { Name = "Plant" + _plants.Count, Position = at, Pot = new Node3D(), Green = new Node3D { Position = new Vector3(0f, Plant.High - 0.008f, 0f) }, Soil = new Node3D { Visible = false } };
        plant.AddChild(plant.Pot);
        plant.Pot.AddChild(plant.Green);
        AddChild(plant);
        AddChild(plant.Soil);
        _plants.Add(plant);
        var random = new RandomNumberGenerator { Seed = (ulong)(31 + _plants.Count) };
        Color clay = _plants.Count % 2 == 0 ? new(0.66f, 0.38f, 0.28f) : new(0.74f, 0.4f, 0.28f), leaf = new(0.36f, 0.56f, 0.34f), earth = new(0.14f, 0.1f, 0.08f);
        void Round(Node3D into, float y, float high, float low, float top, Color colour) => into.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { BottomRadius = low, TopRadius = top, Height = high, RadialSegments = 9, Rings = 1 },
            MaterialOverride = Plain(colour),
            Position = new Vector3(0f, y + high / 2f, 0f),
        });
        const float R = Plant.Radius, High = Plant.High;
        Round(plant.Pot, 0f, High - 0.018f, R * 0.74f, R * 0.92f, clay);
        Round(plant.Pot, High - 0.022f, 0.022f, R, R, clay * 1.1f);
        Round(plant.Pot, High - 0.002f, 0.003f, R * 0.88f, R * 0.88f, earth);

        void Leaf(float turn, float lean, float tall, float wide, Color colour)
        {
            Vector3 L(float x, float y, float z) => new Vector3(x, y, z).Rotated(Vector3.Right, lean).Rotated(Vector3.Up, turn);
            foreach (float s in new[] { -1f, 1f })
                plant.Green.AddChild(new MeshInstance3D { Mesh = Folded([L(0f, 0f, 0f), L(s * wide, tall * 0.5f, 0.007f), L(0f, tall, 0.006f)]), MaterialOverride = Plain(colour) });
        }
        void Flower(Vector3 head, float size)
        {
            for (int k = 0; k < 5; k++)
                Part(plant.Green, head + new Vector3(size, 0f, 0f).Rotated(Vector3.Up, k * Mathf.Tau / 5f), new Vector3(size * 1.2f, size * 0.3f, size * 0.9f), flower, new Vector3(0f, k * 72f, 14f));
            Part(plant.Green, head + Vector3.Up * size * 0.2f, new Vector3(size, size * 0.6f, size) * 0.75f, Mustard);
        }
        if (kind == 0)
        {
            for (int i = 0; i < 7; i++) Leaf(i * 2.4f, 0.25f + 0.2f * (i % 3), 0.07f + 0.015f * (i % 2), 0.013f, i % 2 == 0 ? leaf : leaf * 0.8f);
            Stick(plant.Green, Vector3.Zero, new Vector3(0.006f, 0.105f, 0f), 0.005f, leaf * 0.8f);
            Flower(new Vector3(0.006f, 0.108f, 0f), 0.013f);
        }
        else if (kind == 1)
            for (int i = 0; i < 9; i++) Leaf(i * 2.4f, 0.06f + 0.055f * i, 0.125f - 0.007f * i, 0.008f, i % 2 == 0 ? new Color(0.4f, 0.6f, 0.5f) : new Color(0.32f, 0.5f, 0.42f));
        else
        {
            // Short broad leaves all round, in two tiers, and small flowers over them.
            for (int i = 0; i < 15; i++) Leaf(i * 2.4f, i < 9 ? 1.05f - 0.03f * i : 0.55f - 0.08f * (i - 9), i < 9 ? 0.06f : 0.068f, 0.017f, leaf * (0.75f + 0.12f * (i % 3)));
            for (int i = 0; i < 4; i++)
            {
                var head = new Vector3(0.022f, 0.074f - 0.005f * i, 0f).Rotated(Vector3.Up, i * 1.7f + 0.4f);
                Stick(plant.Green, Vector3.Zero, head, 0.003f, leaf * 0.8f);
                Flower(head, 0.008f);
            }
        }

        // What it breaks into.
        Round(plant.Soil, 0.001f, 0.018f, 0.055f, 0.018f, earth);
        for (int i = 0; i < 8; i++)
        {
            float a = random.RandfRange(0.013f, 0.026f), b = random.RandfRange(0.012f, 0.024f);
            var shard = new Node3D { Visible = false };
            shard.AddChild(new MeshInstance3D { Mesh = Folded([new(-a, 0f, -b), new(a * 0.7f, 0.006f, -b * 0.8f), new(a, 0.002f, b * 0.4f), new(-a * 0.2f, 0.007f, b)]), MaterialOverride = Plain(i % 3 == 0 ? clay * 1.1f : clay) });
            AddChild(shard);
            plant.Shards.Add(shard);
        }
    }

    /// <summary>drive=paw: before plant n= (from=&lt;degrees&gt; round it, 90 from the lane's left; off=&lt;metres&gt;), the key held; tap=1 pressed once only; away=&lt;s&gt; runs off then (slant=&lt;degrees&gt;), space=&lt;s&gt; Space then.</summary>
    private void PawPlant()
    {
        var plant = _plants[(int)Shot.Number("n", 0f)];
        float from = Mathf.DegToRad(Shot.Number("from", 90f));
        _player.View = null;
        _player.Position = plant.Position + new Vector3(Mathf.Sin(from), 0f, Mathf.Cos(from)) * Shot.Number("off", 0.3f) + Vector3.Up * 0.01f;
        _player.Rotation = new Vector3(0f, from + Mathf.Pi + Mathf.DegToRad(Shot.Number("facing", 0f)), 0f);
        bool pressed = false;
        _player.Driver = t =>
        {
            if (t > 1f && !pressed) { pressed = true; _player.Paw(); }
            _player.PawHeld = pressed && !Shot.Args.ContainsKey("tap");
            if (t > Shot.Number("away", 99f)) return (Vector2.Up.Rotated(Mathf.DegToRad(Shot.Number("slant", 0f))), 3, false); // off somewhere in the middle of it
            return (Vector2.Zero, 0, Mathf.Abs(t - Shot.Number("space", -9f)) < 0.009f);
        };
    }

    /// <summary>drive=bed: the same by the cushion, to sleep on it (which=&lt;n&gt; another: 0 and 1 in the garage, 2 to 4 on the roof; below=&lt;m&gt; from so much lower, for a seat).</summary>
    private void GoSleep()
    {
        var bed = _cushions[(int)Shot.Number("which", 0f)];
        float from = Mathf.DegToRad(Shot.Number("from", 270f)), said = 0f;
        _player.View = null;
        _player.Position = bed + new Vector3(Mathf.Sin(from), 0f, Mathf.Cos(from)) * Shot.Number("off", 0.45f) + Vector3.Down * Shot.Number("below", 0f);
        _player.Rotation = new Vector3(0f, from + Mathf.Pi + Mathf.DegToRad(Shot.Number("facing", 0f)), 0f);
        if (Shot.Args.ContainsKey("across"))
        {
            // across=<cm aside of its middle>: over it instead, on and off again, and back.
            var on = -new Vector3(Mathf.Sin(from), 0f, Mathf.Cos(from));
            _player.Position += on.Cross(Vector3.Up) * Shot.Number("across", 0f) / 100f;
            var way = new Vector2(-on.X, on.Z);
            _player.Driver = t => t % 3f is > 1f and < 2.6f ? (way * (t % 6f < 3f ? 1f : -1f), (int)Shot.Number("gait", 3f), false) : (Vector2.Zero, 0, false);
            return;
        }
        bool pressed = false;
        _player.Driver = t =>
        {
            if (t > 1f && !pressed) { pressed = true; _player.Paw(); }
            if (t > said) { said = t + 1f; GD.Print($"SLEEP {t:0.0}s health={Life.Health:0.0} asleep={_player.Idle.Asleep} at={_player.GlobalPosition - bed:0.000}"); }
            return t > Shot.Number("away", 99f) ? (Vector2.Left, 3, false) : (Vector2.Zero, 0, false);
        };
    }

    /// <summary>
    /// drive=low: sits with the key, creeps off, turns all ways, lies there, gets up with it running, down again as it runs, a jump out of it.
    /// </summary>
    private void GoAboutLow()
    {
        float[] presses = [1.5f, 9f, 11f];
        int pressed = 0;
        float said = 0f;
        _player.Driver = t =>
        {
            if (pressed == 0 && t > 0.3f && t < 0.35f && _player.Cat.CurrentPose == Taken.Cat.CatPose.Sitting) _player.Stand(); // on its feet first
            if (pressed < presses.Length && t >= presses[pressed]) { pressed++; _player.Low(); }
            if (t > said) { said = t + 0.25f; GD.Print($"POSE {t:0.0}s {_player.Cat.CurrentPose.Name} speed={_player.Cat.Speed:0.00} at={_player.GlobalPosition:0.00} yaw={_player.RotationDegrees.Y:0}"); }
            var way = t < 3.5f ? Vector2.Zero : t < 5f ? Vector2.Up : t < 6f ? Vector2.Right : t < 7.5f ? Vector2.Down : t < 8.5f ? Vector2.Zero : t < 13.5f ? Vector2.Up : Vector2.Zero;
            return (way, way == Vector2.Zero ? 0 : 3, Mathf.Abs(t - 12.5f) < 0.009f);
        };
    }

    /// <summary>
    /// drive=chair: under it from all round, straight and aside (gait=), says UNDER how far it got past, or HELD; up=1: with Space,
    /// says ON or NOJUMP; from=<n> begins at that try. sleep=1: up, then the paw key (below=1: the key from the floor): curled up there; away=<s> off it then.
    /// mad=1 (seed=): any way at all about it, with Space now and then: STUCK, OUT.
    /// </summary>
    private void AboutChair()
    {
        const float Each = 3.5f;
        var seat = _cushions[1];
        var middle = seat with { Y = 0.012f };
        var random = new RandomNumberGenerator { Seed = (ulong)Shot.Number("seed", 1f) };
        int n = (int)Shot.Number("from", 0f) - 1, gait = (int)Shot.Number("gait", 3f);
        bool up = Shot.Args.ContainsKey("up"), sleep = Shot.Args.ContainsKey("sleep"), mad = Shot.Args.ContainsKey("mad"), pressed = false, again = false;
        float next = 0f, best = 0f, since = 0f, said = 0f;
        var (way, spot, start) = (Vector2.Zero, Vector3.Zero, Vector3.Zero);
        if (!Shot.Args.ContainsKey("view")) _player.View = null;
        bool Free(Vector3 at) => _end.ToLocal(at) is var p && p.X is > 0.3f and < 2.62f && p.Z is > -4.6f and < -1.38f;
        _player.Driver = t =>
        {
            var at = _player.GlobalPosition;
            if (mad)
            {
                if (!Free(at) && !(_end.ToLocal(at) is var q && q.X is > RoomLeft and < RoomRight && q.Z is > RoomBack and < 0.5f)) GD.Print($"OUT {t:0.0}s at={_end.ToLocal(at):0.00}");
                if (at.DistanceTo(spot) > 0.15f) (spot, since) = (at, t);
                if (t > since + 6f) { GD.Print($"STUCK {t:0.0}s at={_end.ToLocal(at):0.00} from the chair {at - middle:0.00}"); since = t; }
                if (t > next || (_player.Settled && (at - middle).Length() > 0.9f))
                {
                    if ((at - middle).Length() > 0.9f || t < 0.1f) { _player.Position = middle + new Vector3(random.RandfRange(-0.1f, 0.1f), 0.01f, random.RandfRange(-0.1f, 0.1f)); since = t; }
                    (next, way) = (t + random.RandfRange(0.4f, 1.5f), Vector2.Up.Rotated(random.Randf() * Mathf.Tau));
                }
                return (way, t % 9f < 6f ? 3 : 2, t % 2.3f < 0.017f);
            }
            if (t < 1f) return (Vector2.Zero, 0, false);
            if (t > next && !(sleep && next > 0f))
            {
                if (next > 0f)
                    GD.Print(up ? $"CHAIR #{n} {(Mathf.Abs(at.Y - seat.Y) < 0.03f ? "ON" : "NOJUMP")} at={at - seat:0.000}" : $"CHAIR #{n} {(best > 0.12f ? "UNDER" : "HELD")} past={best:0.00} at={at - middle:0.00}");
                float turn = 0f;
                Vector3 aside = Vector3.Zero;
                do
                {
                    turn = Mathf.DegToRad(++n * 25f);
                    way = Vector2.Up.Rotated(turn);
                    aside = new Vector3(-way.X, 0f, way.Y).Cross(Vector3.Up) * ((n * 7 % 5 - 2) * 0.05f);
                    start = middle - new Vector3(-way.X, 0f, way.Y) * 0.5f + aside;
                } while (!Free(start));
                (next, best) = (t + Each, -1f);
                _player.Position = start + Vector3.Up * 0.005f;
                _player.Rotation = new Vector3(0f, Mathf.Atan2(-way.X, way.Y), 0f);
                _player.Velocity = Vector3.Zero;
            }
            var on = new Vector3(-way.X, 0f, way.Y);
            best = Mathf.Max(best, (at - middle).Dot(on));
            float into = t - next + Each;
            if (sleep)
            {
                if (into > (Shot.Args.ContainsKey("below") ? 0.8f : 3f) + (pressed ? 3f : 0f) && (!pressed || !again)) { (again, pressed) = (pressed, true); _player.Paw(); } // (a drawing near takes the first)
                if (t > said) { said = t + 1f; GD.Print($"SLEEP {t:0.0}s health={Life.Health:0.0} asleep={_player.Idle.Asleep} at={at - seat:0.000}"); }
                if (into > Shot.Number("away", 99f)) return (-way, 3, false);
            }
            // (Up: Space, and stop once on it.)
            if (sleep && Shot.Args.ContainsKey("below")) return (Vector2.Zero, 0, false);
            if (up || sleep) return into is < 0.4f or > 1.3f || at.Y > 0.2f ? (Vector2.Zero, 0, false) : (way, gait, into % 0.3f < 0.017f);
            return into < 0.4f || !Free(at + on * 0.1f) ? (Vector2.Zero, 0, false) : (way, gait, false);
        };
    }

    /// <summary>drive=drink: before the bowl of milk (which=1 the one on the roof; from=&lt;degrees&gt; round it, off=&lt;metres&gt;), the key pressed; away=&lt;s&gt; walks off then.</summary>
    private void DrinkMilk()
    {
        var bowl = _bowls[(int)Shot.Number("which", 0f)];
        float from = Mathf.DegToRad(Shot.Number("from", 180f)), said = 0f;
        _player.View = null;
        _player.Position = bowl.GlobalPosition + new Vector3(Mathf.Sin(from), 0f, Mathf.Cos(from)) * Shot.Number("off", 0.3f) + Vector3.Up * 0.01f;
        _player.Rotation = new Vector3(0f, from + Mathf.Pi + Mathf.DegToRad(Shot.Number("facing", 0f)), 0f);
        bool pressed = false;
        _player.Driver = t =>
        {
            if (t > 1f && !pressed) { pressed = true; _player.Paw(); }
            if (t > said) { said = t + 1f; GD.Print($"DRINK {t:0.0}s food={Life.Food:0.0} milk={bowl.Milk:0.00} far={(_player.GlobalPosition - bowl.GlobalPosition).Length():0.000}"); }
            return t > Shot.Number("away", 99f) ? (Vector2.Up, 3, false) : (Vector2.Zero, 0, false);
        };
    }
}
