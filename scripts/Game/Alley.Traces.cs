using System.Collections.Generic;
using Godot;

namespace Taken.Game;

/// <summary>
/// The traces of those who lived in the lane, in small groups with quiet stretches between them: a doorstep
/// with shoes and an empty bowl, a table left in a hurry, a bicycle with a wheel missing, dry plants, an open
/// suitcase whose papers blew away, a broken kite; and paper boats, one after the other up the lane. Each
/// thing is a few shapes of paper. The middle is left free to run. What is solid is solid back to the
/// wall, so nothing can get stuck behind it.
/// </summary>
public partial class Alley
{
    private static readonly Color Wood = new(0.55f, 0.4f, 0.32f), DarkWood = new(0.4f, 0.29f, 0.28f), Sheet_ = new(0.88f, 0.85f, 0.78f),
        Rust = new(0.68f, 0.38f, 0.3f), Slate = new(0.36f, 0.42f, 0.56f), Mustard = new(0.8f, 0.62f, 0.34f), Straw = new(0.66f, 0.56f, 0.38f);

    private const float Pavement = 0.06f;

    private void Traces()
    {
        Doorstep(6f);
        TableForTwo(10.1f);
        Bicycle(new Vector3(Width - 0.16f, 0f, 13.75f));
        DryPlants(14f);
        Suitcase(17.1f);
        Kite(new Vector3(Width - 0.02f, 0f, 16.15f));
        Ladder(new Vector3(2.35f, 0f, -0.5f));
        // In puddles (rough.gdshader draws them; top=<z> shows where).
        _afloat.Add(Boat(this, new Vector3(1.72f, 0.004f, 4.98f), 25f));
        _afloat.Add(Boat(this, new Vector3(1.75f, 0.004f, 13.1f), -20f));
        _afloat.Add(Boat(this, new Vector3(1.74f, 0.004f, 21.06f), 10f));
    }

    private readonly List<Node3D> _afloat = [];

    /// <summary>The boats on the ground weigh nothing: the cat coming by nudges them aside, turning them a little.</summary>
    private void Nudge()
    {
        const float Near = 0.2f;
        var facing = _player.GlobalBasis.Z;
        foreach (var boat in _afloat)
        {
            if (_player.GlobalPosition.Y > 0.15f) return;
            // From the cat's length (its middle, its head), not a point.
            var off = boat.Position - _player.GlobalPosition;
            off -= facing * Mathf.Clamp(off.Dot(facing), -0.06f, 0.1f);
            off.Y = 0f;
            float far = off.Length();
            if (far >= Near) continue;
            var aside = far > 0.01f ? off / far : _player.GlobalBasis.X;
            var to = boat.Position + aside * (Near - far);
            // Never into the kerb or the things along the right wall.
            boat.Position = new Vector3(Mathf.Clamp(to.X, 0.95f, 1.95f), to.Y, to.Z);
            boat.RotateY((Near - far) * 2.5f * Mathf.Sign(aside.Cross(facing).Y + 0.001f));
        }
    }

    // ---- The groups ----

