using Godot;
using Taken.Cat;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// The lane's beginning: a stretch behind the rest of it, where the road is dug up from wall to wall. The trench is too
/// wide to jump and too deep to jump out of; one crosses it only from one to the next of the three things standing in
/// it. Fallen in, the cat is not hurt: a low crate against the near side is the way back up, to try again.
/// </summary>
public partial class Alley
{
    private const float Before = 8f;                          // how much further back the lane begins than z = -0.5
    private const float TrenchFrom = -4.7f, TrenchTo = -1.2f; // from wall to wall across the lane
    private const float TrenchDeep = 0.6f;                    // over the cat's highest jump up, and no fall that hurts (Life.SafeFall)
    private static readonly Vector3 Beginning_ = new(1.1f, 0f, -6.8f); // on dry ground: the nearest puddle 35 cm off

    // The things to jump onto: the middles of their tops, level with the road.
    private static readonly Vector3 Hop = new(0.56f, TrenchDeep, 0.5f);
    private static readonly Vector3[] Hops = [new(1.35f, 0f, -3.95f), new(1.85f, 0f, -2.95f), new(1.3f, 0f, -1.95f)];

    /// <summary>The road, with the trench left open in it: a crust of asphalt on earth, that crumbled a little from under it.</summary>
    private void Road(Material asphalt)
    {
        const float Crust = 0.09f, Bottom = -1.2f, Left = -12f, Right = Width + 12f, Back = -Before - 2f, Under = 0.025f;
        var earth = Night.Rough(new Color(0.3f, 0.22f, 0.17f), 0.5f, 0.45f, 2f, 0.4f, 0.004f);
        void Piece(float x0, float x1, float z0, float z1, float inX, float inZ0, float inZ1)
        {
            Box(new Vector3(x0, -Crust, z0), new Vector3(x1 - x0, Crust, z1 - z0), asphalt);
            Box(new Vector3(x0 + (inX < 0f ? Under : 0f), Bottom, z0 + inZ0), new Vector3(x1 - x0 - Mathf.Abs(inX), -Crust - Bottom, z1 - z0 - inZ0 - inZ1), earth);
        }
        Piece(Left, Right, Back, TrenchFrom, 0f, 0f, Under);
        Piece(Left, Right, TrenchTo, End + 3f, 0f, Under, 0f);
        Piece(Left, 0f, TrenchFrom, TrenchTo, Under, 0f, 0f);
        Piece(Width, Right, TrenchFrom, TrenchTo, -Under, 0f, 0f);
        // Its floor: never run down onto (NoClimb), so that the cat stops at the edge instead of going in by itself.
        Box(new Vector3(-0.1f, Bottom, TrenchFrom - 0.1f), new Vector3(Width + 0.2f, -TrenchDeep - Bottom, TrenchTo - TrenchFrom + 0.2f), earth);
        ((StaticBody3D)GetChild(-1)).SetMeta(CatController.NoClimb, true);
    }

    /// <summary>The houses either side of the new stretch, the closed wall behind, and what stands in the trench.</summary>
    private void Beginning()
    {
        // The random numbers put back after, so that the rest of the lane stays as it was.
        ulong layout = _random.State, wear = _wear.State;
        int shops = _shops;
        _random.Seed = 5;
        const float From = -Before - 0.5f, Long = Before / 2f;
        Color[] walls = [new(0.36f, 0.36f, 0.4f), new(0.42f, 0.35f, 0.33f), new(0.3f, 0.32f, 0.38f), new(0.38f, 0.37f, 0.41f)];
        for (int i = 0; i < 4; i++)
        {
            int side = i < 2 ? -1 : 1;
            float z = From + i % 2 * Long, high = 7f + i * 5 % 4, front = side < 0 ? 0f : Width;
            Box(new Vector3(side < 0 ? -5f : Width, 0f, z), new Vector3(5f, high, Long), Wall(walls[i]));
            Front(side, front, z, Long, high, walls[i]);
            Bills(side, front, z, Long);
        }
        (_random.State, _wear.State, _shops) = (layout, wear, shops);

        var into = new Node3D { Name = "Trench" };
        AddChild(into);
        Vector3 Foot(int n) => new(Hops[n].X - Hop.X / 2f, -TrenchDeep, Hops[n].Z - Hop.Z / 2f);
        Crate(Foot(0), Hop);
        Bricks(into, Foot(1), Hop);
        Crate(Foot(2), Hop);
        Crate(new Vector3(2.3f, -TrenchDeep, TrenchFrom - 0.047f), new Vector3(0.6f, 0.3f, 0.507f)); // the way out: right against the side, no slit there

        // The pipe they were digging for, across the trench's floor from side to side.
        var pipe = new Color(0.34f, 0.4f, 0.44f);
        foreach (float x in new[] { 0.55f }) Stick(into, new Vector3(x, -TrenchDeep + 0.02f, TrenchFrom - 0.05f), new Vector3(x, -TrenchDeep + 0.02f, TrenchTo + 0.05f), 0.16f, pipe);
        // A lamp on a trestle at either end, out of the way: the light by which one sees the tops.
        Trestle(into, new Vector3(0.42f, 0f, TrenchFrom - 0.2f));
        Trestle(into, new Vector3(2.58f, 0f, TrenchTo + 0.22f));
    }

