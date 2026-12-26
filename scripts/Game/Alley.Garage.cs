using System.Collections.Generic;
using Godot;

namespace Taken.Game;

/// <summary>
/// Behind the shutter, the garage of someone who kept a cat: a bicycle hung on the wall, a basket on it with a blanket, just a
/// cat's size, and under it the cushion and the bowl; barrels, a scooter over its oil stains, a bench with tools and a toy boat half made,
/// shelves, tyres, a door padlocked shut. On the back wall, two drawings: the two of them, and one leaving.
/// </summary>
public partial class Alley
{
    private const float RoomLeft = -0.35f, RoomRight = 3.25f, RoomBack = -4.9f, RoomHigh = 2.3f;

    private OmniLight3D _roomLight = null!;
    private Node3D _garage = null!;
    private float _glimmer;

    private static readonly Color Iron = new(0.17f, 0.17f, 0.19f), Steel = new(0.52f, 0.53f, 0.55f), Rubber = new(0.12f, 0.115f, 0.125f),
        Leather = new(0.36f, 0.23f, 0.17f), OldTeal = new(0.34f, 0.54f, 0.54f), Cream = new(0.86f, 0.79f, 0.66f), Oak = new(0.46f, 0.32f, 0.22f);

    private void Room(float front)
    {
        const float Left = RoomLeft, Right = RoomRight, Back = RoomBack, High = RoomHigh, T = 0.1f, Floor = 0.012f;
        var plaster = Night.Rough(new Color(0.58f, 0.45f, 0.39f), 0.12f, 0.12f, 2.5f, 0.22f, 0.0015f);
        float deep = front - Back;
        Box(new Vector3(Left - T, 0f, Back - T), new Vector3(Right - Left + 2f * T, High, T), plaster);
        Box(new Vector3(Left - T, 0f, Back), new Vector3(T, High, deep), plaster);
        Box(new Vector3(Right, 0f, Back), new Vector3(T, High, deep), plaster);
        Box(new Vector3(Left - T, High, Back - T), new Vector3(Right - Left + 2f * T, T, deep + T), Plain(new Color(0.3f, 0.25f, 0.23f)));
        // The wall one comes in by, plastered inside too.
        const float Skin = 0.015f;
        Box(new Vector3(Left, 0f, front - Skin), new Vector3(DoorX - Left, High, Skin), plaster);
        Box(new Vector3(DoorX + DoorWide, 0f, front - Skin), new Vector3(Right - DoorX - DoorWide, High, Skin), plaster);
        Box(new Vector3(DoorX, DoorHigh, front - Skin), new Vector3(DoorWide, High - DoorHigh, Skin), plaster);
        // A cement floor, dry, in slabs; below it, to the wall's height, paint that was once green.
        Box(new Vector3(Left, -0.5f, Back), new Vector3(Right - Left, 0.5f + Floor, deep - 0.002f), Night.Rough(new Color(0.36f, 0.32f, 0.31f), 0.1f, 0.16f, 1.3f, 0.3f, 0.001f));
        var seam = Night.Rough(new Color(0.2f, 0.17f, 0.17f), 0.1f, 0.1f, 1.3f, 0.1f); // (card would have pale edges)
        foreach (float x in new[] { 0.85f, 2.05f }) Box(new Vector3(x, Floor - 0.004f, Back), new Vector3(0.008f, 0.0065f, deep - 0.004f), seam, false);
        foreach (float z in new[] { -1.85f, -3f, -4.05f }) Box(new Vector3(Left, Floor - 0.004f, z), new Vector3(Right - Left, 0.007f, 0.008f), seam, false);
        Box(new Vector3(DoorX, 0f, front), new Vector3(DoorWide, 0.008f, EndWall - front), Plain(new Color(0.3f, 0.29f, 0.3f)));

        var room = _garage = new Node3D { Name = "Garage", Position = new Vector3(0f, Floor, 0f) };
        _end.AddChild(room);
        const float Dado = 0.86f;
        Color paint = new(0.33f, 0.4f, 0.38f), rim = new(0.55f, 0.42f, 0.32f);
        Part(room, new Vector3((Left + Right) / 2f, Dado / 2f, Back + 0.002f), new Vector3(Right - Left, Dado, 0.004f), paint);
        Part(room, new Vector3((Left + Right) / 2f, Dado, Back + 0.004f), new Vector3(Right - Left, 0.018f, 0.009f), rim);
        foreach (var (x, way) in new[] { (Left, 1f), (Right, -1f) })
        {
            Part(room, new Vector3(x + way * 0.002f, Dado / 2f, (front + Back) / 2f), new Vector3(0.004f, Dado, deep - 0.03f), paint);
            Part(room, new Vector3(x + way * 0.004f, Dado, (front + Back) / 2f), new Vector3(0.009f, 0.018f, deep - 0.03f), rim);
        }
        // Beams under the ceiling.
        foreach (float z in new[] { -1.4f, -2.4f, -3.4f, -4.4f }) Part(room, new Vector3((Left + Right) / 2f, High - Floor - 0.055f, z), new Vector3(Right - Left, 0.11f, 0.09f), Oak * 0.8f);

        // The lamp on its wire.
        var lamp = new Vector3(1.4f, 1.72f, -2.7f);
        var shade = new Color(0.72f, 0.36f, 0.28f);
        Stick(room, lamp + Vector3.Up * 0.05f, new Vector3(lamp.X, High - Floor, lamp.Z), 0.006f, new Color(0.08f, 0.08f, 0.08f));
        room.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.04f, BottomRadius = 0.17f, Height = 0.12f, RadialSegments = 9, Rings = 1, CapBottom = false }, MaterialOverride = Plain(shade), Position = lamp + Vector3.Up * 0.02f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        Night.Panel(room, lamp - Vector3.Up * 0.035f, new Vector3(0.05f, 0.05f, 0.05f), new Color(1f, 0.75f, 0.42f), 4f);
        _roomLight = new OmniLight3D { Position = lamp - Vector3.Up * 0.1f, LightColor = new Color(1f, 0.66f, 0.36f), LightEnergy = RoomGlow, OmniRange = 4.1f, OmniAttenuation = 0.9f, LightVolumetricFogEnergy = 0.2f };
        room.AddChild(_roomLight);

        // The cat's things, under the bicycle; the chair drawn up to the bench: the way up onto it.
        Cushion(room, new Vector3(0.02f, 0f, -2.35f), 0.2f);
        Chair(room, new Vector3(2.28f, 0f, BenchFace - 0.212f), -84f);
        var bowl = new Bowl { Name = "Bowl", Position = new Vector3(0f, 0f, -1.65f), Clay = Plain(new Color(0.45f, 0.62f, 0.72f)), Dark = Plain(new Color(0.2f, 0.27f, 0.32f)), White = Plain(new Color(0.96f, 0.95f, 0.9f)) };
        room.AddChild(bowl);
        _bowls.Add(bowl);
        Picture(room, new Vector3(0.62f, 0.6f, Back + 0.01f), Drawing.Together);
        Picture(room, new Vector3(1.3f, 0.62f, Back + 0.01f), Drawing.Leaving);

        // All one can stand on is within a jump (CatController.HighestUp) of the floor or of something lower beside it: chair, bench;
        // keg, barrel, tall barrel; the scooter's footboard, or the trunk, then its seat; the trunk, then the shelves; the tyres.
        // Solid right back to the walls (what fills in behind is never climbed): no slot to get stuck in.
        void Stands(float x0, float x1, float z0, float z1, float high, float low = 0f) => Solid(new Vector3(x0, low, z0), new Vector3(x1 - x0, high - low, z1 - z0));
        void Top(float x0, float x1, float z0, float z1, float high) => Box(new Vector3(x0, 0f, z0), new Vector3(x1 - x0, Floor + high, z1 - z0), null);

        Bicycle(room, new Vector3(-0.08f, 1.3f, -1.42f), 90f);
        Stands(Left, 0.18f, -2.85f, -1.05f, 2f, 0.95f);