    /// <summary>By a door on the left: a mat, a pair of shoes set side by side, an umbrella against the wall, an empty bowl.</summary>
    private void Doorstep(float z)
    {
        var mat = Part(this, new Vector3(0.24f, Pavement + 0.004f, z), new Vector3(0.36f, 0.008f, 0.68f), Straw, new Vector3(0f, 4f, 0f));
        foreach (float s in new[] { -0.26f, -0.13f, 0f, 0.13f, 0.26f }) Part(mat, new Vector3(0f, 0.005f, s), new Vector3(0.32f, 0.004f, 0.025f), Rust);
        // The shoes: toes to the wall, as one leaves them coming in.
        Shoe(new Vector3(0.2f, Pavement, z + 0.66f), 84f);
        Shoe(new Vector3(0.19f, Pavement, z + 0.78f), 97f);
        Solid(new Vector3(0f, 0f, z + 0.6f), new Vector3(0.32f, Pavement + 0.1f, 0.25f));
        // The umbrella, rolled, leaning in the corner.
        Vector3 tip = new(0.17f, Pavement, z - 0.68f), top = new(0.035f, 0.92f, z - 0.74f);
        Stick(this, tip, top, 0.014f, DarkWood);
        var cloth = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.012f, Height = 0.56f, RadialSegments = 7, Rings = 1 }, MaterialOverride = Plain(Slate) };
        cloth.Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, (top - tip).Normalized())), tip.Lerp(top, 0.42f));
        AddChild(cloth);
        Stick(this, top, top + new Vector3(0.05f, 0.03f, 0f), 0.018f, Rust);
        Stick(this, top + new Vector3(0.05f, 0.03f, 0f), top + new Vector3(0.075f, -0.03f, 0f), 0.018f, Rust);
        // The bowl, nothing in it, the name on it rubbed out.
        Tube(this, new Vector3(0.36f, Pavement, z - 0.95f), 0.095f, 0.075f, 0.05f, Rust, 10);
        Tube(this, new Vector3(0.36f, Pavement + 0.05f, z - 0.95f), 0.08f, 0.08f, 0.001f, new Color(0.3f, 0.2f, 0.2f), 10);
        Part(this, new Vector3(0.452f, Pavement + 0.027f, z - 0.95f), new Vector3(0.006f, 0.022f, 0.06f), Sheet_, new Vector3(0f, 0f, -21f));
    }

    private void Shoe(Vector3 at, float turn)
    {
        var shoe = new Node3D { Position = at, RotationDegrees = new Vector3(0f, turn + 90f, 0f) };
        AddChild(shoe);
        Part(shoe, new Vector3(0f, 0.008f, 0f), new Vector3(0.082f, 0.016f, 0.25f), DarkWood);
        Part(shoe, new Vector3(0f, 0.05f, -0.055f), new Vector3(0.072f, 0.07f, 0.13f), Rust);
        Part(shoe, new Vector3(0f, 0.036f, 0.06f), new Vector3(0.074f, 0.03f, 0.115f), Rust, new Vector3(14f, 0f, 0f));
        Part(shoe, new Vector3(0f, 0.087f, -0.055f), new Vector3(0.052f, 0.006f, 0.1f), new Color(0.25f, 0.18f, 0.2f));
        Part(shoe, new Vector3(0f, 0.074f, 0.03f), new Vector3(0.05f, 0.005f, 0.05f), Sheet_, new Vector3(28f, 0f, 0f));
    }

    /// <summary>Outside a shop on the right: a small round table, two cups, one knocked over, a chair in its place and one fallen.</summary>
    private void TableForTwo(float z)
    {
        var at = new Vector3(2.58f, 0f, z);
        Tube(this, at, 0.17f, 0.19f, 0.02f, DarkWood, 10);
        Tube(this, at + Vector3.Up * 0.02f, 0.022f, 0.03f, 0.61f, DarkWood, 6);
        Tube(this, at + Vector3.Up * 0.63f, 0.33f, 0.33f, 0.025f, Wood, 14);
        // It can be got onto, from the chair: the post, and the top on it.
        Box(at + new Vector3(-0.05f, 0f, -0.05f), new Vector3(0.1f, 0.6f, 0.1f), null);
        var top = new StaticBody3D { Position = at + Vector3.Up * 0.5525f }; // deeper than it looks, so that from the chair the cat meets its edge
        top.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.33f, Height = 0.205f } });
        AddChild(top);
        float on = 0.655f;
        Cup(at + new Vector3(0.1f, on, -0.16f), Vector3.Zero, true);
        Cup(at + new Vector3(0.05f, on + 0.026f, 0.2f), new Vector3(90f, 40f, 0f), false);
        Tube(this, at + new Vector3(0.12f, on, 0.13f), 0.05f, 0.035f, 0.008f, Sheet_, 10); // its saucer
        Tube(this, at + new Vector3(0.01f, on, 0.26f), 0.05f, 0.05f, 0.001f, new Color(0.42f, 0.26f, 0.2f), 9); // what it spilt
        Boat(this, at + new Vector3(0.16f, on, 0f), 70f);

        Chair(new Transform3D(new Basis(Vector3.Up, 0.06f), new Vector3(2.62f, 0f, z - 0.51f)));
        Box(new Vector3(2.43f, 0f, z - 0.7f), new Vector3(Width - 2.43f, 0.43f, 0.38f), null);
        // The other, thrown back when someone got up.
        var fallen = new Basis(Vector3.Up, 0.35f) * new Basis(Vector3.Right, Mathf.Pi / 2f);
        Chair(new Transform3D(fallen, new Vector3(2.52f, 0.19f, z + 1f)));
        Solid(new Vector3(2.32f, 0f, z + 0.94f), new Vector3(Width - 2.32f, 0.38f, 0.95f));
    }

    /// <summary>A chair standing at its transform's origin, its back towards -z.</summary>
    private void Chair(Transform3D at)
    {
        var chair = new Node3D { Transform = at };
        AddChild(chair);
        const float Half = 0.17f, High = 0.42f;
        Part(chair, new Vector3(0f, High, 0f), new Vector3(0.38f, 0.022f, 0.38f), Wood);
        foreach (float x in new[] { -Half, Half })
        {
            Part(chair, new Vector3(x, High / 2f - 0.006f, Half), new Vector3(0.026f, High - 0.012f, 0.026f), DarkWood);
            Part(chair, new Vector3(x, 0.43f, -Half - 0.006f), new Vector3(0.027f, 0.86f, 0.027f), DarkWood);
            Part(chair, new Vector3(x, 0.17f, 0f), new Vector3(0.016f, 0.02f, 0.3f), DarkWood);
        }
        Part(chair, new Vector3(0f, 0.8f, -Half - 0.006f), new Vector3(0.31f, 0.09f, 0.018f), Wood);
        Part(chair, new Vector3(0f, 0.62f, -Half - 0.006f), new Vector3(0.31f, 0.05f, 0.016f), Wood);
    }

    private void Cup(Vector3 at, Vector3 turn, bool saucer)
    {
        if (saucer) Tube(this, at, 0.05f, 0.035f, 0.008f, Sheet_, 10);
        var cup = new Node3D { Position = at + (saucer ? Vector3.Up * 0.008f : Vector3.Zero), RotationDegrees = turn };
        AddChild(cup);
        Tube(cup, Vector3.Zero, 0.032f, 0.022f, 0.045f, Slate, 9);
        Tube(cup, Vector3.Up * 0.0452f, 0.026f, 0.026f, 0.001f, new Color(0.3f, 0.2f, 0.18f), 9);
        Part(cup, new Vector3(0.036f, 0.026f, 0f), new Vector3(0.018f, 0.022f, 0.007f), Slate);
    }

    /// <summary>Against the shutter on the right: a bicycle, its front wheel gone, down on its fork, a basket still on it.</summary>
    private void Bicycle(Vector3 at)
    {
        const float R = 0.31f;
        // Along +z, a little against the wall; nose down until the fork rests on the ground.
        var bike = new Node3D { Position = at + Vector3.Up * R, RotationDegrees = new Vector3(16f, 0f, -7f) };
        AddChild(bike);
        Vector3 hub = Vector3.Zero, crank = new(0f, -0.02f, 0.44f), seat = new(0f, 0.44f, 0.3f), head = new(0f, 0.42f, 0.88f), fork = new(0f, 0f, 1.05f);
        bike.AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = R - 0.03f, OuterRadius = R, Rings = 18, RingSegments = 4 },
            MaterialOverride = Plain(new Color(0.5f, 0.5f, 0.6f)),
            RotationDegrees = new Vector3(0f, 0f, 90f),
        });
        for (int i = 0; i < 5; i++)
        {
            var along = new Vector3(0f, Mathf.Sin(i * Mathf.Pi / 5f), Mathf.Cos(i * Mathf.Pi / 5f)) * (R - 0.02f);
            Stick(bike, -along, along, 0.006f, Sheet_);
        }
        foreach (var (a, b) in new[] { (crank, seat), (crank, head), (seat + (crank - seat) * 0.15f, head), (hub, crank), (hub, seat) }) Stick(bike, a, b, 0.026f, Rust);
        Stick(bike, head + (head - fork) * 0.25f, head + (fork - head) * 0.2f, 0.032f, Rust);
        foreach (float x in new[] { -0.04f, 0.04f }) Stick(bike, head + new Vector3(x, -0.06f, 0.025f), fork + new Vector3(x, 0f, 0f), 0.018f, Rust);
        var bar = head + (head - fork) * 0.32f;
        Stick(bike, bar + Vector3.Left * 0.13f, bar + Vector3.Right * 0.2f, 0.018f, DarkWood);
        Stick(bike, seat, seat + new Vector3(0f, 0.1f, -0.03f), 0.018f, DarkWood);
        Part(bike, seat + new Vector3(0f, 0.115f, -0.03f), new Vector3(0.11f, 0.035f, 0.23f), DarkWood);
        Stick(bike, crank + new Vector3(-0.05f, 0f, 0f), crank + new Vector3(-0.05f, -0.1f, 0.12f), 0.014f, DarkWood);
        Part(bike, crank + new Vector3(-0.08f, -0.1f, 0.12f), new Vector3(0.07f, 0.014f, 0.05f), DarkWood);
        // The basket before the bars.
        var basket = head + new Vector3(0f, -0.02f, 0.14f);
        Stick(bike, head, basket, 0.014f, DarkWood);
        Part(bike, basket, new Vector3(0.22f, 0.012f, 0.18f), Straw);
        foreach (float x in new[] { -0.106f, 0.106f }) Part(bike, basket + new Vector3(x, 0.075f, 0f), new Vector3(0.01f, 0.15f, 0.18f), Straw);
        foreach (float z in new[] { -0.086f, 0.086f }) Part(bike, basket + new Vector3(0f, 0.074f, z), new Vector3(0.2f, 0.146f, 0.01f), Straw);
        Solid(new Vector3(at.X - 0.16f, 0f, at.Z - R), new Vector3(Width - at.X + 0.16f, 0.75f, 1.4f));
    }

    /// <summary>Either side of a door on the left: pots of plants nobody waters, stalks bent, leaves on the ground.</summary>
    private void DryPlants(float z)
    {
        (float X, float Z, float R, float H, Color Pot, int Stalks)[] pots =
        [
            (0.17f, z - 0.75f, 0.12f, 0.2f, Rust, 5), (0.15f, z - 1.03f, 0.09f, 0.15f, Slate, 3), (0.17f, z + 0.76f, 0.13f, 0.17f, Mustard, 4),
        ];
        foreach (var (x, pz, r, h, pot, stalks) in pots)
        {
            var at = new Vector3(x, Pavement, pz);
            Tube(this, at, r, r * 0.7f, h, pot, 8);
            Tube(this, at + Vector3.Up * (h - 0.035f), r * 1.1f, r * 1.1f, 0.037f, pot, 8);
            Tube(this, at + Vector3.Up * (h + 0.002f), r * 0.92f, r * 0.92f, 0.002f, new Color(0.27f, 0.2f, 0.2f), 8);
            for (int k = 0; k < stalks; k++)
            {
                float a = 0.6f + k * 2.4f, tall = h * (1.1f + 0.35f * (k % 3));
                var out_ = new Vector3(Mathf.Cos(a) * 0.6f + 0.25f, 0f, Mathf.Sin(a)) * r * 0.8f;
                Vector3 foot = at + Vector3.Up * h + out_ * 0.3f, bend = foot + Vector3.Up * tall * 0.75f + out_ * 0.5f, end = bend + out_ * 0.9f + Vector3.Up * tall * (0.12f - 0.12f * (k % 3));
                Stick(this, foot, bend, 0.008f, Straw);
                Stick(this, bend, end, 0.007f, Straw);
                Part(this, end, new Vector3(0.024f, 0.003f, 0.085f), k % 2 == 0 ? Straw : Rust, new Vector3(50f, k * 70f, 20f));
                Part(this, foot.Lerp(bend, 0.7f) + out_ * 0.2f, new Vector3(0.02f, 0.003f, 0.07f), Straw, new Vector3(35f, k * 110f, -30f));
            }
            for (int k = 0; k < 3; k++) // fallen
                Part(this, new Vector3(x + r + 0.06f + 0.05f * k, Pavement + 0.003f, pz - 0.07f + 0.075f * k), new Vector3(0.022f, 0.003f, 0.065f), k == 1 ? Rust : Straw, new Vector3(0f, k * 65f + 20f, 0f));
        }
        Solid(new Vector3(0f, 0f, z - 1.14f), new Vector3(0.3f, Pavement + 0.2f, 0.52f));
        Solid(new Vector3(0f, 0f, z + 0.62f), new Vector3(0.31f, Pavement + 0.2f, 0.28f));
    }

    /// <summary>On the pavement near the end: a suitcase lying open, a few things left in it, and its papers blown on up the lane.</summary>
    private void Suitcase(float z)
    {
        const float Wall = -0.2f; // the front is set back here
        var case_ = new Node3D { Position = new Vector3(0.12f, Pavement, z), RotationDegrees = new Vector3(0f, 6f, 0f) };
        AddChild(case_);
        const float Deep = 0.36f, Long = 0.56f, High = 0.12f, T = 0.012f;
        Part(case_, new Vector3(0f, T / 2f, 0f), new Vector3(Deep + 0.008f, T, Long + 0.008f), DarkWood);
        foreach (float x in new[] { -1f, 1f }) Part(case_, new Vector3(x * (Deep - T) / 2f, High / 2f, 0f), new Vector3(T, High, Long), Mustard);
        foreach (float s in new[] { -1f, 1f }) Part(case_, new Vector3(0f, High / 2f, s * (Long - T) / 2f), new Vector3(Deep - 2f * T, High - 0.002f, T), Mustard);
        // The lid, open, leaning back.
        var lid = new Node3D { Position = new Vector3(-Deep / 2f, High, 0f), RotationDegrees = new Vector3(0f, 0f, 14f) };
        case_.AddChild(lid);
        Part(lid, new Vector3(-0.045f, Deep / 2f, 0f), new Vector3(T, Deep, Long), Mustard);
        foreach (float s in new[] { -1f, 1f }) Part(lid, new Vector3(-0.02f, Deep / 2f, s * (Long - T) / 2f), new Vector3(0.05f, Deep - 0.002f, T), Mustard);
        Part(lid, new Vector3(-0.02f, Deep - T / 2f, 0f), new Vector3(0.05f, T, Long - 2f * T), Mustard);
        foreach (float s in new[] { -0.15f, 0.15f }) Part(case_, new Vector3(Deep / 2f + 0.003f, High / 2f, s), new Vector3(0.008f, High - 0.02f, 0.035f), DarkWood);
        Part(case_, new Vector3(Deep / 2f + 0.012f, High * 0.6f, 0f), new Vector3(0.02f, 0.02f, 0.12f), DarkWood);
        // In it: a folded jersey, letters tied together, a boat.
        Part(case_, new Vector3(0.01f, 0.04f, -0.14f), new Vector3(0.24f, 0.05f, 0.2f), Slate, new Vector3(0f, 8f, 0f));
        Part(case_, new Vector3(-0.02f, 0.035f, 0.16f), new Vector3(0.11f, 0.04f, 0.17f), Sheet_, new Vector3(0f, -14f, 0f));
        Part(case_, new Vector3(-0.02f, 0.036f, 0.16f), new Vector3(0.114f, 0.044f, 0.014f), Rust, new Vector3(0f, -14f, 0f));
        Boat(case_, new Vector3(0.1f, 0.013f, 0.06f), 20f, 0.7f);
        Solid(new Vector3(Wall, 0f, z - 0.31f), new Vector3(0.12f + Deep / 2f + 0.04f - Wall, Pavement + High, 0.62f));

        (float X, float Z, float Turn)[] papers =
        [
            (0.5f, 0.12f, 20f), (0.42f, 0.55f, -35f), (0.58f, 0.62f, 70f), (0.25f, 1.05f, 15f), (1.02f, 0.75f, 50f), (1.45f, 1.05f, -20f),
            (0.95f, 1.5f, 85f), (1.9f, 1.75f, 30f), (1.35f, 2.2f, -55f), (2.35f, 2.6f, 10f), (1.75f, 3.1f, 65f),
        ];
        int n = 0;
        foreach (var (x, dz, turn) in papers)
        {
            float floor = x < 0.7f && z + dz < Length ? Pavement : 0f;
            // Not quite flat, each lifted at a corner.
            float lift = n++ % 3 == 0 ? 5f : 1.5f;
            var page = Part(this, new Vector3(x, floor + 0.004f + 0.075f * Mathf.Sin(Mathf.DegToRad(lift)), z + dz), new Vector3(0.15f, 0.0015f, 0.21f), Sheet_, new Vector3(0f, turn, lift));
            for (int k = 0; k < 4; k++) // lines of writing, too far gone to read
                Part(page, new Vector3(-0.005f * (k % 2), 0.0025f, -0.065f + k * 0.036f), new Vector3(0.1f - 0.02f * (k % 3), 0.0008f, 0.007f), new Color(0.45f, 0.45f, 0.58f));
        }
    }

    /// <summary>A kite come down against the wall on the right, one of its panels torn away, its tail along the ground.</summary>
    private void Kite(Vector3 at)
    {
        var kite = new Node3D { Position = at + new Vector3(-0.17f, 0.02f, 0f), RotationDegrees = new Vector3(0f, 0f, -13f) };
        AddChild(kite);
        Vector3 foot = Vector3.Zero, top = new(0f, 0.72f, 0f), left = new(0f, 0.47f, -0.25f), right = new(0f, 0.47f, 0.25f), mid = new(0f, 0.47f, 0f);
        void Panel(Color color, params Vector3[] ring) => kite.AddChild(new MeshInstance3D { Mesh = Folded(ring), MaterialOverride = Plain(color) });
        Panel(Rust, foot, mid, left);
        Panel(Mustard, left, mid, top);
        Panel(Sheet_, mid, right, top);
        // Of the last only rags are left.
        Panel(Mustard, mid, new Vector3(0f, 0.47f, 0.14f), new Vector3(0f, 0.39f, 0.09f), new Vector3(0f, 0.36f, 0.03f), new Vector3(0f, 0.27f, 0.035f), new Vector3(0f, 0.2f, 0f));
        Stick(kite, foot, top, 0.01f, DarkWood);
        Stick(kite, left, right, 0.009f, DarkWood);
        // The tail: a thread with bows on it.
        Vector3[] tail = [new(-0.17f, 0.02f, 0f), new(-0.28f, 0.005f, 0.13f), new(-0.24f, 0.005f, 0.32f), new(-0.36f, 0.005f, 0.47f), new(-0.3f, 0.005f, 0.66f)];
        for (int i = 1; i < tail.Length; i++)
        {
            Stick(this, at + tail[i - 1], at + tail[i], 0.005f, Sheet_);
            foreach (float s in new[] { -0.022f, 0.022f })
                Part(this, at + tail[i] + new Vector3(s, 0.004f + 0.002f * i, 0f), new Vector3(0.035f, 0.004f, 0.05f), i % 2 == 0 ? Rust : Mustard, new Vector3(0f, i * 40f, s * 400f));
        }
    }

    /// <summary>In the dead end: a ladder against the wall, a rung missing.</summary>
    private void Ladder(Vector3 at)
    {
        const float Wide = 0.4f, High = 2.3f, Out = 0.42f;
        foreach (float x in new[] { 0f, Wide }) Stick(this, at + new Vector3(x, 0f, Out), at + new Vector3(x, High, 0.03f), 0.035f, Wood);
        for (int i = 1; i < 8; i++)
        {
            if (i == 5) continue;
            float t = i / 8f;
            var rung = at + new Vector3(0f, High * t, Mathf.Lerp(Out, 0.03f, t));
            Stick(this, rung, rung + Vector3.Right * Wide, 0.022f, DarkWood);
        }
        Solid(at + new Vector3(-0.02f, 0f, 0f), new Vector3(Width - at.X + 0.02f, 0.6f, Out + 0.02f)); // to the corner
    }

    /// <summary>A boat folded from a sheet of paper, some 22 cm long.</summary>
    private Node3D Boat(Node3D into, Vector3 at, float turn, float size = 1f)
    {
        var boat = new Node3D { Position = at, RotationDegrees = new Vector3(0f, turn, 0f), Scale = Vector3.One * size };
        into.AddChild(boat);
        Vector3 bow = new(0f, 0.075f, 0.115f), stern = new(0f, 0.075f, -0.115f), front = new(0f, 0f, 0.055f), back = new(0f, 0f, -0.055f);
        void Face(params Vector3[] ring) => boat.AddChild(new MeshInstance3D { Mesh = Folded(ring), MaterialOverride = Plain(Sheet_) });
        foreach (float s in new[] { -1f, 1f })
        {
            Vector3 low = new(s * 0.032f, 0f, 0f), rim = new(s * 0.046f, 0.045f, 0f);
            Face(front, bow, rim, low);
            Face(back, stern, rim, low);
            // The sail: the sheet's middle, stood up between the sides.
            Vector3 peak = new(0f, 0.125f, 0f), foot = new(s * 0.026f, 0.02f, 0f);
            Face(foot, new Vector3(0f, 0.03f, 0.06f), peak);
            Face(foot, new Vector3(0f, 0.03f, -0.06f), peak);
        }
        Face(front, new Vector3(0.032f, 0f, 0f), back, new Vector3(-0.032f, 0f, 0f));
        return boat;
    }

    // ---- Shapes ----

    /// <summary>A flat piece of paper seen from both sides: a ring of corners, filled from the first one.</summary>
    private static ArrayMesh Folded(IReadOnlyList<Vector3> ring)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        st.SetSmoothGroup(uint.MaxValue);
        for (int i = 2; i < ring.Count; i++)
        {
            st.AddVertex(ring[0]); st.AddVertex(ring[i - 1]); st.AddVertex(ring[i]);
            st.AddVertex(ring[0]); st.AddVertex(ring[i]); st.AddVertex(ring[i - 1]);
        }
        st.GenerateNormals();
        return st.Commit();
    }

    /// <summary>A box of paper by its middle, turned (degrees); only drawn.</summary>
    private MeshInstance3D Part(Node3D into, Vector3 at, Vector3 size, Color color, Vector3 turn = default)
    {
        var part = new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = Plain(color), Position = at, RotationDegrees = turn };
        part.SetInstanceShaderParameter("extent", size / 2f);
        into.AddChild(part);
        return part;
    }

    /// <summary>A thin square rod between two points; only drawn.</summary>
    private void Stick(Node3D into, Vector3 a, Vector3 b, float thick, Color color)
    {
        var along = b - a;
        var part = Part(into, Vector3.Zero, new Vector3(thick, thick, along.Length()), color);
        part.Transform = new Transform3D(Basis.LookingAt(along, Mathf.Abs(along.Normalized().Y) > 0.98f ? Vector3.Right : Vector3.Up), (a + b) / 2f);
    }

    /// <summary>A round thing standing on a point, few-sided; only drawn.</summary>
    private void Tube(Node3D into, Vector3 foot, float top, float bottom, float high, Color color, int sides) => into.AddChild(new MeshInstance3D
    {
        Mesh = new CylinderMesh { TopRadius = top, BottomRadius = bottom, Height = high, RadialSegments = sides, Rings = 1 },
        MaterialOverride = Plain(color),
        Position = foot + Vector3.Up * high / 2f,
    });

    /// <summary>Unseen and solid, and nothing to climb: round things too slight to stand on.</summary>
    private void Solid(Vector3 min, Vector3 size)
    {
        var body = new StaticBody3D { Position = min + size / 2f };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        body.SetMeta(CatController.NoClimb, true);
        AddChild(body);
    }
}
