using System;
using Godot;

namespace Taken.Game;

/// <summary>
/// What the wine maker's cellar (Alley.Cellar.cs) is full of besides its great things: pictures along the stair, a table to
/// taste at with things to knock down, shelves with jars and plants, a ladder, ropes and a hoist, herbs drying on the beams,
/// crates of grapes, strings of bulbs.
/// </summary>
public partial class Alley
{
    private void CellarThings()
    {
        const float Left = CellarLeft, Right = CellarRight, Front = CellarFront - 0.015f, Floor = CellarFloor, Beam = RoofHigh - Deck - 0.14f;
        var random = new RandomNumberGenerator { Seed = 29 };
        Pieces p = new(), own = new(), lines = new();
        void Stands(Vector3 min, Vector3 size, Color colour, bool climb = false)
        {
            var body = Solid(min, size);
            if (climb) body.RemoveMeta(CatController.NoClimb);
            Gather(body, size, colour);
        }
        void Gather(StaticBody3D body, Vector3 size, Color colour)
        {
            Vanishes(_cellar, own, lines, body, size, colour);
            (own, lines) = (new Pieces(), new Pieces());
        }

        // Pictures, going up with the stair. (Old prints under dark frames, unlike the drawings one is to find.)
        const float Side = CellarRight - 0.016f, Far = CellarBack + 0.016f;
        Print(p, new Vector3(Side, 1.02f, -2.75f), -90f, new Vector2(0.34f, 0.27f), -1.5f, 0);
        Print(p, new Vector3(Side, 1.32f, -3.42f), -90f, new Vector2(0.24f, 0.32f), 1f, 1);
        Print(p, new Vector3(Side, 1.4f, -4.1f), -90f, new Vector2(0.4f, 0.28f), 2.5f, 2);
        Print(p, new Vector3(Side, 1.86f, -4.0f), -90f, new Vector2(0.2f, 0.2f), -2f, 4);
        Print(p, new Vector3(Side, 1.74f, -4.95f), -90f, new Vector2(0.28f, 0.36f), -1f, 3);
        Print(p, new Vector3(2.35f, 1.95f, Far), 0f, new Vector2(0.42f, 0.3f), 1.5f, 5);
        Print(p, new Vector3(1.62f, 2.08f, Far), 0f, new Vector2(0.24f, 0.3f), -2f, 2);
        Print(p, new Vector3(-0.12f, 1.95f, Front), 180f, new Vector2(0.36f, 0.28f), -2f, 0);
        // Two lamps on the wall by the stair, small, burning low.
        foreach (var (at, yaw) in new[] { (new Vector3(Side, 1.72f, -3.42f), -90f), (new Vector3(1.98f, 2.1f, Far), 0f) })
        {
            var out_ = Vector3.Back.Rotated(Vector3.Up, Mathf.DegToRad(yaw));
            p.Disc(at + out_ * 0.006f, out_, 0.03f, 0.012f, Brass, 10);
            p.Bent(0.006f, Brass, at + out_ * 0.01f, at + out_ * 0.07f + Vector3.Down * 0.03f, at + out_ * 0.09f);
            p.Turned(At(at + out_ * 0.09f), [new(0.012f, 0f), new(0.03f, 0.012f), new(0.028f, 0.02f)], 9, Brass);
            Flame(at + out_ * 0.09f + Vector3.Up * 0.055f, 0.02f);
            _cellar.AddChild(new OmniLight3D { Position = at + out_ * 0.2f + Vector3.Up * 0.05f, LightColor = new Color(1f, 0.6f, 0.3f), LightEnergy = 0.55f, OmniRange = 1.5f, OmniAttenuation = 1.1f, LightVolumetricFogEnergy = 0.2f, LightSpecular = 0.2f });
        }

        // The table by the foot of the stair, where the wine was tasted; sacks and a crate under it. One gets up on it.
        const float T0 = 2.36f, High = 0.54f, Edge = -1.27f;
        for (int i = 0; i < 3; i++) own.Box(new Vector3((T0 + Right) / 2f, High - 0.016f, Edge + 0.075f + i * 0.151f), new Vector3(Right - T0 - 0.02f, 0.032f, 0.146f), Oak * (1.1f - 0.08f * (i % 2)));
        own.Box(new Vector3((T0 + Right) / 2f, High - 0.07f, Edge + 0.05f), new Vector3(Right - T0 - 0.12f, 0.075f, 0.02f), Oak * 0.8f);
        foreach (float x in new[] { T0 + 0.05f, Right - 0.05f }) foreach (float z in new[] { Edge + 0.05f, Front - 0.04f }) own.Box(new Vector3(x, (Floor + High - 0.03f) / 2f, z), new Vector3(0.055f, High - 0.04f, 0.055f), Oak * 0.75f);
        Edges(lines, new Vector3(T0, Floor, Edge), new Vector3(Right - T0, High - Floor, Front - Edge), Oak);
        // (Open under it, but for its legs and what stands there against the wall: the cat walks in, and jumps up by its edge, as onto a chair.)
        Vector3 topMin = new(T0, High - 0.11f, Edge), topSize = new(Right - T0, 0.11f, Front - Edge);
        var topBody = Solid(topMin, topSize);
        topBody.RemoveMeta(CatController.NoClimb);
        topBody.SetMeta(CatController.Seat, true);
        Gather(topBody, topSize, Oak);
        foreach (float x in new[] { T0 + 0.05f, Right - 0.05f }) foreach (float z in new[] { Edge + 0.05f, Front - 0.04f }) Post(new Vector3(x, 0f, z), 0.055f, High - 0.11f);
        Vector3 underMin = new(2.59f, 0f, -1.16f), underSize = new(Right - 2.59f, 0.42f, Front + 1.16f);
        var kept = Solids(underMin, underSize, (new Vector3(3.17f, 0f, -1.155f), new Vector3(Right - 3.17f, 0.42f, Front + 1.155f)));
        foreach (var (x, lean, tone) in new[] { (2.735f, 3f, 1f), (3.02f, -5f, 0.88f) })
        {
            var sack = new Vector3(x, Floor, -0.955f);
            Sack(own, sack, lean, Wicker * 1.15f * tone);
            Rounds(lines, At(sack), Oak, 0, new Vector2(0.12f, 0.1f));
            Rounded(kept, sack + Vector3.Up * 0.2f, 0.125f, 0.42f);
        }
        own.Box(new Vector3(3.38f, Floor + 0.12f, -0.985f), new Vector3(0.38f, 0.02f, 0.32f), Oak);
        foreach (float y in new[] { 0.05f, 0.13f, 0.21f }) own.Box(new Vector3(3.38f, Floor + y, -1.145f), new Vector3(0.4f, 0.055f, 0.014f), Oak * 1.15f);
        for (int i = 0; i < 6; i++) Bottle(own, new Vector3(3.25f + 0.13f * (i % 3), Floor + 0.13f, -1.055f + 0.13f * (i / 3)), i % 2 == 0 ? GreenGlass : Must * 1.3f, 0.95f);
        Gather(kept, underSize, Oak);
        // Along the wall what stays: a book of accounts, a rack of glasses, a scale.
        Vector3 On(float x, float z = -0.91f) => new(x, High, z);
        p.Box(On(2.6f) + Vector3.Up * 0.012f, new Vector3(0.27f, 0.02f, 0.18f), Leather, new Vector3(0f, 6f, 0f));
        foreach (float s in new[] { -1f, 1f })
        {
            p.Box(On(2.6f) + new Vector3(s * 0.066f, 0.027f, 0f), new Vector3(0.125f, 0.012f, 0.168f), Cream, new Vector3(0f, 6f, s * -3f));
            for (int i = 0; i < 6; i++) p.Box(On(2.6f) + new Vector3(s * 0.066f, 0.0345f, -0.06f + i * 0.022f), new Vector3(0.09f - 0.02f * (i * 3 % 4) / 3f, 0.001f, 0.003f), Slate, new Vector3(0f, 6f, s * -3f));
        }
        Balance(p, On(3.02f));
        for (int i = 0; i < 3; i++) Bottle(p, On(3.3f + 0.085f * i, -0.88f), i == 1 ? Must * 1.5f : Glass, 1f + 0.08f * (i % 2));
        // A candle in a bottle, its wax run down.
        Bottle(p, On(2.83f, -0.89f), GreenGlass, 0.8f);
        p.Turned(At(On(2.83f, -0.89f) + Vector3.Up * 0.2f), [new(0.012f, 0f), new(0.012f, 0.07f), new(0.007f, 0.074f)], 8, Cream * 1.1f);
        foreach (var (turn, long_) in new[] { (0.4f, 0.05f), (2f, 0.075f), (3.9f, 0.04f) }) p.Rod(On(2.83f, -0.89f) + new Vector3(0.013f, 0.215f, 0f).Rotated(Vector3.Up, turn), On(2.83f, -0.89f) + new Vector3(0.016f, 0.215f - long_, 0f).Rotated(Vector3.Up, turn), 0.004f, Cream * 1.1f, 5);
        Flame(On(2.83f, -0.89f) + Vector3.Up * 0.292f, 0.016f);
        _cellar.AddChild(new OmniLight3D { Position = On(2.83f, -1.0f) + Vector3.Up * 0.36f, LightColor = new Color(1f, 0.6f, 0.28f), LightEnergy = 0.8f, OmniRange = 1.7f, OmniAttenuation = 1.1f, LightVolumetricFogEnergy = 0.3f, LightSpecular = 0.2f });
        Solid(new Vector3(T0, High, Front - 0.18f), new Vector3(Right - T0, 0.32f, 0.18f));
        // By its edge what a paw can send down.
        var tasted = Loose(_cellar, "Goblet", new Vector3(2.52f, High, Edge + 0.09f), new Vector3(0.028f, 0.055f, 0.028f), true, q => q.Turned(At(Vector3.Zero), [new(0.026f, 0f), new(0.024f, 0.005f), new(0.005f, 0.01f), new(0.005f, 0.05f), new(0.026f, 0.066f), new(0.028f, 0.11f), new(0.025f, 0.11f), new(0.022f, 0.08f)], 10, Clear));
        Breaks(tasted, 7, Clear, 0.018f);
        Spills(tasted, Must * 1.3f, 0.055f);
        var jug = Loose(_cellar, "Jug", new Vector3(2.78f, High, Edge + 0.1f), new Vector3(0.05f, 0.07f, 0.05f), true, q =>
        {
            q.Turned(At(Vector3.Zero), [new(0.035f, 0f), new(0.05f, 0.03f), new(0.049f, 0.07f), new(0.028f, 0.11f), new(0.034f, 0.14f), new(0.028f, 0.14f)], 11, Blue_);
            q.Turned(At(Vector3.Zero), [new(0.0505f, 0.048f), new(0.0512f, 0.058f)], 11, Cream, ends: false);
            q.Bent(0.006f, Blue_ * 0.9f, new Vector3(0.03f, 0.125f, 0f), new Vector3(0.065f, 0.115f, 0f), new Vector3(0.068f, 0.075f, 0f), new Vector3(0.046f, 0.05f, 0f));
        });
        Breaks(jug, 9, Blue_, 0.024f);
        Spills(jug, Must * 1.3f, 0.09f);
        Loose(_cellar, "Funnel", new Vector3(3.06f, High, Edge + 0.09f), new Vector3(0.05f, 0.05f, 0.05f), true, q => q.Turned(At(Vector3.Zero), [new(0.05f, 0f), new(0.048f, 0.006f), new(0.011f, 0.055f), new(0.007f, 0.1f)], 11, Copper));
        var corks = Loose(_cellar, "Corks", new Vector3(3.36f, High, Edge + 0.1f), new Vector3(0.055f, 0.03f, 0.055f), true, q =>
        {
            q.Turned(At(Vector3.Zero), [new(0.03f, 0f), new(0.055f, 0.045f), new(0.05f, 0.045f), new(0.04f, 0.025f)], 11, Clay);
            for (int i = 0; i < 9; i++) { var c = new Vector3(0.011f * Mathf.Sqrt(i), 0.042f + 0.004f * (i % 3), 0f).Rotated(Vector3.Up, i * 2.4f); q.Rod(c, c + new Vector3(0.022f, 0.004f * (i % 2), 0f).Rotated(Vector3.Up, i * 1.9f), 0.0085f, Wicker * 1.25f, 6); }
        });
        Breaks(corks, 6, Clay, 0.022f, spills: [(9, new Vector3(0.016f, 0.016f, 0.025f), Wicker * 1.25f)]);

        // Shelves over the table; others over the bottles, plants reaching down from them.
        static Vector3 X(float x, float z = 0.11f) => new(x, 0f, z);
        WallShelf(_cellar, new Vector3(2.98f, 1.22f, Front), 180f, 1.1f, 0.3f, q =>
        {
            Pot(q, random, X(-0.44f, 0.12f), 4, 1.25f);
            for (int i = 0; i < 4; i++) Jar(q, X(-0.24f + i * 0.12f), 0.045f, 0.12f + 0.02f * (i % 2), new[] { Must * 1.5f, Mustard, Red_, Foliage }[i]);
            Pot(q, random, X(0.27f, 0.1f), 0, 1.1f);
            Pot(q, random, X(0.44f, 0.12f), 4, 1.3f);
        });
        WallShelf(_cellar, new Vector3(2.98f, 1.68f, Front), 180f, 1.1f, 0.3f, q =>
        {
            Jug(q, X(-0.4f), OldTeal * 0.9f);
            for (int i = 0; i < 3; i++) Bottle(q, X(-0.2f + i * 0.09f), i == 1 ? Must * 1.4f : GreenGlass, 0.95f + 0.07f * i);
            Basket(q, X(0.2f), 0.09f, 0.1f);
            for (int i = 0; i < 9; i++) q.Turned(At(X(0.2f) + new Vector3(0.024f * Mathf.Sqrt(i), 0.075f, 0f).Rotated(Vector3.Up, i * 2.4f)), [new(0.012f, 0f), new(0.02f, 0.014f), new(0.004f, 0.034f)], 7, Cream);
            Demijohn(q, X(0.43f), 0.45f);
        });
        WallShelf(_cellar, new Vector3(Left + 0.015f, 1.34f, -2.35f), 90f, 1f, 0.3f, q =>
        {
            Pot(q, random, X(-0.4f, 0.12f), 4, 1.3f);
            Pot(q, random, X(-0.2f, 0.1f), 2, 1.1f);
            Jar(q, X(-0.04f), 0.05f, 0.13f, Mustard);
            Jar(q, X(0.09f, 0.09f), 0.042f, 0.17f, Must * 1.5f);
            Pot(q, random, X(0.23f, 0.11f), 1, 1.1f);
            Pot(q, random, X(0.41f, 0.12f), 4, 1.2f);
        });
        WallShelf(_cellar, new Vector3(-0.2f, 1.42f, Front), 180f, 0.8f, 0.3f, q =>
        {
            Book(q, X(-0.3f), new Vector3(0.14f, 0.18f, 0.034f), Rust * 0.9f, new Vector3(0f, 90f, 0f));
            Book(q, X(-0.262f), new Vector3(0.14f, 0.2f, 0.03f), Slate * 0.9f, new Vector3(0f, 90f, 0f));
            Book(q, X(-0.21f), new Vector3(0.14f, 0.17f, 0.036f), Mustard * 0.85f, new Vector3(0f, 90f, 9f));
            Clock(q, X(-0.03f));
            Pot(q, random, X(0.16f), 3, 1.1f);
            Pot(q, random, X(0.31f, 0.12f), 4, 1.2f);
        });

        // On pegs by the rack: a coil of rope, hoops of old casks, a sieve.
        Vector3 Wall(float y, float z, float off = 0.03f) => new(Left + 0.015f + off, y, z);
        void Peg(float y, float z) => p.Rod(Wall(y, z, 0f), Wall(y + 0.012f, z, 0.085f), 0.009f, Oak * 1.2f);
        var flat = Pieces.Upright(Vector3.Right);
        Peg(1.12f, -1.55f);
        for (int i = 0; i < 5; i++) p.Ring(new Transform3D(flat, Wall(1.0f - 0.004f * (i % 2), -1.55f + 0.008f * (i % 3), 0.014f + i * 0.014f)), 0.115f + 0.005f * (i % 3), 0.0095f, 0.0095f, 18, Wicker * (1.05f + 0.07f * (i % 2)), 6);
        p.Ring(new Transform3D(new Basis(Vector3.Up, 0.4f) * Pieces.Upright(Vector3.Up), Wall(1.06f, -1.55f, 0.045f)), 0.04f, 0.009f, 0.02f, 10, Wicker * 0.95f, 5);
        p.Bent(0.0095f, Wicker * 1.05f, Wall(0.9f, -1.5f, 0.06f), Wall(0.78f, -1.47f, 0.05f), Wall(0.66f, -1.49f, 0.04f));
        Peg(1.34f, -1.15f);
        foreach (var (r, y, x) in new[] { (0.23f, 1.12f, 0.02f), (0.19f, 1.16f, 0.035f), (0.15f, 1.2f, 0.05f) }) p.Ring(new Transform3D(new Basis(Vector3.Right, r) * flat, Wall(y, -1.15f + 0.02f * (r - 0.19f) / 0.04f, x)), r, 0.003f, 0.014f, 24, (r == 0.19f ? Rust * 0.75f : Iron * 1.4f), 4);

        // The ladder, by the way in.
        Ladder(own, new Vector3(1.53f, Floor, -1.34f), new Vector3(1.53f, 2.2f, Front - 0.02f), 0.32f, 9);
        foreach (float s in new[] { -0.15f, 0.15f }) lines.Rod(new Vector3(1.53f + s, Floor, -1.34f), new Vector3(1.53f + s, 2.2f, Front - 0.02f), Line, Oak, 4);
        // (It leans: one passes behind it, and between its two feet.)
        float leans = Mathf.Atan2(Front - 0.02f + 1.34f, 2.2f - Floor), length = 0.6f;
        var rungs = Solid(new Vector3(1.35f, 0.27f, -1.34f), new Vector3(0.36f, length, 0.045f));
        rungs.Position = new Vector3(1.53f, Floor, -1.34f) + new Vector3(0f, Mathf.Cos(leans), Mathf.Sin(leans)) * (0.26f + length / 2f);
        rungs.Rotation = new Vector3(leans, 0f, 0f);
        Gather(rungs, new Vector3(0.36f, length, 0.045f), Oak);
        foreach (float s in new[] { -0.16f, 0.16f }) Post(new Vector3(1.53f + s, 0f, -1.31f), 0.045f, 0.28f);

        // Crates of grapes just come in, by the stair.
        for (int k = 0; k < 2; k++)
        {
            float z = -3.62f + k * 0.44f, x = 2.78f, y = Floor;
            for (int i = 0; i < 3; i++)
            {
                foreach (float s in new[] { -1f, 1f }) own.Box(new Vector3(x + s * 0.17f, y + 0.035f + i * 0.065f, z), new Vector3(0.014f, 0.052f, 0.4f), Oak * (1.15f + 0.06f * (i % 2)));
                foreach (float s in new[] { -1f, 1f }) own.Box(new Vector3(x, y + 0.035f + i * 0.065f, z + s * 0.195f), new Vector3(0.34f, 0.052f, 0.014f), Oak * (1.05f + 0.06f * (i % 2)));
            }
            own.Box(new Vector3(x, y + 0.1f, z), new Vector3(0.33f, 0.12f, 0.38f), Must * 0.5f);
            for (int i = 0; i < 70; i++)
                Ball(own, new Vector3(x + random.RandfRange(-0.145f, 0.145f), y + 0.168f + 0.022f * random.Randf(), z + random.RandfRange(-0.17f, 0.17f)), 0.019f, (k == 0 ? new[] { Must * 1.8f, Must * 1.45f } : new[] { new Color(0.56f, 0.62f, 0.32f), new Color(0.48f, 0.55f, 0.28f) })[i % 2]);
            Leaves(own, random, new Vector3(x, y + 0.19f, z), new Vector3(0.12f, 0.015f, 0.15f), 7, 0.075f, [Foliage]);
            Edges(lines, new Vector3(x - 0.18f, y, z - 0.2f), new Vector3(0.36f, 0.2f, 0.4f), Oak);
        }
        Stands(new Vector3(2.6f, 0f, -3.83f), new Vector3(StairRight - 2.6f, 0.22f, 0.86f), Oak);

        // From the beams: a hoist with a small cask in its sling, its rope made fast by the stair; herbs, garlic, drying.
        var pulley = new Vector3(2.42f, Beam - 0.08f, -2.8f);
        p.Box(pulley + Vector3.Up * 0.06f, new Vector3(0.03f, 0.05f, 0.05f), Iron);
        p.Disc(pulley, Vector3.Back, 0.05f, 0.028f, Oak * 1.2f, 14);
        p.Disc(pulley, Vector3.Back, 0.016f, 0.04f, Iron, 8);
        p.Rod(pulley + new Vector3(0.05f, 0f, 0f), new Vector3(Side - 0.04f, 1.5f, -2.3f), 0.007f, Wicker, 5);
        p.Bent(0.009f, Iron * 1.3f, new Vector3(Side, 1.52f, -2.3f), new Vector3(Side - 0.05f, 1.5f, -2.3f), new Vector3(Side - 0.05f, 1.56f, -2.3f));
        for (int i = 0; i < 3; i++) p.Ring(new Transform3D(flat, new Vector3(Side - 0.03f - 0.012f * i, 1.4f, -2.3f)), 0.075f, 0.007f, 0.007f, 14, Wicker, 5);
        var hung = new Node3D { Position = pulley + new Vector3(-0.05f, 0f, 0f) };
        _cellar.AddChild(hung);
        var load = new Pieces();
        load.Rod(Vector3.Zero, Vector3.Down * 0.62f, 0.007f, Wicker, 5);
        load.Ring(new Transform3D(Pieces.Upright(Vector3.Back), Vector3.Down * 0.645f), 0.024f, 0.006f, 0.006f, 12, Iron * 1.4f, 5);
        BarrelShape(load, new Transform3D(new Basis(Vector3.Back, Mathf.Pi / 2f), new Vector3(0.17f, -0.97f, 0f)), 0.125f, 0.34f, 12);
        foreach (float x in new[] { -0.1f, 0.1f })
        {
            load.Ring(new Transform3D(flat, new Vector3(x, -0.97f, 0f)), 0.127f, 0.006f, 0.008f, 16, Wicker, 5);
            foreach (float s in new[] { -1f, 1f }) load.Rod(new Vector3(x, -0.89f, s * 0.1f), Vector3.Down * 0.665f, 0.006f, Wicker, 5);
        }
        load.Into(hung, Plain);
        ulong above = _above.State;
        _above.Seed = 21;
        Swings(hung, new Vector3(0.7f, 0f, 0.7f), 1.6f, 0.9f);
        _above.State = above;
        foreach (var (x, z, kind) in new[] { (0.15f, -1.5f, 0), (0.5f, -1.5f, 2), (0.82f, -1.5f, 1), (2.0f, -1.5f, 0), (2.75f, -1.5f, 2), (0.3f, -4.1f, 1), (0.75f, -4.1f, 0), (2.25f, -4.1f, 2), (2.65f, -4.1f, 0) }) Bunch(p, random, new Vector3(x, Beam - 0.005f, z), kind);

        // Bulbs, to and fro under the beams.
        const float Y = Beam - 0.02f;
        foreach (var (a, b) in new[] { (new Vector3(0f, Y, -1.44f), new Vector3(Right - 0.05f, Y, -2.74f)), (new Vector3(Right - 0.05f, Y, -2.74f), new Vector3(0f, Y, -4.04f)), (new Vector3(0f, Y, -4.04f), new Vector3(Right - 0.05f, Y, -5.34f)) })
        {
            Night.Bulbs(_cellar, a, b, 9, 0.17f);
            Wire(p, a + Vector3.Up * 0.03f, b + Vector3.Up * 0.03f, 0.17f, 0.003f);
        }

        // A broom leaning in the corner.
        Vector3 brush = new(-0.58f, Floor, -0.98f), top = new(-0.62f, 1.18f, Front - 0.02f);
        p.Rod(brush + (top - brush).Normalized() * 0.24f, top, 0.01f, Wicker * 1.1f); // (out of the middle of the brush, that leans as it does)
        p.Turned(new Transform3D(Pieces.Upright(top - brush), brush), [new(0.085f, 0f), new(0.06f, 0.14f), new(0.02f, 0.27f)], 9, Mustard * 0.8f);
        p.Turned(new Transform3D(Pieces.Upright(top - brush), brush), [new(0.052f, 0.16f), new(0.045f, 0.18f)], 9, Rust);
        Solid(new Vector3(Left, 0f, -1.08f), new Vector3(0.24f, 0.6f, Front + 1.08f));
        p.Into(_cellar, Plain);

        CellarSkirting();

        // On the floor two small jugs, under a cask's tap and where the still drips: to bat about, as the plants. (Clear of the cask: what it touches at first it would go through.)
        Loose(_cellar, "TapJug", new Vector3(1.9f, Floor, CellarBack + 0.66f), new Vector3(0.065f, 0.075f, 0.065f), true, q => q.Turned(At(Vector3.Zero), [new(0.045f, 0f), new(0.065f, 0.05f), new(0.05f, 0.11f), new(0.035f, 0.13f), new(0.042f, 0.15f)], 10, Slate));
        Loose(_cellar, "StillJug", new Vector3(Left + 0.665f, Floor, -3.75f), new Vector3(0.055f, 0.0675f, 0.055f), true, q => q.Turned(At(Vector3.Zero), [new(0.04f, 0f), new(0.055f, 0.05f), new(0.04f, 0.1f), new(0.03f, 0.12f), new(0.036f, 0.135f)], 10, Cream * 0.9f));

        // The story's first drawing, on the wall at the stair's foot: one cannot but go by. (Not seen from the stair yet.)
        var first = Picture(_cellar, new Vector3(Right - 0.015f, 0.6f, -1.72f), Drawing.Together);
        first.RotationDegrees = new Vector3(0f, -90f, Drawing.Together.Tilt);
        first.Aside = 0.6f;
    }

