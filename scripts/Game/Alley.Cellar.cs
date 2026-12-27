using System.Collections.Generic;
using Godot;

namespace Taken.Game;

/// <summary>
/// The low house at the closed end of the first lane, where someone made wine and spirits. Its shutter, on the lane, has
/// stuck half way up. Behind it the cellar: a vat, a press, a copper still over its embers, casks lying along the wall;
/// and, going up round three of its walls, a stair of stone slabs to the roof (Alley.Roof.cs), where the level begins.
/// Built in the first lane's own space: there the lane's end wall is at z = -0.5, and the house goes on toward -z.
/// </summary>
public partial class Alley
{
    // Inside: from wall to wall; and how high the roof is walked on.
    private const float CellarLeft = -0.7f, CellarRight = 3.6f, CellarBack = -6.3f, CellarFront = -0.8f, CellarFloor = 0.012f;
    private const float Rise = 0.05f, Tread = 0.2f, FlightWide = 0.62f; // the stair's slabs
    private const int SlabsRight = 18, SlabsBack = 16, SlabsLeft = 21;  // its three flights, the last slab of each its landing
    private const float RoofHigh = CellarFloor + (SlabsRight + SlabsBack + SlabsLeft) * Rise;
    private const float OuterWall = 0.3f, Deck = 0.14f;                 // how thick the walls are, and the roof
    private const float LandingFront = CellarBack + FlightWide;         // the two landings' edge to the room
    private const float StairRight = CellarRight - FlightWide;          // the first flight's side to the room
    private const float StairLeft = StairRight - (SlabsBack - 0.5f) * Tread; // the last one's
    private const float HoleFront = LandingFront + (SlabsLeft - 0.5f) * Tread; // where one comes out on the roof
    private const float HalfUp = 0.5f;                                  // how far up the shutter has stuck

    private Node3D _cellar = null!;
    private OmniLight3D _embers = null!;
    private ShaderMaterial[] _stones = null!;

    /// <summary>The house: its walls, the way in from the lane, the cellar, the stair, the roof.</summary>
    private void WineHouse()
    {
        ulong layout = _random.State, wear = _wear.State;
        (_random.Seed, _wear.Seed) = (15, 18);
        _cellar = new Node3D { Name = "Cellar" };
        _first.AddChild(_cellar);
        _into = _first;

        var bricks = Night.Rough(new Color(0.42f, 0.33f, 0.31f), 0.07f, 0.16f, 3f, 0.22f, 0.003f);
        bricks.SetShaderParameter("brick", new Vector2(0.24f, 0.075f));
        bricks.SetShaderParameter("brick_vary", 0.14f);
        bricks.SetShaderParameter("age", 0.8f);
        // The wall on the lane, round the way in; the others.
        const float Front = EndWall - OuterWall, Left = CellarLeft - OuterWall, Right = CellarRight + OuterWall, Back = CellarBack - OuterWall;
        Box(new Vector3(Left, 0f, Front), new Vector3(DoorX - Left, RoofHigh, OuterWall), bricks);
        Box(new Vector3(DoorX + DoorWide, 0f, Front), new Vector3(Right - DoorX - DoorWide, RoofHigh, OuterWall), bricks);
        Box(new Vector3(DoorX, DoorHigh, Front), new Vector3(DoorWide, RoofHigh - DoorHigh, OuterWall), bricks);
        Box(new Vector3(Left, 0f, Back), new Vector3(OuterWall, RoofHigh, Front - Back), bricks);
        Box(new Vector3(CellarRight, 0f, Back), new Vector3(OuterWall, RoofHigh, Front - Back), bricks);
        Box(new Vector3(CellarLeft, 0f, Back), new Vector3(CellarRight - CellarLeft, RoofHigh, OuterWall), bricks);
        Shutter(_first, HalfUp);
        Night.Panel(_first, new Vector3(DoorX + DoorWide / 2f, 2.22f, EndWall + 0.05f), new Vector3(0.12f, 0.1f, 0.1f), Warm, 3f);
        Night.Lamp(_first, new Vector3(DoorX + DoorWide / 2f, 2.05f, 0f), Warm, 0.8f, 3f);
        _first.AddChild(new OmniLight3D { Position = new Vector3(DoorX + DoorWide / 2f, 0.2f, EndWall + 0.25f), LightColor = Warm, OmniRange = 1.5f, OmniAttenuation = 1.2f, LightEnergy = 1f, LightVolumetricFogEnergy = 0.35f });

        _into = _cellar;
        Cellar();
        Stair();
        Roof();
        _into = this;
        (_random.State, _wear.State) = (layout, wear);
    }

