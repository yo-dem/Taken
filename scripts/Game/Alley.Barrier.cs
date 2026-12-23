using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// Across the lane, half way: a hoarding of old boards round some road works, from wall to wall and too high to
/// jump. Under it goes a length of square concrete drain, just high enough for a cat: the only way through.
/// </summary>
public partial class Alley
{
    private const float BarrierFrom = 14.7f, BarrierTo = 15.6f, BarrierHigh = 1.9f;
    private const float DrainX = 1.95f, DrainWide = 0.4f, DrainHigh = 0.25f;

    private void Barrier()
    {
        const float T = 0.05f, Out = 0.07f, Left = -0.25f; // the drain's concrete, how far it sticks out, and the wall set back
        const float From = DrainX - DrainWide / 2f, To = DrainX + DrainWide / 2f, Long = BarrierTo - BarrierFrom, Mid = (BarrierFrom + BarrierTo) / 2f;
        const float Near = 0.75f; // so far to either side of the drain it all vanishes, with the cat within
        var random = new RandomNumberGenerator { Seed = 31 }; // its own, so the rest stays as it was
        var room = new Aabb(new Vector3(From, 0f, BarrierFrom), new Vector3(DrainWide, DrainHigh, Long));
        var crossed = new Aabb(new Vector3(DrainX - Near, 0f, BarrierFrom - Out), new Vector3(2f * Near, BarrierHigh, Long + 2f * Out));
        _dens.Add(_den = new Den(room, crossed));

        // Solid all through, but for the drain.
        void Block(float x0, float x1, float y0, float out_)
        {
            Solid(new Vector3(x0, y0, BarrierFrom - out_), new Vector3(x1 - x0, BarrierHigh - y0, Long + 2f * out_));
            _den.Bodies.Add((StaticBody3D)GetChild(GetChildCount() - 1));
        }
        Block(Left, From, 0f, 0.02f);
        Block(To, Width + 0.25f, 0f, 0.02f);
        Block(From, To, DrainHigh, 0.02f);

        // The drain: two sides and a top, sticking out a little at both ends.
        var concrete = new Color(0.56f, 0.55f, 0.53f);
        const float DrainLong = Long + 2f * Out;
        void Slab(Vector3 at, Vector3 size, Vector3 faces)
        {
            Part(this, at, size, concrete);
            Vanishes(faces);
        }
        Slab(new Vector3(From - T / 2f, DrainHigh / 2f, Mid), new Vector3(T, DrainHigh, DrainLong), Vector3.Left);
        Slab(new Vector3(To + T / 2f, DrainHigh / 2f, Mid), new Vector3(T, DrainHigh, DrainLong), Vector3.Right);
        Slab(new Vector3(DrainX, DrainHigh + T / 2f, Mid), new Vector3(DrainWide + 2f * T, T, DrainLong), Vector3.Up);

        // The boards, on both sides: upright, no two alike, two rails across them, and a red and white bar.
        Color[] boards = [new(0.45f, 0.36f, 0.29f), new(0.4f, 0.31f, 0.26f), new(0.5f, 0.41f, 0.33f), new(0.36f, 0.38f, 0.4f)];
        foreach (float way in new[] { -1f, 1f })
        {
            float face = way < 0f ? BarrierFrom : BarrierTo;
            var faces = Vector3.Back * way;
            void Board(Vector3 at, Vector3 size, Color colour, float turn = 0f)
            {
                Part(this, at, size, colour, new Vector3(0f, 0f, turn));
                if (Mathf.Abs(at.X - DrainX) < Near) Vanishes(faces);
            }
            const float Each = 0.23f;
            int n = 0;
            for (float x = Left; x < Width + 0.25f; x += Each)
            {
                float mid = x + Each / 2f, top = BarrierHigh - random.RandfRange(0f, 0.16f);
                // Over the drain they stop at it; over the pavement, at that.
                float low = mid + Each / 2f > From - T && mid - Each / 2f < To + T ? DrainHigh + T + 0.004f : mid < 0.8f ? Pavement + 0.004f : 0.004f;
                Board(new Vector3(mid, (low + top) / 2f, face - way * 0.0125f * (n % 2)), new Vector3(Each - 0.008f, top - low, 0.022f), boards[random.RandiRange(0, boards.Length - 1)], random.RandfRange(-0.4f, 0.4f));
                // What is left open beside the drain, under a board cut short.
                if (low > DrainHigh)
                    foreach (var (a, b) in new[] { (x, From - T), (To + T, x + Each) })
                        if (b - a is > 0.004f and < Each) Board(new Vector3((a + b) / 2f, low / 2f, face), new Vector3(b - a - 0.002f, low - 0.004f, 0.018f), boards[1]);
                n++;
            }
            const float Piece = 0.32f;
            n = 0;
            for (float x = Left + 0.02f; x < Width + 0.2f; x += Piece)
            {
                float mid = x + Piece / 2f;
                foreach (float y in new[] { 0.5f, 1.55f }) Board(new Vector3(mid, y, face + way * 0.022f), new Vector3(Piece, 0.07f, 0.02f), boards[1] * 0.8f);
                Board(new Vector3(mid, 0.95f, face + way * 0.02f), new Vector3(Piece, 0.16f, 0.016f), n++ % 2 == 0 ? new Color(0.72f, 0.2f, 0.16f) : new Color(0.84f, 0.81f, 0.75f));
            }
        }
        // Two amber lamps on it, as at any road works; and past it, something glimmering at the end of the drain.
        var amber = new Color(1f, 0.6f, 0.15f);
        foreach (float x in new[] { 0.95f, 2.8f })
        {
            Part(this, new Vector3(x, 1.12f, BarrierFrom - 0.06f), new Vector3(0.07f, 0.14f, 0.05f), new Color(0.2f, 0.2f, 0.2f));
            Night.Panel(this, new Vector3(x, 1.24f, BarrierFrom - 0.06f), new Vector3(0.09f, 0.1f, 0.05f), amber, 3f);
        }
        Night.Lamp(this, new Vector3(DrainX, 0.75f, BarrierFrom - 0.45f), amber, 0.7f, 1.6f);
        Night.Lamp(this, new Vector3(DrainX, 0.35f, BarrierTo + 0.45f), Warm, 0.8f, 1.4f);
    }

