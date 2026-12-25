using System.Collections.Generic;
using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// The lane's puzzle, at its far end, by the florist's: a shutter a hand's breadth up, light under it. Its
/// counterweight is a tray hung on the other end of the rope. The florist's cart, pushed along its rails to
/// the heap of crates, is the step up to them; from the crates onto the tray the cat's own weight takes it
/// down, and the shutter goes up; let go of, the tray comes up again, slowly, and the shutter down: a quick cat
/// gets in, and the shutter jams there. Behind the shutter, the room of someone who kept a cat.
/// All of it is built in the end's own space (<see cref="_end"/>), turned about: there the wall is at z = -0.5 and
/// the lane comes toward +z. At the lane's other end, behind the cat as it begins, a shutter like it, shut for good.
/// </summary>
public partial class Alley
{
    private const float End = 25f;                                           // where the lane is closed (in the world)
    private const float EndWall = -0.5f;                                     // the closing wall's face
    private const float DoorX = 0.32f, DoorWide = 0.96f, DoorHigh = 1.1f;    // the way in
    private const float Gap = 0.05f;                                         // how far up the shutter hangs by itself
    private const float TrayHigh = 0.85f, Travel = 0.66f, TrayRing = 0.62f;  // the tray's floor when up; how far it sinks
    private static readonly Vector3 TrayAt = new(2f, 0f, -0.08f), TrayHalf = new(0.25f, 0f, 0.36f);
    private const float PulleyHigh = 2.45f, HeapX = 2.28f; // the crates' side to the tray

    private Node3D _end = null!;
    private StaticBody3D _shutter = null!, _tray = null!;
    private Pushable _cart = null!;
    private MeshInstance3D _ropeDoor = null!, _ropeTray = null!;
    private OmniLight3D _spill = null!;
    private const float Rising = 0.08f;  // how fast the tray comes up again, let go of (metres a second)
    private bool _jammed;                // the cat has been in: the shutter stays a cat's height up
    private float _sunk, _sinking;       // how far the tray is down (metres), and how fast it goes

    /// <summary>Behind the cat as it begins: a wall, and in it a shutter down to the ground, that never opens.</summary>
    private void DeadEnd()
    {
        Box(new Vector3(-0.5f, 0f, EndWall - 0.2f), new Vector3(Width + 1f, 8f, 0.2f), Wall(new Color(0.36f, 0.34f, 0.38f)));
        Night.Panel(_into, new Vector3(1.5f, 2.75f, EndWall + 0.02f), new Vector3(0.25f, 0.12f, 0.08f), Cold, 2f);
        Night.Lamp(_into, new Vector3(1.5f, 2.5f, 0f), Cold, 1.2f, 3f);
        Shutter(_into, 0f);
    }

    /// <summary>The far end: a wall across the lane, two windows lit high up in it, and the puzzle before it.</summary>
    private void FarEnd()
    {
        _end = new Node3D { Name = "End", Position = new Vector3(Width, 0f, End + EndWall), RotationDegrees = new Vector3(0f, 180f, 0f) };
        AddChild(_end);
        _into = _end;
        var wall = Wall(new Color(0.36f, 0.34f, 0.38f));
        const float Thick = 0.2f, Left = -0.5f;
        float right = Width + 0.5f, back = EndWall - Thick;
        Box(new Vector3(Left, 0f, back), new Vector3(DoorX - Left, 8f, Thick), wall);
        Box(new Vector3(DoorX + DoorWide, 0f, back), new Vector3(right - DoorX - DoorWide, 8f, Thick), wall);
        Box(new Vector3(DoorX, DoorHigh, back), new Vector3(DoorWide, 8f - DoorHigh, Thick), wall);
        Night.Panel(_end, new Vector3(1.5f, 2.75f, EndWall + 0.02f), new Vector3(0.25f, 0.12f, 0.08f), Cold, 3f);
        Night.Lamp(_end, new Vector3(1.5f, 2.5f, 0f), Cold, 2f, 4.5f);
        foreach (var (x, y, lit) in new[] { (0.75f, 3.9f, false), (2.2f, 3.9f, true), (0.75f, 6f, true), (2.2f, 6f, false) })
        {
            Pane(0, new Vector3(x, y, EndWall + 0.012f), new Vector2(0.7f, 1f), lit ? 1 : 2, Warm, lit ? 0.6f : 0f, new Vector2(2f, 2f));
            Box(new Vector3(x - 0.4f, y - 0.55f, EndWall), new Vector3(0.8f, 0.05f, 0.07f), Plain(new Color(0.45f, 0.44f, 0.43f)), false);
        }

        Room(back);
        _shutter = Shutter(_end, Gap);
        // The light from inside: under it on the wet ground, more as it opens.
        _spill = new OmniLight3D { Position = new Vector3(DoorX + DoorWide / 2f, 0.12f, EndWall + 0.16f), LightColor = Warm, OmniRange = 1.3f, OmniAttenuation = 1.2f, LightEnergy = 0.5f, LightVolumetricFogEnergy = 0.35f };
        _end.AddChild(_spill);
        Crates();
        Cart();
        Hoist();
        _into = this;
    }

