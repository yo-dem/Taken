using System.Collections.Generic;
using Godot;

namespace Taken.Game;

/// <summary>
/// What someone left on the roof (Alley.Roof.cs), each corner for something: the kitten's bed, looking out at the town; a
/// telescope beside it; a settle of pallets by the chimney; the chair and its crate on a rug under the pergola; a ladder up to
/// the grapes; a trough of tomatoes, a stand of small plants; a lemon tree; washing over the stairwell.
/// </summary>
public partial class Alley
{
    private static readonly Vector3 RoofBed = new(1.95f, RoofHigh + 0.042f, -5.5f); // (in the first lane's space) where the level begins, asleep

    private static readonly Color Clay = new(0.7f, 0.39f, 0.28f), Foliage = new(0.34f, 0.5f, 0.3f), Earth = new(0.14f, 0.1f, 0.08f),
        Red_ = new(0.78f, 0.3f, 0.24f), Blue_ = new(0.4f, 0.48f, 0.66f);

    private void RoofThings(Pieces p, Node3D ground)
    {
        const float H = RoofHigh;
        var random = new RandomNumberGenerator { Seed = 83 };
        Pieces own = new(), lines = new();
        // Each large thing in pieces of its own: it vanishes but for a few lines when it hides the cat.
        void Stands(Vector3 min, Vector3 size, Color colour, bool climb = false)
        {
            var body = Solid(min, size);
            if (climb) body.RemoveMeta(CatController.NoClimb);
            Vanishes(_roof, own, lines, body, size, colour);
            (own, lines) = (new Pieces(), new Pieces());
        }

        Bed(ground, RoofBed with { Y = 0f });
        var bowl = new Bowl { Name = "Bowl", Position = new Vector3(1.5f, 0f, -5.72f), Clay = Plain(Rust), Dark = Plain(Rust * 0.5f), White = Plain(new Color(0.96f, 0.95f, 0.9f)) };
        ground.AddChild(bowl);
        _bowls.Add(bowl);
        // A rug under the chair and its crate.
        Rug(p, new Vector3(2.3f, H, -2.95f), new Vector2(1.35f, 1.5f), [Rust, Cream, Slate, Mustard]);
        _mats.Add((_first.GlobalTransform * new Transform3D(Basis.Identity, new Vector3(2.3f, H, -2.95f)), new Vector2(0.68f, 0.79f), 0.003f));

        // The settle: two pallets, a mattress, cushions against the parapet, a blanket over its end. One sleeps on it too.
        const float X0 = 2.94f, Z0 = -5.92f, Z1 = -4.46f, Seat = 0.34f;
        float long_ = Z1 - Z0, deep = CellarRight - X0;
        for (int k = 0; k < 2; k++)
        {
            float y = H + k * 0.13f;
            for (int i = 0; i < 3; i++) own.Box(new Vector3(X0 + 0.05f + i * (deep - 0.1f) / 2f, y + 0.045f, (Z0 + Z1) / 2f), new Vector3(0.09f, 0.09f, long_), Oak * (0.75f + 0.07f * i));
            for (int i = 0; i < 9; i++) own.Box(new Vector3((X0 + CellarRight) / 2f, y + 0.108f, Z0 + 0.06f + i * (long_ - 0.12f) / 8f), new Vector3(deep, 0.022f, 0.115f), Oak * (0.95f + 0.09f * (i * 5 % 4)));
        }
        own.Box(new Vector3((X0 + CellarRight) / 2f + 0.02f, H + 0.3f, (Z0 + Z1) / 2f), new Vector3(deep - 0.06f, 0.078f, long_ - 0.04f), Slate * 0.95f);
        foreach (var (z, turn, colour) in new[] { (-5.6f, 4f, Rust * 1.05f), (-5.17f, -6f, Cream), (-4.76f, 3f, Mustard) })
            Pillow(own, new Vector3(CellarRight - 0.1f, H + Seat + 0.15f, z), new Vector3(0.1f, 0.3f, 0.36f), new Vector3(turn, 0f, -14f), colour);
        // (The blanket lies in folds over the corner, down to the floor's side.)
        own.Box(new Vector3(X0 + 0.27f, H + Seat + 0.002f, Z1 - 0.17f), new Vector3(0.6f, 0.006f, 0.32f), OldTeal * 0.9f, new Vector3(0f, 3f, 0f));
        own.Box(new Vector3(X0 - 0.012f, H + 0.24f, Z1 - 0.17f), new Vector3(0.008f, 0.21f, 0.32f), OldTeal * 0.9f, new Vector3(3f, 0f, -2f));
        for (int i = 0; i < 12; i++) own.Box(new Vector3(X0 - 0.017f, H + 0.12f, Z1 - 0.31f + i * 0.026f), new Vector3(0.004f, 0.04f, 0.007f), Cream);
        Edges(lines, new Vector3(X0, H, Z0), new Vector3(deep, Seat, long_), Oak);
        Stands(new Vector3(X0, H, Z0), new Vector3(deep, Seat, long_), Oak, climb: true);
        Solid(new Vector3(CellarRight - 0.2f, H + Seat, Z0), new Vector3(0.2f, 0.2f, long_));
        _cushions.Add(_first.ToGlobal(new Vector3(X0 + 0.24f, H + Seat, -5.2f)));

        // The telescope, on three legs, aimed out over the town.
        var eye = new Vector3(0.6f, H + 0.74f, -5.98f);
        var aim = new Vector3(0.34f, 0.16f, -1f).Normalized();
        for (int i = 0; i < 3; i++)
        {
            var foot = eye with { Y = H } + new Vector3(0f, 0f, 0.23f).Rotated(Vector3.Up, 0.5f + i * Mathf.Tau / 3f);
            own.Rod(foot, eye + Vector3.Down * 0.06f, 0.011f, Oak * 1.1f, 6, 0.014f);
            own.Rod(foot, foot.Lerp(eye, 0.08f), 0.013f, Brass, 6);
            lines.Rod(foot, eye, Line, Brass, 4);
            own.Rod(foot.Lerp(eye, 0.42f), (eye with { Y = H }).Lerp(eye, 0.42f), 0.004f, Brass, 4);
        }
        own.Turned(At(eye + Vector3.Down * 0.09f), [new(0.03f, 0f), new(0.034f, 0.03f), new(0.014f, 0.07f)], 9, Brass);
        var tube = new Transform3D(Pieces.Upright(aim), eye - aim * 0.24f);
        own.Turned(tube, [new(0.018f, -0.07f), new(0.022f, -0.06f), new(0.016f, -0.04f), new(0.016f, 0.02f)], 10, Iron);
        own.Turned(tube, [new(0.024f, 0f), new(0.024f, 0.16f)], 12, Brass);
        own.Turned(tube, [new(0.031f, 0.15f), new(0.031f, 0.46f)], 12, Slate * 0.8f);
        foreach (float at in new[] { 0.15f, 0.3f, 0.45f }) own.Turned(tube, [new(0.034f, at), new(0.034f, at + 0.014f)], 12, Brass * 1.1f);
        own.Turned(tube, [new(0.039f, 0.46f), new(0.041f, 0.54f), new(0.036f, 0.54f), new(0.034f, 0.5f)], 12, Brass);
        lines.Rod(eye - aim * 0.3f, eye + aim * 0.3f, Line, Brass, 4);
        // (One goes between its legs.)
        for (int i = 0; i < 3; i++) Post((eye with { Y = H }) + new Vector3(0f, 0f, 0.205f).Rotated(Vector3.Up, 0.5f + i * Mathf.Tau / 3f) - Vector3.Up * 0.02f, 0.045f, 0.4f);
        Stands(new Vector3(eye.X - 0.17f, H + 0.32f, eye.Z - 0.17f), new Vector3(0.34f, 0.56f, 0.34f), Brass);

        // The lemon tree, in the corner past the stairwell.
        var pot = new Vector3(CellarLeft + 0.216f, H, CellarBack + 0.216f); // right in the corner: no slot behind it
        own.Turned(At(pot), [new(0.15f, 0f), new(0.2f, 0.25f), new(0.215f, 0.25f), new(0.215f, 0.3f), new(0.18f, 0.3f), new(0.175f, 0.27f)], 12, Clay);
        own.Disc(pot + Vector3.Up * 0.272f, Vector3.Up, 0.177f, 0.01f, Earth, 12);
        own.Turned(At(pot), [new(0.19f, 0.14f), new(0.198f, 0.15f), new(0.2f, 0.17f), new(0.19f, 0.18f)], 12, Clay * 1.15f, ends: false);
        var crown = pot + new Vector3(0.03f, 0.95f, 0.02f);
        own.Bent(0.016f, Oak * 0.8f, pot + Vector3.Up * 0.26f, pot + new Vector3(0.02f, 0.5f, 0f), pot + new Vector3(0f, 0.7f, 0.02f), crown);
        foreach (float t in new[] { 0.3f, 2.2f, 4.1f }) own.Rod(pot + new Vector3(0f, 0.7f, 0.02f), crown + new Vector3(0.17f, 0.02f, 0f).Rotated(Vector3.Up, t), 0.009f, Oak * 0.8f, 5, 0.004f);
        Leaves(own, random, crown, new Vector3(0.27f, 0.26f, 0.25f), 150, 0.075f, [Foliage * 0.85f, Foliage, new(0.42f, 0.56f, 0.32f)]);
        for (int i = 0; i < 11; i++)
        {
            var lemon = crown + new Vector3(0.25f, 0f, 0f).Rotated(Vector3.Up, i * 2.4f) + Vector3.Up * (0.13f - 0.034f * (i * 7 % 11));
            own.Turned(At(lemon), [new(0.004f, -0.032f), new(0.017f, -0.018f), new(0.021f, 0f), new(0.015f, 0.018f), new(0.004f, 0.026f)], 7, new Color(0.9f, 0.75f, 0.28f));
        }
        Rounds(lines, At(pot), Foliage, 4, new(0.16f, 0f), new(0.2f, 0.3f));
        Rounds(lines, At(crown), Foliage, 0, new Vector2(0.27f, 0f));
        Vector3 potMin = pot - new Vector3(0.215f, 0f, 0.215f), potSize = new(0.43f, 1.2f, 0.43f);
        var potBody = Solids(potMin, potSize, (pot + new Vector3(-0.03f, 0.3f, -0.03f), new Vector3(0.06f, 0.7f, 0.06f)));
        Rounded(potBody, pot + Vector3.Up * 0.15f, 0.205f, 0.3f);
        Vanishes(_roof, own, lines, potBody, potSize, Foliage);
        (own, lines) = (new Pieces(), new Pieces());

        // A trough of tomatoes and salad by the parapet, their canes tied at the top.
        const float T0 = -4.18f, T1 = -2.08f, Tx = 3.34f, Deep = 0.22f;
        var soil = new Vector3((Tx + CellarRight) / 2f, H + Deep - 0.03f, (T0 + T1) / 2f);
        own.Box(soil, new Vector3(CellarRight - Tx - 0.02f, 0.02f, T1 - T0 - 0.02f), Earth);
        for (int k = 0; k < 2; k++) own.Box(new Vector3(Tx + 0.011f, H + 0.055f + k * 0.11f, soil.Z), new Vector3(0.022f, 0.1f, T1 - T0), Oak * (1f + 0.12f * k));
        foreach (float z in new[] { T0 + 0.011f, T1 - 0.011f }) own.Box(new Vector3(soil.X, H + Deep / 2f, z), new Vector3(CellarRight - Tx, Deep, 0.022f), Oak * 0.9f);
        for (int i = 0; i < 4; i++) own.Box(new Vector3(Tx - 0.008f, H + Deep / 2f, T0 + 0.05f + i * (T1 - T0 - 0.1f) / 3f), new Vector3(0.016f, Deep, 0.05f), Oak * 0.75f);
        for (int i = 0; i < 4; i++)
        {
            float z = T0 + 0.22f + i * 0.33f, high = 0.62f + 0.08f * (i * 3 % 4) / 3f;
            var foot = new Vector3(soil.X + 0.02f, H + Deep - 0.02f, z);
            foreach (float s in new[] { -1f, 1f }) own.Rod(foot + new Vector3(0f, 0f, s * 0.08f), foot + new Vector3(0f, high, s * -0.012f), 0.005f, Wicker, 5);
            own.Bent(0.006f, Foliage * 0.8f, foot, foot + new Vector3(-0.02f, high * 0.35f, 0.02f), foot + new Vector3(0.015f, high * 0.7f, -0.01f), foot + new Vector3(0f, high * 0.95f, 0f));
            Leaves(own, random, foot + Vector3.Up * high * 0.55f, new Vector3(0.09f, high * 0.4f, 0.11f), 34, 0.06f, [Foliage, Foliage * 0.8f]);
            for (int k = 0; k < 6; k++)
                Ball(own, foot + new Vector3(-0.075f, high * (0.25f + 0.11f * k), 0.07f * Mathf.Sin(k * 2.4f + i)), k % 4 == 3 ? 0.013f : 0.018f, k % 4 == 3 ? new Color(0.66f, 0.62f, 0.3f) : Red_);
        }
        for (int i = 0; i < 4; i++) // the salad
            for (int k = 0; k < 11; k++)
            {
                var turn = new Vector3(-28f - 5f * (k % 4), k * 137f, 0f);
                var out_ = Basis.FromEuler(turn * Mathf.Pi / 180f) * new Vector3(0f, 0.045f, 0.012f);
                own.Box(new Vector3(soil.X - 0.02f, H + Deep - 0.015f, -2.75f + i * 0.175f) + out_ * (1f - 0.05f * (k % 3)), new Vector3(0.05f, 0.085f, 0.004f), (i % 2 == 0 ? new Color(0.5f, 0.62f, 0.32f) : new Color(0.52f, 0.34f, 0.34f)) * (0.85f + 0.08f * (k % 3)), turn);
            }
        Edges(lines, new Vector3(Tx, H, T0), new Vector3(CellarRight - Tx, Deep, T1 - T0), Oak);
        Stands(new Vector3(Tx, H, T0), new Vector3(CellarRight - Tx, 0.55f, T1 - T0), Oak);
        // A coil of hose after it.
        for (int i = 0; i < 4; i++) p.Ring(At(new Vector3(3.45f + 0.006f * (i % 2), H + 0.013f + i * 0.021f, -1.86f)), 0.1f - 0.006f * (i % 2), 0.012f, 0.012f, 18, new Color(0.36f, 0.5f, 0.42f), 6);
        p.Bent(0.011f, new Color(0.36f, 0.5f, 0.42f), new(3.35f, H + 0.075f, -1.86f), new(3.33f, H + 0.05f, -1.78f), new(3.34f, H + 0.012f, -1.7f), new(3.4f, H + 0.012f, -1.63f));
        Solid(new Vector3(3.32f, H, T1), new Vector3(CellarRight - 3.32f, 0.13f, 0.36f));

        // A stand of three steps for the small plants, by the lane's side; the watering can on the lowest.
        const float S0 = 2.36f, S1 = CellarRight, Front = CellarFront;
        for (int k = 0; k < 3; k++)
        {
            float y = H + 0.2f + 0.2f * k, z = Front - 0.41f + 0.165f * k;
            foreach (float s in new[] { -0.04f, 0.04f }) own.Box(new Vector3((S0 + S1) / 2f, y - 0.01f, z + s), new Vector3(S1 - S0 - 0.02f, 0.02f, 0.072f), Oak * (1.05f + (s > 0f ? 0.12f : 0f)));
            for (int i = 0; i < 3; i++) own.Box(new Vector3(S0 + 0.05f + i * (S1 - S0 - 0.1f) / 2f, (H + y - 0.02f) / 2f, z), new Vector3(0.035f, y - 0.02f - H, 0.035f), Oak * 0.8f);
            for (int i = 0; i < 6; i++)
                if (k > 0 || i > 1) Pot(own, random, new Vector3(S0 + 0.12f + i * 0.2f + random.RandfRange(-0.02f, 0.02f), y, z), (i * 3 + k * 2) % 5);
        }
        // Slats close it below: nothing rolls in under there.
        foreach (float y in new[] { 0.045f, 0.12f })
        {
            own.Box(new Vector3((S0 + S1) / 2f, H + y, Front - 0.435f), new Vector3(S1 - S0 - 0.03f, 0.062f, 0.014f), Oak * 0.9f);
            own.Box(new Vector3(S0 + 0.022f, H + y, Front - 0.22f), new Vector3(0.014f, 0.062f, 0.41f), Oak * 0.82f);
        }
        WateringCan(own, new Vector3(S0 + 0.2f, H + 0.2f, Front - 0.41f));
        foreach (int k in new[] { 0, 1, 2 }) Edges(lines, new Vector3(S0, H, Front - 0.49f + 0.165f * k), new Vector3(S1 - S0, 0.2f + 0.2f * k, 0.16f), Oak);
        Stands(new Vector3(S0, H, Front - 0.46f), new Vector3(S1 - S0, 0.75f, 0.46f), Oak);

        // The ladder against the pergola, a basket half full of grapes at its foot.
        Ladder(p, new Vector3(1.68f, H, -1.3f), new Vector3(1.68f, H + 1.68f, -1.765f), 0.32f, 7);
        Basket(p, new Vector3(2.0f, H, -1.32f), 0.12f, 0.15f);
        for (int i = 0; i < 26; i++) Ball(p, new Vector3(2.0f, H + 0.135f + 0.012f * (i % 3), -1.32f) + new Vector3(0.022f * Mathf.Sqrt(i), 0f, 0f).Rotated(Vector3.Up, i * 2.4f), 0.018f, i % 3 == 0 ? Must * 1.8f : Must * 1.4f);
        Solid(new Vector3(1.5f, H, -1.46f), new Vector3(0.63f, 0.3f, 0.28f));

        // Lanterns of paper under the beams, one on the crate; a chime of pipes at the corner; bulbs along the lane's side.
        foreach (var (x, y, z, colour) in new[] { (1.75f, 1.06f, -3.98f, new Color(0.8f, 0.36f, 0.13f)), (3.0f, 1.0f, -2.32f, new Color(0.78f, 0.24f, 0.1f)), (1.62f, 0.98f, -2.33f, new Color(0.82f, 0.45f, 0.18f)) })
        {
            Paper(p, new Vector3(x, H + y, z), colour);
            p.Rod(new Vector3(x, H + y + 0.35f, z), new Vector3(x, H + 1.6f, z), 0.002f, Iron, 3);
        }
        var chime = new Node3D { Position = new Vector3(1.15f, H + 1.5f, -4.52f) };
        _roof.AddChild(chime);
        var pipes = new Pieces();
        pipes.Rod(Vector3.Zero, Vector3.Down * 0.14f, 0.002f, Iron, 3);
        pipes.Disc(Vector3.Down * 0.14f, Vector3.Up, 0.05f, 0.012f, Oak, 9);
        for (int i = 0; i < 6; i++)
        {
            var from = new Vector3(0.04f, -0.15f, 0f).Rotated(Vector3.Up, i * Mathf.Tau / 6f);
            pipes.Rod(from, from + Vector3.Down * 0.04f, 0.001f, Iron, 3);
            pipes.Rod(from + Vector3.Down * 0.04f, from + Vector3.Down * (0.13f + 0.02f * i), 0.0065f, Brass * 1.1f, 6);
        }
        pipes.Rod(Vector3.Down * 0.14f, Vector3.Down * 0.33f, 0.001f, Iron, 3);
        pipes.Box(Vector3.Down * 0.36f, new Vector3(0.045f, 0.06f, 0.004f), Rust, new Vector3(0f, 30f, 45f));
        pipes.Into(chime, Plain).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;

        Vector3 pole = new(0.35f, H + 1.73f, CellarFront - 0.025f), far = new(CellarRight + OuterWall - 0.02f, H + 1.5f, CellarFront + OuterWall - 0.02f); // (at the outer corner: the cat walks round it)
        p.Rod(far with { Y = H + ParapetHigh }, far + Vector3.Up * 0.03f, 0.016f, Iron * 1.2f);
        Night.Bulbs(_roof, pole, far, 13, 0.16f);
        Wire(p, pole + Vector3.Up * 0.03f, far + Vector3.Up * 0.03f, 0.16f, 0.003f);

        // Washing over the stairwell, from the pole in the corner to one by the lane.
        ulong above = _above.State;
        _above.Seed = 12;
        Vector3 a = new(-0.6f, H + 1.68f, -6.2f), b = new(-0.6f, H + 1.62f, CellarFront - 0.025f);
        p.Rod(b with { Y = H }, b + Vector3.Up * 0.04f, 0.018f, Iron * 1.2f);
        Vector3 On(float t) => a.Lerp(b, t) + Vector3.Down * 0.12f * 4f * t * (1f - t);
        Wire(p, a, b, 0.12f, 0.005f);
        foreach (var (t, what, cloth, trim) in new[] { (0.3f, "sheet", Cream, Blue_), (0.44f, "towel", Rust * 1.2f, Cream), (0.56f, "towel", Mustard, Slate), (0.7f, "trousers", Blue_, Cream) })
        {
            var thing = new Node3D { Position = On(t), RotationDegrees = new Vector3(0f, 90f, 0f) };
            _roof.AddChild(thing);
            Cloth(thing, what, cloth, trim);
            Swings(thing, Vector3.Right, 6f, 1f);
        }
        Swings(chime, new Vector3(0.6f, 0f, 0.8f), 7f, 1.5f);
        _above.State = above;
    }

