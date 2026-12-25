using System.Collections.Generic;
using Godot;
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
        Low(1.22f, 12.2f, new(0.54f, 0.46f, 0.52f), 17f);
        // Before the gap.
        Stack(1.86f, 13.02f, -9f, (new(0.58f, 0.52f, 0.52f), 0f), (new(0.5f, 0.44f, 0.46f), 15f));
        Low(2.45f, 12.96f, new(0.52f, 0.42f, 0.48f), 6f);
        // Beyond.
        Stack(2.7f, 16.75f, 7f, (new(0.58f, 0.5f, 0.52f), 0f), (new(0.48f, 0.42f, 0.44f), -16f));
        Low(2.2f, 17.3f, new(0.52f, 0.43f, 0.5f), -12f, label: true);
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
    }

    private readonly List<Screen> _screens = [];
    private bool _seesPast;

    /// <summary>
    /// The cartons that come between the camera and the cat vanish but for their edges, and the camera takes no notice of them: among them
    /// it would else have to look straight down, and one would not see where to go.
    /// </summary>
    private void SeePast(float dt)
    {
        if (!_seesPast) foreach (var screen in _screens) _view.Ignore(screen.Body);
        _seesPast = true;
        Vector3 cat = _player.GlobalPosition + Vector3.Up * 0.08f, eye = _view.Camera.GlobalPosition;
        foreach (var screen in _screens)
        {
            Vector3 from = screen.Body.ToLocal(eye), to = screen.Body.ToLocal(cat);
            bool within = screen.Room.Grow(0.08f).HasPoint(from), hides = within || screen.Room.Grow(0.03f).IntersectsSegment(from, to);
            // Not for a moment only; nor what it is jumping onto, or down from: that it comes up against, and over.
            if (!within && !screen.Gone && !_player.Settled) hides = false;
            screen.Since = hides ? screen.Since + dt : 0f;
            bool gone = within || screen.Since > (screen.Gone ? 0f : 0.15f);
            if (gone != screen.Gone && Shot.Args.ContainsKey("jumplog")) GD.Print($"SEEPAST {(gone ? "gone" : "back")} {screen.Body.Position:0.00} settled={_player.Settled} within={within} cat={to:0.00}");
            screen.Gone = gone;
            foreach (var look in screen.Looks) Gone(look, gone, dt);
        }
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
        var low = _screens.FindAll(s => !s.Body.HasMeta(CatController.NoClimb));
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

    /// <summary>drive=cartons: from the open box round the cartons to the barrier's gap (over=1: over the low ones, jumping).</summary>
    private void RoundCartons()
    {
        Vector2[] way = Shot.Args.ContainsKey("over")
            ? [new(2.15f, 10.55f), new(1.9f, 11.4f), new(1.22f, 12.2f), new(1.7f, 12.5f), new(2.45f, 12.96f), new(2.3f, 13.6f), new(GapMid, 14.1f)]
            : [new(1.5f, 10.3f), new(1.9f, 11.5f), new(1.72f, 12.35f), new(1.3f, 12.85f), new(1.35f, 13.6f)];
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
