using System.Collections.Generic;
using Godot;
using Taken.Cat;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// Cartons that have come down off the barrier's heap, on both sides of it: one alone the furthest off, more the nearer.
/// Single ones the cat can jump onto, and stacks it cannot; the last stack stands before the gap and hides it until one
/// is round it. Few, and none in a row.
/// </summary>
public partial class Alley
{
    private void Cartons()
    {
        var about = new Node3D { Name = "Cartons" };
        AddChild(about);
        var random = new RandomNumberGenerator { Seed = 47 }; // its own, so the rest stays as it was
        int n = 0;

        // One carton, by the middle of its foot; solid just as it is drawn. As high as the cat jumps, no higher.
        void Low(float x, float z, Vector3 size, float yaw, bool label = false)
        {
            float floor = x < 0.8f ? Pavement : 0f;
            var at = new Vector3(x, floor + size.Y / 2f + 0.002f, z);
            Carton(about, random, n++, at, size, yaw, label: label);
            Firm(about, 1, at, size, yaw, climbed: true);
        }

        // Two or three on top of each other, each turned its own way: a wall to the cat, even from the top of a low one.
        void Stack(float x, float z, float yaw, params (Vector3 Size, float Yaw)[] cartons)
        {
            float floor = x < 0.8f ? Pavement : 0f, y = floor;
            for (int i = 0; i < cartons.Length; i++)
            {
                var (size, turn) = cartons[i];
                Carton(about, random, n++, new Vector3(x, y + size.Y / 2f + 0.002f, z), size, yaw + turn, flaps: i == cartons.Length - 1 && i % 2 == 1 ? 1 : 0, label: i == 0);
                y += size.Y + 0.002f;
            }
            var foot = cartons[0].Size;
            Firm(about, cartons.Length, new Vector3(x, (floor + y) / 2f, z), new Vector3(foot.X, y - floor, foot.Z), yaw + cartons[0].Yaw, climbed: false);
        }

        // Either all but touching or well apart: never a slot that the cat could squeeze into and not turn round in.
        Low(2.15f, 10.55f, new(0.56f, 0.44f, 0.52f), -14f, label: true);
        Stack(2.72f, 11.6f, 8f, (new(0.6f, 0.52f, 0.5f), 0f), (new(0.52f, 0.46f, 0.46f), -13f));
        Stack(0.4f, 12.05f, -5f, (new(0.66f, 0.54f, 0.5f), 0f), (new(0.54f, 0.44f, 0.46f), 11f));
        // (Near enough to the first to jump over to it.)
        Low(1.5f, 11.5f, new(0.54f, 0.46f, 0.52f), 17f);
        // Before the gap.
        Stack(1.86f, 13.02f, -9f, (new(0.58f, 0.52f, 0.52f), 0f), (new(0.5f, 0.44f, 0.46f), 15f));
        Low(2.45f, 12.96f, new(0.52f, 0.42f, 0.48f), 6f);
        // Beyond.
        Stack(2.7f, 16.75f, 7f, (new(0.58f, 0.5f, 0.52f), 0f), (new(0.48f, 0.42f, 0.44f), -16f));
        Low(2.2f, 17.3f, new(0.52f, 0.43f, 0.5f), -12f, label: true);
        // After the corner, the first ones; and the two that shut the narrows from wall to wall (no slit beside them).
        Low(2.58f, 1.76f, new(0.54f, 0.42f, 0.5f), 14f, label: true);
        Stack(1.35f, 2.95f, -9f, (new(0.6f, 0.5f, 0.52f), 0f), (new(0.5f, 0.42f, 0.44f), 14f));
        Low(ShedOut + 0.29f, 6.3f, new(0.59f, 0.46f, 0.54f), 2f);
        Low(ShedOut + 0.87f, 6.38f, new(0.58f, 0.42f, 0.52f), -2f, label: true);
    }