    /// <summary>The kitten's own bed: a cushion of patches, a low rim of wicker round one side (free before it: out over the town is where one goes first).</summary>
    private void Bed(Node3D into, Vector3 at)
    {
        const float R = 0.24f, Top = 0.0425f;
        Cushion(into, at, R);
        var p = new Pieces();
        // Patches, sewn together in a ring; one round in the middle.
        Color[] cloths = [Rust * 1.1f, Cream, Slate, Mustard, OldTeal, Sheet_];
        for (int i = 0; i < 12; i++)
        {
            Vector3 On(float r, float turn) => at + new Vector3(0f, Top, r).Rotated(Vector3.Up, (i + turn) * Mathf.Tau / 12f);
            var ring = new[] { On(0.085f, 0f), On(0.085f, 1f), On(0.215f, 1f), On(0.215f, 0f) };
            p.Loft([ring, System.Array.ConvertAll(ring, v => v + Vector3.Up * 0.0025f)], cloths[(i * 5 + i / 6) % cloths.Length]);
        }
        p.Disc(at + Vector3.Up * (Top + 0.0015f), Vector3.Up, 0.084f, 0.003f, Cream, 12);
        // The rim: osiers woven round uprights, from one side of the bed to the other.
        const float Rim = 0.3f, From = 38f, To = 172f, High = 0.105f;
        for (int k = 0; k < 7; k++) p.Ring(At(at + Vector3.Up * (0.008f + k * High / 7f)), Rim + 0.004f * (k % 2), 0.008f, 0.0085f, 24, Wicker * (k % 2 == 0 ? 0.95f : 0.8f), 5, From, To);
        p.Ring(At(at + Vector3.Up * High), Rim, 0.013f, 0.011f, 24, Wicker * 1.1f, 6, From - 4f, To + 4f);
        for (int i = 0; i <= 12; i++)
        {
            var up = at + new Vector3(0f, 0f, Rim).Rotated(Vector3.Up, Mathf.DegToRad(Mathf.Lerp(From, To, i / 12f)));
            p.Rod(up, up + Vector3.Up * High, 0.011f, Wicker * 0.7f, 5);
        }
        p.Into(into, Plain);

        void Low(Vector3 middle, Vector3 size, float yaw)
        {
            var body = new StaticBody3D { Position = middle + Vector3.Up * size.Y / 2f, RotationDegrees = new Vector3(0f, yaw, 0f) };
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
            body.SetMeta(CatController.NoClimb, true);
            into.AddChild(body);
            _legs.Add(body);
        }
        for (int i = 0; i < 6; i++)
        {
            float yaw = Mathf.Lerp(From, To, (i + 0.5f) / 6f);
            Low(at + new Vector3(0f, 0f, Rim).Rotated(Vector3.Up, Mathf.DegToRad(yaw)), new Vector3(0.15f, 0.14f, 0.03f), yaw);
        }
    }

