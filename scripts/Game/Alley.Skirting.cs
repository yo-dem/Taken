using Godot;

namespace Taken.Game;

/// <summary>The skirting boards of the rooms one walks in: along the foot of the cellar's walls, up beside its stair, round the garage, in the ways in too, and round the roof along its parapet. Only drawn: no body.</summary>
public partial class Alley
{
    private const float BoardHigh = 0.07f, BoardThick = 0.013f;

    /// <summary>
    /// A board along the foot of a wall, from a to b (on the wall's face, at the floor), standing out that way; its top edge bevelled.
    /// Beside a stair it slopes, and goes down from the line of the floor by so much more, behind the slabs.
    /// </summary>
    private static void Board(Pieces p, Vector3 a, Vector3 b, Vector3 out_, Color colour, float high = BoardHigh, float below = 0f, float thick = BoardThick)
    {
        Vector3[] End(Vector3 at) =>
        [
            at + Vector3.Down * below, at + Vector3.Down * below + out_ * thick, at + out_ * thick + Vector3.Up * (high - 0.01f),
            at + out_ * (thick - BoardThick * 0.55f) + Vector3.Up * high, at + Vector3.Up * high,
        ];
        p.Loft([End(a), End(b)], colour);
    }

    private static readonly Color CellarBoard = Oak * 0.62f, GarageBoard = new(0.5f, 0.38f, 0.29f), RoofBoard = new(0.36f, 0.23f, 0.19f);

    private void CellarSkirting()
    {
        const float Skin = 0.015f, T = BoardThick, Floor = CellarFloor, Left = CellarLeft + Skin, Right = CellarRight - Skin, Back = CellarBack + Skin, Front = CellarFront - Skin;
        const float First = CellarFloor + SlabsRight * Rise, Second = First + SlabsBack * Rise, Foot = LandingFront + (SlabsRight - 0.5f) * Tread;
        var p = new Pieces();
        Vector3 L = Vector3.Left, R = Vector3.Right, F = Vector3.Forward, B = Vector3.Back; // (B: +z)
        // The room. (In each corner one board stops at the other's face.)
        Board(p, new(Left, Floor, Back), new(Left, Floor, Front), R, CellarBoard);
        Board(p, new(Left + T, Floor, Back), new(StairRight + 0.01f, Floor, Back), B, CellarBoard);
        // (Round the corners into the way in, on both sides, as far as the shutter.)
        Board(p, new(Left + T, Floor, Front), new(DoorX + T, Floor, Front), F, CellarBoard);
        Board(p, new(DoorX, Floor, Front), new(DoorX, Floor, EndWall), R, CellarBoard);
        Board(p, new(DoorX + DoorWide, Floor, Front), new(DoorX + DoorWide, Floor, EndWall), L, CellarBoard);
        Board(p, new(DoorX + DoorWide - T, Floor, Front), new(Right - T, Floor, Front), F, CellarBoard);
        Board(p, new(Right, Floor, Foot + (Rise + 0.05f - BoardHigh) / Rise * Tread), new(Right, Floor, Front), L, CellarBoard);
        // Along what the stair's first flight and its landing are built up on, from where that is high enough.
        const float Side = CellarRight - FlightWide + 0.05f;
        Board(p, new(Side, Floor, Foot - 2f * Tread), new(Side, Floor, LandingFront - 0.01f), L, CellarBoard);
        // (And along the landing's block, a little further out.)
        Board(p, new(StairRight + 0.01f - T, Floor, LandingFront - 0.01f), new(Side, Floor, LandingFront - 0.01f), B, CellarBoard);
        Board(p, new(StairRight + 0.01f, Floor, Back + T), new(StairRight + 0.01f, Floor, LandingFront - 0.01f), L, CellarBoard);

        // (Over: from the line through the slabs' inner corners to its top; it sets out so much before the first slab that its top meets the level one's.)
        const float Over = Rise + 0.05f, Before = (Over - BoardHigh) / Rise * Tread;
        // Up the stair, on the wall's side: sloping over the slabs' edges, level on the landings.
        void Up(Vector3 foot, Vector3 along, Vector3 across, int slabs, float until)
        {
            float end = Mathf.Min((slabs - 0.5f) * Tread, (until - foot.Y - Over) / Rise * Tread);
            Vector3 On(float d) => foot + across * Skin + along * d + Vector3.Up * (Rise * d / Tread);
            Board(p, On(-Before), On(end), across, CellarBoard, Over);
        }
        Up(new(CellarRight, CellarFloor, Foot), F, L, SlabsRight, 99f);
        Board(p, new(Right, First, LandingFront), new(Right, First, Back), L, CellarBoard);
        Board(p, new(Right - T, First, Back), new(StairRight + Before, First, Back), B, CellarBoard);
        Up(new(StairRight, First, CellarBack), L, B, SlabsBack, 99f);
        Board(p, new(StairLeft, Second, Back), new(Left + T, Second, Back), B, CellarBoard);
        Board(p, new(Left, Second, Back), new(Left, Second, LandingFront - Before), R, CellarBoard);
        Up(new(CellarLeft, Second, LandingFront), B, R, SlabsLeft, RoofHigh);
        // (Through the roof's own thickness there is no plaster: there it is so much thicker; and it ends at the height of the roof's own board.)
        const float Length = (SlabsLeft - 0.5f) * Tread, There = (RoofHigh - Second - Over) / Rise * Tread;
        Vector3 Last(float d) => new(CellarLeft, Second + Rise * d / Tread, LandingFront + d);
        Board(p, Last(There), Last(Length), R, CellarBoard, Over, thick: Skin + T);
        p.Into(_cellar, Plain);
    }