    /// <summary>What is solid of the last cartons drawn: a box turned as they are; or a wall, never climbed. They can vanish.</summary>
    private void Firm(Node3D about, int drawn, Vector3 at, Vector3 size, float yaw, bool climbed)
    {
        var body = new StaticBody3D { Position = at, RotationDegrees = new Vector3(0f, yaw, 0f) };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        if (!climbed) body.SetMeta(CatController.NoClimb, true);
        AddChild(body);
        var looks = new List<ShaderMaterial>();
        for (int i = 1; i <= drawn; i++)
            foreach (var mesh in about.GetChild(-i).FindChildren("*", "MeshInstance3D", true, false)) looks.Add(Vanishing((MeshInstance3D)mesh));
        _screens.Add(new Screen(body, new Aabb(-size / 2f, size), looks));
    }

    private sealed record Screen(StaticBody3D Body, Aabb Room, List<ShaderMaterial> Looks)
    {
        public float Since; // how long it has been in the way
        public bool Gone;
        public bool Furniture; // not one of the cartons (for the checks that jump onto those)
        public bool OnlyUnder; // solid to the view, and never gone, but with the cat under it (what stands on it would hang in the air)
        public float Low;      // under it: lower than this (from its middle)
        public bool Under;     // the cat is under it
    }

    private readonly List<Screen> _screens = [];
    private bool _seesPast;

    /// <summary>
    /// The cartons that come between the camera and the cat vanish but for their edges, and the camera takes no notice of them: among them
    /// it would else have to look straight down, and one would not see where to go.
    /// </summary>
    private void SeePast(float dt)
    {
        if (!_seesPast) foreach (var screen in _screens) if (!screen.OnlyUnder) _view.Ignore(screen.Body);
        if (!_seesPast) foreach (var leg in _legs) _view.Ignore(leg);
        _seesPast = true;
        Vector3 cat = _player.GlobalPosition + Vector3.Up * 0.08f, eye = _view.Camera.GlobalPosition;
        foreach (var screen in _screens)
        {
            Vector3 from = screen.Body.ToLocal(eye), to = screen.Body.ToLocal(cat);
            var (within, hides) = Hides(screen.Body, eye, cat);
            if (screen.OnlyUnder)
            {
                bool under = screen.Room.Grow(screen.Under ? 0.12f : 0f).HasPoint(to) && to.Y < screen.Low;
                if (under != screen.Under) _view.Ignore(screen.Body, screen.Under = under);
                if (!under) (within, hides) = (false, false); // (under it, and seen in there: it stays too)
            }
            // Not for a moment only; nor what it is jumping onto, or down from: that it comes up against, and over.
            if (!within && !screen.Gone && !_player.Settled) hides = false;
            screen.Since = hides ? screen.Since + dt : 0f;
            bool gone = within || screen.Since > (screen.Gone ? 0f : 0.15f);
            if (gone != screen.Gone && Shot.Args.ContainsKey("jumplog")) GD.Print($"SEEPAST {(gone ? "gone" : "back")} {screen.Body.Position:0.00} settled={_player.Settled} within={within} cat={to:0.00}");
            screen.Gone = gone;
            foreach (var look in screen.Looks) Gone(look, gone, dt);
        }
    }

    /// <summary>
    /// Whether the view is in what is solid of a thing, or that stands between the view and the cat: by its real shapes, not the room it takes up
    /// (by that, what stood before the cat vanished, right by a vat or under the still's neck). What is ahead of the cat never does: one wants to see it
    /// (the user's wish); it is for when the view is turned round, and the thing has come behind the cat.
    /// </summary>
    private static (bool Within, bool Hides) Hides(StaticBody3D body, Vector3 eye, Vector3 cat)
    {
        cat += (eye - cat).Normalized() * 0.06f; // (what it only touches, on its far side, is not between)
        const float Near = 0.05f, Wide = 0.02f;
        bool hides = false;
        foreach (var child in body.GetChildren())
        {
            if (child is not CollisionShape3D { Shape: { } shape } solid) continue;
            Vector3 from = solid.ToLocal(eye), to = solid.ToLocal(cat);
            if (shape is CylinderShape3D round)
            {
                if (Mathf.Abs(from.Y) < round.Height / 2f + Near && new Vector2(from.X, from.Z).Length() < round.Radius + Near) return (true, true);
                static Vector3 Lying(Vector3 v) => new(v.X, v.Z, v.Y); // (that asks about one lying along z)
                hides |= Geometry3D.SegmentIntersectsCylinder(Lying(from), Lying(to), round.Height + 2f * Wide, round.Radius + Wide).Length > 0;
                continue;
            }
            if (shape is not BoxShape3D box) continue;
            var room = new Aabb(-box.Size / 2f, box.Size);
            if (room.Grow(Near).HasPoint(from)) return (true, true);
            hides |= room.Grow(Wide).IntersectsSegment(from, to);
        }
        return (false, hides);
    }