    /// <summary>Bricks stacked on a pallet, a strap round them.</summary>
    private void Bricks(Node3D into, Vector3 min, Vector3 size)
    {
        const float Pallet = 0.08f;
        Box(min, size, null);
        for (int k = 0; k < 3; k++) Part(into, min + new Vector3(0.05f + k * (size.X - 0.1f) / 2f, Pallet / 2f, size.Z / 2f), new Vector3(0.08f, Pallet, size.Z), DarkWood);
        var clay = Night.Rough(new Color(0.55f, 0.3f, 0.24f), 0.07f, 0.2f, 1.5f, 0.2f, 0.003f);
        clay.SetShaderParameter("brick", new Vector2(0.18f, 0.065f));
        clay.SetShaderParameter("brick_vary", 0.2f);
        clay.SetShaderParameter("mortar", 0.006f);
        Box(min + new Vector3(0.01f, Pallet, 0.01f), size - new Vector3(0.02f, Pallet, 0.02f), clay, false);
        var mid = min + new Vector3(size.X / 2f, Pallet + (size.Y - Pallet) / 2f, size.Z / 2f);
        Part(into, mid, new Vector3(size.X - 0.012f, size.Y - Pallet + 0.004f, 0.03f), Slate);
    }

    /// <summary>A road works trestle: two boards, red and white, on two legs, an amber lamp on it. Not to be climbed.</summary>
    private void Trestle(Node3D into, Vector3 at)
    {
        const float Wide = 0.62f, High = 0.5f;
        foreach (float s in new[] { -1f, 1f }) Part(into, at + new Vector3(s * (Wide / 2f - 0.05f), High / 2f, 0f), new Vector3(0.03f, High, 0.05f), DarkWood);
        foreach (float y in new[] { 0.24f, 0.42f })
            for (int k = 0; k < 5; k++)
                Part(into, at + new Vector3((k - 2) * Wide / 5f, y, 0f), new Vector3(Wide / 5f, 0.1f, 0.056f), k % 2 == 0 ? new Color(0.62f, 0.2f, 0.16f) : Sheet_);
        var amber = new Color(1f, 0.5f, 0.12f);
        Night.Panel(into, at + new Vector3(0f, High + 0.05f, 0f), new Vector3(0.07f, 0.09f, 0.07f), amber, 3f);
        Night.Lamp(into, at + new Vector3(0f, High + 0.2f, 0f), Warm, 1f, 3f);
        Solid(at + new Vector3(-Wide / 2f, 0f, -0.03f), new Vector3(Wide, High + 0.1f, 0.06f));
    }