    /// <summary>drive=drain: runs up the lane at the barrier and through (x= from there across, gait=, turn=1 turns back inside, hop=1 with Space all the way).</summary>
    private void ThroughDrain()
    {
        float x = Shot.Number("x", DrainX);
        int gait = (int)Shot.Number("gait", 3f);
        _player.View = null;
        _player.Position = new Vector3(x, 0.07f, 12.6f);
        bool back = false;
        _player.Driver = t =>
        {
            var at = _player.GlobalPosition;
            if (t < 0.6f) return (Vector2.Zero, 0, false);
            bool hop = Shot.Args.ContainsKey("hop") && t % 0.5f < 0.02f;
            if (Shot.Args.ContainsKey("turn") && at.Z > BarrierFrom + 0.4f) back = true;
            if (back) return at.Z < 13.4f ? (Vector2.Zero, 0, false) : (Vector2.Up, gait, hop);
            // At the mouth first, then straight on.
            var to = at.Z < BarrierFrom - 0.35f ? new Vector3(DrainX, 0f, BarrierFrom - 0.2f) : new Vector3(at.X, 0f, at.Z + 1f);
            if (Shot.Args.ContainsKey("straight")) to = at + Vector3.Back; // straight=1: does not aim at it
            return at.Z > 17f ? (Vector2.Zero, 0, false) : (new Vector2(at.X - to.X, to.Z - at.Z).Normalized(), gait, hop);
        };
    }
}