    // ---- The shutter, the tray and the rope between them ----

    private StaticBody3D Shutter(Node3D into, float up)
    {
        const float Over = 0.04f, High = DoorHigh + 0.02f, T = 0.03f;
        var steel = new Color(0.34f, 0.4f, 0.44f);
        var shutter = new StaticBody3D { Name = "Shutter", Position = new Vector3(DoorX + DoorWide / 2f, up, EndWall + 0.02f + T / 2f) };
        into.AddChild(shutter);
        float wide = DoorWide + 2f * Over;
        shutter.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(wide, High, T) }, Position = new Vector3(0f, High / 2f, 0f) });
        shutter.SetMeta(CatController.NoClimb, true);
        Part(shutter, new Vector3(0f, High / 2f, 0f), new Vector3(wide, High, T), steel);
        for (float y = 0.1f; y < High - 0.05f; y += 0.12f) Part(shutter, new Vector3(0f, y, T / 2f + 0.006f), new Vector3(wide - 0.02f, 0.03f, 0.012f), steel * 0.75f);
        Part(shutter, new Vector3(0f, 0.02f, T / 2f + 0.01f), new Vector3(wide - 0.01f, 0.04f, 0.024f), new Color(0.75f, 0.6f, 0.2f)); // its lower edge, yellow: what moves
        // The guides it runs in, up past the lintel.
        var iron = new Color(0.14f, 0.14f, 0.16f);
        foreach (float side in new[] { -1f, 1f })
            Box(new Vector3(DoorX + DoorWide / 2f + side * (wide / 2f + 0.022f) - 0.02f, 0f, EndWall), new Vector3(0.04f, 2f, 0.075f), Plain(iron));

        return shutter;
    }

    private void Hoist()
    {
        var wood = new Color(0.5f, 0.38f, 0.26f);
        var rope = new Color(0.72f, 0.62f, 0.44f);
        _tray = new StaticBody3D { Name = "Tray", Position = TrayAt + Vector3.Up * TrayHigh };
        _end.AddChild(_tray);
        const float T = 0.03f;
        // Solid as far down as it hangs from the ground when low, and back to the wall and the crates: nothing to get caught under or behind.
        const float Solid = TrayHigh - Travel - 0.004f;
        float back = TrayAt.Z - TrayHalf.Z - EndWall, aside = HeapX - 0.004f - TrayAt.X - TrayHalf.X;
        _tray.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(2f * TrayHalf.X + aside, Solid, 2f * TrayHalf.Z + back) },
            Position = new Vector3(aside / 2f, -Solid / 2f, -back / 2f),
        });
        for (int i = 0; i < 5; i++) // boards, with a gap between
        {
            float each = 2f * TrayHalf.Z / 5f;
            Part(_tray, new Vector3(0f, -T / 2f, -TrayHalf.Z + (i + 0.5f) * each), new Vector3(2f * TrayHalf.X - 0.03f, T - 0.004f, each * 0.92f), i % 2 == 0 ? wood : wood * 0.85f);
        }
        foreach (float side in new[] { -1f, 1f })
        {
            Part(_tray, new Vector3(side * (TrayHalf.X - 0.008f), -0.02f, 0f), new Vector3(0.016f, 0.044f, 2f * TrayHalf.Z + 0.01f), wood * 0.7f);
            foreach (float end in new[] { -1f, 1f })
                Stick(_tray, new Vector3(side * (TrayHalf.X - 0.01f), 0f, end * (TrayHalf.Z - 0.01f)), new Vector3(0f, TrayRing, 0f), 0.009f, rope);
        }
        Part(_tray, new Vector3(0f, TrayRing, 0f), new Vector3(0.04f, 0.04f, 0.04f), new Color(0.2f, 0.2f, 0.22f), new Vector3(0f, 45f, 0f));

        // Two pulleys: over the shutter, on the wall; over the tray, on an arm.
        var iron = new Color(0.16f, 0.16f, 0.18f);
        Vector3 a = new(DoorX + DoorWide / 2f, PulleyHigh, _shutter.Position.Z), b = new(TrayAt.X, PulleyHigh, TrayAt.Z);
        Box(new Vector3(b.X - 0.02f, PulleyHigh + 0.05f, EndWall), new Vector3(0.04f, 0.04f, b.Z - EndWall + 0.08f), Plain(iron), false);
        Box(new Vector3(a.X - 0.02f, PulleyHigh + 0.05f, EndWall), new Vector3(0.04f, 0.04f, 0.1f), Plain(iron), false);
        Stick(_end, new Vector3(b.X, PulleyHigh - 0.25f, EndWall), new Vector3(b.X, PulleyHigh + 0.05f, b.Z - 0.05f), 0.025f, iron);
        foreach (var at in new[] { a, b })
            _end.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.05f, Height = 0.025f, RadialSegments = 12, Rings = 1 },
                MaterialOverride = Plain(new Color(0.45f, 0.36f, 0.28f)),
                Position = at,
                RotationDegrees = new Vector3(90f, 0f, 0f),
            });
        Stick(_end, a + Vector3.Up * 0.05f, b + Vector3.Up * 0.05f, 0.012f, rope);
        MeshInstance3D Hung() => Part(_end, Vector3.Zero, new Vector3(0.012f, 1f, 0.012f), rope);
        (_ropeDoor, _ropeTray) = (Hung(), Hung());
        Place(0f);
    }

    /// <summary>The shutter as high as the tray is low, and the rope to both.</summary>
    private void Place(float sunk)
    {
        _sunk = sunk;
        _tray.Position = TrayAt + Vector3.Up * (TrayHigh - sunk);
        _shutter.Position = _shutter.Position with { Y = Gap + sunk };
        _tray.ForceUpdateTransform(); // at once, for the cat that moves after it this frame
        static void Hang(MeshInstance3D rope, float x, float z, float low)
        {
            rope.Position = new Vector3(x, (low + PulleyHigh) / 2f, z);
            rope.Scale = new Vector3(1f, PulleyHigh - low, 1f);
        }
        Hang(_ropeDoor, _shutter.Position.X, _shutter.Position.Z, _shutter.Position.Y + DoorHigh);
        Hang(_ropeTray, TrayAt.X, TrayAt.Z, _tray.Position.Y + TrayRing);
        _spill.LightEnergy = 0.5f + 1.6f * sunk / Travel;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        var cat = _player.GlobalPosition - _tray.GlobalPosition;
        bool over = Mathf.Abs(cat.X) < TrayHalf.X + 0.03f && Mathf.Abs(cat.Z) < TrayHalf.Z + 0.03f && Mathf.Abs(cat.Y) < 0.06f;
        bool on = over && _player.Settled;
        // Jumping onto it or off it: it waits where it is, so the jump ends where it was meant to.
        if (!on && over) { _sinking = 0f; return; }
        // The shutter never comes down on the cat: it stops, a cat's height up, until it is through.
        var under = _player.GlobalPosition;
        bool beneath = Mathf.Abs(under.X - _shutter.GlobalPosition.X) < DoorWide / 2f + 0.1f && Mathf.Abs(under.Z - _shutter.GlobalPosition.Z) < 0.24f;
        // Once it has got in the shutter jams there, never shutting it in.
        var inside = _end.ToLocal(under);
        _jammed |= inside.Z < EndWall - 0.1f && Mathf.Abs(inside.Y) < 0.3f;
        float least = _jammed || (beneath && _sunk > 0.2f) ? 0.24f : 0f;

        // It gathers speed and eases into its ends; back up, unloaded, slowly: a quick cat gets in under the shutter in time.
        float goal = on ? Travel : least, left = goal - _sunk;
        float want = Mathf.Sign(left) * Mathf.Min(on || left > 0f ? 0.55f : Rising, Mathf.Abs(left) * 6f + 0.02f);
        _sinking = Mathf.MoveToward(_sinking, want, dt * (on ? 1.6f : 5f));
        if (Mathf.Abs(left) < 0.0005f) { _sinking = 0f; return; }
        float to = Mathf.Clamp(_sunk + _sinking * dt, 0f, Travel), was = _sunk;
        Place(to);
        if (on) _player.Ride(Vector3.Down * (to - was));
    }

    // ---- What one climbs by ----

    /// <summary>What stands by the tray: a tall crate.</summary>
    private void Crates()
    {
        Crate(new Vector3(HeapX, 0f, EndWall + 0.01f), new Vector3(0.71f, 1f, 1f));
    }

    /// <summary>The florist's cart: a crate on four wheels, on two rails along the right wall that end at the heap.</summary>
    private void Cart()
    {
        const float Wide = 0.54f, High = 0.5f, Long = 0.56f, X = 2.63f, From = 2.95f, HeapFace = EndWall + 1.01f;
        _cart = new Pushable { Name = "Cart", Position = new Vector3(X, 0f, From), Axis = Vector3.Forward, Most = From - Long / 2f - HeapFace }; // right up to it: a gap would be an edge
        // On its wheels it rolls on a while once let go of; and nearly at the heap, the last of the way by itself: never left a paw's breadth short.
        (_cart.Rolls, _cart.Drawn) = (0.14f, 0.15f);
        _cart.Face = (Long / 2f, Wide / 2f);
        _cart.Clear = way =>
        {
            var cat = _player.GlobalPosition - _cart.GlobalPosition;
            float before = cat.Dot(way) - Long / 2f;
            return Mathf.Abs(cat.X) > Wide / 2f + 0.07f || cat.Y > High - 0.05f || before < 0f || before > 0.15f;
        };
        _end.AddChild(_cart);
        // Solid right to the wall behind it: no slot for the cat to squeeze into.
        const float Solid = Width - (X - Wide / 2f);
        _cart.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(Solid, High, Long) }, Position = new Vector3((Solid - Wide) / 2f, High / 2f, 0f) });
        Color paint = new(0.36f, 0.6f, 0.62f), worn = new(0.3f, 0.5f, 0.53f), iron = new(0.16f, 0.16f, 0.18f);
        const float Low = 0.1f, T = 0.02f;
        Part(_cart, new Vector3(0f, (Low + High) / 2f, 0f), new Vector3(Wide - 0.05f, High - Low - 0.03f, Long - 0.05f), new Color(0.05f, 0.05f, 0.05f)); // dark inside
        for (int k = 0; k < 3; k++) // slats round it
        {
            float y = Low + 0.055f + k * 0.125f;
            var colour = k % 2 == 0 ? paint : worn;
            foreach (float s in new[] { -1f, 1f })
            {
                Part(_cart, new Vector3(s * (Wide - T) / 2f, y, 0f), new Vector3(T, 0.095f, Long - 0.004f), colour);
                Part(_cart, new Vector3(0f, y, s * (Long - T) / 2f), new Vector3(Wide - 2f * T - 0.002f, 0.095f, T), colour);
            }
        }
        for (int k = 0; k < 4; k++) // boards on top
            Part(_cart, new Vector3(0f, High - T / 2f, (k - 1.5f) * Long / 4f), new Vector3(Wide, T, Long / 4f * 0.92f), k % 2 == 0 ? paint : worn);
        // A flower painted on the side to the lane: the florist's.
        for (int k = 0; k < 5; k++)
            Part(_cart, new Vector3(-Wide / 2f - 0.002f, 0.29f, 0f) + new Vector3(0f, 0.045f, 0f).Rotated(Vector3.Right, k * Mathf.Tau / 5f), new Vector3(0.004f, 0.045f, 0.045f), new Color(0.9f, 0.8f, 0.72f), new Vector3(k * 72f + 45f, 0f, 0f));
        Part(_cart, new Vector3(-Wide / 2f - 0.003f, 0.29f, 0f), new Vector3(0.007f, 0.035f, 0.035f), Mustard);
        var wheels = new System.Collections.Generic.List<MeshInstance3D>();
        foreach (float x in new[] { -0.2f, 0.2f })
            foreach (float z in new[] { -0.19f, 0.19f })
            {
                var wheel = new Node3D { Position = new Vector3(x, 0.056f, z) };
                _cart.AddChild(wheel);
                var tyre = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.05f, Height = 0.03f, RadialSegments = 10, Rings = 1 }, MaterialOverride = Plain(iron), RotationDegrees = new Vector3(0f, 0f, 90f) };
                wheel.AddChild(tyre);
                Part(wheel, new Vector3(-0.017f, 0f, 0f), new Vector3(0.004f, 0.08f, 0.014f), new Color(0.6f, 0.6f, 0.62f)); // a spoke, so one sees it turn
                wheels.Add(tyre);
            }
        _cart.Moved = () => { foreach (var tyre in wheels) ((Node3D)tyre.GetParent()).Rotation = new Vector3(-_cart.At / 0.05f, 0f, 0f); };
        // The rails, let into the ground, a stop at the far end.
        var rail = Plain(new Color(0.42f, 0.4f, 0.4f));
        foreach (float x in new[] { X - 0.2f, X + 0.2f })
            Box(new Vector3(x - 0.012f, 0f, HeapFace), new Vector3(0.024f, 0.006f, From + Long / 2f + 0.06f - HeapFace), rail, false);
        Box(new Vector3(X - 0.24f, 0f, From + Long / 2f + 0.03f), new Vector3(0.48f, 0.025f, 0.03f), Plain(new Color(0.75f, 0.6f, 0.2f)), false);
    }

    // ---- Behind the shutter ----

    private OmniLight3D _roomLight = null!;
    private float _glimmer;

    /// <summary>A small warm room: a lamp still lit, a cushion by a bowl, a chair, two drawings on the wall: the two of them, and one leaving.</summary>
    private void Room(float front)
    {
        const float Left = 0.05f, Right = 2.25f, Back = -2.9f, High = 1.9f, T = 0.1f;
        var plaster = Night.Rough(new Color(0.62f, 0.46f, 0.38f), 0.12f, 0.1f, 2.5f, 0.15f, 0.0015f);
        var boards = Plain(new Color(0.46f, 0.33f, 0.24f));
        float deep = front - Back;
        Box(new Vector3(Left - T, 0f, Back - T), new Vector3(Right - Left + 2f * T, High, T), plaster);
        Box(new Vector3(Left - T, 0f, Back), new Vector3(T, High, deep), plaster);
        Box(new Vector3(Right, 0f, Back), new Vector3(T, High, deep), plaster);
        Box(new Vector3(Left - T, High, Back - T), new Vector3(Right - Left + 2f * T, T, deep + T), Plain(new Color(0.34f, 0.27f, 0.24f)));
        // A floor of boards, from the threshold in; solid under them.
        const float Floor = 0.012f;
        Box(new Vector3(Left, -0.5f, Back), new Vector3(Right - Left, 0.5f + Floor - 0.004f, deep - 0.002f), Plain(new Color(0.12f, 0.08f, 0.06f)));
        for (int i = 0; i < 11; i++)
            Box(new Vector3(Left + i * 0.2f + 0.003f, 0f, Back), new Vector3(0.194f, Floor, deep), i % 3 == 1 ? Plain(new Color(0.42f, 0.3f, 0.22f)) : boards);
        Box(new Vector3(DoorX, 0f, front), new Vector3(DoorWide, 0.008f, EndWall - front), Plain(new Color(0.3f, 0.29f, 0.3f)));

        var room = new Node3D { Position = new Vector3(0f, Floor, 0f) };
        _end.AddChild(room);
        // The lamp on its wire.
        var lamp = new Vector3(1.05f, 1.35f, -1.75f);
        Stick(room, lamp + Vector3.Up * 0.05f, new Vector3(lamp.X, High - Floor, lamp.Z), 0.006f, new Color(0.08f, 0.08f, 0.08f));
        room.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.04f, BottomRadius = 0.15f, Height = 0.11f, RadialSegments = 9, Rings = 1, CapBottom = false }, MaterialOverride = Plain(new Color(0.72f, 0.36f, 0.28f)), Position = lamp + Vector3.Up * 0.02f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        Night.Panel(room, lamp - Vector3.Up * 0.035f, new Vector3(0.05f, 0.05f, 0.05f), new Color(1f, 0.75f, 0.42f), 4f);
        _roomLight = new OmniLight3D { Position = lamp - Vector3.Up * 0.1f, LightColor = new Color(1f, 0.66f, 0.36f), LightEnergy = 1.7f, OmniRange = 2.3f, OmniAttenuation = 1.1f };
        room.AddChild(_roomLight);

        // Someone's chair, and by the side wall the cat's things: a cushion, worn hollow, and a bowl of milk.

        var bed = new Vector3(1.98f, 0f, -1.75f); // along the side wall, clear of the drawings
        Cushion(room, bed, 0.2f);
        Chair(room, new Vector3(1.8f, 0f, -2.45f), -28f);

        var bowl = new Bowl { Name = "Bowl", Position = new Vector3(2.0f, 0f, -1.05f), Clay = Plain(new Color(0.45f, 0.62f, 0.72f)), Dark = Plain(new Color(0.2f, 0.27f, 0.32f)), White = Plain(new Color(0.96f, 0.95f, 0.9f)) };
        room.AddChild(bowl);
        _bowls.Add(bowl);

        Picture(room, new Vector3(0.56f, 0.6f, Back + 0.006f), Drawing.Together);
        Picture(room, new Vector3(1.22f, 0.62f, Back + 0.006f), Drawing.Leaving);
    }

    /// <summary>
    /// A chair, a shawl left over its back: the cat walks under it between the legs, jumps up onto the seat, and sleeps
    /// there as on a cushion. Its legs are bodies of their own, walked round (CatController.Leg); seat and back vanish but
    /// for their edges when they hide the cat, each by itself.
    /// </summary>
    private void Chair(Node3D into, Vector3 at, float yaw)
    {
        const float Half = 0.19f, Top = 0.455f, Thick = 0.03f, High = 0.9f, Leg = 0.032f, BackAt = -0.172f;
        Color wood = new(0.5f, 0.36f, 0.25f);
        var chair = new Node3D { Name = "Chair", Position = at, RotationDegrees = new Vector3(0f, yaw, 0f) };
        into.AddChild(chair);
        List<ShaderMaterial> under = [], behind = [];
        StaticBody3D Body(Vector3 middle, Vector3 size, string mark)
        {
            var body = new StaticBody3D { Position = middle };
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
            body.SetMeta(mark, true);
            chair.AddChild(body);
            return body;
        }

        under.Add(Vanishing(Part(chair, new Vector3(0f, Top - Thick / 2f, 0f), new Vector3(2f * Half, Thick, 2f * Half), wood)));
        foreach (float x in new[] { -0.165f, 0.165f })
            foreach (float z in new[] { BackAt, 0.165f })
            {
                float high = Top - Thick;
                under.Add(Vanishing(Part(chair, new Vector3(x, high / 2f, z), new Vector3(Leg, high, Leg), wood * 0.8f)));
                var leg = Body(new Vector3(x, high / 2f, z), new Vector3(Leg, high - 0.002f, Leg), CatController.Leg);
                leg.SetMeta(CatController.NoClimb, true);
                _legs.Add(leg);
                if (z < 0f) behind.Add(Vanishing(Part(chair, new Vector3(x, (Top + High) / 2f, z), new Vector3(Leg, High - Top, Leg), wood * 0.8f)));
            }
        foreach (float y in new[] { 0.62f, 0.78f }) behind.Add(Vanishing(Part(chair, new Vector3(0f, y, BackAt), new Vector3(0.3f, 0.08f, 0.018f), wood)));
        behind.Add(Vanishing(Part(chair, new Vector3(0.02f, 0.68f, BackAt + 0.022f), new Vector3(0.26f, 0.43f, 0.012f), Slate, new Vector3(-3f, 0f, 2f))));

        Vector3 seat = new(2f * Half, Thick, 2f * Half), back = new(2f * Half, High - Top, 0.05f);
        _screens.Add(new Screen(Body(new Vector3(0f, Top - Thick / 2f, 0f), seat, CatController.Seat), new Aabb(-seat / 2f, seat), under) { Furniture = true });
        _screens.Add(new Screen(Body(new Vector3(0f, (Top + High) / 2f, BackAt), back, CatController.NoClimb), new Aabb(-back / 2f, back), behind) { Furniture = true });
        _cushions.Add(chair.ToGlobal(new Vector3(0f, Top, 0.022f)));
    }

    /// <summary>
    /// A cushion to sleep on: a round step like the kerb, upright at its edge, flat on top, an unseen slope all round it
    /// carrying the body up while each paw steps onto it.
    /// </summary>
    private void Cushion(Node3D into, Vector3 at, float radius)
    {
        const float High = 0.042f, Out = 0.11f;
        const int Sides = 12;
        void Round(float low, float top, float y, float high, Color colour) => into.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { BottomRadius = low, TopRadius = top, Height = high, RadialSegments = Sides, Rings = 1 },
            MaterialOverride = Plain(colour),
            Position = at + new Vector3(0f, y + high / 2f, 0f),
        });
        Round(radius + 0.004f, radius + 0.004f, 0f, 0.02f, Rust * 0.8f);
        Round(radius, radius, 0.02f, High - 0.0215f, Rust * 1.1f);
        Round(radius * 0.76f, radius * 0.76f, High - 0.004f, 0.004f, Sheet_);

        void Body(float low, uint layer)
        {
            var points = new Vector3[2 * Sides];
            for (int i = 0; i < Sides; i++)
            {
                var way = Vector3.Back.Rotated(Vector3.Up, i * Mathf.Tau / Sides);
                (points[2 * i], points[2 * i + 1]) = (way * low, way * radius + Vector3.Up * High);
            }
            var body = new StaticBody3D { Position = at, CollisionLayer = layer };
            body.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = points } });
            into.AddChild(body);
        }
        Body(radius, 1u);
        Body(radius + Out, CatController.SlopeLayer);
        _cushions.Add(into.ToGlobal(at + Vector3.Up * High));
    }

    private readonly List<StaticBody3D> _legs = []; // of chairs: the camera takes no notice of them
    private readonly System.Collections.Generic.List<Bowl> _bowls = [];
    private readonly System.Collections.Generic.List<Vector3> _cushions = [];

    /// <summary>Drawings hung in the lane: the memory watches for the cat to see them.</summary>
    private readonly System.Collections.Generic.List<(Drawing Drawing, Node3D On)> _drawings = [];

    /// <summary>A child's drawing in a frame, on a wall.</summary>
    private void Picture(Node3D into, Vector3 at, Drawing drawing)
    {
        var picture = new Node3D { Position = at, RotationDegrees = new Vector3(0f, 0f, drawing.Tilt) };
        into.AddChild(picture);
        foreach (var c in drawing.Cuts)
            Part(picture, new Vector3(c.X, c.Y, 0.004f + c.Layer * 0.003f), new Vector3(c.Wide, c.High, 0.0025f), c.Colour, new Vector3(0f, 0f, c.Turn));
        _drawings.Add((drawing, picture));
    }

    /// <summary>The lamp in the room is not quite steady.</summary>
    private void Glimmer()
    {
        _glimmer += (float)GetProcessDeltaTime();
        _roomLight.LightEnergy = 1.7f * (1f + 0.05f * Mathf.Sin(_glimmer * 7.3f) * Mathf.Sin(_glimmer * 2.1f));
    }

    // ---- For checking ----

    /// <summary>drive=roll: pushes the cart until letgo= seconds, then lets go (space=(s): Space then; again=(s): pushes on again from then); ahead=1 stands before it instead, shoved from afar;
    /// viewturn=(degrees a second) turns the view round as it pushes, away=(s) steers to the view's right from then.</summary>
    private void RollCart()
    {
        float letGo = Shot.Number("letgo", 5f), space = Shot.Number("space", -1f), again = Shot.Number("again", 99f);
        bool ahead = Shot.Args.ContainsKey("ahead");
        float turn = Shot.Number("viewturn", 0f), away = Shot.Number("away", 99f);
        var view = new Node3D { Rotation = new Vector3(0f, Mathf.Pi, 0f) }; // looks along +Z, as without one
        AddChild(view);
        _player.View = view;
        _player.Position = _end.ToGlobal(ahead ? new Vector3(2.6f, 0f, 2.2f) : new Vector3(Shot.Number("cx", 2.63f), 0f, Shot.Number("cz", 3.9f)));
        float said = 0f;
        _player.Driver = t =>
        {
            if (_player.Pushing) view.RotateY(Mathf.DegToRad(turn) / 60f);
            if (ahead && t < 1f) _cart.Push(_cart.Line, 0.6f / 60f);
            if (t > said) { said = t + 0.25f; GD.Print($"CART {t:0.00} at={_cart.At:0.000} speed={_cart.Speed:0.00} cat={_player.GlobalPosition:0.000} pushing={_player.Pushing} view={view.RotationDegrees.Y:0}"); }
            bool going = !ahead && t > 0.5f && (t < letGo || t > again);
            if (t > away) return (Vector2.Right, 3, false);
            return (going ? Vector2.Down.Rotated(Mathf.DegToRad(Shot.Number("slant", 0f))) : Vector2.Zero, going ? 3 : 0, space > 0f && t >= space && t < space + 0.02f);
        };
    }

    /// <summary>
    /// drive=roam: pushed and made to jump at random round the puzzle (seed=, paw=1 the paw too), a new way every
    /// second or so; it says where it has been left if, pushed four ways or more, it has not got away from a spot.
    /// </summary>
    private void Roam()
    {
        var random = new RandomNumberGenerator { Seed = (ulong)Shot.Number("seed", 1f) };
        _player.View = null;
        bool among = Shot.Args.ContainsKey("cartons"); // cartons=1: there instead
        var where = among ? this : _end;
        _player.Position = where.ToGlobal(new Vector3(1.6f, 0f, among ? 9.5f : 1f));
        if (Shot.Args.ContainsKey("cart")) _cart.Push(_cart.Line, 9f);
        // Now and then set down somewhere: before the crate, on it, on the tray, in the room.
        Vector3[] places = [new(1.6f, 0.01f, 1f), new(2.6f, 1.01f, 0.3f), new(2f, 0.86f, 0f), new(2.6f, 0.51f, 1f), new(0.8f, 0.02f, -1.5f)];
        if (among) places = [new(1.4f, 0.01f, 11.2f), new(2.15f, 0.46f, 10.55f), new(2f, 0.01f, 12.3f), new(1.22f, 0.48f, 12.2f), new(1f, 0.01f, 12.9f), new(2.45f, 0.44f, 12.96f), new(1.5f, 0.01f, 16.3f), new(2.2f, 0.45f, 17.3f), new(0.3f, 0.57f, 9.8f), new(0.45f, 0.07f, 18.2f)];
        int place = 0;
        float until = 0f, said = 0f, moved = 0f;
        int ways = 0;
        var (way, gait, spot) = (Vector2.Zero, 3, Vector3.Zero);
        _player.Driver = t =>
        {
            var at = where.ToLocal(_player.GlobalPosition);
            if (Shot.Args.ContainsKey("paw") && t % 1.3f < 0.017f) _player.Paw();
            if (at.DistanceTo(spot) > 0.3f) (spot, ways) = (at, 0);
            if (at.Y < -0.05f || at.Y > 2.5f || at.X < 0f || at.X > Width) GD.Print($"OUT {t:0.0}s at={at:0.00}");
            if (t > said) GD.Print($"AT {said = t + 5f:0} {at:0.00} sunk={_sunk:0.00} cart={_cart.At:0.00}");
            if (t > until)
            {
                until = t + random.RandfRange(0.5f, 1.8f);
                way = Vector2.Up.Rotated(random.Randf() * Mathf.Tau);
                if (((among ? at.Z is < 9f or > 18.3f : at.Z > 4f) || t > moved + 12f) && _player.Settled)
                {
                    do place = (place + 1) % places.Length; while (!among && place == 3 && _cart.At < 1f);
                    (_player.Position, spot, ways, moved) = (where.ToGlobal(places[place]), Vector3.Zero, 0, t);
                }
                gait = random.Randf() < 0.3f ? 2 : 3;
                if (++ways > 9) GD.Print($"STUCK {t:0.0}s at={at:0.000} ways={ways}");
            }
            return (way, gait, t % 0.4f < 0.017f);
        };
    }

    /// <summary>drive=puzzle does it all, going from point to point: the cart, the crate, the tray (off it slowly first, too late; then up again), in under the shutter before it is down, and out again.</summary>
    private void SolveShutter()
    {
        _player.View = null;
        _player.Position = _end.ToGlobal(new Vector3(1.9f, 0f, 3.6f));
        // Where to go; how high it must be to count as there; Space on the way; a wait once there.
        (Vector3 To, bool Space, float Wait)[] legs =
        [
            (new(2.63f, 0f, 3.75f), false, 0f), (new(2.63f, 0f, 0.9f), false, 0.4f), // behind the cart, and pushing it to the heap
            (new(2.63f, 0.5f, 0.8f), true, 0.2f), (new(2.63f, 1f, 0.3f), true, 0.2f), // up
            (new(2f, 0.19f, 0.1f), false, 2f),                                       // onto the tray, down with it
            (new(1.2f, 0f, 0.6f), false, 9f),                                        // off, and dawdling: the shutter comes down again
            (new(1.6f, 0f, 1.6f), false, 0f), (new(2.63f, 0f, 1.75f), false, 0f),
            (new(2.63f, 0.5f, 0.8f), true, 0.2f), (new(2.63f, 1f, 0.3f), true, 0.2f), (new(2f, 0.19f, 0.1f), false, 1.5f), // once more
            (new(1.1f, 0f, 0.15f), false, 0f), (new(0.8f, 0f, -1.4f), false, 6f),    // straight for the way in: it must get there in time
            (new(0.8f, 0f, 0.6f), false, 99f),                                       // and out again
        ];
        // leg=<n> begins there, with all before it done.
        int n = Mathf.Clamp((int)Shot.Number("leg", 0f), 0, legs.Length - 1);
        if (n > 0) _player.Position = _end.ToGlobal(legs[n - 1].To + Vector3.Up * 0.02f);
        if (n > 1) _cart.Push(_cart.Line, 9f);
        float waited = 0f, since = 0f, last = 0f;
        _player.Driver = t =>
        {
            float dt = t - last;
            last = t;
            var (to, space, wait) = legs[n];
            var off = to - _end.ToLocal(_player.GlobalPosition);
            bool there = new Vector2(off.X, off.Z).Length() < 0.16f && Mathf.Abs(off.Y) < 0.12f && _player.Settled;
            if (n == 1 && _cart.At > _cart.Most - 0.002f || n is 4 or 10 && _sunk > Travel - 0.01f) there = true;
            since += dt;
            if (there || waited > 0f)
            {
                if (waited == 0f) GD.Print($"LEG {n} {t:0.0}s at={_end.ToLocal(_player.GlobalPosition):0.00} cart={_cart.At:0.00} sunk={_sunk:0.00}");
                waited += dt;
                if (waited < wait) return (Vector2.Zero, 0, false);
                (waited, since) = (0f, 0f);
                n = Mathf.Min(n + 1, legs.Length - 1);
                return (Vector2.Zero, 0, false);
            }
            var way = new Vector2(off.X, -off.Z).Normalized();
            return (way, off.Length() < 0.5f && !space ? 2 : 3, space && since % 0.6f < 0.03f && since > 0.3f);
        };
    }
}
