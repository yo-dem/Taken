using System.Collections.Generic;
using Godot;

namespace Taken.Game;

/// <summary>
/// The traces of those who lived in the lane, in small groups with quiet stretches between them: a doorstep
/// with shoes and an empty bowl, a table left in a hurry, a cardboard box on its side, dry plants, an open
/// suitcase whose papers blew away, a broken kite. Each thing is a few shapes of paper, and what looks
/// as if one could stand in it, one can: the suitcase, the box, the bowl. The middle is left free to run. What is solid is solid back to the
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
        DryPlants(14f);
        Suitcase(17.1f);
        Kite(new Vector3(Width - 0.02f, 0f, 16.15f));
        Ladder(new Vector3(2.35f, 0f, -0.5f));
        OpenBox(new Vector3(0.02f, Pavement, 8.97f));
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
        Box(new Vector3(0.29f, Pavement, z - 1.02f), new Vector3(0.14f, 0.045f, 0.14f), null);
        Slopes(new Vector3(0.29f, Pavement, z - 1.02f), new Vector3(0.14f, 0f, 0.14f), 0.045f, 0.07f);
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
        const float Deep = 0.46f, Long = 0.74f, High = 0.065f, T = 0.012f, Floor = 0.028f;
        var min = new Vector3(0.02f, Pavement, z - Long / 2f);
        var case_ = new Node3D { Position = new Vector3(min.X + Deep / 2f, Pavement, z) };
        AddChild(case_);
        Part(case_, new Vector3(0f, T / 2f, 0f), new Vector3(Deep + 0.008f, T, Long + 0.008f), DarkWood);
        foreach (float x in new[] { -1f, 1f }) Part(case_, new Vector3(x * (Deep - T) / 2f, High / 2f, 0f), new Vector3(T, High, Long), Mustard);
        foreach (float s in new[] { -1f, 1f }) Part(case_, new Vector3(0f, High / 2f, s * (Long - T) / 2f), new Vector3(Deep - 2f * T, High - 0.002f, T), Mustard);
        // The lid, open, leaning back.
        var lid = new Node3D { Position = new Vector3(-Deep / 2f, High, 0f), RotationDegrees = new Vector3(0f, 0f, 14f) };
        case_.AddChild(lid);
        Part(lid, new Vector3(-0.045f, Deep / 2f, 0f), new Vector3(T, Deep, Long), Mustard);
        foreach (float s in new[] { -1f, 1f }) Part(lid, new Vector3(-0.02f, Deep / 2f, s * (Long - T) / 2f), new Vector3(0.05f, Deep - 0.002f, T), Mustard);
        Part(lid, new Vector3(-0.02f, Deep - T / 2f, 0f), new Vector3(0.05f, T, Long - 2f * T), Mustard);
        foreach (float s in new[] { -0.2f, 0.2f }) Part(case_, new Vector3(Deep / 2f + 0.003f, High / 2f, s), new Vector3(0.008f, High - 0.01f, 0.035f), DarkWood);
        Part(case_, new Vector3(Deep / 2f + 0.012f, High * 0.6f, 0f), new Vector3(0.02f, 0.016f, 0.12f), DarkWood);
        // Spread over its bottom, clothes: something soft to stand on; and letters tied together, by the lid.
        Part(case_, new Vector3(0f, Floor / 2f + 0.002f, 0f), new Vector3(Deep - 2f * T - 0.004f, Floor - 0.004f, Long - 2f * T - 0.004f), Rust);
        Part(case_, new Vector3(0.03f, Floor, -0.13f), new Vector3(0.3f, 0.006f, 0.34f), Slate, new Vector3(0f, 9f, 0f));
        Part(case_, new Vector3(0.05f, Floor + 0.001f, 0.2f), new Vector3(0.26f, 0.006f, 0.22f), Sheet_, new Vector3(0f, -13f, 0f));
        Part(case_, new Vector3(-0.15f, Floor + 0.017f, 0.24f), new Vector3(0.1f, 0.034f, 0.16f), Sheet_, new Vector3(0f, -8f, 0f));
        Part(case_, new Vector3(-0.15f, Floor + 0.018f, 0.24f), new Vector3(0.104f, 0.038f, 0.014f), Rust, new Vector3(0f, -8f, 0f));
        // One walks in over its low sides: the paws on its floor or its rim, the body carried by slopes.
        Box(min, new Vector3(Deep, Floor, Long), null);
        Rim(min + new Vector3(Deep, 0f, 0f), Vector3.Right, Vector3.Back * Long, High, Floor, T);
        Rim(min, Vector3.Forward, Vector3.Right * Deep, High, Floor, T);
        Rim(min + new Vector3(0f, 0f, Long), Vector3.Back, Vector3.Right * Deep, High, Floor, T);
        Solid(new Vector3(Wall, 0f, min.Z), new Vector3(min.X + 0.02f - Wall, Pavement + 0.5f, Long)); // the lid

        (float X, float Z, float Turn)[] papers =
        [
            (0.66f, 0.12f, 20f), (0.34f, 0.6f, -35f), (0.52f, 0.68f, 70f), (0.25f, 1.05f, 15f), (1.02f, 0.75f, 50f), (1.45f, 1.05f, -20f),
            (0.95f, 1.5f, 85f), (1.9f, 1.75f, 30f), (1.35f, 2.2f, -55f), (2.35f, 2.6f, 10f), (1.75f, 3.1f, 65f),
        ];
        int n = 0;
        foreach (var (x, dz, turn) in papers)
        {
            float floor = x < 0.68f && z + dz < Length ? Pavement : 0f;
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

    /// <summary>A big cardboard box lying on its side on the pavement, open to the lane, its flaps out: one can go in.</summary>
    private void OpenBox(Vector3 min)
    {
        const float Deep = 0.46f, High = 0.44f, Wide = 0.5f, T = 0.012f, Flap = 0.17f;
        var card = Plain(new Color(0.66f, 0.5f, 0.36f));
        var inner = Plain(new Color(0.56f, 0.42f, 0.31f));
        _boxRoom = new Aabb(min, new Vector3(Deep, High, Wide));
        Box(min, new Vector3(Deep, T, Wide), inner);
        Box(min + new Vector3(0f, High - T, 0f), new Vector3(Deep, T, Wide), card);
        Vanishes(Vector3.Up);
        Box(min + new Vector3(0f, T, 0f), new Vector3(T, High - 2f * T, Wide), inner);
        Vanishes(Vector3.Left);
        foreach (float z in new[] { 0f, Wide - T })
        {
            Box(min + new Vector3(T, T, z), new Vector3(Deep - T - 0.001f, High - 2f * T, T), card);
            Vanishes(z > 0f ? Vector3.Back : Vector3.Forward);
        }
        Slopes(min, new Vector3(Deep, 0f, Wide), T, 0.05f, back: false, sides: false);
        // The flaps: one flat on the pavement, one hanging up, one each side.
        void Hinge(Vector3 at, Vector3 turn, Vector3 off, Vector3 size)
        {
            var hinge = new Node3D { Position = min + at, RotationDegrees = turn };
            AddChild(hinge);
            Part(hinge, off, size, new Color(0.66f, 0.5f, 0.36f));
        }
        const float Thin = 0.006f;
        Hinge(new Vector3(Deep, 0.007f, Wide / 2f), new Vector3(0f, 0f, -1f), new Vector3(Flap / 2f, 0f, 0f), new Vector3(Flap, Thin, Wide - 0.03f));
        Hinge(new Vector3(Deep, High - 0.004f, Wide / 2f), new Vector3(0f, 0f, 24f), new Vector3(Flap / 2f, 0f, 0f), new Vector3(Flap, Thin, Wide - 0.02f));
        Vanishes(Vector3.Up);
        Hinge(new Vector3(Deep, High / 2f, 0.004f), new Vector3(0f, 58f, 0f), new Vector3(Flap / 2f, 0f, 0f), new Vector3(Flap, High - 0.04f, Thin));
        Vanishes(Vector3.Forward);
        Hinge(new Vector3(Deep, High / 2f, Wide - 0.004f), new Vector3(0f, -66f, 0f), new Vector3(Flap / 2f, 0f, 0f), new Vector3(Flap, High - 0.04f, Thin));
        Vanishes(Vector3.Back);
        // A strip of tape along its top.
        Box(min + new Vector3(0.002f, High - 0.001f, Wide / 2f - 0.03f), new Vector3(Deep - 0.004f, 0.003f, 0.06f), Plain(new Color(0.78f, 0.7f, 0.56f)), false);
        Vanishes(Vector3.Up);
    }

    // The box's sides, each with the way it faces: with the cat inside, those between it and the camera vanish,
    // as in a doll's house, and the camera takes no notice of them.
    private readonly List<(ShaderMaterial Look, StaticBody3D? Body, Vector3 Out)> _vanishing = [];
    private Aabb _boxRoom;
    private bool _boxed;
    private Shader? _vanishingPaper;

    /// <summary>What was added last is a side of the box, facing this way.</summary>
    private void Vanishes(Vector3 out_)
    {
        var last = GetChild(GetChildCount() - 1);
        var mesh = last as MeshInstance3D ?? (MeshInstance3D)last.GetChild(last.GetChildCount() - 1);
        var look = (ShaderMaterial)mesh.MaterialOverride.Duplicate();
        // The paper, with holes in it as it goes; a shader of its own, as holes cost a little everywhere.
        _vanishingPaper ??= new Shader
        {
            Code = look.Shader.Code.Replace("void fragment() {", "uniform float gone = 0.0;\nvoid fragment() {\n\tif (!IN_SHADOW_PASS && fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715)))) < gone) discard;"),
        };
        look.Shader = _vanishingPaper;
        mesh.MaterialOverride = look;
        _vanishing.Add((look, last as StaticBody3D, out_));
    }

    private void OpenUp(float dt)
    {
        var cat = _player.GlobalPosition + Vector3.Up * 0.08f;
        bool inside = _boxRoom.Grow(_boxed ? 0.03f : -0.02f).HasPoint(cat);
        if (inside != _boxed)
        {
            _boxed = inside;
            foreach (var (_, body, _) in _vanishing) if (body is not null) _view.Ignore(body, inside);
        }
        var eye = _view.Camera.GlobalPosition - _boxRoom.GetCenter();
        foreach (var (look, _, out_) in _vanishing)
        {
            float past = eye.Dot(out_) - Mathf.Abs(_boxRoom.Size.Dot(out_)) / 2f; // how far beyond that side the camera is
            float now = (float)look.GetShaderParameter("gone").AsDouble(), want = inside && past > -0.06f ? 1.01f : 0f;
            if (!Mathf.IsEqualApprox(now, want)) look.SetShaderParameter("gone", Mathf.MoveToward(now, want, dt * 5f));
        }
    }

    /// <summary>
    /// The low side of something one walks into: the paws may stand on its thin edge (met by no body, only
    /// looked for by the paws), while one unseen hump carries the body over it, from the ground outside to the floor inside.
    /// </summary>
    private void Rim(Vector3 at, Vector3 out_, Vector3 along, float high, float floor, float thick)
    {
        Vector3 up = Vector3.Up * high, inner = -out_ * thick;
        var edge = new StaticBody3D { CollisionLayer = CatController.PawLayer };
        edge.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = [at, at + up, at + inner, at + inner + up, at + along, at + along + up, at + along + inner, at + along + inner + up] } });
        AddChild(edge);
        Vector3 foot = out_ * 0.12f, inside = inner - out_ * 0.08f, crest = Vector3.Up * (high - 0.012f);
        var end = along.Normalized() * 0.12f; // it slopes off at its ends too: no corner to bump into
        var hump = new StaticBody3D { CollisionLayer = CatController.SlopeLayer };
        hump.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = [at + foot - end, at - end, at + crest, at + inner + crest, at + inside + Vector3.Up * floor, at + inside,
            at + along + foot + end, at + along + end, at + along + crest, at + along + inner + crest, at + along + inside + Vector3.Up * floor, at + along + inside] } });
        AddChild(hump);
    }

    /// <summary>Unseen slopes up to a low thing's edges, all round or not, that carry the cat's body over them.</summary>
    private void Slopes(Vector3 min, Vector3 size, float high, float out_, bool back = true, bool sides = true)
    {
        if (back && sides)
        {
            // All round, in one piece: no corners to bump into.
            Vector3 up = Vector3.Up * high, x = Vector3.Right * size.X, z = Vector3.Back * size.Z, dx = Vector3.Right * out_, dz = Vector3.Back * out_;
            var hump = new StaticBody3D { CollisionLayer = CatController.SlopeLayer };
            hump.AddChild(new CollisionShape3D { Shape = new ConvexPolygonShape3D { Points = [min - dx - dz, min + x + dx - dz, min + z - dx + dz, min + x + z + dx + dz, min + up, min + x + up, min + z + up, min + x + z + up] } });
            AddChild(hump);
            return;
        }
        Ramp(min + Vector3.Right * size.X, Vector3.Right * out_, Vector3.Back * size.Z, high);
        if (back) Ramp(min, Vector3.Left * out_, Vector3.Back * size.Z, high);
        if (!sides) return;
        Ramp(min, Vector3.Forward * out_, Vector3.Right * size.X, high);
        Ramp(min + Vector3.Back * size.Z, Vector3.Back * out_, Vector3.Right * size.X, high);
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