    // ---- What roof and cellar are dressed with ----

    private static void Ball(Pieces p, Vector3 at, float r, Color colour) =>
        p.Turned(At(at), [new(r * 0.3f, -r * 0.95f), new(r * 0.85f, -r * 0.5f), new(r, 0f), new(r * 0.85f, r * 0.5f), new(r * 0.3f, r * 0.95f)], 8, colour);

    /// <summary>A cushion plumped up, its corners flat.</summary>
    private static void Pillow(Pieces p, Vector3 at, Vector3 size, Vector3 turn, Color colour)
    {
        var frame = new Transform3D(Basis.FromEuler(turn * Mathf.Pi / 180f), at);
        var rings = new List<Vector3[]>();
        foreach (var (x, wide) in new[] { (-0.5f, 0.42f), (-0.36f, 0.72f), (-0.14f, 0.95f), (0f, 1f), (0.14f, 0.95f), (0.36f, 0.72f), (0.5f, 0.42f) })
        {
            float y = size.Y * wide / 2f, z = size.Z * wide / 2f, cut = 0.8f;
            rings.Add([frame * new Vector3(x * size.X, -y, -z * cut), frame * new Vector3(x * size.X, -y * cut, -z), frame * new Vector3(x * size.X, y * cut, -z), frame * new Vector3(x * size.X, y, -z * cut),
                frame * new Vector3(x * size.X, y, z * cut), frame * new Vector3(x * size.X, y * cut, z), frame * new Vector3(x * size.X, -y * cut, z), frame * new Vector3(x * size.X, -y, z * cut)]);
        }
        p.Loft(rings, colour);
    }

