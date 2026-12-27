using System.Collections.Generic;
using Godot;
using Taken.Cat;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// Another way round the corner (the user's wish): a makeshift scaffold for painting the two walls there, planks on wooden
/// trestles. From the bin in the first lane over a gap onto the planks, over another onto the higher ones, round the corner
/// before the shop, down a step and onto the carton under its window; and the same way back. All of the building site is
/// here, and only at those two walls: without the call of <see cref="Scaffold"/> the lane is as it was.
/// </summary>
public partial class Alley
{
    // The planks' tops, and how thick they are. In the world's space: the first wall is at z = -0.5, the second at x = Width.
    private const float LowPlanks = 1.1f, HighPlanks = 1.28f, StepPlanks = 0.86f, Planks = 0.035f;
    private const float WallGap = 0.09f, PlanksWide = 0.52f; // clear of the shutter's ribs and the shop's sill
    private const float PlanksIn = -0.5f - WallGap, PlanksOut = PlanksIn - PlanksWide;       // along the first wall (z)
    private const float SideIn = Width - WallGap, SideOut = SideIn - PlanksWide;             // along the second (x)
    private const float LowFrom = 6.52f, LowTo = 4.86f, HighFrom = 4.46f, HighTo = 0.68f, StepTo = 1.56f;

    private static readonly Color Deal = new(0.6f, 0.47f, 0.34f), PaintNew = new(0.66f, 0.56f, 0.4f), Drips = new(0.8f, 0.74f, 0.6f);

    private void Scaffold()
    {
        var random = new RandomNumberGenerator { Seed = 71 };
        var site = new Node3D { Name = "Scaffold" };
        AddChild(site);
        var dressing = new Pieces();

        // The low planks, the high ones round the corner, the step.
        Platform(site, random, LowPlanks, p =>
        {
            Boards(p, random, new Vector3(LowTo, LowPlanks, PlanksOut), new Vector3(LowFrom, LowPlanks, PlanksIn), alongX: true);
            Trestle(p, new Vector3(LowTo + 0.3f, 0f, PlanksOut), new Vector3(0f, 0f, PlanksWide), LowPlanks);
            Trestle(p, new Vector3(LowFrom - 0.3f, 0f, PlanksOut), new Vector3(0f, 0f, PlanksWide), LowPlanks);
            Brace(p, new Vector3(LowTo + 0.3f, 0f, PlanksOut), new Vector3(LowFrom - 0.3f, 0f, PlanksOut), LowPlanks);
            Kick(p, new Vector3(LowTo + 0.02f, LowPlanks, PlanksOut), new Vector3(LowFrom - 0.02f, LowPlanks, PlanksOut));
        }, (new Vector3(LowTo, 0f, PlanksOut), new Vector3(LowFrom, 0f, PlanksIn)));

        Platform(site, random, HighPlanks, p =>
        {
            Boards(p, random, new Vector3(SideOut, HighPlanks, PlanksOut), new Vector3(HighFrom, HighPlanks, PlanksIn), alongX: true);
            Boards(p, random, new Vector3(SideOut, HighPlanks, PlanksIn), new Vector3(SideIn, HighPlanks, HighTo), alongX: false);
            Trestle(p, new Vector3(HighFrom - 0.3f, 0f, PlanksOut), new Vector3(0f, 0f, PlanksWide), HighPlanks);
            Trestle(p, new Vector3(SideOut + 0.36f, 0f, PlanksOut), new Vector3(0f, 0f, PlanksWide), HighPlanks);
            Trestle(p, new Vector3(SideOut, 0f, HighTo - 0.28f), new Vector3(PlanksWide, 0f, 0f), HighPlanks);
            Brace(p, new Vector3(SideOut + 0.36f, 0f, PlanksOut), new Vector3(HighFrom - 0.3f, 0f, PlanksOut), HighPlanks);
            // What carries the planks of the second wall at the corner: a beam under both.
            p.Box(new Vector3((SideOut + SideIn) / 2f, HighPlanks - Planks - 0.03f, PlanksIn - 0.03f), new Vector3(PlanksWide + 0.06f, 0.06f, 0.05f), Deal * 0.8f);
            Kick(p, new Vector3(SideOut - 0.012f, HighPlanks, PlanksOut), new Vector3(HighFrom - 0.02f, HighPlanks, PlanksOut));
            Kick(p, new Vector3(SideOut, HighPlanks, PlanksOut + 0.012f), new Vector3(SideOut, HighPlanks, HighTo - 0.02f));
        }, (new Vector3(SideOut, 0f, PlanksOut), new Vector3(HighFrom, 0f, PlanksIn)), (new Vector3(SideOut, 0f, PlanksIn - 0.1f), new Vector3(SideIn, 0f, HighTo)));

        Platform(site, random, StepPlanks, p =>
        {
            Boards(p, random, new Vector3(SideOut, StepPlanks, HighTo + 0.02f), new Vector3(SideIn, StepPlanks, StepTo), alongX: false);
            Trestle(p, new Vector3(SideOut, 0f, (HighTo + StepTo) / 2f + 0.03f), new Vector3(PlanksWide, 0f, 0f), StepPlanks);
        }, (new Vector3(SideOut, 0f, HighTo + 0.02f), new Vector3(SideIn, 0f, StepTo)));

        FreshPaint(site, random);
        Poles(dressing);
        SiteThings(site, dressing, random);
        dressing.Into(site, Plain);

        // The painters' lamp, left on, hung from the upper planks; and a small amber one at the corner, for who comes by.
        Night.Panel(site, new Vector3(4.4f, 2.36f, PlanksOut + 0.1f), new Vector3(0.16f, 0.1f, 0.05f), Warm, 4f);
        Night.Lamp(site, new Vector3(4.4f, 2.15f, PlanksOut - 0.05f), Warm, 1.5f, 3.6f);
        Night.Panel(site, new Vector3(SideOut - 0.045f, HighPlanks + 0.15f, PlanksOut - 0.03f), new Vector3(0.06f, 0.08f, 0.06f), new Color(1f, 0.5f, 0.12f), 1.6f);
        Night.Lamp(site, new Vector3(SideOut - 0.12f, HighPlanks + 0.12f, PlanksOut - 0.12f), new Color(1f, 0.5f, 0.15f), 0.6f, 1.6f);
    }