    private static readonly Color[] Cards = [new(0.62f, 0.47f, 0.34f), new(0.55f, 0.41f, 0.3f), new(0.68f, 0.54f, 0.4f), new(0.5f, 0.39f, 0.31f), new(0.6f, 0.52f, 0.44f)];

    /// <summary>A carton, by its middle, turned (degrees); a band of tape round it, on some a label, or flaps standing open; only drawn.</summary>
    private void Carton(Node3D into, RandomNumberGenerator random, int n, Vector3 at, Vector3 size, float yaw, float roll = 0f, int flaps = 0, bool label = false)
    {
        var carton = new Node3D { Position = at, RotationDegrees = new Vector3(0f, yaw, roll) };
        into.AddChild(carton);
        var card = Cards[n % Cards.Length];
        Part(carton, Vector3.Zero, size, card);
        var tape = new Color(0.76f, 0.68f, 0.55f);
        float off = random.RandfRange(-0.04f, 0.04f);
        Part(carton, new Vector3(off, size.Y / 2f, 0f), new Vector3(0.05f, 0.003f, size.Z + 0.002f), tape);
        foreach (float way in new[] { -1f, 1f })
        {
            float face = way * size.Z / 2f;
            Part(carton, new Vector3(off, size.Y / 2f - 0.045f, face), new Vector3(0.05f, 0.09f, 0.003f), tape);
            if (!label) continue;
            Part(carton, new Vector3(-size.X * 0.22f, -size.Y * 0.1f, face), new Vector3(0.12f, 0.08f, 0.003f), new Color(0.8f, 0.78f, 0.72f));
            foreach (float x in new[] { 0.24f, 0.31f }) // this way up
                Part(carton, new Vector3(size.X * x, 0f, face), new Vector3(0.012f, 0.07f, 0.003f), new Color(0.2f, 0.17f, 0.16f));
        }
        foreach (float way in new[] { -1f, 1f })
        {
            if (flaps == 0 || (flaps == 1 && way > 0f)) continue;
            var hinge = new Node3D { Position = new Vector3(0f, size.Y / 2f, way * size.Z / 2f), RotationDegrees = new Vector3(way * random.RandfRange(18f, 50f), 0f, 0f) };
            carton.AddChild(hinge);
            Part(hinge, new Vector3(0f, 0.07f, 0f), new Vector3(size.X - 0.01f, 0.14f, 0.006f), card * 1.08f);
        }
    }