    /// <summary>Folded leaves all through a round space, thickest toward its outside.</summary>
    private static void Leaves(Pieces p, RandomNumberGenerator random, Vector3 at, Vector3 reach, int count, float size, Color[] colours)
    {
        for (int i = 0; i < count; i++)
        {
            float lift = random.RandfRange(-1f, 1f), round = random.Randf() * Mathf.Tau, flat = Mathf.Sqrt(1f - lift * lift);
            var way = new Vector3(flat * Mathf.Cos(round), lift, flat * Mathf.Sin(round));
            var frame = new Transform3D(new Basis(Vector3.Up, random.Randf() * Mathf.Tau) * new Basis(Vector3.Right, random.RandfRange(-0.3f, 1.1f)), at + way * reach * Mathf.Pow(random.Randf(), 0.4f));
            float l = size * random.RandfRange(0.7f, 1.2f), w = l * 0.24f;
            // Two halves, folded along the middle; each from both sides.
            Vector3 stem = frame * Vector3.Zero, tip = frame * new Vector3(0f, -l * 0.12f, l);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 side = frame * new Vector3(s * w, l * 0.1f, l * 0.45f), under = frame.Basis.Y * 0.0012f;
                p.Loft([[stem, side, tip], [stem - under, side - under, tip - under]], colours[i % colours.Length]);
            }
        }
    }

    /// <summary>A small plant in its pot, only to look at.</summary>
    private static void Pot(Pieces p, RandomNumberGenerator random, Vector3 at, int kind, float s = 1f)
    {
        float r = 0.05f * s, h = 0.085f * s;
        var clay = kind switch { 1 => Blue_, 3 => Cream * 0.9f, _ => Clay * random.RandfRange(0.9f, 1.12f) };
        p.Turned(At(at), [new(r * 0.72f, 0f), new(r * 0.95f, h * 0.76f), new(r * 1.1f, h * 0.78f), new(r * 1.1f, h), new(r * 0.92f, h), new(r * 0.9f, h * 0.88f)], 9, clay);
        var crown = at + Vector3.Up * h * 0.92f;
        p.Disc(crown, Vector3.Up, r * 0.9f, 0.004f, Earth, 9);
        switch (kind)
        {
            case 0: // a bush of herbs
                Leaves(p, random, crown + Vector3.Up * 0.05f * s, new Vector3(0.05f, 0.045f, 0.05f) * s, 34, 0.034f * s, [Foliage, Foliage * 0.8f]);
                break;
            case 1: // blades
                for (int i = 0; i < 11; i++)
                {
                    var tip = new Vector3(0.02f + 0.006f * i, 0.16f - 0.007f * i, 0f).Rotated(Vector3.Up, i * 2.4f) * s;
                    p.Rod(crown, crown + tip, 0.0065f * s, i % 2 == 0 ? new Color(0.4f, 0.56f, 0.46f) : new Color(0.32f, 0.48f, 0.4f), 4, 0.001f);
                }
                break;
            case 2: // flowers on stems
                for (int i = 0; i < 7; i++)
                {
                    var head = crown + new Vector3(0.012f + 0.008f * i, 0.12f - 0.008f * i, 0f).Rotated(Vector3.Up, i * 2.4f) * s;
                    p.Rod(crown, head, 0.0025f * s, Foliage * 0.8f, 4);
                    p.Turned(At(head), [new(0.004f * s, 0f), new(0.017f * s, 0.008f * s), new(0.011f * s, 0.014f * s)], 6, i % 3 == 0 ? Cream : new Color(0.84f, 0.44f, 0.42f));
                }
                Leaves(p, random, crown + Vector3.Up * 0.025f * s, new Vector3(0.05f, 0.02f, 0.05f) * s, 18, 0.036f * s, [Foliage]);
                break;
            case 3: // a cactus, with a flower
                p.Turned(At(crown), [new(0.022f * s, 0f), new(0.033f * s, 0.03f * s), new(0.031f * s, 0.08f * s), new(0.012f * s, 0.105f * s)], 8, new Color(0.36f, 0.52f, 0.4f));
                p.Bent(0.012f * s, new Color(0.36f, 0.52f, 0.4f), crown + Vector3.Up * 0.05f * s, crown + new Vector3(0.05f, 0.055f, 0f) * s, crown + new Vector3(0.055f, 0.09f, 0f) * s);
                p.Turned(At(crown + Vector3.Up * 0.103f * s), [new(0.004f, 0f), new(0.014f * s, 0.012f * s)], 6, new Color(0.88f, 0.5f, 0.5f));
                break;
            default: // hanging down over the edge
                for (int i = 0; i < 7; i++)
                {
                    float turn = i * 0.9f - 0.4f, long_ = (0.09f + 0.022f * (i * 3 % 4)) * s;
                    Vector3 V(float x, float y) => crown + new Vector3(x * s, y, 0f).Rotated(Vector3.Up, turn);
                    var over = new[] { V(0f, 0f), V(0.04f, 0.024f * s), V(0.066f, -0.01f), V(0.07f, -Mathf.Min(long_, 0.07f * s)) };
                    p.Bent(0.0022f, Foliage * 0.8f, over);
                    for (int k = 1; k < 4; k++) Leaves(p, random, over[k], Vector3.One * 0.014f * s, 4, 0.03f * s, [Foliage * 1.1f, Foliage * 0.9f]);
                }
                break;
        }
    }

    private static void WateringCan(Pieces p, Vector3 at)
    {
        var tin = OldTeal * 0.95f;
        p.Turned(At(at), [new(0.058f, 0f), new(0.06f, 0.1f), new(0.05f, 0.108f), new(0.042f, 0.1f)], 11, tin);
        p.Rod(at + new Vector3(-0.05f, 0.025f, 0f), at + new Vector3(-0.155f, 0.125f, 0f), 0.013f, tin * 0.9f, 7, 0.008f);
        p.Turned(new Transform3D(Pieces.Upright(new Vector3(-1f, 0.9f, 0f)), at + new Vector3(-0.15f, 0.12f, 0f)), [new(0.008f, 0f), new(0.024f, 0.022f), new(0.022f, 0.027f)], 9, Brass);
        p.Bent(0.0055f, tin * 0.85f, at + new Vector3(0.058f, 0.03f, 0f), at + new Vector3(0.105f, 0.06f, 0f), at + new Vector3(0.09f, 0.13f, 0f), at + new Vector3(0.02f, 0.155f, 0f), at + new Vector3(-0.035f, 0.11f, 0f));
    }

    /// <summary>A round basket of wicker with a handle over it.</summary>
    private static void Basket(Pieces p, Vector3 at, float r, float high)
    {
        p.Turned(At(at), [new(r * 0.75f, 0f), new(r, high * 0.6f), new(r, high), new(r * 0.93f, high), new(r * 0.9f, high * 0.7f)], 12, Wicker * 0.85f);
        for (int k = 0; k < 5; k++) p.Ring(At(at + Vector3.Up * (0.012f + k * high / 5f)), Mathf.Lerp(r * 0.79f, r * 1.01f, Mathf.Min(1f, k / 3f)), 0.005f, 0.007f, 14, Wicker * (k % 2 == 0 ? 1.05f : 0.92f), 4);
        p.Ring(new Transform3D(Pieces.Upright(Vector3.Back), at + Vector3.Up * high), r, 0.006f, 0.008f, 18, Wicker, 5, 90f, 270f);
    }

    private static void Ladder(Pieces p, Vector3 foot, Vector3 top, float wide, int rungs)
    {
        var across = (top - foot).Cross(Vector3.Up).Normalized() * wide / 2f;
        foreach (float s in new[] { -1f, 1f }) p.Rod(foot + across * s, top + across * s * 0.82f, 0.018f, Oak * 1.05f, 6, 0.015f);
        for (int i = 0; i < rungs; i++)
        {
            float t = (i + 0.7f) / (rungs + 0.4f);
            var at = foot.Lerp(top, t);
            float w = Mathf.Lerp(1f, 0.82f, t);
            p.Rod(at - across * w, at + across * w, 0.011f, i == 2 ? Oak * 1.35f : Oak * 0.85f); // (one of them mended)
        }
    }

    /// <summary>A woven rug in stripes, a fringe at its two ends.</summary>
    private static void Rug(Pieces p, Vector3 at, Vector2 size, Color[] stripes)
    {
        const float T = 0.003f;
        float[] widths = [3f, 1f, 1f, 2f, 1f, 4f, 1f, 2f, 1f, 1f, 3f];
        float z = -size.Y / 2f;
        for (int i = 0; i < widths.Length; i++)
        {
            float w = widths[i] / 20f * size.Y;
            p.Box(at + new Vector3(0f, T / 2f, z + w / 2f), new Vector3(size.X, T, w), stripes[(i < 6 ? i : 10 - i) % stripes.Length] * 0.85f);
            z += w;
        }
        int threads = (int)(size.X / 0.035f);
        for (int i = 0; i <= threads; i++)
            foreach (float s in new[] { -1f, 1f }) p.Box(at + new Vector3((i / (float)threads - 0.5f) * (size.X - 0.012f), T / 3f, s * (size.Y / 2f + 0.02f)), new Vector3(0.008f, T * 0.6f, 0.045f), Cream * 0.85f, new Vector3(0f, 9f * Mathf.Sin(i * 2.1f), 0f));
    }
}
