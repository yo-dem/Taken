using System.Collections.Generic;
using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>Balls of wool (<see cref="Game.Wool"/>), one here and there where the kitten rests or passes, each its own colour.</summary>
public partial class Alley
{
    private readonly List<Wool> _wools = [];

    /// <summary>Railings: see <see cref="Wool.Rails"/>.</summary>
    private readonly List<StaticBody3D> _rails = [];

    /// <summary>Rugs and mats, for the wool to go over (<see cref="Wool.Mats"/>), in the world's space.</summary>
    private readonly List<(Transform3D At, Vector2 Half, float Thick)> _mats = [];

    private void Wools()
    {
        Yarn(_first.ToGlobal(new Vector3(1.54f, RoofHigh, -5.22f)), Red_);                    // by its bed
        Yarn(_first.ToGlobal(new Vector3(0.55f, CellarFloor, -2.45f)), Mustard);              // in the cellar
        Yarn(new Vector3(1.05f, 0f, BoxAt.Z + 0.42f), new Color(0.55f, 0.78f, 0.95f));                                   // near the cardboard box
        Yarn(_end.ToGlobal(new Vector3(0.5f, 0.012f, -2.75f)), new Color(0.62f, 0.76f, 0.66f)); // in the garage, by the cushion
    }

    private void Yarn(Vector3 foot, Color colour)
    {
        var ball = new Node3D();
        var wool = new Wool
        {
            Name = "Wool" + _wools.Count, Ball = ball, Mats = _mats, Rails = _rails, Cat = _player, Position = foot + Vector3.Up * (Wool.Radius + 0.002f),
            Thread = new StandardMaterial3D { AlbedoColor = colour, Roughness = 1f, CullMode = BaseMaterial3D.CullModeEnum.Disabled },
        };
        wool.AddChild(ball);
        const float R = Wool.Radius;
        var p = new Pieces();
        Ball(p, Vector3.Zero, R * 0.97f, colour * 0.85f);
        // Wound round and round, every bundle of turns another way.
        int k = 0;
        foreach (var axis in new Vector3[] { new(1f, 0.3f, 0.1f), new(0.1f, 0.5f, 1f), new(-0.7f, 1f, 0.4f), new(0.6f, 0.9f, 0.8f), new(1f, -0.6f, 0.7f) })
        {
            foreach (float off in new[] { -0.011f, -0.0037f, 0.0037f, 0.011f })
                p.Ring(new Transform3D(Pieces.Upright(axis), axis.Normalized() * off), Mathf.Sqrt(R * R - off * off) - 0.0012f, 0.0026f, 0.0026f, 14, colour * (0.95f + 0.09f * (k % 3)), 4);
            k++;
        }
        p.Into(ball, Plain);
        AddChild(wool);
        _wools.Add(wool);
        _player.Wools.Add(wool);
    }

    /// <summary>
    /// drive=wool: before ball n= (from=&lt;degrees&gt; round it, off=&lt;metres&gt;), the paw key held (tap=1 once): where it goes; through=1 runs into it instead.
    /// throw=1 (seed=): the balls sent off any way, again and again: STRAY (out of where one can go), LOST, NEVER (still rolling after 12 s): none.
    /// drop=x,y,z toward=x,y,z (the roof house's own space): ball n= sent off from there at that speed, where it goes. THREAD: more than one bit of its loose end goes through something, or it is drawn too long.
    /// </summary>
    private void PlayWool()
    {
        _player.View = null;
        float said = 0f;
        if (Shot.Args.ContainsKey("throw"))
        {
            var random = new RandomNumberGenerator { Seed = (ulong)Shot.Number("seed", 1f) };
            var began = _wools.ConvertAll(w => (At: w.GlobalPosition, Since: 0f));
            _player.Driver = t =>
            {
                for (int i = 0; i < _wools.Count; i++)
                {
                    var wool = _wools[i];
                    var at = _first.ToLocal(wool.GlobalPosition);
                    if (t > said && wool.Checked() is var (bits, far) && (bits > 1 || far > 0.36f)) GD.Print($"THREAD {t:0.0}s {wool.Name} {bits} long={far:0.00} at={at:0.00}");
                    bool roof = i == 0, house = at.X > CellarLeft - OuterWall - 0.05f && at.X < CellarRight + OuterWall + 0.05f && at.Z > CellarBack - OuterWall - 0.05f;
                    if (roof && !house || at.Y < -0.1f) { GD.Print($"STRAY {t:0.0}s {wool.Name} at={at:0.00}"); wool.GlobalPosition = began[i].At; }
                    if (t - began[i].Since > 12f) { GD.Print($"NEVER {t:0.0}s {wool.Name} at={at:0.00}"); began[i] = (began[i].At, t); }
                    if (!wool.Rests && t > 0.1f) continue;
                    began[i] = (began[i].At, t);
                    wool.Send(new Vector3(random.RandfRange(-2f, 2f), random.RandfRange(0f, 1.5f), random.RandfRange(-2f, 2f)));
                }
                if (t > said) said = t + 0.5f;
                return (Vector2.Zero, 0, false);
            };
            return;
        }
        var ball = _wools[(int)Shot.Number("n", 0f)];
        if (Shot.Args.TryGetValue("drop", out string? dropped))
        {
            Vector3 Read(string s) { var v = System.Array.ConvertAll(s.Split(','), x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)); return new Vector3(v[0], v[1], v[2]); }
            Vector3 at = _first.ToGlobal(Read(dropped)), way = _first.GlobalBasis * Read(Shot.Args["toward"]);
            _player.Position = _first.ToGlobal(new Vector3(2.2f, RoofHigh + 0.01f, -4.3f)); // (the house is drawn only from near)
            bool sent = false;
            _player.Driver = t =>
            {
                if (t > 0.5f && !sent) { sent = true; ball.Put(at); ball.Send(way); }
                if (t > said) { said = t + 0.25f; GD.Print($"DROP {t:0.0}s at={_first.ToLocal(ball.GlobalPosition):0.00} rests={ball.Rests} thread={ball.Checked()}"); }
                return (Vector2.Zero, 0, false);
            };
            return;
        }
        float from = Mathf.DegToRad(Shot.Number("from", 90f)), off = Shot.Number("off", 0.35f);
        var start = ball.Place;
        var back = new Vector3(Mathf.Sin(from), 0f, Mathf.Cos(from));
        (_player.Position, _player.Rotation) = (start + back * off + Vector3.Up * 0.01f, new Vector3(0f, from + Mathf.Pi, 0f));
        bool pressed = false;
        _player.Driver = t =>
        {
            if (t > said) { said = t + 0.5f; GD.Print($"WOOL {t:0.0}s off={ball.Place - start:0.00} cat={(_player.GlobalPosition - ball.Place).Length():0.00} rests={ball.Rests}"); }
            if (Shot.Args.ContainsKey("through")) return t is > 1f and < 3f ? (new Vector2(back.X, -back.Z), (int)Shot.Number("gait", 3f), false) : (Vector2.Zero, 0, false);
            if (t > 1f && !pressed) { pressed = true; _player.Paw(); }
            _player.PawHeld = pressed && !Shot.Args.ContainsKey("tap");
            return (Vector2.Zero, 0, false);
        };
    }
}