    /// <summary>
    /// drive=hop: jump after jump onto the low cartons, from every side and aslant, at a stand, a trot or a run (hopfrom=<n>);
    /// each says where on it the cat ended: in= is how far from its nearest edge (metres; below 0: off it).
    /// </summary>
    private void HopCartons()
    {
        var low = _screens.FindAll(s => !s.Furniture && !s.Body.HasMeta(CatController.NoClimb));
        const float Each = 3.2f;
        int from = (int)Shot.Number("hopfrom", 0f), shown = -1;
        var (way, gait, press, jumped, told) = (Vector2.Zero, 3, 0f, 0f, false);
        string what = "";
        _player.View = null;
        _player.Driver = t =>
        {
            int n = from + (int)(t / Each);
            var (body, room) = (low[n % low.Count].Body, low[n % low.Count].Room);
            float into = t % Each;
            if (n != shown)
            {
                (shown, jumped, told) = (n, 0f, false);
                var random = new RandomNumberGenerator { Seed = (ulong)(1000 + n) };
                Vector3 start, aim;
                do
                {
                    float round = random.Randf() * Mathf.Tau;
                    float half = 0.45f + random.Randf() * 0.4f;
                    start = body.GlobalPosition with { Y = 0f } + new Vector3(Mathf.Sin(round), 0f, Mathf.Cos(round)) * half;
                    if (start.X < 0.8f) start.Y = Pavement;
                    aim = body.ToGlobal(new Vector3(random.RandfRange(-0.45f, 0.45f) * room.Size.X, 0f, random.RandfRange(-0.45f, 0.45f) * room.Size.Z));
                }
                while (start.X is < 0.15f or > 2.85f || _screens.Exists(s => s.Room.Grow(0.13f).HasPoint(s.Body.ToLocal(start with { Y = s.Body.GlobalPosition.Y }))
                    || (s.Body != body && s.Room.Grow(0.1f).IntersectsSegment(s.Body.ToLocal(start + Vector3.Up * 0.1f), s.Body.ToLocal(aim with { Y = start.Y + 0.1f })))));
                var to = (aim - start) with { Y = 0f };
                way = new Vector2(-to.X, to.Z).Normalized();
                gait = random.RandiRange(1, 3); // 1: from a stand
                press = gait == 1 ? 0.5f : random.RandfRange(0.4f, 0.8f);
                _player.Position = start + Vector3.Up * 0.005f;
                _player.Rotation = new Vector3(0f, Mathf.Atan2(to.X, to.Z), 0f);
                _player.Velocity = Vector3.Zero;
                what = $"HOP {n} gait={gait} from={start:0.00}";
            }
            if (!_player.Settled && jumped == 0f && into > 0.4f) jumped = into;
            if (into > Each - 0.1f && !told)
            {
                told = true;
                var at = body.ToLocal(_player.GlobalPosition);
                float inside = Mathf.Min(room.Size.X / 2f - Mathf.Abs(at.X), room.Size.Z / 2f - Mathf.Abs(at.Z));
                GD.Print($"{what} {(jumped == 0f ? "NOJUMP" : inside > 0f && at.Y > room.Size.Y / 2f - 0.05f ? "ON" : "OFF")} in={inside:0.000}");
            }
            // Let go of once in the air.
            return (into < 0.4f || jumped > 0f || into > 2.4f || (gait == 1 && into > press + 0.05f) ? Vector2.Zero : way, gait == 1 ? 2 : gait, into > press && into < 2.4f && jumped == 0f && into % 0.2f < 0.02f);
        };
    }

    /// <summary>
    /// drive=down: on top of a low carton (box=<n>), standing back=<m> from its middle, then going that way (facing=<degrees>, gait=,
    /// space=<s> with Space then, only=<s> let go of after that long); bodylog=1 prints how it goes.
    /// </summary>
    private void DownCarton()
    {
        var body = _screens.FindAll(s => !s.Furniture && !s.Body.HasMeta(CatController.NoClimb))[(int)Shot.Number("box", 0f)];
        float yaw = Mathf.DegToRad(Shot.Number("facing", 180f));
        var way = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
        _player.Position = body.Body.GlobalPosition + Vector3.Up * (body.Room.Size.Y / 2f + 0.005f) - way * Shot.Number("back", 0f);
        _player.Rotation = new Vector3(0f, yaw, 0f);
        _view.Yaw = yaw + Mathf.Pi + Mathf.DegToRad(Shot.Number("viewfrom", 0f));
        _player.View = null;
        float space = Shot.Number("space", 99f);
        _player.Driver = t => t < 1.5f || t > 1.5f + Shot.Number("only", 99f) ? (Vector2.Zero, 0, t >= space && t < space + 0.02f) : (new Vector2(-way.X, way.Z), (int)Shot.Number("gait", 3f), t >= space && t < space + 0.02f);
    }

