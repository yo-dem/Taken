using Godot;
using Taken.Cat;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// How the level begins: a first lane, free from end to end, that the cat walks up to the corner; there it turns left
/// into the lane with everything else. After the corner a few cartons on the ground, then the narrows: a brick shed built
/// out into the lane leaves little more than a metre, and two cartons side by side fill it. One gets by only over them.
/// </summary>
public partial class Alley
{
    // The first lane is built in a space of its own, turned about: there it runs along +z as the other does, from its
    // closed end at -0.5 to the wall of the corner at FirstLong; in the world it comes along -x, between z = Corner and -0.5.
    private const float FirstLong = 14f, Corner = -0.5f - Width;
    private Node3D _first = null!;
    private static readonly Vector3 Starts = new(2.1f, 0f, 1.7f); // (in the first lane) where the cat begins, on dry ground

    // The narrows: the shed from the wall out to here, from z to z; what is left beside it is all the way there is.
    private const float ShedOut = 1.85f, ShedFrom = 4.95f, ShedTo = 7.35f, ShedHigh = 2.5f;

    private void FirstLane()
    {
        // The random numbers put back after, so that the rest stays as it was.
        ulong layout = _random.State, wear = _wear.State;
        int shops = _shops;
        (_random.Seed, _wear.Seed) = (5, 8);
        _shops = 4; // (not the same shop twice side by side)
        _first = new Node3D { Name = "First", Position = new Vector3(FirstLong, 0f, Corner), RotationDegrees = new Vector3(0f, -90f, 0f) };
        AddChild(_first);

        // The wall one walks toward, at the corner: a lit shop, to draw one on.
        Color[] walls = [new(0.36f, 0.36f, 0.4f), new(0.42f, 0.35f, 0.33f), new(0.3f, 0.32f, 0.38f), new(0.38f, 0.37f, 0.41f), new(0.3f, 0.34f, 0.36f)];
        Box(new Vector3(-5f, 0f, Corner - 5f), new Vector3(5f, 8f, Width + 5f), Wall(walls[1]));
        Front(-1, 0f, Corner, Width, 8f, walls[1], 0.1f);

        _into = _first;
        void House(int side, float z, float long_, float high, int wall, float pick, bool built = false)
        {
            if (!built) Box(new Vector3(side < 0 ? -5f : Width, 0f, z), new Vector3(5f, high, long_), Wall(walls[wall]));
            float front = side < 0 ? 0f : Width;
            Front(side, front, z, long_, high, walls[wall], pick);
            Bills(side, front, z, long_);
        }
        House(-1, -0.5f, 4.5f, 8f, 0, 0.6f);
        House(-1, 4f, 5f, 7f, 3, 0.1f);
        House(-1, 9f, 5f, 9f, 2, 0.9f);
        House(1, -0.5f, 3.5f, 7f, 4, 0.9f);
        House(1, 3f, 3f, 9f, 1, 0.1f);
        House(1, 6f, 5f, 6f, 0, 0.6f, built: true); // the flank of the other lane's first house
        DeadEnd();

        Crate(new Vector3(2.29f, 0f, 4.6f), new Vector3(0.7f, 0.5f, 1f)); // up onto the bin from here
        Dumpster(new Vector3(2.08f, 0f, 5.6f), new Vector3(0.9f, 1f, 1.5f));
        for (int i = 0; i < 3; i++)
        {
            float z = 2.4f + i * 3.6f, y = 3.7f + i % 2 * 0.4f;
            Night.Bulbs(_first, new Vector3(0f, y, z), new Vector3(Width, y - 0.2f, z + (i % 2 == 0 ? 1.5f : -1.1f)), 14, 0.35f);
        }
        Night.Lamp(_first, new Vector3(1.5f, 3f, 10f), Warm, 0.6f, 3f);
        Night.Lamp(_first, new Vector3(1.5f, 2.6f, 3f), Warm, 0.7f, 3.2f);
        _into = this;
        (_random.State, _wear.State, _shops) = (layout, wear, shops);
    }

    /// <summary>The shed: bricks, a tin roof sloping out, a boarded door; a lamp on its corner, by the way that is left.</summary>
    private void Shed()
    {
        const float In = -0.3f, Long = ShedTo - ShedFrom, Over = 0.1f;
        var bricks = Night.Rough(new Color(0.44f, 0.3f, 0.26f), 0.07f, 0.16f, 3f, 0.22f, 0.003f);
        bricks.SetShaderParameter("brick", new Vector2(0.24f, 0.075f));
        bricks.SetShaderParameter("brick_vary", 0.16f);
        bricks.SetShaderParameter("age", 0.9f);
        Box(new Vector3(In - 0.03f, 0f, ShedFrom), new Vector3(ShedOut - In + 0.03f, ShedHigh, Long), bricks);
        var shed = new Node3D { Name = "Shed" };
        AddChild(shed);
        // The roof: sheets of tin side by side, each a little higher or lower than the next, down toward the lane.
        const int Sheets = 6;
        float wide = ShedOut + Over + 0.1f, each = (Long + 2f * Over) / Sheets;
        for (int i = 0; i < Sheets; i++)
            Part(shed, new Vector3((ShedOut + Over - 0.1f) / 2f, ShedHigh + 0.13f + i % 2 * 0.018f, ShedFrom - Over + (i + 0.5f) * each), new Vector3(wide, 0.02f, each + 0.03f), i % 2 == 0 ? new Color(0.36f, 0.42f, 0.46f) : new Color(0.3f, 0.35f, 0.39f), new Vector3(0f, 0f, -6f - i % 2 * 0.15f));
        // Facing who comes: a door boarded up.
        const float DoorAt = 1.05f, High = 1.75f;
        Part(shed, new Vector3(DoorAt, High / 2f + 0.03f, ShedFrom - 0.012f), new Vector3(0.8f, High, 0.03f), DarkWood);
        foreach (var (y, turn) in new[] { (0.6f, 9f), (1.15f, -7f) })
            Part(shed, new Vector3(DoorAt, y, ShedFrom - 0.04f), new Vector3(1f, 0.13f, 0.025f), Wood, new Vector3(0f, 0f, turn));
        // The lamp, on an arm at the corner.
        var iron = new Color(0.2f, 0.2f, 0.22f);
        Part(shed, new Vector3(ShedOut + 0.09f, 2.05f, ShedFrom + 0.25f), new Vector3(0.18f, 0.03f, 0.03f), iron);
        Night.Panel(shed, new Vector3(ShedOut + 0.18f, 1.97f, ShedFrom + 0.25f), new Vector3(0.09f, 0.12f, 0.09f), Warm, 4f);
        Night.Lamp(shed, new Vector3(ShedOut + 0.3f, 1.8f, ShedFrom + 0.2f), Warm, 1.6f, 3.2f);
    }