    /// <summary>The cellar is drawn from the first lane only, the roof from there and from the corner.</summary>
    private void RestWineHouse()
    {
        var at = _player.GlobalPosition;
        _cellar.Visible = at.X > FirstLong - 8f;
        _roof.Visible = at.Z < 2f;
        if (_roof.Visible) RunTrain();
        _embers.LightEnergy = 1.1f + 0.16f * Mathf.Sin(Time.GetTicksMsec() * 0.0031f) + 0.1f * Mathf.Sin(Time.GetTicksMsec() * 0.0073f);
    }

    private static readonly Color Copper = new(0.72f, 0.4f, 0.26f), Must = new(0.36f, 0.13f, 0.2f), Wicker = new(0.6f, 0.47f, 0.3f), GreenGlass = new(0.2f, 0.36f, 0.27f);

    private void Cellar()
    {
        const float Left = CellarLeft, Right = CellarRight, Back = CellarBack, Front = CellarFront, Floor = CellarFloor, Skin = 0.015f;
        var plaster = Night.Rough(new Color(0.5f, 0.42f, 0.37f), 0.12f, 0.14f, 2.5f, 0.26f, 0.002f);
        plaster.SetShaderParameter("age", 0.7f);
        float under = RoofHigh - Deck;
        Box(new Vector3(Left, -0.5f, Back), new Vector3(Right - Left, 0.5f + Floor, Front - Back), Night.Rough(new Color(0.35f, 0.3f, 0.29f), 0.1f, 0.18f, 1.3f, 0.3f, 0.0015f));
        Box(new Vector3(DoorX, 0f, Front), new Vector3(DoorWide, 0.008f, EndWall - Front), Plain(new Color(0.3f, 0.29f, 0.3f)));
        // Plaster on the walls, inside.
        Box(new Vector3(Left, 0f, Back), new Vector3(Skin, under, Front - Back), plaster, false);
        Box(new Vector3(Right - Skin, 0f, Back), new Vector3(Skin, under, Front - Back), plaster, false);
        Box(new Vector3(Left + Skin, 0f, Back), new Vector3(Right - Left - 2f * Skin, under, Skin), plaster, false);
        Box(new Vector3(Left + Skin, 0f, Front - Skin), new Vector3(DoorX - Left - Skin, under, Skin), plaster, false);
        Box(new Vector3(DoorX + DoorWide, 0f, Front - Skin), new Vector3(Right - DoorX - DoorWide - Skin, under, Skin), plaster, false);
        Box(new Vector3(DoorX, DoorHigh, Front - Skin), new Vector3(DoorWide, under - DoorHigh, Skin), plaster, false);
        // Beams, across the part that has a ceiling.
        for (int i = 0; i < 4; i++)
            Part(_cellar, new Vector3((StairLeft + Right) / 2f, under - 0.07f, -5.4f + i * 1.3f), new Vector3(Right - StairLeft - 0.04f, 0.14f, 0.12f), Oak * 0.75f);

        var p = new Pieces();
        // The lamp, over the vat, on its wire.
        var lamp = new Vector3(1.5f, 1.85f, -3.35f);
        p.Rod(lamp + Vector3.Up * 0.06f, new Vector3(lamp.X, under, lamp.Z), 0.004f, Iron, 4);
        p.Turned(new Transform3D(Basis.Identity, lamp), [new(0.17f, -0.05f), new(0.05f, 0.05f), new(0.035f, 0.08f)], 10, OldTeal * 0.7f, ends: false);
        Night.Panel(_cellar, lamp - Vector3.Up * 0.05f, new Vector3(0.05f, 0.05f, 0.05f), new Color(1f, 0.75f, 0.42f), 4f);
        _cellar.AddChild(new OmniLight3D { Position = lamp - Vector3.Up * 0.12f, LightColor = new Color(1f, 0.68f, 0.38f), LightEnergy = 2.4f, OmniRange = 4.8f, OmniAttenuation = 0.9f, LightVolumetricFogEnergy = 0.2f });
        // What comes back off the walls, from the way in: else the near side of all is black.
        _cellar.AddChild(new OmniLight3D { Position = new Vector3(2.5f, 1.3f, -1.6f), LightColor = new Color(1f, 0.6f, 0.4f), LightEnergy = 0.55f, OmniRange = 4f, OmniAttenuation = 0.8f, LightVolumetricFogEnergy = 0f, LightSpecular = 0f });
        _cellar.AddChild(new OmniLight3D { Position = new Vector3(2.2f, 1.2f, -5.2f), LightColor = new Color(1f, 0.6f, 0.4f), LightEnergy = 0.5f, OmniRange = 3f, OmniAttenuation = 0.8f, LightVolumetricFogEnergy = 0f, LightSpecular = 0f });
        // The night, down the stairwell.
        _cellar.AddChild(new OmniLight3D { Position = new Vector3(-0.3f, 2.5f, -3.4f), LightColor = Cold, LightEnergy = 0.7f, OmniRange = 2.6f, OmniAttenuation = 1f, LightVolumetricFogEnergy = 0.6f });

        // Everything large vanishes but for a few lines when it comes between the view and the cat. (Each in pieces of its own.)
        var l = new Pieces();
        void Stands(float x0, float x1, float z0, float z1, float high, Color colour)
        {
            var size = new Vector3(x1 - x0, high, z1 - z0);
            Gather(Solid(new Vector3(x0, 0f, z0), size), size, colour);
        }
        void Gather(StaticBody3D body, Vector3 size, Color colour)
        {
            Vanishes(_cellar, p, l, body, size, colour);
            (p, l) = (new Pieces(), new Pieces());
        }
        p.Into(_cellar, Plain);
        p = new Pieces();

        // The vat, a lid of boards over half of it, the must dark in the other; a crate to get up by.
        var vat = new Vector3(1.5f, Floor, -3.75f);
        const float VatWide = 0.5f, VatHigh = 0.8f;
        Vat(p, vat, VatWide, VatHigh);
        var round = new StaticBody3D { Position = vat + Vector3.Up * VatHigh / 2f };
        round.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = VatWide, Height = VatHigh } });
        _cellar.AddChild(round);
        Rounds(l, new Transform3D(Basis.Identity, vat), Oak, 6, new(VatWide, 0f), new(VatWide * 0.95f, VatHigh));
        Vanishes(_cellar, p, l, round, new Vector3(2f * VatWide, VatHigh, 2f * VatWide), Oak);
        (p, l) = (new Pieces(), new Pieces());
        VanishingCrate(new Vector3(1.24f, Floor, vat.Z + VatWide + 0.01f), new Vector3(0.52f, 0.38f, 0.4f));

        // The press, by the wall next to the way in.
        var press = new Vector3(2.05f, Floor, -1.2f);
        Press(p, press);
        Rounds(l, new Transform3D(Basis.Identity, press), Oak, 6, new(0.2f, 0.26f), new(0.2f, 0.66f));
        Rounds(l, new Transform3D(Basis.Identity, press), Oak, 0, new Vector2(0.27f, 0.24f));
        l.Rod(press + Vector3.Up * 0.66f, press + Vector3.Up * 1.22f, Line, Oak, 4);
        l.Rod(press + new Vector3(-0.28f, 0.965f, 0.1f), press + new Vector3(0.28f, 0.965f, -0.1f), Line, Oak, 4);
        foreach (float a in new[] { 0.5f, 2.6f, 4.7f }) l.Rod(press + new Vector3(0f, 0f, 0.24f).Rotated(Vector3.Up, a), press + new Vector3(0f, 0.22f, 0.17f).Rotated(Vector3.Up, a), Line, Oak, 4);
        // (On three legs: open under it.)
        Vector3 pressMin = new(press.X - 0.3f, 0f, press.Z - 0.3f), pressSize = new(0.6f, 1.35f, 0.6f);
        var pressed = Solids(pressMin, pressSize);
        Rounded(pressed, press + Vector3.Up * 0.7f, 0.27f, 1f);
        foreach (float a in new[] { 0.5f, 2.6f, 4.7f }) Post(press + new Vector3(0f, 0f, 0.215f).Rotated(Vector3.Up, a), 0.045f, 0.2f);
        Gather(pressed, pressSize, Oak);

        // Casks lying along the back wall under the second flight, each on its cradle; a jug under a tap.
        foreach (float x in new[] { 2.62f, 1.9f, 1.18f })
        {
            float x0 = x == 1.18f ? 0.8f : x - 0.36f, x1 = x == 2.62f ? StairRight : x + 0.36f;
            var lying = new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2f) * new Basis(Vector3.Up, x * 9f), new Vector3(x, 0.42f, Back + 0.03f));
            BarrelShape(p, lying, 0.3f, 0.56f, 16);
            foreach (float z in new[] { Back + 0.12f, Back + 0.5f })
            {
                // (The front beam goes on to the next cask: between two of them there is no room but for a ball of wool, never got out again.)
                p.Box(new Vector3(z > Back + 0.3f ? (x0 + x1) / 2f : x, 0.07f, z), new Vector3(z > Back + 0.3f ? x1 - x0 : 0.6f, 0.12f, 0.07f), Oak * 0.6f);
                foreach (float s in new[] { -1f, 1f }) p.Box(new Vector3(x + s * 0.2f, 0.17f, z), new Vector3(0.12f, 0.1f, 0.06f), Oak * 0.7f, new Vector3(0f, 0f, s * 35f));
            }
            float face = Back + 0.59f;
            p.Rod(new Vector3(x, 0.23f, face), new Vector3(x, 0.23f, face + 0.07f), 0.012f, Mustard * 0.8f, 8);
            p.Rod(new Vector3(x, 0.23f, face + 0.055f), new Vector3(x, 0.185f, face + 0.055f), 0.008f, Mustard * 0.8f, 8);
            p.Box(new Vector3(x, 0.255f, face + 0.045f), new Vector3(0.045f, 0.01f, 0.012f), Mustard * 0.8f);
            if (x == 1.9f) p.Turned(new Transform3D(Basis.Identity, new Vector3(1.9f, Floor, Back + 0.66f)), [new(0.045f, 0f), new(0.065f, 0.05f), new(0.05f, 0.11f), new(0.035f, 0.13f), new(0.042f, 0.15f)], 10, Slate);
            Rounds(l, lying, Oak, 4, new(0.264f, 0f), new(0.3f, 0.28f), new(0.264f, 0.56f));
            var size = new Vector3(x1 - x0, 0.8f, 0.76f);
            var cask = Solids(new Vector3(x0, 0f, Back), size, (new Vector3(x0, 0f, Back), new Vector3(x1 - x0, 0.8f, 0.535f)));
            Rounded(cask, new Vector3(x, 0.42f, Back + 0.31f), 0.3f, 0.56f, lying: true);
            Gather(cask, size, Oak);
            if (x == 1.9f) Post(new Vector3(x, 0f, Back + 0.66f), 0.11f, 0.16f);
        }

        // Demijohns in their wicker, in the corner under the landing.
        foreach (var (x, z, size) in new[] { (0.48f, Back + 0.27f, 1f), (0.06f, Back + 0.25f, 1.1f), (-0.42f, Back + 0.3f, 1.05f), (0.27f, Back + 0.58f, 0.8f), (-0.13f, Back + 0.62f, 0.85f) })
        {
            Demijohn(p, new Vector3(x, Floor, z), size);
            Rounds(l, new Transform3D(Basis.Identity.Scaled(Vector3.One * size), new Vector3(x, Floor, z)), Wicker, 4, new(0.12f, 0f), new(0.165f, 0.23f), new(0.035f, 0.385f), new(0.035f, 0.46f));
        }
        // (Behind a board on edge: nothing gets in between them.)
        p.Box(new Vector3((Left + 0.8f) / 2f, 0.065f, Back + 0.787f), new Vector3(0.8f - Left - 0.03f, 0.11f, 0.022f), Oak * 0.8f);
        p.Box(new Vector3(0.787f, 0.065f, Back + 0.66f), new Vector3(0.022f, 0.11f, 0.23f), Oak * 0.72f);
        Stands(Left, 0.8f, Back, Back + 0.8f, 0.6f, Wicker);

        // The still, on its hearth, by the wall under the last flight.
        Still(p, l);
        // (The hearth, and the cask; between them one walks under the neck.)
        Vector3 stillMin = new(Left, 0f, -5.5f), stillSize = new(StairLeft - 0.03f - Left, 1.28f, 2.3f);
        Gather(Solids(stillMin, stillSize, (new Vector3(Left, 0f, -5.31f), new Vector3(0.645f, 1.28f, 0.72f)), (new Vector3(Left, 0f, -4.01f), new Vector3(0.59f, 0.8f, 0.52f))), stillSize, Copper);
        Post(new Vector3(Left + 0.64f, 0f, -3.75f), 0.09f, 0.14f);

        // Bottles on two boards, under the top of the stair.
        const float RackZ = -2.35f, RackLong = 0.95f;
        foreach (float y in new[] { 0.32f, 0.74f })
        {
            p.Box(new Vector3(Left + 0.15f, y, RackZ), new Vector3(0.27f, 0.025f, RackLong), Oak);
            Edges(l, new Vector3(Left + 0.015f, y - 0.0125f, RackZ - RackLong / 2f), new Vector3(0.27f, 0.025f, RackLong), Oak);
            for (int i = 0; i < 8; i++)
                Bottle(p, new Vector3(Left + 0.1f + 0.09f * (i % 2), y + 0.0125f, RackZ - 0.4f + i * 0.113f), i % 5 == 2 ? Must * 1.4f : i % 3 == 0 ? Glass : GreenGlass, 1.05f + 0.1f * (i * 3 % 4) / 3f);
        }
        foreach (float z in new[] { -1f, 1f })
            foreach (float x in new[] { 0.03f, 0.27f })
            {
                p.Box(new Vector3(Left + x, 0.5f, RackZ + z * RackLong / 2f), new Vector3(0.03f, 1f, 0.03f), Oak * 0.8f);
                l.Rod(new Vector3(Left + x, 0f, RackZ + z * RackLong / 2f), new Vector3(Left + x, 1f, RackZ + z * RackLong / 2f), Line, Oak, 4);
            }
        // (Open under its lower board.)
        var rackSize = new Vector3(0.3f, 1.02f, 1f);
        Gather(Solids(new Vector3(Left, 0f, RackZ - 0.5f), rackSize, (new Vector3(Left, 0.305f, RackZ - 0.5f), new Vector3(0.3f, 0.715f, 1f))), rackSize, Oak);
        foreach (float z in new[] { -1f, 1f }) foreach (float x in new[] { 0.03f, 0.27f }) Post(new Vector3(Left + x, 0f, RackZ + z * RackLong / 2f), 0.034f, 0.3f);
        CellarThings();
    }

    /// <summary>Upright staves held by hoops, wider below; boards laid over the back half, the must in the other.</summary>
    private static void Vat(Pieces p, Vector3 at, float wide, float high)
    {
        const int Staves = 22;
        for (int i = 0; i < Staves; i++)
        {
            float a = i * Mathf.Tau / Staves, half = Mathf.Pi / Staves - 0.008f;
            Vector3 At(float turn, float r, float y) => at + new Vector3(0f, y, r).Rotated(Vector3.Up, a + turn);
            float top = wide * 0.95f;
            p.Loft([[At(-half, wide, 0f), At(half, wide, 0f), At(half, wide - 0.03f, 0f), At(-half, wide - 0.03f, 0f)], [At(-half, top, high), At(half, top, high), At(half, top - 0.03f, high), At(-half, top - 0.03f, high)]],
                Oak * (0.92f + 0.08f * (i * 5 % 4)));
        }
        foreach (float u in new[] { 0.12f, 0.5f, 0.88f })
            p.Turned(new Transform3D(Basis.Identity, at), [new(Mathf.Lerp(wide, wide * 0.95f, u) + 0.001f, u * high - 0.02f), new(Mathf.Lerp(wide, wide * 0.95f, u) + 0.006f, u * high - 0.018f), new(Mathf.Lerp(wide, wide * 0.95f, u) + 0.005f, u * high + 0.02f)], Staves, Iron * 1.3f);
        p.Disc(at + Vector3.Up * (high - 0.07f), Vector3.Up, wide * 0.92f, 0.004f, Must, Staves);
        const int Boards = 7;
        for (int i = 0; i < Boards; i++)
        {
            float x = (i - (Boards - 1) / 2f) * wide * 1.84f / Boards, reach = Mathf.Sqrt(Mathf.Max(0.01f, wide * wide * 0.92f - x * x));
            p.Box(at + new Vector3(x, high - 0.011f, 0f), new Vector3(wide * 1.84f / Boards - 0.008f, 0.02f, 2f * reach), Oak * (1.1f - 0.07f * (i % 3)), new Vector3(0f, 0.6f * (i % 3 - 1), 0f));
        }
        p.Box(at + new Vector3(0f, high + 0.004f, -0.08f), new Vector3(wide * 1.5f, 0.012f, 0.06f), Oak * 0.8f);
    }

    /// <summary>A basket press: slats in a ring on a stone foot, a screw through it, a bar across.</summary>
    private static void Press(Pieces p, Vector3 at)
    {
        const float R = 0.2f;
        foreach (float a in new[] { 0.5f, 2.6f, 4.7f }) p.Rod(at + new Vector3(0f, 0f, 0.24f).Rotated(Vector3.Up, a), at + new Vector3(0f, 0.22f, 0.17f).Rotated(Vector3.Up, a), 0.022f, Oak * 0.7f);
        p.Turned(new Transform3D(Basis.Identity, at + Vector3.Up * 0.2f), [new(0.24f, 0f), new(0.27f, 0.02f), new(0.27f, 0.06f), new(0.25f, 0.062f), new(0.24f, 0.035f)], 16, Iron * 1.4f);
        p.Box(at + new Vector3(0f, 0.215f, -0.3f), new Vector3(0.06f, 0.02f, 0.12f), Iron * 1.4f, new Vector3(-12f, 0f, 0f));
        for (int i = 0; i < 18; i++)
            p.Box(at + new Vector3(0f, 0.46f, R).Rotated(Vector3.Up, i * Mathf.Tau / 18f), new Vector3(0.05f, 0.4f, 0.014f), Oak * (1f + 0.08f * (i % 3)), new Vector3(0f, i * 20f, 0f));
        foreach (float y in new[] { 0.33f, 0.6f }) p.Ring(new Transform3D(Basis.Identity, at + Vector3.Up * y), R + 0.012f, 0.004f, 0.014f, 18, Iron * 1.3f, 4);
        p.Disc(at + Vector3.Up * 0.62f, Vector3.Up, R - 0.02f, 0.03f, Must * 1.2f, 16);
        p.Box(at + Vector3.Up * 0.68f, new Vector3(0.1f, 0.09f, 0.34f), Oak * 0.8f);
        p.Box(at + Vector3.Up * 0.76f, new Vector3(0.3f, 0.07f, 0.1f), Oak * 0.8f);
        p.Rod(at + Vector3.Up * 0.2f, at + Vector3.Up * 1.22f, 0.018f, Steel, 8);
        for (int i = 0; i < 12; i++) p.Disc(at + Vector3.Up * (0.86f + i * 0.03f), Vector3.Up, 0.023f, 0.01f, Steel * 0.8f, 8);
        p.Turned(new Transform3D(Basis.Identity, at + Vector3.Up * 0.92f), [new(0.03f, 0f), new(0.05f, 0.02f), new(0.05f, 0.07f), new(0.03f, 0.09f)], 8, Iron * 1.4f);
        p.Rod(at + new Vector3(-0.28f, 0.965f, 0.1f), at + new Vector3(0.28f, 0.965f, -0.1f), 0.014f, Oak * 0.9f, 8);
    }

    /// <summary>A big round bottle down in a wicker basket, corked.</summary>
    private static void Demijohn(Pieces p, Vector3 at, float size)
    {
        var frame = new Transform3D(new Basis(Vector3.Up, at.X * 7f).Scaled(Vector3.One * size), at);
        p.Turned(frame, [new(0.12f, 0f), new(0.165f, 0.06f), new(0.175f, 0.16f), new(0.165f, 0.23f)], 14, Wicker);
        foreach (float y in new[] { 0.03f, 0.09f, 0.15f, 0.21f }) p.Ring(new Transform3D(frame.Basis, at + Vector3.Up * y * size), y < 0.05f ? 0.147f : 0.172f, 0.006f, 0.012f, 14, Wicker * 0.78f, 4);
        p.Turned(frame, [new(0.158f, 0.225f), new(0.145f, 0.29f), new(0.09f, 0.35f), new(0.035f, 0.385f), new(0.03f, 0.44f), new(0.038f, 0.445f), new(0.038f, 0.46f)], 14, GreenGlass);
        p.Turned(frame, [new(0.022f, 0.46f), new(0.026f, 0.49f)], 8, Wicker * 1.2f);
    }

    /// <summary>A copper still on a brick hearth, embers under it; its neck bends over to a cask with the coil in it, that drips into a jug.</summary>
    private void Still(Pieces p, Pieces l)
    {
        const float X = CellarLeft + 0.33f, HearthZ = -4.95f, CaskZ = -3.75f, Hearth = 0.42f;
        var bricks = new Color(0.5f, 0.27f, 0.21f);
        // The hearth: courses of bricks round a mouth toward the room.
        for (int row = 0; row < 5; row++)
        {
            float y = CellarFloor + (row + 0.5f) * Hearth / 5f;
            for (int i = 0; i < 4; i++)
            {
                float z = HearthZ + (i - 1.5f) * 0.16f + (row % 2 == 0 ? 0.02f : -0.02f);
                if (row is 0 or 4 || i is 0 or 3) p.Box(new Vector3(X + 0.27f, y, z), new Vector3(0.07f, Hearth / 5f - 0.006f, 0.15f), bricks * (0.9f + 0.08f * ((i + row * 3) % 4)));
            }
            foreach (float s in new[] { -1f, 1f }) p.Box(new Vector3(X - 0.03f, y, HearthZ + s * 0.31f), new Vector3(0.56f, Hearth / 5f - 0.006f, 0.07f), bricks * (0.95f + 0.07f * ((row + (s > 0f ? 1 : 0)) % 3)));
        }
        p.Box(new Vector3(X, CellarFloor + Hearth, HearthZ), new Vector3(0.62f, 0.03f, 0.7f), bricks * 0.7f);
        p.Box(new Vector3(X - 0.05f, 0.05f, HearthZ), new Vector3(0.5f, 0.05f, 0.52f), new Color(0.06f, 0.05f, 0.05f));
        for (int i = 0; i < 7; i++)
            Night.Panel(_cellar, new Vector3(X + 0.1f - 0.06f * (i % 3), 0.09f + 0.012f * (i % 2), HearthZ - 0.13f + i * 0.043f), new Vector3(0.05f, 0.03f, 0.035f), new Color(1f, 0.3f, 0.08f), 1.5f + 0.7f * (i % 3)).RotationDegrees = new Vector3(0f, i * 50f, 12f);
        _embers = new OmniLight3D { Position = new Vector3(X + 0.36f, 0.2f, HearthZ), LightColor = new Color(1f, 0.42f, 0.16f), LightEnergy = 1.1f, OmniRange = 1.7f, OmniAttenuation = 1.1f, LightVolumetricFogEnergy = 0.3f };
        _cellar.AddChild(_embers);
        // The boiler and its helmet.
        var pot = new Vector3(X, CellarFloor + Hearth + 0.015f, HearthZ);
        var upright = new Transform3D(Basis.Identity, pot);
        Edges(l, new Vector3(X - 0.31f, CellarFloor, HearthZ - 0.35f), new Vector3(0.62f, Hearth, 0.7f), Copper);
        Rounds(l, upright, Copper, 4, new(0.2f, 0f), new(0.28f, 0.15f), new(0.13f, 0.36f), new(0.17f, 0.47f), new(0.04f, 0.68f));
        Rounds(l, new Transform3D(Basis.Identity, new Vector3(X, CellarFloor + 0.14f, CaskZ)), Copper, 4, new(0.22f, 0f), new(0.25f, 0.31f), new(0.22f, 0.62f));
        p.Turned(upright, [new(0.2f, 0f), new(0.27f, 0.07f), new(0.28f, 0.19f), new(0.24f, 0.3f), new(0.13f, 0.36f)], 16, Copper);
        p.Turned(upright, [new(0.135f, 0.355f), new(0.145f, 0.365f), new(0.145f, 0.385f), new(0.13f, 0.395f)], 16, Mustard * 0.8f);
        p.Turned(upright, [new(0.12f, 0.39f), new(0.17f, 0.47f), new(0.155f, 0.56f), new(0.07f, 0.63f), new(0.04f, 0.68f)], 16, Copper * 1.12f);
        for (int i = 0; i < 12; i++) p.Disc(pot + new Vector3(0f, 0.19f, 0.281f).Rotated(Vector3.Up, i * Mathf.Tau / 12f), new Vector3(0f, 0f, 1f).Rotated(Vector3.Up, i * Mathf.Tau / 12f), 0.009f, 0.006f, Mustard * 0.8f, 6);
        // The neck, over and down; the cask, the end of the coil out of it low down, the jug.
        Vector3 V(float y, float z) => new(X, y, z);
        p.Bent(0.03f, Copper * 1.05f, pot + Vector3.Up * 0.67f, V(1.19f, HearthZ + 0.06f), V(1.24f, HearthZ + 0.2f), V(1.2f, HearthZ + 0.4f), V(0.98f, CaskZ - 0.12f), V(0.7f, CaskZ - 0.06f));
        l.Bent(Line, Copper, pot + Vector3.Up * 0.67f, V(1.19f, HearthZ + 0.06f), V(1.24f, HearthZ + 0.2f), V(1.2f, HearthZ + 0.4f), V(0.98f, CaskZ - 0.12f), V(0.7f, CaskZ - 0.06f));
        BarrelShape(p, new Transform3D(Basis.Identity, V(CellarFloor + 0.14f, CaskZ)), 0.25f, 0.62f, 16);
        p.Box(V(CellarFloor + 0.07f, CaskZ), new Vector3(0.5f, 0.13f, 0.5f), Oak * 0.6f);
        p.Bent(0.012f, Copper, new Vector3(X + 0.2f, 0.32f, CaskZ), new Vector3(X + 0.3f, 0.32f, CaskZ), new Vector3(X + 0.315f, 0.27f, CaskZ));
        p.Turned(new Transform3D(Basis.Identity, new Vector3(X + 0.33f - 0.02f, CellarFloor, CaskZ)), [new(0.04f, 0f), new(0.055f, 0.05f), new(0.04f, 0.1f), new(0.03f, 0.12f), new(0.036f, 0.135f)], 10, Cream * 0.9f);
    }

    // ---- The stair ----

    /// <summary>
    /// Up along the right wall, the back one and the left one, and out on the roof. The cat's body goes up an unseen
    /// incline through the middle of the slabs, its paws stand on the slabs (CatController.StairLayer, SlabLayer).
    /// </summary>
    private void Stair()
    {
        _stones = System.Array.ConvertAll(new[] { 0.45f, 0.41f, 0.48f }, v => Night.Rough(new Color(v, v * 0.96f, v * 0.93f), 0.05f, 0.24f, 1.7f, 0.25f, 0.001f));
        const float First = CellarFloor + SlabsRight * Rise, Second = First + SlabsBack * Rise;
        float foot = LandingFront + (SlabsRight - 0.5f) * Tread;
        Flight(new Vector3(CellarRight, CellarFloor, foot), Vector3.Forward, Vector3.Left, SlabsRight, FlightWide, built: true);
        Landing(StairRight, CellarRight, First, built: true);
        Flight(new Vector3(StairRight, First, CellarBack), Vector3.Left, Vector3.Back, SlabsBack, FlightWide, built: false);
        Landing(CellarLeft, StairLeft, Second, built: false);
        Flight(new Vector3(CellarLeft, Second, LandingFront), Vector3.Back, Vector3.Right, SlabsLeft, StairLeft - CellarLeft, built: false);
    }

    /// <summary>A landing in a back corner: a large slab, all the wall under it if it is built up.</summary>
    private void Landing(float x0, float x1, float high, bool built)
    {
        const float Thick = 0.07f;
        Box(new Vector3(x0, high - Thick, CellarBack), new Vector3(x1 - x0, Thick, FlightWide), _stones[0]);
        if (built) Box(new Vector3(x0 + 0.01f, 0f, CellarBack), new Vector3(x1 - x0 - 0.01f, high - Thick, FlightWide - 0.01f), _stones[1]);
    }

    /// <summary>A flight from its foot by the wall, along, as wide as told away from it; its last slab is half of one: the landing goes on from there. All alike, a little out past the rail on its open side.</summary>
    private void Flight(Vector3 foot, Vector3 along, Vector3 across, int slabs, float wide, bool built)
    {
        const float Thick = 0.045f, Nosing = 0.02f, Past = 0.04f, RailHigh = 0.42f;
        float end = (slabs - 0.5f) * Tread, up = slabs * Rise;
        for (int i = 0; i < slabs; i++)
        {
            float from = i * Tread, to = Mathf.Min((i + 1) * Tread, end), top = (i + 1) * Rise;
            // (Beside the roof's own thickness it ends at it: its edge would lie in the tiles, in one plane with them, and flicker.)
            float past = foot.Y + top > RoofHigh - Deck ? 0f : Past;
            var middle = foot + along * (from + to) / 2f + across * (wide + past) / 2f + Vector3.Up * (top - Thick / 2f);
            Vector3 Size(float l, float h, float w) => (along * l).Abs() + (across * w).Abs() + Vector3.Up * h;
            var drawn = Size(to - from + Nosing, Thick, wide + past);
            Box(middle - along * Nosing / 2f - drawn / 2f, drawn, _stones[i % 2], false);
            if (built)
            {
                var wall = Size(to - from, foot.Y + top - Thick, wide - 0.05f);
                Box((middle - across * (past + 0.05f) / 2f) with { Y = wall.Y / 2f } - wall / 2f, wall, _stones[1], false);
            }
            var step = new StaticBody3D { CollisionLayer = CatController.SlabLayer, CollisionMask = 0, Position = middle };
            step.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = Size(to - from, Thick, wide + past) } });
            _into.AddChild(step);
        }
        // The incline: from half a tread before the first slab up to the landing, half way up each.
        StaticBody3D Prism(uint layer, float a, float b, params Vector2[] side) // (how far along, how high)
        {
            var points = new List<Vector3>();
            foreach (var v in side) foreach (float s in new[] { a, b }) points.Add(foot + along * v.X + Vector3.Up * v.Y + across * s);
            var body = new StaticBody3D { CollisionLayer = layer };
            body.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = points.ToArray() } });
            _into.AddChild(body);
            return body;
        }
        Prism(CatController.StairLayer, 0f, wide, new(-Tread / 2f, 0f), new(end, up), new(end, up - 0.15f), new(Tread, -0.1f));
        // Under it, if it is built up, solid, a little out from the wall as drawn: the view, close by it, must not see through.
        if (built) Prism(1u, 0f, wide, new(Tread, 0f), new(end, up - 0.07f), new(end, 0f)).SetMeta(CatController.NoClimb, true);
        // The rail: solid to the cat as far down as anything it could get at.
        var rail = Prism(1u, wide - 0.02f, wide + 0.02f, new(-0.06f, -0.1f), new(-0.06f, RailHigh + 0.1f), new(end, up + RailHigh + 0.1f), new(end, built ? -0.1f : up - 0.3f), new(0.1f, -0.1f));
        rail.SetMeta(CatController.NoClimb, true);
        _legs.Add(rail);
        _rails.Add(rail);
        var p = new Pieces();
        Vector3 On(float d, float y) => foot + along * d + Vector3.Up * (y + Rise * d / Tread + Rise / 2f) + across * (wide - 0.02f);
        p.Rod(On(0.04f, RailHigh), On(end - 0.02f, RailHigh), 0.013f, Iron * 1.2f);
        for (float d = 0.04f; d < end; d += 2f * Tread) p.Rod(On(d, 0f), On(d, RailHigh), 0.007f, Iron, 5);
        p.Into(_into, Plain);
    }
}