    /// <summary>
    /// drive=pair: from the first low carton to the second and back, from anywhere on them, try after try: standing near, running
    /// at it, turning back toward it (Space a moment after, or at once); pairfrom=<n>, one=1 only that one. Says PAIR ON, FELL or NOJUMP.
    /// </summary>
    private void PairOfCartons()
    {
        const float Each = 5f;
        var low = _screens.FindAll(s => !s.Furniture && !s.Body.HasMeta(CatController.NoClimb));
        int first = (int)Shot.Number("pairfrom", 0f), shown = -1;
        bool one = Shot.Args.ContainsKey("one");
        var (way, press, kind, told) = (Vector2.Zero, 0f, 0, false);
        string what = "";
        _player.View = null;
        _player.Driver = t =>
        {
            if (t < 1.5f)
            {
                if (_player.Cat.CurrentPose == CatPose.Sitting) _player.Stand();
                return (Vector2.Zero, 0, false);
            }
            t -= 1.5f;
            int n = one ? first : first + (int)(t / Each);
            float into = one ? t : t % Each;
            var (from, to) = (low[n % 2], low[1 - n % 2]);
            if (n != shown)
            {
                (shown, told) = (n, false);
                var random = new RandomNumberGenerator { Seed = (ulong)(900 + n) };
                kind = n / 2 % 4;
                var half = from.Room.Size / 2f - Vector3.One * 0.09f;
                var at = from.Body.ToGlobal(new Vector3(random.RandfRange(-half.X, half.X), half.Y + 0.095f, random.RandfRange(-half.Z, half.Z)));
                var line = (to.Body.GlobalPosition - at) with { Y = 0f };
                float yaw = Mathf.Atan2(line.X, line.Z), aside = random.RandfRange(-0.4f, 0.4f);
                way = new Vector2(-Mathf.Sin(yaw + aside), Mathf.Cos(yaw + aside));
                _player.Position = at;
                _player.Rotation = new Vector3(0f, yaw + (kind < 2 ? aside : Mathf.Pi + aside), 0f);
                _player.Velocity = Vector3.Zero;
                _view.Yaw = yaw + Mathf.DegToRad(Shot.Number("viewfrom", 90f));
                press = 0.5f + (kind switch { 0 => 0f, 1 => random.RandfRange(0.05f, 0.3f), 2 => random.RandfRange(0.1f, 0.7f), _ => 0f });
                what = $"PAIR #{n} {(n % 2 == 0 ? "1>2" : "2>1")} {(kind switch { 0 => "standing", 1 => "running", 2 => "turning", _ => "atonce" })} press={press - 0.5f:0.00} from={from.Body.ToLocal(at) with { Y = 0f }:0.00} aside={Mathf.RadToDeg(aside):0}";
            }
            if (into > Each - 0.1f && !told)
            {
                told = true;
                bool On(Screen s) { var p = s.Body.ToLocal(_player.GlobalPosition); return Mathf.Abs(p.X) < s.Room.Size.X / 2f && Mathf.Abs(p.Z) < s.Room.Size.Z / 2f && Mathf.Abs(p.Y - s.Room.Size.Y / 2f) < 0.04f; }
                GD.Print($"{what} {(On(to) ? "ON" : On(from) ? "NOJUMP" : "FELL")}");
            }
            bool space = into > press && into < press + 0.02f;
            return kind == 0 || into < 0.5f || into > Mathf.Max(press + 0.15f, 0.7f) ? (Vector2.Zero, 0, space) : (way, 3, space);
        };
    }