    /// <summary>
    /// drive=first: from the beginning up the first lane, round the corner, among the cartons, over the two in the narrows and
    /// on (gait= 2 or 3; hopfrom=<n>: from other places, first by the corner); says THERE or LATE.
    /// mad=1 (seed=): any way at all about the narrows; nospace=1: without Space, and then it must never get by (BY).
    /// </summary>
    private void WalkFirst()
    {
        _player.View = null;
        if (Shot.Args.ContainsKey("mad"))
        {
            var random = new RandomNumberGenerator { Seed = (ulong)Shot.Number("seed", 1f) };
            bool space = !Shot.Args.ContainsKey("nospace");
            float until = 0f, since = 0f, set = 0f;
            var (way, spot, by, going, place) = (Vector2.Zero, Vector3.Zero, 0, 3, 0);
            Vector3[] places = [new(2.4f, 0f, 5.4f), new(1.4f, 0f, 4.4f), new(2.6f, 0f, 4.6f), new(1.2f, 0f, 2.2f), new(2.1f, 0f, 5.6f), new(2.4f, 0f, 7f), new(0.5f, 0.07f, 4.6f), new(0.4f, 0.07f, 7.9f)];
            _player.Driver = t =>
            {
                var at = _player.GlobalPosition;
                if (at.DistanceTo(spot) > 0.3f) (spot, since) = (at, t);
                if (t > since + 6f) { GD.Print($"STUCK {t:0.0}s at={at:0.00}"); since = t; }
                bool beyond = place > 0 && places[(place - 1) % places.Length].Z > 6.5f;
                if (t > since + 0.5f && t < set - 0.5f && t > set - 7.5f && (beyond ? at.Z < 5.9f : at.Z > 6.9f)) { GD.Print($"BY {++by} {t:0.0}s at={at:0.00}"); set = t; }
                if (t >= set && _player.Settled) { (set, since) = (t + 8f, t); _player.Position = places[place++ % places.Length] + Vector3.Up * 0.01f; }
                if (t > until)
                {
                    (until, way, going) = (t + random.RandfRange(0.4f, 1.4f), Vector2.Up.Rotated(random.Randf() * Mathf.Tau), random.Randf() < 0.3f ? 2 : 3);
                    if (Shot.Args.ContainsKey("poslog")) GD.Print($"WAY {t:0.0}s {new Vector2(-way.X, way.Y):0.00} gait={going}");
                }
                return (way, going, space && t % 0.4f < 0.017f);
            };
            return;
        }
        int n = (int)Shot.Number("hopfrom", 0f), leg = 0, gait = (int)Shot.Number("gait", 3f);
        float began = 0f;
        Vector3[] route = [new(1.7f, 0f, -2f), new(1.9f, 0f, 1f), new(1.95f, 0f, 2.2f), new(2.1f, 0f, 3.4f), new(2f, 0f, 4.4f), new(2.4f, 0f, 5.5f), new(2.4f, 0.45f, 6.3f), new(2.2f, 0f, 7.4f), new(1.6f, 0f, 8.3f)];
        void Again(float t)
        {
            (began, leg) = (t, 0);
            var random = new RandomNumberGenerator { Seed = (ulong)(30 + n) };
            _player.Position = n == 0 ? _first.ToGlobal(Starts) : new Vector3(random.RandfRange(2f, 4.5f), 0.01f, random.RandfRange(-2.4f, -1f));
            _player.Rotation = new Vector3(0f, -Mathf.Pi / 2f, 0f);
            _player.Velocity = Vector3.Zero;
            route[5].X = random.RandfRange(2.05f, 2.8f);
            route[6].X = route[5].X + random.RandfRange(-0.15f, 0.15f);
        }
        _player.Driver = t =>
        {
            if (_player.Cat.CurrentPose == CatPose.Sitting) { _player.Stand(); began = -9f; return (Vector2.Zero, 0, false); }
            if (began <= 0f) Again(t);
            var at = _player.GlobalPosition;
            if (leg == route.Length || t > began + (gait == 2 ? 70f : 30f))
            {
                GD.Print($"FIRST #{n} {(leg == route.Length ? "THERE" : "LATE")} leg={leg} {t - began:0.0}s at={at:0.00}");
                n++;
                Again(t);
                return (Vector2.Zero, 0, false);
            }
            var to = route[leg] - at;
            float far = new Vector2(to.X, to.Z).Length();
            if (far < 0.3f && (leg != 6 || at.Y > 0.35f)) { leg++; return (Vector2.Zero, gait, false); }
            return (new Vector2(-to.X, to.Z).Normalized(), gait, _player.Settled && (leg == 6 || (leg == 7 && gait == 2)) && t % 0.4f < 0.017f);
        };
    }
}
