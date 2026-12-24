using System.Collections.Generic;
using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// Between the box one can go into and the barrier: cartons left about the lane. Single ones the cat can jump onto, and
/// stacks it cannot; they stand in three loose groups, open now at one side and now at the other, so that one winds
/// (or climbs) through them, and comes round the last one upon the barrier and its gap.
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

        // Side by side they all but touch: never a slot that the cat could squeeze into and not turn round in.
        // The first: from the right wall, open on the left, by the pavement.
        Stack(2.76f, 10.62f, 10f, (new(0.6f, 0.52f, 0.5f), 0f), (new(0.52f, 0.46f, 0.46f), -13f));
        Low(2.17f, 10.46f, new(0.56f, 0.44f, 0.52f), -8f, label: true);
        Stack(1.6f, 10.27f, 14f, (new(0.54f, 0.5f, 0.52f), 0f), (new(0.46f, 0.4f, 0.44f), 16f), (new(0.36f, 0.26f, 0.34f), -9f));
        Low(0.34f, 10.78f, new(0.5f, 0.4f, 0.46f), 21f);
        // The second: from the left wall, open on the right.
        Stack(0.38f, 11.42f, -5f, (new(0.72f, 0.54f, 0.5f), 0f), (new(0.56f, 0.44f, 0.46f), 11f));
        Stack(1.08f, 11.54f, 9f, (new(0.56f, 0.5f, 0.54f), 0f), (new(0.5f, 0.48f, 0.46f), -14f));
        Low(1.65f, 11.66f, new(0.54f, 0.46f, 0.52f), -11f);
        Low(2.74f, 11.78f, new(0.5f, 0.42f, 0.48f), 19f, label: true);
        // The last: across from the right again, hiding the gap until one is round it.
        Stack(2.74f, 12.74f, -6f, (new(0.62f, 0.5f, 0.5f), 0f), (new(0.5f, 0.42f, 0.44f), 12f));
        Low(2.15f, 12.84f, new(0.54f, 0.45f, 0.5f), 8f);
        Stack(1.57f, 12.98f, -10f, (new(0.56f, 0.52f, 0.52f), 0f), (new(0.5f, 0.44f, 0.46f), 15f));
        Stack(0.34f, 12.72f, 17f, (new(0.5f, 0.46f, 0.48f), 0f), (new(0.42f, 0.42f, 0.42f), -12f));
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
        _screens.Add((body, new Aabb(-size / 2f, size), looks));
    }

    private readonly List<(StaticBody3D Body, Aabb Room, List<ShaderMaterial> Looks)> _screens = [];
    private bool _seesPast;

    /// <summary>
    /// The cartons that come between the camera and the cat vanish, and the camera takes no notice of them: among them
    /// it would else have to look straight down, and one would not see where to go.
    /// </summary>
    private void SeePast(float dt)
    {
        if (!_seesPast) foreach (var (body, _, _) in _screens) _view.Ignore(body);
        _seesPast = true;
        Vector3 cat = _player.GlobalPosition + Vector3.Up * 0.08f, eye = _view.Camera.GlobalPosition;
        foreach (var (body, room, looks) in _screens)
        {
            Vector3 from = body.ToLocal(eye), to = body.ToLocal(cat);
            bool hides = room.Grow(0.08f).HasPoint(from) || room.Grow(0.03f).IntersectsSegment(from, to);
            float now = (float)looks[0].GetShaderParameter("gone").AsDouble(), want = hides ? 1.01f : 0f;
            if (Mathf.IsEqualApprox(now, want)) continue;
            now = Mathf.MoveToward(now, want, dt * 5f);
            foreach (var look in looks) look.SetShaderParameter("gone", now);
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

    /// <summary>drive=cartons: from the open box round the cartons to the barrier's gap (over=1: over the low ones, jumping).</summary>
    private void RoundCartons()
    {
        Vector2[] way = Shot.Args.ContainsKey("over")
            ? [new(2.17f, 10.46f), new(2.1f, 11.05f), new(1.65f, 11.66f), new(1.95f, 12.25f), new(2.15f, 12.84f), new(1.95f, 13.5f), new(GapMid, 14.1f)]
            : [new(1.02f, 9.9f), new(1f, 10.9f), new(2.1f, 11.05f), new(2.2f, 11.7f), new(2.1f, 12.25f), new(0.98f, 12.25f), new(0.98f, 13.3f), new(1.5f, 13.8f)];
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