    private void Flame(Vector3 at, float size)
    {
        var p = new Pieces();
        p.Turned(At(at), [new(size * 0.25f, -size * 0.8f), new(size * 0.55f, -size * 0.1f), new(size * 0.35f, size * 0.7f), new(size * 0.05f, size * 1.6f)], 6, new Color(1f, 0.62f, 0.25f));
        p.Into(_into, c => new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = c * 4f }).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    private static void Jar(Pieces p, Vector3 at, float r, float high, Color what)
    {
        p.Turned(At(at), [new(r * 0.92f, 0f), new(r, 0.01f), new(r, high * 0.78f), new(r * 0.8f, high * 0.9f)], 10, what);
        p.Turned(At(at), [new(r * 0.82f, high * 0.9f), new(r * 0.86f, high * 0.92f), new(r * 0.86f, high), new(r * 0.6f, high * 1.02f)], 10, Wicker * 1.2f);
        p.Ring(At(at + Vector3.Up * high * 0.89f), r * 0.83f, 0.003f, 0.003f, 10, Cream, 4);
    }

    /// <summary>A sack, full, its neck tied.</summary>
    private static void Sack(Pieces p, Vector3 at, float lean, Color colour)
    {
        var frame = new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(lean)).Scaled(new Vector3(1f, 1f, 0.82f)), at);
        p.Turned(frame, [new(0.1f, 0f), new(0.135f, 0.05f), new(0.135f, 0.19f), new(0.1f, 0.28f), new(0.03f, 0.33f), new(0.06f, 0.375f)], 9, colour);
        p.Turned(frame, [new(0.036f, 0.322f), new(0.036f, 0.338f)], 8, Rust);
    }

    private static void Balance(Pieces p, Vector3 at)
    {
        p.Turned(At(at), [new(0.05f, 0f), new(0.045f, 0.012f), new(0.012f, 0.02f), new(0.008f, 0.17f), new(0.013f, 0.185f)], 9, Brass);
        Vector3 a = at + new Vector3(-0.11f, 0.155f, 0f), b = at + new Vector3(0.11f, 0.18f, 0f);
        p.Rod(a, b, 0.005f, Brass * 1.1f);
        foreach (var end in new[] { a, b })
        {
            for (int i = 0; i < 3; i++) p.Rod(end, end + new Vector3(0.042f, -0.1f, 0f).Rotated(Vector3.Up, i * 2.1f), 0.001f, Iron, 3);
            p.Turned(At(end + Vector3.Down * 0.115f), [new(0.02f, 0f), new(0.047f, 0.014f), new(0.043f, 0.014f), new(0.018f, 0.004f)], 10, Brass);
        }
        p.Turned(At(a + Vector3.Down * 0.111f), [new(0.016f, 0f), new(0.016f, 0.03f), new(0.007f, 0.036f)], 8, Iron * 1.4f);
    }

    /// <summary>Tied up under a beam: herbs, a braid of garlic, red peppers on a string.</summary>
    private static void Bunch(Pieces p, RandomNumberGenerator random, Vector3 at, int kind)
    {
        p.Rod(at + Vector3.Up * 0.005f, at + Vector3.Down * 0.07f, 0.002f, Wicker, 3);
        if (kind == 0)
        {
            p.Turned(At(at + Vector3.Down * 0.09f), [new(0.011f, 0f), new(0.011f, 0.02f)], 7, Rust);
            Color dry = new(0.46f, 0.52f, 0.36f);
            for (int i = 0; i < 9; i++) p.Rod(at + Vector3.Down * 0.07f, at + new Vector3(0.01f + 0.005f * i, -0.24f - 0.01f * (i % 3), 0f).Rotated(Vector3.Up, i * 2.4f), 0.003f, dry * 0.8f, 4);
            Leaves(p, random, at + Vector3.Down * 0.22f, new Vector3(0.055f, 0.075f, 0.055f), 44, 0.035f, [dry, dry * 0.8f, new(0.56f, 0.48f, 0.56f)]);
        }
        else
            for (int i = 0; i < 9; i++)
            {
                var one = at + Vector3.Down * (0.08f + 0.024f * i) + new Vector3(0.022f, 0f, 0f).Rotated(Vector3.Up, i * 2.2f);
                if (kind == 1) p.Turned(At(one), [new(0.008f, -0.018f), new(0.022f, -0.004f), new(0.016f, 0.012f), new(0.004f, 0.026f)], 7, Cream * (0.95f + 0.06f * (i % 3)));
                else p.Rod(one, one + new Vector3(0.02f, -0.06f, 0f).Rotated(Vector3.Up, i * 2.2f), 0.011f, Red_ * (0.9f + 0.1f * (i % 3)), 6, 0.002f);
            }
    }

    /// <summary>
    /// An old print in a dark frame, its middle on a wall, facing Z turned by yaw. What is on it: 0 rows of vines under hills, 1 a
    /// gentleman with a moustache, 2 a bottle and grapes, 3 a tree, 4 a leaf, 5 the roofs of the town with the mountain.
    /// </summary>
    private static void Print(Pieces p, Vector3 at, float yaw, Vector2 size, float tilt, int kind)
    {
        var turn = new Basis(Vector3.Up, Mathf.DegToRad(yaw)) * new Basis(Vector3.Back, Mathf.DegToRad(tilt));
        // Flat pieces over one another, their corners given in halves of the picture inside.
        Vector2 half = size / 2f - Vector2.One * 0.034f;
        void Flat(int layer, Color colour, params Vector2[] ring)
        {
            Vector3 At3(Vector2 v, float z) => at + turn * new Vector3(v.X * half.X, v.Y * half.Y, z);
            p.Loft([Array.ConvertAll(ring, v => At3(v, 0.002f)), Array.ConvertAll(ring, v => At3(v, 0.008f + layer * 0.0014f))], colour);
        }
        void Box2(int layer, Color colour, float x0, float x1, float y0, float y1) => Flat(layer, colour, new(x0, y0), new(x1, y0), new(x1, y1), new(x0, y1));
        void Blob(int layer, Color colour, float x, float y, float r, float tall = 1f)
        {
            var ring = new Vector2[9];
            for (int i = 0; i < 9; i++) ring[i] = new Vector2(x + r * Mathf.Cos(i * Mathf.Tau / 9f) * half.Y / half.X, y + r * tall * Mathf.Sin(i * Mathf.Tau / 9f));
            Flat(layer, colour, ring);
        }
        var degrees = turn.GetEuler() * 180f / Mathf.Pi;
        var frame = kind % 2 == 0 ? new Color(0.24f, 0.17f, 0.13f) : new Color(0.46f, 0.36f, 0.2f);
        foreach (float s in new[] { -1f, 1f })
        {
            p.Box(at + turn * new Vector3(0f, s * (size.Y / 2f - 0.011f), 0.012f), new Vector3(size.X, 0.022f, 0.024f), frame, degrees);
            p.Box(at + turn * new Vector3(s * (size.X / 2f - 0.011f), 0f, 0.012f), new Vector3(0.022f, size.Y - 0.044f, 0.024f), frame * 0.9f, degrees);
        }
        p.Box(at + turn * new Vector3(0f, 0f, 0.003f), new Vector3(size.X - 0.03f, size.Y - 0.03f, 0.006f), Cream * 0.92f, degrees);
        Color sky = new(0.68f, 0.6f, 0.46f), dark = new(0.28f, 0.22f, 0.18f), mid = new(0.48f, 0.38f, 0.28f), green = new(0.4f, 0.42f, 0.28f);
        Box2(0, sky, -0.96f, 0.96f, -0.96f, 0.96f);
        switch (kind)
        {
            case 0:
                Flat(1, mid * 1.15f, new(-0.96f, -0.1f), new(-0.96f, 0.25f), new(-0.4f, 0.5f), new(0.15f, 0.2f), new(0.6f, 0.4f), new(0.96f, 0.15f), new(0.96f, -0.1f));
                Box2(2, green * 1.2f, -0.96f, 0.96f, -0.96f, 0.05f);
                for (int i = -3; i <= 3; i++) Flat(3, i % 2 == 0 ? green * 0.7f : dark, new(i * 0.31f - 0.05f, -0.95f), new(i * 0.31f + 0.06f, -0.95f), new(i * 0.09f + 0.015f, 0.04f), new(i * 0.09f - 0.015f, 0.04f));
                Box2(4, Cream, 0.42f, 0.66f, 0.05f, 0.24f);
                Flat(5, Red_ * 0.7f, new(0.37f, 0.23f), new(0.71f, 0.23f), new(0.54f, 0.4f));
                break;
            case 1:
                Flat(1, dark, new(-0.75f, -0.95f), new(0.75f, -0.95f), new(0.55f, -0.42f), new(0.15f, -0.25f), new(-0.15f, -0.25f), new(-0.55f, -0.42f));
                Flat(2, Cream, new(-0.13f, -0.3f), new(0.13f, -0.3f), new(0f, -0.7f));
                Blob(3, new Color(0.72f, 0.54f, 0.4f), 0f, 0.08f, 0.32f, 1.25f);
                Box2(4, dark, -0.5f, 0.5f, 0.33f, 0.4f);
                Box2(4, dark, -0.33f, 0.33f, 0.38f, 0.72f);
                Flat(5, dark * 1.2f, new(0f, 0.02f), new(-0.3f, -0.1f), new(-0.1f, -0.1f), new(0f, -0.05f), new(0.1f, -0.1f), new(0.3f, -0.1f));
                foreach (float s in new[] { -0.12f, 0.12f }) Blob(5, dark, s, 0.18f, 0.03f);
                break;
            case 2:
                Box2(1, mid, -0.96f, 0.96f, -0.96f, -0.45f);
                Flat(2, GreenGlass * 1.1f, new(-0.5f, -0.65f), new(-0.14f, -0.65f), new(-0.14f, 0.15f), new(-0.26f, 0.38f), new(-0.26f, 0.78f), new(-0.38f, 0.78f), new(-0.38f, 0.38f), new(-0.5f, 0.15f));
                Box2(3, Cream, -0.47f, -0.17f, -0.35f, 0f);
                for (int i = 0; i < 10; i++) { int row = i < 4 ? 0 : i < 7 ? 1 : i < 9 ? 2 : 3; Blob(3 + i % 2, i % 3 == 0 ? Must * 1.8f : Must * 1.4f, 0.12f + 0.16f * (i - new[] { 0, 4, 7, 9 }[row]) + row * 0.08f, -0.2f - row * 0.15f, 0.11f); }
                Blob(5, green, 0.4f, 0.02f, 0.13f, 0.6f);
                break;
            case 3:
                Box2(1, green, -0.96f, 0.96f, -0.96f, -0.55f);
                Flat(2, dark, new(-0.09f, -0.7f), new(0.1f, -0.7f), new(0.05f, 0.05f), new(-0.04f, 0.05f));
                foreach (var (x, y, r) in new[] { (-0.28f, 0.12f, 0.3f), (0.28f, 0.18f, 0.28f), (0f, 0.42f, 0.34f) }) Blob(3, green * (0.8f + y * 0.5f), x, y, r);
                break;
            case 4:
                Flat(1, Rust, new(0f, -0.5f), new(0.45f, -0.35f), new(0.3f, -0.05f), new(0.65f, 0.2f), new(0.28f, 0.3f), new(0f, 0.7f), new(-0.28f, 0.3f), new(-0.65f, 0.2f), new(-0.3f, -0.05f), new(-0.45f, -0.35f));
                Flat(2, dark, new(-0.03f, -0.85f), new(0.03f, -0.85f), new(0.015f, 0.55f), new(-0.015f, 0.55f));
                break;
            default:
                Flat(1, mid * 1.2f, new(-0.8f, -0.2f), new(-0.12f, 0.55f), new(0.12f, 0.55f), new(0.85f, -0.2f));
                Flat(2, Cream, new(-0.3f, 0.35f), new(-0.12f, 0.55f), new(0.12f, 0.55f), new(0.32f, 0.33f), new(0.12f, 0.4f), new(0f, 0.28f), new(-0.13f, 0.4f));
                for (int i = 0; i < 6; i++)
                {
                    float x = -0.95f + i * 0.32f, y = -0.35f - 0.12f * (i * 2 % 3);
                    Box2(3, i % 2 == 0 ? mid : mid * 0.85f, x, Mathf.Min(x + 0.29f, 0.96f), -0.96f, y);
                    Flat(4, dark * (1f + 0.15f * (i % 3)), new(x - 0.01f, y), new(Mathf.Min(x + 0.31f, 0.96f), y), new(x + 0.24f, y + 0.16f), new(x + 0.06f, y + 0.16f));
                    Box2(5, Mustard * 1.2f, x + 0.1f, x + 0.17f, y - 0.25f, y - 0.12f);
                }
                break;
        }
    }
}