    /// <summary>
    /// drive=over: jumps from one top to another across a gap, on two blocks put high over the lane for it, try after try, with
    /// other gaps, heights, slants, places and gaits (overfrom=<n>, only that one with one=1); says OVER ON, FELL or NOJUMP.
    /// </summary>
    private void OverGaps()
    {
        const float Each = 3.5f, High = 4f;
        var tops = new List<StaticBody3D>();
        foreach (var _ in new[] { 0, 1 })
        {
            var top = new StaticBody3D();
            top.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.54f, 0.44f, 0.52f) } });
            top.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.54f, 0.44f, 0.52f) }, MaterialOverride = Plain(Cards[0]) });
            AddChild(top);
            tops.Add(top);
        }
        int first = (int)Shot.Number("overfrom", 0f), shown = -1;
        var (way, gait, press, gap, up, what, told, jumped) = (Vector2.Zero, 3, 0f, 0f, 0f, "", false, false);
        _player.View = null;
        _player.Driver = t =>
        {
            if (t < 1.5f)
            {
                if (_player.Cat.CurrentPose == CatPose.Sitting) _player.Stand(); // up on its feet first
                return (Vector2.Zero, 0, false);
            }
            t -= 1.5f;
            int n = Shot.Args.ContainsKey("one") ? first : first + (int)(t / Each);
            float into = Shot.Args.ContainsKey("one") ? t : t % Each;
            if (n != shown)
            {
                (shown, told, jumped) = (n, false, false);
                var random = new RandomNumberGenerator { Seed = (ulong)(500 + n) };
                gap = random.RandfRange(0.12f, 0.7f);
                up = random.RandfRange(-0.3f, 0.3f);
                float slant = random.RandfRange(-0.35f, 0.35f);
                tops[0].Position = new Vector3(1.5f, High, 5f);
                tops[1].Position = new Vector3(1.5f + random.RandfRange(-0.12f, 0.12f), High + up, 5f + 0.52f + gap);
                tops[1].RotationDegrees = new Vector3(0f, random.RandfRange(-12f, 12f), 0f);
                way = new Vector2(-Mathf.Sin(slant), Mathf.Cos(slant));
                gait = random.RandiRange(0, 3); // 0: standing at the edge
                press = gait == 0 ? 1.4f : random.RandfRange(0.45f, 0.7f);
                _player.Position = tops[0].Position + new Vector3(random.RandfRange(-0.12f, 0.12f), 0.225f, gait == 0 ? 0.2f : -0.15f);
                _player.Rotation = new Vector3(0f, slant, 0f);
                _player.Velocity = Vector3.Zero;
                what = $"OVER #{n} gap={gap:0.00} up={up:0.00} slant={Mathf.RadToDeg(slant):0} gait={gait}";
            }
            jumped |= !_player.Settled;
            if (into > Each - 0.1f && !told)
            {
                told = true;
                var at = tops[1].ToLocal(_player.GlobalPosition);
                bool on = Mathf.Abs(at.X) < 0.27f && Mathf.Abs(at.Z) < 0.26f && Mathf.Abs(at.Y - 0.22f) < 0.04f;
                bool stayed = tops[0].ToLocal(_player.GlobalPosition).Y > 0.18f;
                GD.Print($"{what} {(on ? "ON" : stayed ? "NOJUMP" : "FELL")} at={at:0.00}");
            }
            return into < 0.4f || gait == 0 || jumped || into > 1.6f ? (Vector2.Zero, 0, into > press && into < press + 0.02f) : (way, gait, into > press && into < press + 0.02f);
        };
    }

    /// <summary>drive=cartons: from the open box round the cartons to the barrier's gap (over=1: over the low ones, jumping).</summary>
    private void RoundCartons()
    {
        Vector2[] way = Shot.Args.ContainsKey("over")
            ? [new(2.15f, 10.55f), new(1.5f, 11.5f), new(1.45f, 12.5f), new(2.45f, 12.96f), new(2.3f, 13.6f), new(GapMid, 14.1f)]
            : [new(1.5f, 10.3f), new(2.08f, 11.5f), new(1.75f, 12.35f), new(1.3f, 12.85f), new(1.35f, 13.6f)];
        int next = 0;
        _player.View = null;
        _player.Position = new Vector3(1.8f, 0.01f, 9f);
        _player.Driver = t =>
        {
            var at = _player.GlobalPosition;
            if (t < 0.6f || at.Z > 17f) return (Vector2.Zero, 0, false);
            if (next == way.Length) return (new Vector2(0f, 1f), 3, false); // only on, from there: into the gap by itself
            var to = way[next] - new Vector2(at.X, at.Z);
            if (to.Length() < 0.17f && _player.Settled) GD.Print($"PLACE {next++} {t:0.0}s at={at:0.00}");
            return (new Vector2(-to.X, to.Y).Normalized(), (int)Shot.Number("gait", 3f), Shot.Args.ContainsKey("over") && t % 0.6f < 0.03f);
        };
    }
}