    /// <summary>
    /// drive=trench: crosses it, Space at each edge, again and again from other places (hopfrom=<n>, back=1 the other way);
    /// says OVER or FELL. fallen=1: set down on its floor, it must get out by the crate; mad=1 (seed=): any way at all, with
    /// Space: it says BEYOND if it gets across, and STUCK.
    /// </summary>
    private void CrossTrench()
    {
        _player.View = null;
        bool back = Shot.Args.ContainsKey("back");
        var random = new RandomNumberGenerator { Seed = (ulong)Shot.Number("seed", 1f) };
        if (Shot.Args.ContainsKey("mad"))
        {
            float until = 0f, since = 0f, set = 0f;
            var (way, spot, reached, going, place) = (Vector2.Zero, Vector3.Zero, 0, 3, 0);
            // Set down now here, now there: before it, on its floor, on the tops, on the way out.
            Vector3[] places = [new(1.6f, 0f, TrenchFrom - 0.5f), new(0.8f, -TrenchDeep, -3f), Hops[0], new(2.6f, -0.3f, TrenchFrom + 0.25f), new(2.4f, -TrenchDeep, -1.6f), Hops[1], new(1.6f, -TrenchDeep, -4.4f), new(1.5f, 0f, -7f), Hops[2]];
            _player.Driver = t =>
            {
                var at = _player.GlobalPosition;
                if (at.DistanceTo(spot) > 0.3f) (spot, since) = (at, t);
                if (t > since + 6f) { GD.Print($"STUCK {t:0.0}s at={at:0.00}"); since = t; }
                if (at.Z > TrenchTo && at.Y > -0.05f && t > 1f) { GD.Print($"BEYOND {++reached} {t:0.0}s at={at:0.00}"); set = t; }
                if (t >= set && _player.Settled) { (set, since) = (t + 9f, t); _player.Position = places[place++ % places.Length] + Vector3.Up * 0.01f; }
                if (t > until) (until, way, going) = (t + random.RandfRange(0.5f, 1.8f), Vector2.Up.Rotated(random.Randf() * Mathf.Tau), random.Randf() < 0.3f ? 2 : 3);
                return (way, going, t % 0.4f < 0.017f);
            };
            return;
        }
        int n = (int)Shot.Number("hopfrom", 0f), leg = 0, gait = 3;
        bool fallen = Shot.Args.ContainsKey("fallen");
        float began = 0f, still = 0f, rest = 0f;
        Vector3 aim = Vector3.Zero;
        Vector3[] route = fallen ? [new(2.6f, -0.3f, TrenchFrom + 0.25f), new(2.4f, 0f, TrenchFrom - 0.5f)]
            : back ? [Hops[2], Hops[1], Hops[0], new(1.6f, 0f, TrenchFrom - 0.5f)] : [Hops[0], Hops[1], Hops[2], new(1.6f, 0f, TrenchTo + 0.5f)];
        void Again(float t)
        {
            (leg, began, still) = (0, t, 0f);
            random.Seed = (ulong)(70 + n);
            gait = n % 3 == 2 ? 2 : 3;
            float x = random.RandfRange(0.9f, 2.2f);
            _player.Position = fallen ? new Vector3(random.RandfRange(0.9f, 2.6f), -TrenchDeep + 0.01f, random.Randf() < 0.5f ? -3.45f : -2.45f)
                : new Vector3(x, 0.01f, back ? TrenchTo + 1.4f : TrenchFrom - 1.4f);
            _player.Rotation = new Vector3(0f, back ? Mathf.Pi : 0f, 0f);
            _player.Velocity = Vector3.Zero;
            Aim();
        }
        void Aim() => aim = route[leg] + new Vector3(random.RandfRange(-0.12f, 0.12f), 0f, random.RandfRange(-0.08f, 0.08f));
        _player.Driver = t =>
        {
            if (_player.Cat.CurrentPose == CatPose.Sitting) { _player.Sit(); began = -9f; return (Vector2.Zero, 0, false); }
            if (began < 0f) Again(t);
            if (rest > 0f)
            {
                // At rest before it is set down again: nothing of the last try goes on.
                if ((rest -= 1f / 60f) <= 0f && !_player.Settled) rest = 0.1f;
                if (rest <= 0f) Again(t);
                return (Vector2.Zero, 0, false);
            }
            var at = _player.GlobalPosition;
            bool fell = !fallen && at.Y < -0.4f, late = t > began + 25f;
            if (fell || late || leg == route.Length)
            {
                GD.Print($"TRENCH #{n} {(fell ? "FELL" : late ? "LATE" : "OVER")} leg={leg} {t - began:0.0}s at={at:0.00}");
                (n, rest) = (n + 1, 0.8f);
                return (Vector2.Zero, 0, false);
            }
            var to = aim - at;
            if (_player.Settled && Mathf.Abs(at.Y - aim.Y) < 0.06f && new Vector2(to.X, to.Z).Length() < 0.2f)
            {
                still += 1f / 60f;
                if (still < (n % 2 == 0 ? 0.3f : 0.02f)) return (Vector2.Zero, 0, false); // now stopping there, now straight on
                still = 0f;
                if (++leg < route.Length) Aim();
                return (Vector2.Zero, 0, false);
            }
            bool space = _player.Settled && t % 0.5f < 0.017f && (fallen || new Vector2(to.X, to.Z).Length() is > 0.3f and < 1.15f);
            return (new Vector2(-to.X, to.Z).Normalized(), gait, space);
        };
    }
}