    /// <summary>Planks up on legs: one goes up by their edge, and under them; they vanish only with the cat under them.</summary>
    private void Platform(Node3D site, RandomNumberGenerator random, float high, System.Action<Pieces> draw, params (Vector3 Min, Vector3 Max)[] tops)
    {
        var p = new Pieces();
        draw(p);
        var looks = new List<ShaderMaterial>();
        p.Into(site, c => { var look = VanishingPaper(Plain(c)); looks.Add(look); return look; });
        // (Round the corner two pieces of one body; the room under both takes in the house's corner, where nobody is.)
        var (low, far) = tops[0];
        foreach (var (min, max) in tops) (low, far) = (low.Min(min), far.Max(max));
        var (middle, room) = (((low + far) / 2f) with { Y = high / 2f }, (far - low) with { Y = high });
        var body = new StaticBody3D { Position = middle };
        foreach (var (min, max) in tops)
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = (max - min) with { Y = Planks } }, Position = ((min + max) / 2f - middle) with { Y = high / 2f - Planks / 2f } });
        body.SetMeta(CatController.Seat, true);
        AddChild(body);
        _screens.Add(new Screen(body, new Aabb(-room / 2f, room), looks) { Furniture = true, OnlyUnder = true, Low = high / 2f - 0.1f });
    }

    /// <summary>Three planks side by side, none quite as long as the next, a cleat across them here and there, drops of paint.</summary>
    private static void Boards(Pieces p, RandomNumberGenerator random, Vector3 min, Vector3 max, bool alongX)
    {
        const int Many = 3;
        float wide = (alongX ? max.Z - min.Z : max.X - min.X) / Many, from = alongX ? min.X : min.Z, to = alongX ? max.X : max.Z;
        Vector3 At(float along, float across, float y) => alongX ? new(along, y, min.Z + across) : new(min.X + across, y, along);
        Vector3 Size(float along, float high, float across) => alongX ? new(along, high, across) : new(across, high, along);
        for (int i = 0; i < Many; i++)
        {
            // (They lie within what is solid at one end and reach a finger's breadth past it at the other.)
            float a = from - random.RandfRange(0f, 0.02f), b = to + random.RandfRange(0f, 0.015f);
            p.Box(At((a + b) / 2f, (i + 0.5f) * wide, min.Y - Planks / 2f), Size(b - a, Planks, wide - 0.006f), Deal * (0.86f + 0.1f * (i * 2 % 3)));
        }
        for (int i = 0; i < (int)((to - from) * 7f); i++)
            p.Disc(At(random.RandfRange(from + 0.05f, to - 0.05f), random.RandfRange(0.04f, wide * Many - 0.04f), min.Y + 0.0008f), Vector3.Up, random.RandfRange(0.004f, 0.02f), 0.0016f, i % 4 == 0 ? PaintNew : Drips, 7);
    }

    /// <summary>A trestle: a beam across, at each end two legs astride and a rung between them. The cat goes round its feet.</summary>
    private void Trestle(Pieces p, Vector3 foot, Vector3 across, float high)
    {
        const float Astride = 0.15f, Thick = 0.042f;
        var way = across.Normalized();
        var along = way.Cross(Vector3.Up);
        float under = high - Planks;
        void Beam(Vector3 a, Vector3 b, float w, float h, Color colour)
        {
            var dir = (b - a).Normalized();
            Vector3 side = Mathf.Abs(dir.Dot(way)) > 0.9f ? along : way, up = dir.Cross(side).Normalized();
            Vector3[] Ring(Vector3 at) => [at - side * w / 2f - up * h / 2f, at + side * w / 2f - up * h / 2f, at + side * w / 2f + up * h / 2f, at - side * w / 2f + up * h / 2f];
            p.Loft([Ring(a), Ring(b)], colour);
        }
        Beam(foot - way * 0.03f + Vector3.Up * (under - 0.035f), foot + across + way * 0.03f + Vector3.Up * (under - 0.035f), 0.06f, 0.07f, Deal * 0.82f);
        foreach (float end in new[] { 0.035f, across.Length() - 0.035f })
        {
            var at = foot + way * end;
            foreach (float s in new[] { -1f, 1f })
            {
                Beam(at + along * s * Astride, at + along * s * 0.035f + Vector3.Up * (under - 0.02f), Thick, Thick, Deal * (s < 0f ? 0.7f : 0.76f));
                Post(at + along * s * (Astride - 0.012f), Thick + 0.012f, 0.4f);
            }
            float y = high * 0.42f, half = Mathf.Lerp(Astride, 0.035f, y / under) + 0.03f;
            Beam(at + way * 0.026f - along * half + Vector3.Up * y, at + way * 0.026f + along * half + Vector3.Up * y, 0.02f, 0.05f, Deal * 0.9f);
        }
    }

    /// <summary>Laths nailed slantwise from one trestle to the next, high enough to go under.</summary>
    private static void Brace(Pieces p, Vector3 a, Vector3 b, float high)
    {
        var out_ = new Vector3(0f, 0f, -0.022f);
        p.Rod(a - (b - a).Normalized() * 0.13f + out_ + Vector3.Up * (high * 0.36f), b + out_ + Vector3.Up * (high - 0.12f), 0.02f, Deal * 0.92f, 4);
    }

    /// <summary>A board on edge along the open side: the cat, running, does not go over it.</summary>
    private void Kick(Pieces p, Vector3 a, Vector3 b)
    {
        const float High = 0.1f, Thick = 0.02f;
        var size = (b - a).Abs() + new Vector3(a.X == b.X ? Thick : 0f, High, a.Z == b.Z ? Thick : 0f);
        var middle = (a + b) / 2f + Vector3.Up * High / 2f;
        p.Box(middle, size, Deal * 0.95f);
        var body = Solid(middle - size / 2f, size);
        _legs.Add(body); // the camera takes no notice of it
    }

    /// <summary>New paint on the two walls, as far as they have got: strokes of a roller, one beside the other, their ends uneven.</summary>
    private void FreshPaint(Node3D site, RandomNumberGenerator random)
    {
        var p = new Pieces();
        const float Out = 0.015f;
        // (put: a point of the wall by how far along it, how high, how far out.)
        void Strokes(float from, float to, float low, float high, System.Func<float, float, float, Vector3> put)
        {
            float a = low, b = high;
            for (float at = from; at < to - 0.01f;)
            {
                float next = Mathf.Min(to, at + random.RandfRange(0.05f, 0.13f)), a2 = low + random.RandfRange(-0.05f, 0.05f), b2 = high + random.RandfRange(-0.03f, 0.03f);
                float thick = Out + random.RandfRange(0f, 0.002f);
                Vector3[] Edge(float x, float y0, float y1) => [put(x, y0, 0f), put(x, y0, thick), put(x, y1, thick), put(x, y1, 0f)];
                p.Loft([Edge(at, a, b), Edge(next, a2, b2)], PaintNew * random.RandfRange(0.96f, 1.03f));
                (at, a, b) = (next, a2, b2);
            }
        }
        // The first wall: beside the shutter to the corner, and over it as far as the upper planks let them.
        static Vector3 First(float x, float y, float out_) => new(x, y, -0.5f - out_);
        Strokes(Width + 0.02f, 4.26f, 0.95f, 3f, First);
        Strokes(4.26f, 5.6f, 2.36f, 3f, First);
        // The second: from the corner to the shop's window.
        static Vector3 Second(float z, float y, float out_) => new(Width - out_, y, z);
        Strokes(-0.48f, 0.12f, 1.0f, 2.2f, Second);
        p.Into(site, c => Night.Rough(c, 0.05f, 0.05f, 1.2f, 0.06f, 0.001f));
    }

    /// <summary>Steel poles along the first wall, up to a second row of planks the cat cannot reach, where the painters stood.</summary>
    private void Poles(Pieces p)
    {
        const float Upper = 2.44f, High = 3.3f, Out = PlanksOut - 0.05f;
        float[] at = [3.3f, 4.66f, 6.0f];
        foreach (float x in at)
        {
            p.Rod(new Vector3(x, 0f, Out), new Vector3(x, High, Out), 0.018f, Steel * 0.75f, 7);
            p.Box(new Vector3(x, 0.006f, Out), new Vector3(0.11f, 0.012f, 0.11f), Iron * 1.3f);
            p.Rod(new Vector3(x, Upper - 0.06f, Out - 0.06f), new Vector3(x, Upper - 0.06f, -0.52f), 0.016f, Steel * 0.7f, 6);
            foreach (float y in new[] { Upper - 0.06f, High - 0.2f }) p.Box(new Vector3(x, y, Out), new Vector3(0.05f, 0.05f, 0.055f), Rust * 0.8f); // the clamps
            Post(new Vector3(x, 0f, Out), 0.05f, 0.4f);
        }
        p.Rod(new Vector3(at[0] - 0.15f, High - 0.2f, Out + 0.03f), new Vector3(at[^1] + 0.15f, High - 0.2f, Out + 0.03f), 0.015f, Steel * 0.72f, 6);
        p.Rod(new Vector3(at[0], Upper + 0.02f, Out - 0.03f), new Vector3(at[1], High - 0.24f, Out - 0.03f), 0.013f, Steel * 0.66f, 6);
        for (int i = 0; i < 2; i++) p.Box(new Vector3((at[0] + at[^1]) / 2f + i * 0.04f, Upper - 0.028f, Out + 0.2f + i * 0.23f), new Vector3(at[^1] - at[0] + 0.3f, Planks, 0.22f), Deal * (0.84f + i * 0.1f));
        // The lamp's cable.
        p.Bent(0.004f, Iron, new Vector3(4.4f, 2.4f, PlanksOut + 0.1f), new Vector3(4.55f, Upper, Out + 0.04f), new Vector3(4.66f, 2.3f, Out + 0.02f), new Vector3(4.68f, 1.2f, Out + 0.02f), new Vector3(4.68f, 0.02f, Out + 0.02f));
    }

    /// <summary>What the painters left: tins, brushes, a roller on its pole, a ladder, a sheet on the ground against the drops.</summary>
    private void SiteThings(Node3D site, Pieces p, RandomNumberGenerator random)
    {
        // The sheet under the planks, its corner turned, and drops on it.
        var cloth = new Color(0.62f, 0.6f, 0.54f);
        var at = new Vector3(3.75f, 0.002f, -1.02f);
        Vector3 Corner_(float x, float z) => at + new Vector3(x, 0f, z).Rotated(Vector3.Up, 0.06f);
        Vector3[] low = [Corner_(-0.62f, -0.44f), Corner_(0.1f, -0.5f), Corner_(0.7f, -0.42f), Corner_(0.66f, 0.38f), Corner_(-0.05f, 0.42f), Corner_(-0.66f, 0.36f)];
        p.Loft([System.Array.ConvertAll(low, v => v), System.Array.ConvertAll(low, v => v + Vector3.Up * 0.003f)], cloth);
        _mats.Add((new Transform3D(new Basis(Vector3.Up, 0.06f), at), new Vector2(0.62f, 0.4f), 0.004f));
        for (int i = 0; i < 16; i++) p.Disc(Corner_(random.RandfRange(-0.55f, 0.55f), random.RandfRange(-0.36f, 0.34f)) + Vector3.Up * 0.0036f, Vector3.Up, random.RandfRange(0.006f, 0.03f), 0.0015f, i % 3 == 0 ? Drips : PaintNew, 8);

        // Up on the high planks of the painters, out of reach: a tin, a bucket.
        PaintTin(p, new Vector3(3.75f, 2.43f, -0.85f), 0.08f, 0.17f, PaintNew);
        PaintTin(p, new Vector3(5.2f, 2.43f, -0.8f), 0.07f, 0.14f, Drips);

        // Things to send down, on the outer side of the cat's planks where nothing keeps them: past their ends.
        var tin = Loose(site, "Tin", new Vector3(5.05f, LowPlanks, PlanksIn - 0.06f), new Vector3(0.045f, 0.045f, 0.045f), true, q => PaintTin(q, Vector3.Zero, 0.043f, 0.08f, PaintNew));
        Spills(tin, PaintNew, 0.09f);
        var other = Loose(site, "Tin2", new Vector3(SideIn - 0.07f, StepPlanks, StepTo - 0.1f), new Vector3(0.045f, 0.045f, 0.045f), true, q => PaintTin(q, Vector3.Zero, 0.043f, 0.08f, Drips));
        Spills(other, Drips, 0.09f);

        // A roller on its long pole, leaning on the wall beyond the shutter; a ladder by it.
        Vector3 low_ = new(3.18f, HighPlanks, PlanksIn - 0.02f), up_ = new(3.3f, 2.2f, -0.55f);
        p.Rod(low_, up_, 0.009f, Oak * 1.3f, 6);
        p.Bent(0.004f, Steel, up_, up_ + new Vector3(0.01f, 0.05f, 0f), up_ + new Vector3(0.09f, 0.06f, 0f), up_ + new Vector3(0.09f, 0.1f, 0f), up_ + new Vector3(0.06f, 0.1f, 0f));
        p.Rod(up_ + new Vector3(-0.1f, 0.1f, 0f), up_ + new Vector3(0.07f, 0.1f, 0f), 0.026f, PaintNew * 1.05f, 9);
    }

    /// <summary>
    /// drive=scaffold (gait=, n=<tries>): from the ground up the crate, the bin, along all the planks, down onto the carton, and all the way
    /// back: DOWN tells each fall. mad=1 seed=<n>: any way at all from somewhere up there, with Space now and then (STUCK, OUT).
    /// </summary>
    private void WalkScaffold()
    {
        if (!Shot.Args.ContainsKey("view")) _player.View = null;
        int gait = (int)Shot.Number("gait", 3f), leg = 0;
        float mid = (PlanksIn + PlanksOut) / 2f, side = (SideIn + SideOut) / 2f;
        Vector3[] there = [new(8.9f, 0.5f, -0.86f), new(7.3f, 1f, -0.9f), new(6.2f, LowPlanks, mid), new(5.15f, LowPlanks, mid), new(4.1f, HighPlanks, mid), new(side, HighPlanks, mid), new(side, HighPlanks, 0.4f), new(side, StepPlanks, 1.05f), new(2.58f, 0.42f, 1.76f)];
        var route = new List<Vector3>(there);
        for (int i = there.Length - 2; i >= 0; i--) route.Add(there[i]);
        if (Shot.Args.ContainsKey("mad"))
        {
            var random = new RandomNumberGenerator { Seed = (ulong)Shot.Number("seed", 1f) };
            float until = 0f, since = 0f, set = -99f;
            var (way, spot, going) = (Vector2.Zero, Vector3.Zero, 3);
            _player.Driver = t =>
            {
                var at = _player.GlobalPosition;
                if (at.DistanceTo(spot) > 0.25f) (spot, since) = (at, t);
                if (t > since + 7f) { GD.Print($"STUCK {t:0.0}s at={at:0.00}"); since = t; }
                if (at.Y < -0.1f) { GD.Print($"OUT {t:0.0}s at={at:0.00}"); set = -99f; }
                if (t > set + 9f && _player.Settled) { (set, since) = (t, t); _player.Position = there[random.RandiRange(1, there.Length - 1)] + Vector3.Up * 0.02f; }
                if (t > until) (until, way, going) = (t + random.RandfRange(0.4f, 1.5f), Vector2.Up.Rotated(random.Randf() * Mathf.Tau), random.RandiRange(1, 3));
                return (way, going, t % 0.7f < 0.017f);
            };
            return;
        }
        float began = -1f;
        bool fell = false;
        _player.Driver = t =>
        {
            if (began < 0f)
            {
                (began, leg, fell) = (t, 0, false);
                _player.Position = new Vector3(10f, 0.01f, -0.86f);
                _player.Rotation = new Vector3(0f, -Mathf.Pi / 2f, 0f);
                return (Vector2.Zero, 0, false);
            }
            var at = _player.GlobalPosition;
            if (t < began + 1f) return (Vector2.Zero, 0, false);
            if (leg == route.Count || t > began + 60f) { GD.Print($"SCAFFOLD {(leg == route.Count ? "THERE" : "LATE")} leg={leg} {t - began:0.0}s at={at:0.00}"); began = -1f; return (Vector2.Zero, 0, false); }
            var to = route[leg] - at;
            if (!fell && leg > 0 && _player.Settled && at.Y < Mathf.Min(route[leg].Y, route[leg - 1].Y) - 0.2f) { GD.Print($"DOWN {t:0.0}s leg={leg} at={at:0.00}"); fell = true; }
            if (new Vector2(to.X, to.Z).Length() < 0.17f && Mathf.Abs(to.Y) < 0.1f) { GD.Print($"LEG {leg} {t - began:0.0}s at={at:0.00}"); leg++; return (Vector2.Zero, gait, false); }
            bool gap = leg > 0 && Mathf.Min(at.X, route[leg].X) > 2.95f && Mathf.Abs(route[leg].Y - route[leg - 1].Y) > 0.05f;
            bool jump = to.Y > 0.12f || gap || (gait < 3 && to.Y < -0.2f); // (trotting it stops at an edge, without Space)
            return (new Vector2(-to.X, to.Z).Normalized(), gait, jump && _player.Settled && t % 0.2f < 0.017f);
        };
    }
}