    /// <summary>Of baked clay, along the foot of the parapet and round the chimney; open where the stair comes up.</summary>
    private static void RoofSkirting(Pieces p)
    {
        const float H = RoofHigh, T = BoardThick, Left = CellarLeft, Right = CellarRight, Back = CellarBack, Front = CellarFront, Stack = 3.24f, StackFront = CellarBack + 0.38f;
        Vector3 L = Vector3.Left, R = Vector3.Right, F = Vector3.Forward, B = Vector3.Back;
        Board(p, new(Left, H, Back), new(Left, H, LandingFront - 0.02f), R, RoofBoard);
        Board(p, new(Left, H, HoleFront), new(Left, H, Front), R, RoofBoard);
        Board(p, new(Left + T, H, Front), new(Right - T, H, Front), F, RoofBoard);
        Board(p, new(Right, H, StackFront), new(Right, H, Front), L, RoofBoard);
        Board(p, new(Left + T, H, Back), new(Stack, H, Back), B, RoofBoard);
        Board(p, new(Stack, H, Back + T), new(Stack, H, StackFront), L, RoofBoard);
        Board(p, new(Stack - T, H, StackFront), new(Right - T, H, StackFront), B, RoofBoard);
    }

    private void GarageSkirting(Node3D room, float front, float doorFrom, float doorTo)
    {
        const float T = BoardThick, Skin = 0.015f, Paint = 0.004f, Left = RoomLeft + Paint, Right = RoomRight - Paint, Back = RoomBack + Paint, Hole = HoleWide / 2f + 0.026f;
        float near = front - Skin;
        var p = new Pieces();
        Vector3 L = Vector3.Left, R = Vector3.Right, F = Vector3.Forward, B = Vector3.Back;
        Board(p, new(Left, 0f, Back), new(Left, 0f, near), R, GarageBoard);
        Board(p, new(Right, 0f, Back), new(Right, 0f, near), L, GarageBoard);
        Board(p, new(Left + T, 0f, Back), new(HoleX - Hole, 0f, Back), B, GarageBoard);
        Board(p, new(HoleX + Hole, 0f, Back), new(doorFrom, 0f, Back), B, GarageBoard);
        Board(p, new(doorTo, 0f, Back), new(Right - T, 0f, Back), B, GarageBoard);
        Board(p, new(Left + T, 0f, near), new(DoorX + T, 0f, near), F, GarageBoard);
        Board(p, new(DoorX, 0f, near), new(DoorX, 0f, EndWall), R, GarageBoard);
        Board(p, new(DoorX + DoorWide, 0f, near), new(DoorX + DoorWide, 0f, EndWall), L, GarageBoard);
        Board(p, new(DoorX + DoorWide - T, 0f, near), new(Right - T, 0f, near), F, GarageBoard);
        p.Into(room, Plain);
    }
}