        foreach (var (x, z, radius, high) in new[] { (-0.1f, Back + 0.26f, 0.235f, 0.76f), (-0.11f, Back + 0.71f, 0.215f, 0.54f), (-0.15f, Back + 1.1f, 0.17f, 0.34f) })
        {
            Barrel(room, new Vector3(x, 0f, z), radius, high, x * 100f, tap: high < 0.4f);
            var body = new StaticBody3D { Position = new Vector3(x, (Floor + high) / 2f, z) };
            body.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = radius * 0.95f, Height = Floor + high } });
            _end.AddChild(body);
            Stands(Left, x, z - radius, z + radius * 0.8f, high - 0.03f);
        }

        LockedDoor(room, 2.24f);
        Stands(1.8f, 2.68f, Back, Back + 0.05f, 1.95f);

        const float Sx = 2.92f, Sz = -3.08f; // where its back wheel stands, close by the wall
        Scooter(room, new Vector3(Sx, 0f, Sz), -90f);
        Top(Sx - 0.15f, Sx + 0.13f, Sz - 0.5f * Smaller, Sz + 0.37f * Smaller, 0.75f);  // seat and carrier
        Top(Sx - 0.18f, Sx + 0.18f, Sz + 0.37f * Smaller, Sz + 0.84f * Smaller, 0.245f); // where the feet go
        Stands(Sx - 0.2f, Right, Sz + 0.84f * Smaller, Sz + 1.4f * Smaller, 1.05f);
        Stands(Sx + 0.13f, Right, Sz - 0.55f * Smaller, Sz + 0.84f * Smaller, 1.05f);

        Shelves(room, Back);
        Top(2.86f, Right, Back, Back + 0.86f, ShelvesHigh);
        Stands(2.86f, Right, Back, Back + 0.42f, ShelvesHigh + 0.3f); // what is on them
        Trunk(room, new Vector3(3.02f, 0f, Back + 1.09f));
        Top(2.81f, Right, Back + 0.86f, Sz - 0.5f * Smaller, 0.48f);

        Bench(room, front - Skin);
        Top(BenchFrom, Right, BenchFace, front, BenchHigh);
        Stands(BenchFrom, Right, front - 0.25f, front, BenchHigh + 0.45f); // the things along the wall
        Stands(BenchFrom, 1.82f, BenchFace, front, BenchHigh + 0.16f); // the vice

        Tyres(room, new Vector3(-0.06f, 0f, -1.02f));
        Top(Left, 0.2f, -1.27f, front, 0.283f);
    }

    private const float BenchFace = -1.275f, BenchFrom = 1.54f, BenchHigh = 0.84f, ShelvesHigh = 0.98f, Smaller = 0.93f;
    private const float RoomGlow = 2.6f;

    /// <summary>Seen only from near its door, or in it: from down the lane all of it is behind the wall.</summary>
    private void RestGarage() => _garage.Visible = _player.GlobalPosition.Z > End - 7f;

    // ---- The bicycle ----

    /// <summary>Hung flat along the wall by its rims, its rear hub at a point, pointing along +X turned by yaw.</summary>
    private void Bicycle(Node3D into, Vector3 at, float yaw)
    {
        var bike = new Node3D { Name = "Bicycle", Position = at, RotationDegrees = new Vector3(0f, yaw, 0f) };
        into.AddChild(bike);
        var p = new Pieces();
        var paint = Rust * 1.05f;
        Vector3 V(float x, float y, float z = 0f) => new(x, y, z);
        const float Base = 1.02f, R = 0.31f;
        var axle = Pieces.Upright(Vector3.Back);
        // Wheels: tyre, rim, hub, spokes crossed as they are.
        foreach (float hub in new[] { 0f, Base })
        {
            p.Ring(new Transform3D(axle, V(hub, 0f)), R, 0.017f, 0.017f, 28, Rubber);
            p.Ring(new Transform3D(axle, V(hub, 0f)), R - 0.021f, 0.008f, 0.012f, 28, Steel, 4);
            p.Rod(V(hub, 0f, -0.045f), V(hub, 0f, 0.045f), 0.017f, Steel, 8);
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.Tau / 24f, side = i % 2 == 0 ? 1f : -1f, lead = (i / 2 % 2 == 0 ? 1f : -1f) * 1.1f;
                p.Rod(V(hub + 0.016f * Mathf.Cos(a + lead), 0.016f * Mathf.Sin(a + lead), side * 0.032f), V(hub + (R - 0.026f) * Mathf.Cos(a), (R - 0.026f) * Mathf.Sin(a)), 0.0019f, Steel, 3);
            }
        }
        // The frame.
        Vector3 crank = V(0.43f, -0.055f), seat = V(0.285f, 0.42f), head = V(0.865f, 0.47f), chin = V(0.9f, 0.35f);
        p.Rod(crank, seat, 0.016f, paint, 8);
        p.Rod(seat + V(0.01f, -0.05f), head + V(0.004f, -0.02f), 0.014f, paint, 8);
        p.Rod(crank, chin, 0.017f, paint, 8);
        p.Rod(chin + V(0.012f, -0.035f), head + V(-0.008f, 0.03f), 0.02f, paint, 8);
        p.Rod(crank + V(0f, 0f, -0.04f), crank + V(0f, 0f, 0.04f), 0.022f, paint, 8);
        foreach (float s in new[] { -1f, 1f })
        {
            p.Rod(crank + V(-0.02f, 0f, s * 0.025f), V(0f, 0f, s * 0.05f), 0.008f, paint);
            p.Rod(seat + V(0.006f, -0.03f, s * 0.014f), V(0f, 0f, s * 0.05f), 0.007f, paint);
            p.Bent(0.009f, paint, chin + V(0.014f, -0.035f, s * 0.03f), V(0.945f, 0.16f, s * 0.045f), V(Base, 0f, s * 0.048f));
        }
        p.Box(chin + V(0.014f, -0.03f), V(0.04f, 0.025f, 0.085f), Steel, new Vector3(0f, 0f, 16f));
        p.Rod(V(0.555f, 0.415f), V(0.655f, 0.424f), 0.019f, Cream, 8); // a cloth wound round the bar
        // Saddle, on its post and springs.
        p.Rod(seat, seat + V(-0.032f, 0.105f), 0.011f, Steel, 8);
        var top = seat + V(-0.035f, 0.125f);
        Vector3[] Across(float x, float y, float half, float thick) => [top + V(x, y, -half), top + V(x, y + thick * 0.8f, -half * 0.8f), top + V(x, y + thick, 0f), top + V(x, y + thick * 0.8f, half * 0.8f), top + V(x, y, half)];
        p.Loft([Across(-0.12f, 0.008f, 0.075f, 0.026f), Across(-0.07f, 0f, 0.085f, 0.035f), Across(0f, 0f, 0.05f, 0.03f), Across(0.1f, 0.002f, 0.022f, 0.024f), Across(0.145f, -0.004f, 0.012f, 0.014f)], Leather);
        foreach (float s in new[] { -1f, 1f }) p.Rod(top + V(-0.09f, -0.045f, s * 0.05f), top + V(-0.09f, 0.004f, s * 0.05f), 0.011f, Iron, 6);
        // Handlebar, swept back, grips, brake levers, a bell, the lamp.
        var stem = head + V(-0.016f, 0.1f);
        p.Rod(head, stem, 0.012f, Steel, 8);
        foreach (float s in new[] { -1f, 1f })
        {
            p.Bent(0.0095f, Steel, stem, stem + V(0.03f, 0.02f, s * 0.1f), stem + V(-0.03f, 0.045f, s * 0.19f), stem + V(-0.12f, 0.04f, s * 0.215f));
            p.Rod(stem + V(-0.075f, 0.043f, s * 0.203f), stem + V(-0.17f, 0.037f, s * 0.225f), 0.014f, Leather, 8);
            p.Bent(0.004f, Steel, stem + V(-0.03f, 0.035f, s * 0.19f), stem + V(-0.05f, 0.012f, s * 0.2f), stem + V(-0.14f, 0.008f, s * 0.218f));
            p.Bent(0.0025f, Iron, stem + V(-0.03f, 0.035f, s * 0.19f), stem + V(0.07f, 0.03f, s * 0.12f), stem + V(0.055f, -0.08f, s * 0.03f), chin + V(0.03f, -0.02f, s * 0.02f));
        }
        p.Turned(new Transform3D(Basis.Identity, stem + V(0f, 0.045f, 0.13f)), [new(0.02f, 0f), new(0.018f, 0.011f), new(0.007f, 0.019f)], 9, Steel);
        p.Turned(new Transform3D(Pieces.Upright(Vector3.Right), head + V(0.045f, -0.06f)), [new(0.012f, -0.02f), new(0.03f, 0.005f), new(0.034f, 0.04f)], 9, Steel);
        p.Disc(head + V(0.087f, -0.06f), Vector3.Right, 0.03f, 0.006f, Mustard, 9);
        // Mudguards and their stays, a red eye behind.
        p.Ring(new Transform3D(axle, V(0f, 0f)), R + 0.035f, 0.004f, 0.026f, 28, paint * 0.8f, 4, Guard(35f), Guard(185f));
        p.Ring(new Transform3D(axle, V(Base, 0f)), R + 0.035f, 0.004f, 0.026f, 28, paint * 0.8f, 4, Guard(50f), Guard(165f));
        foreach (float s in new[] { -1f, 1f })
        {
            p.Rod(V(0f, 0f, s * 0.05f), V(-(R + 0.03f), 0.02f, s * 0.022f), 0.0025f, Steel, 4);
            p.Rod(V(Base, 0f, s * 0.05f), V(Base - 0.24f, 0.25f, s * 0.022f), 0.0025f, Steel, 4);
        }
        p.Disc(V(-(R + 0.045f), 0.07f), Vector3.Right, 0.018f, 0.014f, new Color(0.7f, 0.18f, 0.14f), 8);
        // Chainwheel, chain, cranks and pedals, the chain's guard.
        const float Out = 0.05f;
        p.Ring(new Transform3D(axle, crank + V(0f, 0f, Out)), 0.082f, 0.006f, 0.003f, 20, Steel, 4);
        for (int i = 0; i < 5; i++) p.Rod(crank + V(0f, 0f, Out), crank + V(0.08f, 0f, Out).Rotated(Vector3.Back, 0f) + (V(0.08f, 0f).Rotated(Vector3.Back, i * Mathf.Tau / 5f) - V(0.08f, 0f)), 0.005f, Steel, 4);
        p.Disc(V(0f, 0f, Out), Vector3.Back, 0.036f, 0.006f, Steel, 12);
        p.Rod(crank + V(0.01f, 0.086f, Out), V(0f, 0.037f, Out), 0.0035f, Iron, 4);
        p.Bent(0.0035f, Iron, crank + V(0.01f, -0.086f, Out), V(0.2f, -0.095f, Out), V(0f, -0.037f, Out)); // slack
        foreach (float s in new[] { -1f, 1f })
        {
            var arm = V(0.15f, -0.075f) * s;
            var from = crank + V(0f, 0f, s * (Out + 0.016f));
            p.Rod(from, from + arm, 0.0085f, Steel);
            p.Box(from + arm + V(0f, 0f, s * 0.05f), V(0.075f, 0.018f, 0.075f), Rubber);
        }
        // A carrier over the back wheel.
        foreach (float z in new[] { -0.05f, 0f, 0.05f }) p.Rod(V(-0.2f, R + 0.07f, z), V(0.2f, R + 0.07f, z), 0.0045f, Steel, 5);
        foreach (float x in new[] { -0.2f, 0f, 0.2f }) p.Rod(V(x, R + 0.07f, -0.05f), V(x, R + 0.07f, 0.05f), 0.0045f, Steel, 5);
        foreach (float s in new[] { -1f, 1f }) p.Rod(V(-0.12f, R + 0.07f, s * 0.05f), V(0f, 0f, s * 0.052f), 0.004f, Steel, 5);
        // The basket on its front: the cat went along in it.
        var basket = stem + V(0.19f, -0.06f);
        Color cane = new(0.66f, 0.5f, 0.32f);
        const float Bx = 0.115f, Bz = 0.14f, Deep = 0.19f;
        for (int k = 0; k < 6; k++)
        {
            float y = -Deep / 2f + k * Deep / 5f, grow = 0.82f + 0.18f * k / 5f, thick = k == 5 ? 0.008f : 0.005f;
            Vector3 a = basket + V(-Bx * grow, y, -Bz * grow), b = basket + V(Bx * grow, y, -Bz * grow), c = basket + V(Bx * grow, y, Bz * grow), d = basket + V(-Bx * grow, y, Bz * grow);
            foreach (var (m, n) in new[] { (a, b), (b, c), (c, d), (d, a) }) p.Rod(m, n, thick, k % 2 == 0 ? cane : cane * 0.85f, 5);
        }
        for (int i = 0; i < 20; i++)
        {
            float u = (i % 5) / 5f * 2f - 1f;
            var foot = (i / 5) switch { 0 => V(u * Bx, 0f, -Bz), 1 => V(Bx, 0f, u * Bz), 2 => V(-u * Bx, 0f, Bz), _ => V(-Bx, 0f, -u * Bz) };
            p.Rod(basket + foot * 0.82f - V(0f, Deep / 2f), basket + foot + V(0f, Deep / 2f), 0.0045f, cane * 0.92f, 4);
        }
        p.Box(basket - V(0f, Deep / 2f), V(Bx * 1.64f, 0.006f, Bz * 1.64f), cane * 0.8f);
        p.Loft([Round(-0.06f, 0.09f), Round(-0.01f, 0.115f), Round(0.035f, 0.1f), Round(0.05f, 0.05f)], Slate); // a blanket, hollowed in
        Vector3[] Round(float y, float r)
        {
            var ring = new Vector3[9];
            for (int i = 0; i < 9; i++) ring[i] = basket + V(r * 0.86f * Mathf.Cos(i * Mathf.Tau / 9f), y + 0.008f * Mathf.Sin(i * 2.6f), r * 1.05f * Mathf.Sin(i * Mathf.Tau / 9f));
            return ring;
        }
        p.Box(basket + V(-0.05f, 0.09f, 0.125f), V(0.12f, 0.1f, 0.012f), Slate, new Vector3(8f, 0f, 4f)); // a corner of it over the side
        // The two hooks it hangs from, on a board.
        p.Into(bike, Plain);
        foreach (float hub in new[] { 0f, Base })
        {
            Part(bike, V(hub, R - 0.03f, -0.255f), V(0.09f, 0.22f, 0.025f), Oak);
            var hook = new Pieces();
            hook.Bent(0.008f, Iron, V(hub, R - 0.06f, -0.25f), V(hub, R - 0.05f, 0.02f), V(hub, R - 0.02f, 0.04f));
            hook.Into(bike, Plain);
        }
        // Degrees round a wheel from its front, up and back; the rings count from below.
        static float Guard(float degrees) => degrees + 90f;
    }

    // ---- The scooter ----

    /// <summary>An old scooter on its stand, its back wheel's hub over a point, its front toward +X turned by yaw.</summary>
    private void Scooter(Node3D into, Vector3 at, float yaw)
    {
        var scooter = new Node3D { Name = "Scooter", Position = at, RotationDegrees = new Vector3(0f, yaw, 0f), Scale = Vector3.One * Smaller };
        into.AddChild(scooter);
        var p = new Pieces();
        Vector3 V(float x, float y, float z = 0f) => new(x, y, z);
        var axle = Pieces.Upright(Vector3.Back);
        const float R = 0.2f, Base = 1.14f;
        foreach (float hub in new[] { 0f, Base })
        {
            var c = V(hub, R + 0.01f);
            p.Ring(new Transform3D(axle, c), R - 0.043f, 0.043f, 0.046f, 20, Rubber, 8);
            p.Turned(new Transform3D(axle, c), [new(0.11f, -0.035f), new(0.118f, -0.03f), new(0.07f, -0.018f), new(0.07f, 0.018f), new(0.118f, 0.03f), new(0.11f, 0.035f)], 14, Cream);
            p.Disc(c, Vector3.Back, 0.034f, 0.11f, Steel, 8);
            for (int i = 0; i < 5; i++) foreach (float s in new[] { -1f, 1f }) p.Disc(c + V(0.055f, 0f, s * 0.022f).Rotated(Vector3.Back, i * Mathf.Tau / 5f), Vector3.Back, 0.007f, 0.012f, Iron, 6);
        }
        // The body behind, a full round shell; darker below the line, a cream stripe along it.
        Vector3[] Shell(float x, float low, float high, float half)
        {
            float mid = Mathf.Lerp(low, high, 0.45f);
            return [V(x, low, -half * 0.7f), V(x, mid, -half), V(x, high - 0.03f, -half * 0.82f), V(x, high, -half * 0.45f), V(x, high, half * 0.45f), V(x, high - 0.03f, half * 0.82f), V(x, mid, half), V(x, low, half * 0.7f)];
        }
        p.Loft([Shell(-0.34f, 0.49f, 0.6f, 0.07f), Shell(-0.27f, 0.4f, 0.69f, 0.14f), Shell(-0.12f, 0.35f, 0.73f, 0.185f), Shell(0.1f, 0.32f, 0.735f, 0.195f), Shell(0.27f, 0.28f, 0.72f, 0.175f), Shell(0.37f, 0.25f, 0.69f, 0.14f), Shell(0.41f, 0.25f, 0.6f, 0.12f)], OldTeal);
        foreach (float s in new[] { -1f, 1f })
        {
            // A side panel standing out, its edge in cream, slits to let the heat out.
            Vector3[] Panel(float x, float low, float high, float z) => [V(x, low, s * (z - 0.04f)), V(x, low, s * z), V(x, high, s * z), V(x, high, s * (z - 0.04f))];
            p.Loft([Panel(-0.25f, 0.46f, 0.56f, 0.155f), Panel(-0.12f, 0.4f, 0.62f, 0.2f), Panel(0.12f, 0.38f, 0.62f, 0.208f), Panel(0.27f, 0.42f, 0.55f, 0.187f)], OldTeal * 0.9f);
            p.Bent(0.006f, Cream, V(-0.26f, 0.57f, s * 0.158f), V(-0.12f, 0.632f, s * 0.198f), V(0.12f, 0.632f, s * 0.206f), V(0.28f, 0.56f, s * 0.184f));
            for (int i = 0; i < 5; i++) p.Box(V(-0.06f + i * 0.035f, 0.5f, s * 0.206f), V(0.01f, 0.09f, 0.008f), Iron, new Vector3(0f, 0f, -14f));
            // Rust, coming through low down.
            p.Box(V(0.2f, 0.315f, s * 0.152f), V(0.1f, 0.04f, 0.02f), Rust * 0.7f, new Vector3(0f, 0f, 9f));
        }
        // The seat, mended with tape.
        Vector3[] Seat(float x, float low, float high, float half) => [V(x, low, -half), V(x, high - 0.02f, -half), V(x, high, -half * 0.7f), V(x, high, half * 0.7f), V(x, high - 0.02f, half), V(x, low, half)];
        p.Loft([Seat(-0.27f, 0.725f, 0.775f, 0.1f), Seat(-0.22f, 0.725f, 0.815f, 0.13f), Seat(0.02f, 0.73f, 0.81f, 0.135f), Seat(0.1f, 0.73f, 0.79f, 0.13f), Seat(0.3f, 0.715f, 0.785f, 0.11f), Seat(0.38f, 0.7f, 0.745f, 0.07f)], Leather);
        p.Box(V(-0.08f, 0.8135f, 0.03f), V(0.13f, 0.004f, 0.03f), Cream * 0.8f, new Vector3(0f, 24f, 1f));
        p.Box(V(-0.08f, 0.8145f, 0.03f), V(0.11f, 0.004f, 0.026f), Cream * 0.85f, new Vector3(0f, -38f, 1f));
        // Where the feet go, a ribbed mat on it.
        p.Loft([Floorboard(0.36f, 0.24f), Floorboard(0.6f, 0.225f), Floorboard(0.84f, 0.24f), Floorboard(0.93f, 0.3f)], OldTeal);
        Vector3[] Floorboard(float x, float y) => [V(x, y - 0.03f, -0.13f), V(x, y + 0.02f, -0.19f), V(x, y + 0.03f, -0.15f), V(x, y + 0.03f, 0.15f), V(x, y + 0.02f, 0.19f), V(x, y - 0.03f, 0.13f)];
        for (int i = 0; i < 6; i++) p.Box(V(0.63f, 0.2595f, -0.1f + i * 0.04f), V(0.36f, 0.007f, 0.018f), Rubber);
        // The shield before the legs, bent back at its sides, a cream edge round it.
        Vector3[] Shield(float y, float x, float half) => [V(x - 0.05f, y, -half), V(x + 0.012f, y, -half * 0.6f), V(x + 0.03f, y, 0f), V(x + 0.012f, y, half * 0.6f), V(x - 0.05f, y, half), V(x - 0.065f, y, half * 0.97f), V(x - 0.012f, y, half * 0.55f), V(x - 0.012f, y, -half * 0.55f), V(x - 0.065f, y, -half * 0.97f)];
        p.Loft([Shield(0.25f, 0.9f, 0.185f), Shield(0.42f, 0.95f, 0.235f), Shield(0.62f, 0.955f, 0.24f), Shield(0.78f, 0.945f, 0.2f), Shield(0.88f, 0.93f, 0.12f)], OldTeal);
        foreach (float s in new[] { -1f, 1f })
            p.Bent(0.008f, Cream, V(0.845f, 0.25f, s * 0.185f), V(0.895f, 0.42f, s * 0.236f), V(0.9f, 0.62f, s * 0.241f), V(0.89f, 0.78f, s * 0.201f), V(0.875f, 0.88f, s * 0.12f), V(0.9f, 0.905f, 0f));
        // Its nose: a ridge down the front, a horn, louvres.
        p.Loft([Nose(0.36f, 0.965f, 1.0f, 0.045f), Nose(0.55f, 0.97f, 1.035f, 0.05f), Nose(0.8f, 0.95f, 1.02f, 0.045f), Nose(0.88f, 0.93f, 0.98f, 0.035f)], Cream);
        Vector3[] Nose(float y, float x0, float x1, float half) => [V(x0, y, -half), V(x1, y, -half * 0.5f), V(x1, y, half * 0.5f), V(x0, y, half)];
        for (int i = 0; i < 3; i++) p.Box(V(1.03f, 0.6f + i * 0.03f), V(0.02f, 0.012f, 0.04f), Iron);
        // A box behind the shield, with a lid; a hook for a bag, and the bag.
        p.Box(V(0.845f, 0.56f), V(0.11f, 0.2f, 0.28f), OldTeal * 0.85f);
        p.Box(V(0.788f, 0.57f), V(0.008f, 0.14f, 0.24f), OldTeal * 1.1f);
        p.Disc(V(0.782f, 0.615f), Vector3.Right, 0.01f, 0.008f, Steel, 8);
        // The fork and the guard over its wheel.
        foreach (float s in new[] { -1f, 1f })
        {
            p.Rod(V(0.985f, 0.6f, s * 0.07f), V(Base, R + 0.01f, s * 0.075f), 0.017f, Steel, 8);
            p.Rod(V(1.02f, 0.47f, s * 0.07f), V(1.085f, 0.32f, s * 0.073f), 0.026f, Iron, 8);
        }
        p.Ring(new Transform3D(axle, V(Base, R + 0.01f)), R + 0.04f, 0.01f, 0.078f, 24, OldTeal, 6, 118f, 258f);
        p.Ring(new Transform3D(axle, V(0f, R + 0.01f)), R + 0.035f, 0.008f, 0.07f, 24, Iron, 6, 185f, 290f);
        // The head: handlebar, lamp, dial, grips, levers, two mirrors.
        p.Rod(V(0.945f, 0.86f), V(0.9f, 0.98f), 0.03f, OldTeal, 8);
        p.Loft([Head(-0.13f, 0.03f), Head(-0.06f, 0.055f), Head(0.06f, 0.055f), Head(0.13f, 0.03f)], OldTeal);
        Vector3[] Head(float z, float r)
        {
            var ring = new Vector3[8];
            for (int i = 0; i < 8; i++) ring[i] = V(0.91f + r * 1.15f * Mathf.Cos(i * Mathf.Tau / 8f), 0.985f + r * Mathf.Sin(i * Mathf.Tau / 8f), z);
            return ring;
        }
        p.Turned(new Transform3D(Pieces.Upright(V(1f, -0.12f)), V(0.93f, 0.985f)), [new(0.05f, 0f), new(0.066f, 0.045f), new(0.066f, 0.06f), new(0.058f, 0.064f)], 12, Steel);
        p.Turned(new Transform3D(Pieces.Upright(V(1f, -0.12f)), V(0.992f, 0.977f)), [new(0.056f, 0f), new(0.04f, 0.012f), new(0.012f, 0.017f)], 12, new Color(0.9f, 0.82f, 0.6f));
        p.Disc(V(0.872f, 1.04f), V(-0.5f, 1f), 0.034f, 0.014f, Iron, 12);
        p.Disc(V(0.869f, 1.0475f), V(-0.5f, 1f), 0.028f, 0.004f, Cream, 12);
        p.Box(V(0.868f, 1.0505f, 0.006f), V(0.004f, 0.003f, 0.026f), Rust, new Vector3(0f, 40f, 26f));
        foreach (float s in new[] { -1f, 1f })
        {
            p.Bent(0.012f, Steel, V(0.905f, 0.985f, s * 0.12f), V(0.89f, 0.99f, s * 0.21f), V(0.855f, 0.985f, s * 0.32f));
            p.Rod(V(0.888f, 0.99f, s * 0.215f), V(0.853f, 0.985f, s * 0.33f), 0.0175f, Rubber, 8);
            p.Bent(0.005f, Steel, V(0.91f, 0.985f, s * 0.19f), V(0.935f, 0.975f, s * 0.23f), V(0.905f, 0.965f, s * 0.33f));
            p.Bent(0.005f, Steel, V(0.9f, 1f, s * 0.17f), V(0.91f, 1.09f, s * 0.2f), V(0.89f, 1.15f, s * 0.235f));
            p.Disc(V(0.885f, 1.18f, s * 0.24f), V(1f, 0.1f, -s * 0.15f), 0.046f, 0.012f, Iron, 10);
            p.Disc(V(0.877f, 1.18f, s * 0.24f), V(1f, 0.1f, -s * 0.15f), 0.04f, 0.004f, new Color(0.62f, 0.66f, 0.7f), 10);
            // Turn lights.
            p.Disc(V(-0.3f, 0.6f, s * 0.12f), V(-1f, 0f, s * 0.5f), 0.02f, 0.03f, Mustard, 8);
        }
        // Engine, exhaust, the starter's pedal, the stand it is up on.
        p.Box(V(0.1f, 0.25f, 0.075f), V(0.3f, 0.12f, 0.1f), Steel * 0.7f, new Vector3(0f, 0f, 6f));
        for (int i = 0; i < 5; i++) p.Box(V(0.2f + i * 0.02f, 0.285f, 0.075f), V(0.008f, 0.1f, 0.13f), Steel * 0.55f);
        p.Disc(V(0f, R + 0.01f, 0.12f), Vector3.Back, 0.075f, 0.05f, Steel * 0.7f, 10);
        p.Bent(0.014f, Iron, V(0.24f, 0.24f, -0.06f), V(0.18f, 0.15f, -0.11f), V(0.02f, 0.17f, -0.14f));
        p.Turned(new Transform3D(Pieces.Upright(V(-1f, 0.16f)), V(0.03f, 0.17f, -0.145f)), [new(0.02f, 0f), new(0.04f, 0.04f), new(0.042f, 0.27f), new(0.024f, 0.32f), new(0.016f, 0.37f)], 9, Rust * 0.6f);
        p.Bent(0.007f, Steel, V(0.05f, 0.24f, 0.13f), V(0.06f, 0.24f, 0.17f), V(0.19f, 0.31f, 0.175f), V(0.19f, 0.31f, 0.21f));
        foreach (float s in new[] { -1f, 1f }) p.Bent(0.011f, Iron, V(0.36f, 0.22f, s * 0.08f), V(0.33f, 0.011f, s * 0.15f), V(0.28f, 0.011f, s * 0.17f));
        p.Rod(V(0.335f, 0.05f, -0.14f), V(0.335f, 0.05f, 0.14f), 0.008f, Iron);
        // Behind: the red light, a plate with nothing on it, the carrier, a crate tied onto it.
        p.Box(V(-0.35f, 0.55f), V(0.035f, 0.05f, 0.09f), new Color(0.7f, 0.17f, 0.13f));
        p.Box(V(-0.345f, 0.42f), V(0.006f, 0.12f, 0.14f), Cream, new Vector3(0f, 0f, -14f));
        foreach (float s in new[] { -1f, 1f }) p.Bent(0.007f, Steel, V(-0.2f, 0.68f, s * 0.1f), V(-0.29f, 0.79f, s * 0.11f), V(-0.5f, 0.795f, s * 0.11f));
        foreach (float x in new[] { -0.3f, -0.4f, -0.5f }) p.Rod(V(x, 0.795f, -0.11f), V(x, 0.795f, 0.11f), 0.006f, Steel);
        p.Into(scooter, Plain);
        // Oil it has lost, and what was being mended with.
        var stain = new Pieces();
        void Spot(float x, float z, float r, float high) => stain.Turned(new Transform3D(new Basis(Vector3.Up, x * 9f).Scaled(new Vector3(1f, 1f, 0.74f)), V(x, 0f, z)), [new(r, 0f), new(r, high)], 11, new Color(0.13f, 0.105f, 0.11f));
        Spot(0.2f, 0.02f, 0.2f, 0.0016f);
        Spot(0.36f, 0.12f, 0.1f, 0.0022f);
        Spot(0.02f, -0.12f, 0.07f, 0.0012f);
        Spot(0.52f, 0.4f, 0.05f, 0.0014f); // where it stood before
        stain.Into(scooter, Plain);
    }

    // ---- Barrels ----

    private void Barrel(Node3D into, Vector3 at, float radius, float high, float yaw, bool tap)
    {
        var p = new Pieces();
        var frame = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(yaw)), at);
        BarrelShape(p, frame, radius, high, 16);
        // The bung in its lid.
        p.Disc(frame * new Vector3(radius * 0.45f, high - 0.006f, 0f), Vector3.Up, 0.02f, 0.012f, Cream * 0.7f, 8);
        if (tap)
        {
            var on = at + new Vector3(radius * 0.93f, high * 0.24f, 0f);
            p.Rod(on, on + new Vector3(0.07f, 0f, 0f), 0.011f, Mustard * 0.8f, 8);
            p.Rod(on + new Vector3(0.055f, 0.005f, 0f), on + new Vector3(0.055f, -0.035f, 0f), 0.008f, Mustard * 0.8f, 8);
            p.Rod(on + new Vector3(0.045f, 0f, 0f), on + new Vector3(0.045f, 0.035f, 0f), 0.005f, Mustard * 0.8f);
            p.Box(on + new Vector3(0.045f, 0.037f, 0f), new Vector3(0.01f, 0.009f, 0.045f), Mustard * 0.8f);
        }
        p.Into(into, Plain);
    }

    /// <summary>Staves bellied out, by turns darker and lighter, iron hoops round them, the lids nearly flush: the cat stands on them.</summary>
    private static void BarrelShape(Pieces p, Transform3D frame, float radius, float high, int staves)
    {
        float Wide(float u) => radius * (0.88f + 0.12f * Mathf.Sin(Mathf.Pi * u)); // u: 0 at the bottom, 1 at the top
        Color[] woods = [Oak, Oak * 0.88f, Oak * 1.12f, Oak * 0.94f];
        for (int i = 0; i < staves; i++)
        {
            float a = i * Mathf.Tau / staves, half = Mathf.Pi / staves - 0.012f;
            var rings = new List<Vector3[]>();
            for (int k = 0; k <= 6; k++)
            {
                float u = k / 6f, r = Wide(u);
                Vector3 At(float turn, float off) => frame * new Vector3(0f, u * high, r - off).Rotated(Vector3.Up, a + turn);
                rings.Add([At(-half, 0f), At(half, 0f), At(half, 0.022f), At(-half, 0.022f)]);
            }
            p.Loft(rings, woods[(i * 7 + i / 3) % woods.Length]);
        }
        foreach (float u in new[] { 0.035f, 1f - 0.01f / high })
        {
            p.Turned(frame, [new(Wide(u) - 0.02f, u * high - 0.006f), new(Wide(u) - 0.02f, u * high + 0.006f)], staves, Oak * 0.72f);
            for (int i = -2; i <= 2; i++) // its boards
            {
                float across = i * radius * 0.3f, reach = Mathf.Sqrt(Mathf.Max(0f, Mathf.Pow(Wide(u) - 0.026f, 2f) - across * across));
                p.Loft([Side(-1f), Side(1f)], woods[(i + 2) % woods.Length] * 0.9f);
                Vector3[] Side(float s)
                {
                    float w = radius * 0.135f, y = u * high + (u > 0.5f ? 0.006f : -0.006f);
                    return [frame * new Vector3(across - w, y - 0.003f, s * reach), frame * new Vector3(across + w, y - 0.003f, s * reach), frame * new Vector3(across + w, y + 0.003f, s * reach), frame * new Vector3(across - w, y + 0.003f, s * reach)];
                }
            }
        }
        // (Dark within: nothing seen between the staves.)
        var core = new List<Vector2>();
        for (int k = 0; k <= 6; k++) core.Add(new Vector2(Wide(k / 6f) - 0.012f, Mathf.Lerp(0.06f, 0.93f, k / 6f) * high));
        p.Turned(frame, core, staves, new Color(0.08f, 0.06f, 0.055f));
        foreach (float u in new[] { 0.09f, 0.3f, 0.7f, 0.91f })
        {
            const float Band = 0.032f;
            float lo = u - Band / 2f / high, hi = u + Band / 2f / high;
            p.Turned(frame, [new(Wide(lo) + 0.003f, lo * high), new(Wide(hi) + 0.003f, hi * high)], staves, u is 0.3f ? Rust * 0.55f : Iron, ends: false);
            p.Box(frame * new Vector3(0f, u * high, Wide(u) + 0.004f), new Vector3(0.012f, 0.012f, 0.006f), Steel * 0.7f, new Vector3(0f, Mathf.RadToDeg(frame.Basis.GetEuler().Y), 0f)); // a rivet
        }
    }

    // ---- The door that leads nowhere yet ----

    /// <summary>A plank door in the back wall, barred and padlocked; a cold light under it: something is behind.</summary>
    private void LockedDoor(Node3D into, float x)
    {
        const float Wide = 0.78f, High = 1.84f;
        var door = new Node3D { Name = "LockedDoor", Position = new Vector3(x, 0f, RoomBack) };
        into.AddChild(door);
        Color frame = Oak * 0.72f, plank = new(0.36f, 0.45f, 0.47f);
        foreach (float s in new[] { -1f, 1f }) Part(door, new Vector3(s * (Wide / 2f + 0.035f), High / 2f, 0.024f), new Vector3(0.07f, High, 0.048f), frame);
        Part(door, new Vector3(0f, High + 0.04f, 0.026f), new Vector3(Wide + 0.18f, 0.08f, 0.052f), frame);
        Part(door, new Vector3(0f, High / 2f, 0.004f), new Vector3(Wide, High, 0.006f), new Color(0.06f, 0.055f, 0.06f));
        Night.Panel(door, new Vector3(0f, 0.008f, 0.009f), new Vector3(Wide - 0.03f, 0.012f, 0.004f), Cold, 0.8f);
        float[] tone = [1f, 0.9f, 1.07f, 0.94f, 1.02f, 0.88f];
        for (int i = 0; i < 6; i++)
        {
            float w = Wide / 6f;
            Part(door, new Vector3(-Wide / 2f + (i + 0.5f) * w, High / 2f + 0.012f, 0.017f), new Vector3(w - 0.006f, High - 0.03f - (i == 3 ? 0.012f : 0f), 0.018f), plank * tone[i]);
        }
        foreach (float y in new[] { 0.3f, 1.52f }) Part(door, new Vector3(0f, y, 0.034f), new Vector3(Wide - 0.04f, 0.1f, 0.018f), plank * 0.82f);
        Part(door, new Vector3(0f, 0.91f, 0.033f), new Vector3(0.09f, 1.32f, 0.015f), plank * 0.82f, new Vector3(0f, 0f, 24f));
        var p = new Pieces();
        foreach (float y in new[] { 0.3f, 1.52f })
        {
            p.Box(new Vector3(-0.19f, y, 0.046f), new Vector3(0.36f, 0.035f, 0.006f), Iron); // strap hinges
            p.Disc(new Vector3(0f, y, 0.046f), Vector3.Back, 0.026f, 0.006f, Iron, 8);
            p.Rod(new Vector3(-Wide / 2f, y - 0.035f, 0.05f), new Vector3(-Wide / 2f, y + 0.035f, 0.05f), 0.012f, Iron, 8);
            for (int i = 0; i < 4; i++) p.Disc(new Vector3(-0.33f + i * 0.1f, y, 0.05f), Vector3.Back, 0.007f, 0.006f, Steel * 0.6f, 6);
        }
        // Latch and keyhole; over them the hasp, and the padlock hanging closed.
        p.Box(new Vector3(0.3f, 0.93f, 0.029f), new Vector3(0.05f, 0.18f, 0.006f), Mustard * 0.55f);
        p.Bent(0.007f, Mustard * 0.6f, new Vector3(0.3f, 0.97f, 0.03f), new Vector3(0.3f, 0.97f, 0.07f), new Vector3(0.22f, 0.965f, 0.072f));
        p.Disc(new Vector3(0.3f, 0.895f, 0.033f), Vector3.Back, 0.008f, 0.004f, new Color(0.03f, 0.03f, 0.03f), 8);
        p.Box(new Vector3(0.3f, 0.899f - 0.018f, 0.033f), new Vector3(0.007f, 0.02f, 0.004f), new Color(0.03f, 0.03f, 0.03f));
        p.Box(new Vector3(0.345f, 1.18f, 0.05f), new Vector3(0.17f, 0.035f, 0.006f), Iron);
        p.Ring(new Transform3D(Pieces.Upright(Vector3.Right), new Vector3(0.36f, 1.18f, 0.056f)), 0.014f, 0.004f, 0.004f, 10, Steel);
        p.Bent(0.006f, Steel, new Vector3(0.341f, 1.125f, 0.064f), new Vector3(0.341f, 1.165f, 0.064f), new Vector3(0.36f, 1.185f, 0.064f), new Vector3(0.379f, 1.165f, 0.064f), new Vector3(0.379f, 1.125f, 0.064f));
        p.Box(new Vector3(0.36f, 1.1f, 0.066f), new Vector3(0.065f, 0.06f, 0.026f), Mustard * 0.7f);
        p.Disc(new Vector3(0.36f, 1.1f, 0.0805f), Vector3.Back, 0.007f, 0.003f, new Color(0.05f, 0.04f, 0.03f), 8);
        p.Into(door, Plain);
        // A worn mat before it.
        Part(into, new Vector3(x, 0.0015f, RoomBack + 0.3f), new Vector3(0.6f, 0.003f, 0.34f), Rust * 0.62f, new Vector3(0f, 3f, 0f));
        // A broom, left leaning beside it.
        var broom = new Pieces();
        // Long twigs, bound twice, spreading to the floor; a short stick.
        Vector3 neck = new(2.775f, 0.46f, RoomBack + 0.11f), tip = new(2.79f, 1.3f, RoomBack + 0.02f);
        broom.Rod(neck - new Vector3(0f, 0.06f, 0f), tip, 0.012f, new Color(0.62f, 0.47f, 0.3f), 7);
        broom.Rod(neck + new Vector3(0f, 0.035f, -0.004f), neck + new Vector3(0f, -0.05f, 0.004f), 0.02f, Rust * 0.8f, 8, 0.03f);
        for (int i = 0; i < 39; i++)
        {
            float u = i % 13 / 6f - 1f, row = i / 13 - 1f, uneven = i * 7 % 5 * 0.006f;
            var twig = Mustard * (0.62f + 0.07f * (i * 5 % 6));
            Vector3 a = neck + new Vector3(u * 0.02f, -0.02f, row * 0.012f), b = neck + new Vector3(u * 0.062f, -0.23f, 0.015f + row * 0.024f), c = new(neck.X + u * 0.085f, 0.003f + uneven, neck.Z + 0.03f + row * 0.034f);
            broom.Rod(a, b, 0.0065f, twig, 4, 0.0075f);
            broom.Rod(b, c, 0.0075f, twig, 4, 0.003f);
        }
        broom.Box(neck + new Vector3(0f, -0.135f, 0.009f), new Vector3(0.094f, 0.012f, 0.054f), Rust * 0.8f);
        broom.Into(into, Plain);
    }

    // ---- The bench ----

    /// <summary>Along the front wall: a vice, tools on their board and the empty place of one, and a toy boat half made.</summary>
    private void Bench(Node3D into, float wall)
    {
        const float X0 = BenchFrom, X1 = 3.22f, High = BenchHigh;
        float Deep = wall - BenchFace, mid = (X0 + X1) / 2f, z = wall - Deep / 2f, face = wall - Deep;
        for (int i = 0; i < 3; i++) Part(into, new Vector3(mid, High - 0.025f, wall - (i + 0.5f) * Deep / 3f), new Vector3(X1 - X0, 0.05f, Deep / 3f - 0.004f), Oak * (1.05f - 0.07f * i));
        foreach (float x in new[] { X0 + 0.04f, X1 - 0.04f, 2.42f })
            foreach (float at in new[] { wall - 0.04f, face + 0.04f }) Part(into, new Vector3(x, (High - 0.05f) / 2f, at), new Vector3(0.07f, High - 0.05f, 0.07f), Oak * 0.75f);
        Part(into, new Vector3(mid, High - 0.1f, face + 0.03f), new Vector3(X1 - X0 - 0.02f, 0.1f, 0.025f), Oak * 0.82f);
        Part(into, new Vector3(mid, 0.2f, z), new Vector3(X1 - X0 - 0.08f, 0.025f, Deep - 0.06f), Oak * 0.7f);
        Part(into, new Vector3(mid, High / 2f, wall - 0.012f), new Vector3(X1 - X0 - 0.1f, High - 0.1f, 0.01f), new Color(0.12f, 0.09f, 0.09f)); // dark under it
        // Drawers on one side, one not quite shut.
        Part(into, new Vector3(2.8f, 0.46f, z + 0.01f), new Vector3(0.66f, 0.5f, Deep - 0.08f), Oak * 0.6f);
        for (int i = 0; i < 3; i++)
        {
            float y = 0.3f + i * 0.16f, out_ = i == 1 ? 0.07f : 0f;
            Part(into, new Vector3(2.8f, y, face + 0.045f - out_), new Vector3(0.6f, 0.14f, 0.02f), OldTeal * (0.72f + 0.05f * i));
            if (out_ > 0f) Part(into, new Vector3(2.8f, y - 0.01f, face + 0.05f), new Vector3(0.56f, 0.1f, 0.1f), Oak * 0.4f);
            Part(into, new Vector3(2.8f, y, face + 0.026f - out_), new Vector3(0.14f, 0.018f, 0.018f), Mustard * 0.7f);
        }
        // On the shelf under it: a toolbox, a can, a sack.
        var p = new Pieces();
        const float Shelf = 0.2125f, Top = High;
        p.Box(new Vector3(1.86f, Shelf + 0.075f, face + 0.17f), new Vector3(0.4f, 0.15f, 0.2f), Rust);
        p.Loft([Lid(1.66f), Lid(2.06f)], Rust * 1.12f);
        Vector3[] Lid(float x) => [new(x, Shelf + 0.152f, face + 0.07f), new(x, Shelf + 0.19f, face + 0.12f), new(x, Shelf + 0.19f, face + 0.22f), new(x, Shelf + 0.152f, face + 0.27f)];
        p.Bent(0.007f, Steel, new Vector3(1.76f, Shelf + 0.185f, face + 0.17f), new Vector3(1.78f, Shelf + 0.225f, face + 0.17f), new Vector3(1.94f, Shelf + 0.225f, face + 0.17f), new Vector3(1.96f, Shelf + 0.185f, face + 0.17f));
        foreach (float x in new[] { 1.75f, 1.97f }) p.Box(new Vector3(x, Shelf + 0.14f, face + 0.066f), new Vector3(0.03f, 0.045f, 0.01f), Steel);
        p.Turned(new Transform3D(Basis.Identity, new Vector3(2.25f, Shelf, face + 0.2f)), [new(0.09f, 0f), new(0.092f, 0.2f), new(0.08f, 0.22f), new(0.03f, 0.235f), new(0.03f, 0.26f)], 12, Mustard * 0.8f);
        p.Turned(new Transform3D(Basis.Identity, new Vector3(2.25f, Shelf + 0.05f, face + 0.2f)), [new(0.0935f, 0f), new(0.0945f, 0.09f)], 12, Cream, ends: false);

        // The vice, at the bench's corner.
        var vice = new Vector3(1.72f, Top, face + 0.1f);
        p.Turned(new Transform3D(Basis.Identity, vice), [new(0.06f, 0f), new(0.06f, 0.018f), new(0.035f, 0.024f), new(0.035f, 0.05f)], 10, Slate * 0.7f);
        p.Box(vice + new Vector3(0f, 0.085f, 0.04f), new Vector3(0.11f, 0.08f, 0.075f), Slate * 0.75f);
        p.Box(vice + new Vector3(0f, 0.085f, -0.055f), new Vector3(0.11f, 0.08f, 0.045f), Slate * 0.75f);
        foreach (float s in new[] { 0.0f, -0.028f }) p.Box(vice + new Vector3(0f, 0.115f, s - 0.002f), new Vector3(0.1f, 0.024f, 0.008f), Steel);
        p.Rod(vice + new Vector3(0f, 0.075f, 0f), vice + new Vector3(0f, 0.075f, -0.13f), 0.013f, Steel, 8);
        p.Rod(vice + new Vector3(-0.07f, 0.06f, -0.12f), vice + new Vector3(0.07f, 0.09f, -0.12f), 0.006f, Steel);

        // The boat, on its little stand: hull, deck, mast; its sail not on yet. The sea again.
        var boat = new Vector3(2.32f, Top + 0.035f, wall - 0.13f);
        Vector3[] Rib(float x, float half, float keel, float rail) => [boat + new Vector3(x, keel, 0f), boat + new Vector3(x, Mathf.Lerp(keel, rail, 0.45f), half * 0.8f), boat + new Vector3(x, rail, half), boat + new Vector3(x, rail, -half), boat + new Vector3(x, Mathf.Lerp(keel, rail, 0.45f), -half * 0.8f)];
        p.Loft([Rib(-0.17f, 0.034f, 0.03f, 0.082f), Rib(-0.09f, 0.052f, 0.006f, 0.074f), Rib(0.02f, 0.056f, 0f, 0.07f), Rib(0.12f, 0.036f, 0.012f, 0.078f), Rib(0.2f, 0.004f, 0.045f, 0.096f)], Rust * 1.05f);
        p.Loft([Deck(-0.165f, 0.03f, 0.084f), Deck(-0.09f, 0.047f, 0.076f), Deck(0.02f, 0.051f, 0.072f), Deck(0.12f, 0.032f, 0.08f), Deck(0.185f, 0.006f, 0.094f)], Cream);
        Vector3[] Deck(float x, float half, float y) => [boat + new Vector3(x, y, -half), boat + new Vector3(x, y + 0.004f, -half), boat + new Vector3(x, y + 0.004f, half), boat + new Vector3(x, y, half)];
        p.Box(boat + new Vector3(-0.07f, 0.097f, 0f), new Vector3(0.08f, 0.04f, 0.056f), OldTeal);
        p.Rod(boat + new Vector3(0.04f, 0.07f, 0f), boat + new Vector3(0.035f, 0.36f, 0f), 0.006f, Oak * 1.3f, 6, 0.003f);
        p.Rod(boat + new Vector3(0.036f, 0.13f, 0f), boat + new Vector3(-0.13f, 0.14f, 0.02f), 0.004f, Oak * 1.3f, 5);
        foreach (var end in new[] { new Vector3(0.19f, 0.096f, 0f), new Vector3(-0.16f, 0.086f, 0f) }) p.Rod(boat + new Vector3(0.035f, 0.35f, 0f), boat + end, 0.0014f, Cream, 3);
        foreach (float x in new[] { -0.09f, 0.09f }) p.Box(boat + new Vector3(x, -0.008f, 0f), new Vector3(0.016f, 0.05f, 0.11f), Oak);
        float by = wall - 0.13f; // all of it along the wall: the front of the bench is left for the cat
        // Its sail, cut out and lying by; shavings, a pot of red paint and the brush across it.
        p.Loft([[new(2.55f, Top + 0.001f, by + 0.07f), new(2.73f, Top + 0.001f, by + 0.04f), new(2.66f, Top + 0.001f, by - 0.07f)], [new(2.55f, Top + 0.004f, by + 0.07f), new(2.73f, Top + 0.004f, by + 0.04f), new(2.66f, Top + 0.004f, by - 0.07f)]], Sheet_);
        for (int i = 0; i < 9; i++) p.Box(new Vector3(2.14f + 0.045f * i, Top + 0.004f, face + 0.05f + 0.03f * (i * 5 % 4)), new Vector3(0.028f, 0.005f, 0.01f), Cream * 0.9f, new Vector3(0f, i * 47f, 12f));
        p.Turned(new Transform3D(Basis.Identity, new Vector3(2.6f, Top, by - 0.07f)), [new(0.032f, 0f), new(0.034f, 0.055f)], 10, Steel);
        p.Disc(new Vector3(2.6f, Top + 0.0555f, by - 0.07f), Vector3.Up, 0.029f, 0.003f, Rust * 1.05f, 10);
        p.Rod(new Vector3(2.54f, Top + 0.062f, by - 0.085f), new Vector3(2.7f, Top + 0.068f, by - 0.045f), 0.005f, Oak * 1.2f);
        // A jar of brushes and pencils, an oil can with its long spout, a radio.
        var jar = new Vector3(1.98f, Top, wall - 0.1f);
        p.Turned(new Transform3D(Basis.Identity, jar), [new(0.038f, 0f), new(0.04f, 0.09f)], 10, new Color(0.5f, 0.6f, 0.58f));
        for (int i = 0; i < 6; i++)
        {
            var lean = new Vector3(Mathf.Cos(i * 1.05f), 0f, Mathf.Sin(i * 1.05f)) * 0.03f;
            p.Rod(jar + new Vector3(0f, 0.02f, 0f), jar + lean + Vector3.Up * (0.15f + 0.012f * (i % 3)), 0.0045f, i % 2 == 0 ? Mustard : Oak * 1.2f, 5);
            if (i % 2 == 1) p.Rod(jar + lean + Vector3.Up * 0.155f, jar + lean * 1.2f + Vector3.Up * 0.185f, 0.007f, Leather, 5, 0.003f);
        }
        p.Turned(new Transform3D(Basis.Identity, new Vector3(2.8f, Top, wall - 0.08f)), [new(0.05f, 0f), new(0.05f, 0.02f), new(0.018f, 0.075f), new(0.007f, 0.09f)], 10, Steel * 0.8f);
        p.Rod(new Vector3(2.8f, Top + 0.085f, wall - 0.08f), new Vector3(2.73f, Top + 0.17f, wall - 0.1f), 0.006f, Steel * 0.8f, 6, 0.0025f);
        var radio = new Vector3(3.02f, Top + 0.085f, wall - 0.12f);
        p.Box(radio, new Vector3(0.27f, 0.17f, 0.12f), Oak * 1.05f, new Vector3(0f, 10f, 0f));
        var turned = new Basis(Vector3.Up, Mathf.DegToRad(10f));
        p.Box(radio + turned * new Vector3(-0.05f, 0f, -0.0605f), new Vector3(0.13f, 0.13f, 0.006f), Cream * 0.8f, new Vector3(0f, 10f, 0f));
        for (int i = 0; i < 5; i++) p.Box(radio + turned * new Vector3(-0.05f, -0.048f + i * 0.024f, -0.064f), new Vector3(0.115f, 0.007f, 0.004f), Leather, new Vector3(0f, 10f, 0f));
        foreach (float y in new[] { -0.03f, 0.035f }) p.Disc(radio + turned * new Vector3(0.075f, y, -0.065f), turned * Vector3.Back, 0.02f, 0.014f, Mustard * 0.8f, 9);
        p.Rod(radio + new Vector3(0.11f, 0.08f, 0.03f), radio + new Vector3(0.2f, 0.36f, 0.05f), 0.0025f, Steel, 4);

        // The board of tools over it; each hangs on its nails, and one is missing, its shape left on the board.
        float hang = wall - 0.028f;
        Part(into, new Vector3(2.32f, 1.42f, wall - 0.01f), new Vector3(1.3f, 0.62f, 0.018f), new Color(0.56f, 0.45f, 0.34f));
        foreach (float y in new[] { 1.1f, 1.74f }) Part(into, new Vector3(2.32f, y, wall - 0.013f), new Vector3(1.34f, 0.03f, 0.026f), Oak * 0.8f);
        // Spanners, from the largest down.
        for (int i = 0; i < 6; i++)
        {
            float x = 1.76f + i * 0.066f, l = 0.24f - i * 0.024f, r = 0.021f - i * 0.0018f, top = 1.67f;
            if (i == 3) { p.Box(new Vector3(x, top - l / 2f, wall - 0.0195f), new Vector3(0.016f, l, 0.002f), Cream * 0.7f); foreach (float y in new[] { top, top - l }) p.Disc(new Vector3(x, y, wall - 0.0195f), Vector3.Back, r, 0.002f, Cream * 0.7f, 9); continue; }
            p.Box(new Vector3(x, top - l / 2f, hang), new Vector3(0.013f, l - r, 0.007f), Steel);
            p.Ring(new Transform3D(Pieces.Upright(Vector3.Back), new Vector3(x, top, hang)), r * 0.72f, r * 0.32f, 0.005f, 10, Steel, 4);
            p.Ring(new Transform3D(Pieces.Upright(Vector3.Back), new Vector3(x, top - l, hang)), r * 0.72f, r * 0.34f, 0.005f, 10, Steel, 4, 40f, 320f);
        }
        // A saw, a hammer, pliers, screwdrivers.
        p.Loft([[new(2.26f, 1.3f, hang), new(2.26f, 1.42f, hang), new(2.26f, 1.42f, hang - 0.003f), new(2.26f, 1.3f, hang - 0.003f)], [new(2.66f, 1.37f, hang), new(2.66f, 1.42f, hang), new(2.66f, 1.42f, hang - 0.003f), new(2.66f, 1.37f, hang - 0.003f)]], Steel);
        p.Ring(new Transform3D(Pieces.Upright(Vector3.Back), new Vector3(2.215f, 1.36f, hang)), 0.042f, 0.014f, 0.011f, 9, Oak * 1.25f, 5);
        for (int i = 0; i < 20; i++) p.Box(new Vector3(2.28f + i * 0.019f, 1.3035f + i * 0.0033f, hang - 0.0015f), new Vector3(0.009f, 0.009f, 0.003f), Steel, new Vector3(0f, 0f, 45f));
        p.Rod(new Vector3(2.33f, 1.47f, hang - 0.008f), new Vector3(2.33f, 1.68f, hang - 0.008f), 0.0095f, Oak * 1.25f, 7);
        p.Box(new Vector3(2.33f, 1.685f, hang - 0.008f), new Vector3(0.1f, 0.028f, 0.026f), Iron);
        p.Box(new Vector3(2.275f, 1.68f, hang - 0.008f), new Vector3(0.04f, 0.014f, 0.024f), Iron, new Vector3(0f, 0f, 18f));
        foreach (float s in new[] { -1f, 1f })
        {
            p.Bent(0.007f, Rust * 1.1f, new Vector3(2.5f + s * 0.006f, 1.62f, hang - 0.004f), new Vector3(2.5f + s * 0.03f, 1.57f, hang - 0.004f), new Vector3(2.5f + s * 0.022f, 1.49f, hang - 0.004f));
            p.Rod(new Vector3(2.5f + s * 0.009f, 1.615f, hang - 0.004f), new Vector3(2.5f + s * 0.003f, 1.665f, hang - 0.004f), 0.0085f, Steel, 5, 0.004f);
        }
        for (int i = 0; i < 4; i++)
        {
            float x = 2.62f + i * 0.055f, l = 0.1f + 0.018f * (i % 3);
            p.Rod(new Vector3(x, 1.68f, hang - 0.008f), new Vector3(x, 1.61f, hang - 0.008f), 0.012f, new[] { Mustard, Rust, OldTeal, Mustard * 0.8f }[i], 7, 0.009f);
            p.Rod(new Vector3(x, 1.61f, hang - 0.008f), new Vector3(x, 1.61f - l, hang - 0.008f), 0.0032f, Steel, 5);
        }
        // Coils: a rope and a cable.
        for (int i = 0; i < 4; i++) p.Ring(new Transform3D(Pieces.Upright(new Vector3(0.04f * (i - 1.5f), 0.03f, 1f)), new Vector3(2.86f + i * 0.003f, 1.44f - i * 0.005f, hang - 0.006f - i * 0.009f)), 0.082f + 0.004f * (i % 2), 0.008f, 0.008f, 18, new Color(0.72f, 0.6f, 0.42f) * (1f - 0.05f * i), 5);
        for (int i = 0; i < 3; i++) p.Ring(new Transform3D(Pieces.Upright(new Vector3(0.03f, 0.05f * (i - 1f), 1f)), new Vector3(1.86f, 1.24f - i * 0.004f, hang - 0.004f - i * 0.007f)), 0.06f, 0.005f, 0.005f, 14, Iron, 4);
        p.Into(into, Plain);
    }

    // ---- Shelves, tyres ----

    /// <summary>Iron shelves in the corner: paint tins with their drips, jars of screws, a box, a can of petrol; books and a lantern at the far end of the top, the rest of it free.</summary>
    private void Shelves(Node3D into, float back)
    {
        const float X0 = 2.88f, X1 = 3.22f, High = ShelvesHigh - 0.011f;
        float z0 = back + 0.03f, z1 = back + 0.84f, x = (X0 + X1) / 2f, z = (z0 + z1) / 2f;
        foreach (float px in new[] { X0, X1 }) foreach (float pz in new[] { z0, z1 }) Part(into, new Vector3(px, High / 2f, pz), new Vector3(0.025f, High, 0.025f), Slate * 0.62f);
        float[] levels = [0.08f, 0.46f, 0.72f, ShelvesHigh - 0.011f];
        foreach (float y in levels) Part(into, new Vector3(x, y, z), new Vector3(X1 - X0 + 0.03f, 0.022f, z1 - z0 + 0.03f), Slate * 0.75f);
        var p = new Pieces();
        p.Rod(new Vector3(X1 - 0.004f, 0.12f, z0), new Vector3(X1 - 0.004f, High - 0.02f, z1), 0.006f, Slate * 0.6f, 4);
        void Tin(float at, float y, float r, float h, Color colour, float depth = 0f)
        {
            var c = new Vector3(x + depth, y + 0.012f, at);
            p.Turned(new Transform3D(Basis.Identity, c), [new(r, 0f), new(r, h), new(r * 1.05f, h + 0.002f), new(r * 1.05f, h + 0.01f), new(r * 0.9f, h + 0.01f)], 12, Steel);
            p.Turned(new Transform3D(Basis.Identity, c), [new(r + 0.0015f, h * 0.15f), new(r + 0.0015f, h * 0.72f)], 12, colour, ends: false);
            for (int i = 0; i < 3; i++) p.Box(c + new Vector3(-r - 0.001f, h * (0.9f - 0.06f * i), (i - 1) * r * 0.3f), new Vector3(0.004f, h * (0.2f + 0.1f * i), 0.008f), colour);
            p.Ring(new Transform3D(Pieces.Upright(Vector3.Right), c + new Vector3(-r * 0.4f, h * 0.72f, 0f)), r * 1.02f, 0.002f, 0.002f, 14, Steel * 0.8f, 3, -90f, 90f);
        }
        // Lowest: petrol, and a crate of bottles.
        var can = new Vector3(x, levels[0] + 0.012f, z0 + 0.19f);
        p.Box(can + new Vector3(0f, 0.15f, 0f), new Vector3(0.14f, 0.3f, 0.26f), new Color(0.42f, 0.46f, 0.34f));
        foreach (float t in new[] { 42f, -42f }) p.Box(can + new Vector3(-0.0715f, 0.15f, 0f), new Vector3(0.006f, 0.3f, 0.02f), new Color(0.34f, 0.38f, 0.28f), new Vector3(t, 0f, 0f));
        p.Bent(0.009f, new Color(0.34f, 0.38f, 0.28f), can + new Vector3(0f, 0.3f, -0.08f), can + new Vector3(0f, 0.34f, -0.06f), can + new Vector3(0f, 0.34f, 0.04f), can + new Vector3(0f, 0.3f, 0.06f));
        p.Rod(can + new Vector3(0f, 0.3f, 0.1f), can + new Vector3(0f, 0.33f, 0.11f), 0.02f, Iron, 8);
        var crate = new Vector3(x, levels[0] + 0.012f, z0 + 0.57f);
        foreach (float y in new[] { 0.03f, 0.1f, 0.17f })
        {
            foreach (float s in new[] { -1f, 1f }) p.Box(crate + new Vector3(s * 0.13f, y, 0f), new Vector3(0.012f, 0.05f, 0.36f), Oak * 1.1f);
            foreach (float s in new[] { -1f, 1f }) p.Box(crate + new Vector3(0f, y, s * 0.18f), new Vector3(0.25f, 0.05f, 0.012f), Oak);
        }
        for (int i = 0; i < 6; i++)
            p.Turned(new Transform3D(Basis.Identity, crate + new Vector3(i % 2 == 0 ? -0.06f : 0.06f, 0.005f, (i / 2 - 1) * 0.11f)), [new(0.036f, 0f), new(0.037f, 0.15f), new(0.014f, 0.21f), new(0.013f, 0.265f), new(0.016f, 0.267f), new(0.016f, 0.28f)], 9, i == 4 ? Rust * 0.7f : new Color(0.24f, 0.38f, 0.32f));
        // Then paint, jars, boxes.
        Tin(z0 + 0.13f, levels[1], 0.085f, 0.18f, OldTeal);
        Tin(z0 + 0.33f, levels[1], 0.085f, 0.18f, Rust);
        Tin(z0 + 0.5f, levels[1], 0.06f, 0.12f, Mustard, -0.04f);
        Tin(z0 + 0.67f, levels[1], 0.085f, 0.18f, Slate);
        p.Box(new Vector3(x, levels[2] + 0.092f, z0 + 0.2f), new Vector3(0.24f, 0.16f, 0.3f), Cards[2], new Vector3(0f, 6f, 0f));
        p.Box(new Vector3(x - 0.004f, levels[2] + 0.174f, z0 + 0.2f), new Vector3(0.245f, 0.004f, 0.05f), new Color(0.76f, 0.68f, 0.55f), new Vector3(0f, 6f, 0f));
        for (int i = 0; i < 4; i++)
        {
            // Jars of screws, nails, washers: how full, and of what.
            var jar = new Vector3(x - 0.05f + 0.07f * (i % 2), levels[2] + 0.012f, z0 + 0.45f + i * 0.095f);
            float full = 0.05f + 0.018f * (i * 3 % 4);
            p.Turned(new Transform3D(Basis.Identity, jar), [new(0.039f, 0f), new(0.04f, full)], 10, new[] { Steel * 0.75f, Rust * 0.7f, Mustard * 0.75f, Iron }[i]);
            p.Turned(new Transform3D(Basis.Identity, jar), [new(0.0395f, full + 0.001f), new(0.0395f, 0.115f), new(0.034f, 0.125f)], 10, new Color(0.56f, 0.64f, 0.62f));
            p.Turned(new Transform3D(Basis.Identity, jar), [new(0.037f, 0.125f), new(0.037f, 0.145f)], 10, i % 2 == 0 ? Rust : Slate);
        }
        // Books and papers tied up, a lantern as those in the lane.
        for (int i = 0; i < 7; i++)
        {
            float h = 0.17f + 0.02f * (i * 5 % 4);
            p.Box(new Vector3(x + 0.02f, levels[3] + 0.012f + h / 2f, z0 + 0.03f + i * 0.034f), new Vector3(0.15f + 0.012f * (i % 3), h, 0.029f), new[] { Rust, Slate, Mustard, OldTeal, Leather, Cream, Rust * 0.7f }[i] * 0.85f, new Vector3(i == 6 ? -11f : 0f, 0f, 0f));
        }
        var lantern = new Vector3(x - 0.01f, levels[3] + 0.012f, z0 + 0.32f);
        p.Turned(new Transform3D(Basis.Identity, lantern), [new(0.062f, 0f), new(0.062f, 0.04f), new(0.035f, 0.055f)], 10, Rust * 0.75f);
        p.Turned(new Transform3D(Basis.Identity, lantern), [new(0.034f, 0.055f), new(0.05f, 0.1f), new(0.034f, 0.16f)], 10, Cream * 0.8f);
        p.Turned(new Transform3D(Basis.Identity, lantern), [new(0.045f, 0.16f), new(0.03f, 0.19f), new(0.03f, 0.205f), new(0.012f, 0.215f)], 10, Rust * 0.75f);
        p.Ring(new Transform3D(Pieces.Upright(Vector3.Right), lantern + Vector3.Up * 0.17f), 0.075f, 0.0028f, 0.0028f, 16, Steel, 4, 90f, 270f);
        p.Into(into, Plain);
    }

    /// <summary>A travelling trunk, by its middle: straps, brass corners, a lock; one steps up from it.</summary>
    private void Trunk(Node3D into, Vector3 at)
    {
        const float Deep = 0.4f, Long = 0.42f, High = 0.48f, Lid = 0.34f, T = 0.008f;
        Part(into, at + new Vector3(0f, Lid / 2f, 0f), new Vector3(Deep, Lid - 0.004f, Long), Slate * 0.72f);
        Part(into, at + new Vector3(0f, (Lid + High) / 2f, 0f), new Vector3(Deep + 0.006f, High - Lid - 0.004f, Long + 0.006f), Slate * 0.82f);
        var p = new Pieces();
        foreach (float s in new[] { -0.13f, 0.13f }) // straps, right over it
        {
            p.Box(at + new Vector3(-Deep / 2f - 0.005f, High / 2f, s), new Vector3(T, High, 0.035f), Leather * 1.3f);
            p.Box(at + new Vector3(0f, High - 0.001f, s), new Vector3(Deep + 0.018f, 0.005f, 0.035f), Leather * 1.3f);
            p.Box(at + new Vector3(-Deep / 2f - 0.011f, Lid - 0.05f, s), new Vector3(0.006f, 0.045f, 0.05f), Mustard * 0.75f);
            p.Box(at + new Vector3(-Deep / 2f - 0.0125f, Lid - 0.05f, s), new Vector3(0.006f, 0.028f, 0.032f), Leather);
        }
        foreach (float z in new[] { -1f, 1f })
            foreach (float y in new[] { 0.025f, Lid - 0.03f, Lid + 0.03f, High - 0.027f })
                p.Box(at + new Vector3(-Deep / 2f + 0.014f, y, z * (Long / 2f - 0.014f)), new Vector3(0.05f, 0.045f, 0.05f), Mustard * 0.65f);
        p.Box(at + new Vector3(-Deep / 2f - 0.006f, Lid, 0f), new Vector3(0.008f, 0.075f, 0.055f), Mustard * 0.75f);
        p.Disc(at + new Vector3(-Deep / 2f - 0.011f, Lid - 0.012f, 0f), Vector3.Right, 0.007f, 0.004f, new Color(0.05f, 0.04f, 0.03f), 8);
        // Labels of where it has been: a ship, a sun.
        p.Box(at + new Vector3(-Deep / 2f - 0.001f, 0.17f, 0.045f), new Vector3(0.004f, 0.08f, 0.1f), Cream, new Vector3(-9f, 0f, 0f));
        p.Box(at + new Vector3(-Deep / 2f - 0.003f, 0.155f, 0.045f), new Vector3(0.004f, 0.018f, 0.06f), Rust, new Vector3(-9f, 0f, 0f));
        p.Box(at + new Vector3(-Deep / 2f - 0.003f, 0.177f, 0.05f), new Vector3(0.004f, 0.026f, 0.016f), Slate * 0.6f, new Vector3(-9f, 0f, 0f));
        p.Disc(at + new Vector3(-Deep / 2f - 0.001f, 0.1f, -0.05f), Vector3.Right, 0.036f, 0.004f, Mustard, 12);
        p.Into(into, Plain);
    }

    /// <summary>Two old tyres one on the other, boards laid across them.</summary>
    private void Tyres(Node3D into, Vector3 at)
    {
        var p = new Pieces();
        void Tyre(Transform3D frame)
        {
            p.Ring(frame, 0.195f, 0.062f, 0.066f, 22, Rubber, 8);
            for (int i = 0; i < 22; i++) // its tread
                p.Box(frame * new Vector3(0f, 0f, 0.257f).Rotated(Vector3.Up, (i + 0.5f) * Mathf.Tau / 22f), new Vector3(0.026f, 0.07f, 0.012f), Rubber * 0.7f, (frame.Basis * new Basis(Vector3.Up, (i + 0.5f) * Mathf.Tau / 22f)).GetEuler() * (180f / Mathf.Pi));
        }
        Tyre(new Transform3D(new Basis(Vector3.Up, 0.1f), at + new Vector3(0f, 0.064f, 0f)));
        Tyre(new Transform3D(new Basis(Vector3.Up, 0.5f), at + new Vector3(0.012f, 0.19f, -0.01f)));
        for (int i = 0; i < 4; i++) p.Box(at + new Vector3((i - 1.5f) * 0.108f, 0.2705f, 0.004f * (i % 3 - 1)), new Vector3(0.102f, 0.025f, 0.44f - 0.012f * (i * 3 % 4)), Oak * (1.05f - 0.08f * (i % 3)), new Vector3(0f, 1.5f * (i % 3 - 1), 0f));
        p.Into(into, Plain);
    }

    /// <summary>The lamp in the room is not quite steady.</summary>
    private void Glimmer()
    {
        RestGarage();
        _glimmer += (float)GetProcessDeltaTime();
        _roomLight.LightEnergy = RoomGlow * (1f + 0.05f * Mathf.Sin(_glimmer * 7.3f) * Mathf.Sin(_glimmer * 2.1f));
    }
}
