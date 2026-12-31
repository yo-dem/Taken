using Godot;
using Taken.Cat;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// Where the level begins: the roof of the wine maker's house, a quiet place under the sky. A pergola with a vine and
/// bulbs in it, the kitten's bed and all that is about it (Alley.RoofThings.cs), the warm light of the cellar coming up the stairwell; on one
/// side the city far off, on the other the lane one is going down to.
/// </summary>
public partial class Alley
{
    private const float ParapetHigh = 0.3f;
    private static readonly Vector3 RoofStarts = new(1.95f, RoofHigh, -4.75f); // (in the first lane's space) between its bed and the pergola: where drive=roof begins

    private Node3D _roof = null!;

    private void Roof()
    {
        const float Left = CellarLeft, Right = CellarRight, Back = CellarBack, Front = CellarFront, W = OuterWall, T = 0.03f;
        _roof = new Node3D { Name = "Roof" };
        _first.AddChild(_roof);
        // The deck, round the stairwell; under it what the cellar has for a ceiling.
        var tiles = Night.Rough(new Color(0.46f, 0.31f, 0.26f), 0.08f, 0.2f, 2.2f, 0.28f, 0.001f);
        tiles.SetShaderParameter("slab", 0.3f);
        _into = _first;
        void Over(float x0, float x1, float z0, float z1)
        {
            Box(new Vector3(x0, RoofHigh - Deck + T, z0), new Vector3(x1 - x0, Deck - T, z1 - z0), tiles);
            Box(new Vector3(x0, RoofHigh - Deck, z0), new Vector3(x1 - x0, T, z1 - z0), Plain(new Color(0.3f, 0.25f, 0.23f)), false);
        }
        Over(StairLeft, Right, Back, Front);
        Over(Left, StairLeft, HoleFront, Front);
        Over(Left, StairLeft, Back, LandingFront);

        // The parapet, a course of stone on it: low enough to jump onto and look out from. What keeps the cat in is unseen, at its outer edge.
        var bricks = Night.Rough(new Color(0.42f, 0.33f, 0.31f), 0.07f, 0.16f, 3f, 0.22f, 0.003f);
        bricks.SetShaderParameter("brick", new Vector2(0.24f, 0.075f));
        bricks.SetShaderParameter("brick_vary", 0.14f);
        const float Cap = 0.04f, Out = 0.02f, Low = ParapetHigh - Cap;
        foreach (var (min, size) in new[]
        {
            (new Vector3(Left - W, RoofHigh, Back - W), new Vector3(Right - Left + 2f * W, 0f, W)),
            (new Vector3(Left - W, RoofHigh, Front), new Vector3(Right - Left + 2f * W, 0f, W)),
            (new Vector3(Left - W, RoofHigh, Back), new Vector3(W, 0f, Front - Back)),
            (new Vector3(Right, RoofHigh, Back), new Vector3(W, 0f, Front - Back)),
        })
        {
            Box(min, size with { Y = Low }, bricks);
            bool wide = size.X > size.Z;
            var over = wide ? new Vector3(Out, 0f, Out) : new Vector3(Out, 0f, -Out); // (the long ones at the corners)
            Box(min - over + Vector3.Up * Low, size + 2f * over + Vector3.Up * Cap, _stones[wide ? 0 : 2], false);
            Box(min + Vector3.Up * Low, size + Vector3.Up * Cap, null);
        }
        StaticBody3D Keep(float x0, float x1, float z0, float z1, float low, float high)
        {
            Vector3 min = new(x0, RoofHigh + low, z0), size = new(x1 - x0, high - low, z1 - z0);
            var body = new StaticBody3D { Position = min + size / 2f };
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
            body.SetMeta(CatController.NoClimb, true);
            _first.AddChild(body);
            _legs.Add(body); // the camera takes no notice of it
            return body;
        }
        Keep(Left - W - 0.2f, Right + W + 0.2f, Back - W - 0.1f, Back - W + 0.02f, 0f, 2f);
        Keep(Left - W - 0.2f, Right + W + 0.2f, Front + W - 0.02f, Front + W + 0.1f, 0f, 2f);
        Keep(Left - W - 0.1f, Left - W + 0.02f, Back - W, Front + W, 0f, 2f);
        Keep(Right + W - 0.02f, Right + W + 0.1f, Back - W, Front + W, 0f, 2f);

        // Beside the house nothing is ever seen from: the view of the cat on the stair must not go out through the wall.
        foreach (var (x0, x1, z0, z1) in new[] { (Left - W - 1.6f, Left - W - 0.1f, Back - W - 1.6f, EndWall), (Right + W + 0.1f, Right + W + 1.6f, Back - W - 1.6f, EndWall), (Left - W, Right + W, Back - W - 1.6f, Back - W - 0.1f) })
            Solid(new Vector3(x0, 0f, z0), new Vector3(x1 - x0, RoofHigh + ParapetHigh, z1 - z0));

        // The rail round the stairwell. (Along the wall's side it is the parapet: walked all along, but at its inner edge something unseen
        // keeps the cat from falling down the stairwell.)
        _rails.Add(Keep(StairLeft - 0.02f, StairLeft + 0.02f, LandingFront - 0.02f, HoleFront + 0.02f, -Deck, 0.55f));
        _rails.Add(Keep(Left, StairLeft + 0.02f, LandingFront - 0.02f, LandingFront + 0.02f, -Deck, 0.9f));
        Keep(Left - 0.005f, Left + 0.02f, LandingFront - 0.02f, HoleFront + 0.02f, ParapetHigh, 0.9f);
        var p = new Pieces();
        const float RailHigh = 0.44f;
        Vector3 a = new(StairLeft + 0.02f, RoofHigh, HoleFront), b = new(StairLeft + 0.02f, RoofHigh, LandingFront - 0.02f), c = new(Left, RoofHigh, LandingFront - 0.02f);
        foreach (var (from, to, posts) in new[] { (a, b, 11), (b, c, 3) })
        {
            p.Rod(from + Vector3.Up * RailHigh, to + Vector3.Up * RailHigh, 0.013f, Iron * 1.2f);
            p.Rod(from + Vector3.Up * 0.1f, to + Vector3.Up * 0.1f, 0.007f, Iron, 5); // (a ball of wool goes under it)
            for (int i = 0; i < posts; i++) p.Rod(from.Lerp(to, i / (float)(posts - (from == a ? 1 : 0))), from.Lerp(to, i / (float)(posts - (from == a ? 1 : 0))) + Vector3.Up * RailHigh, i % 5 == 0 ? 0.012f : 0.007f, Iron, 5);
        }

        _into = _roof;
        Pergola(p);
        Chimney(p);
        // Under the pergola: the chair, a crate for a table with a bottle and a glass on it; a cushion.
        var ground = new Node3D { Position = new Vector3(0f, RoofHigh, 0f) };
        _roof.AddChild(ground);
        Chair(ground, new Vector3(2.75f, 0f, -3.1f), -62f);
        Crate(new Vector3(2.55f, RoofHigh, -2.62f), new Vector3(0.46f, 0.3f, 0.42f));
        Bottle(p, new Vector3(2.88f, RoofHigh + 0.3f, -2.36f), GreenGlass, 1.2f);
        p.Turned(new Transform3D(Basis.Identity, new Vector3(2.76f, RoofHigh + 0.3f, -2.3f)), [new(0.022f, 0f), new(0.022f, 0.004f), new(0.004f, 0.008f), new(0.004f, 0.045f), new(0.022f, 0.06f), new(0.024f, 0.09f)], 9, Glass);
        Solid(new Vector3(2.72f, RoofHigh + 0.3f, -2.42f), new Vector3(0.24f, 0.14f, 0.18f));
        LanternBase(p, new Vector3(2.66f, RoofHigh + 0.3f, -2.5f));
        Night.Panel(_roof, new Vector3(2.66f, RoofHigh + 0.405f, -2.5f), new Vector3(0.05f, 0.09f, 0.05f), Warm, 2.2f);
        RoofThings(p, ground);
        RoofSkirting(p);
        p.Into(_roof, Plain);

        // Pots along the parapet.
        Color red = new(0.92f, 0.42f, 0.38f), white = new(0.93f, 0.9f, 0.82f), blue = new(0.5f, 0.58f, 0.86f);
        foreach (var (x, z, kind, flower) in new[] { (0.08f, -6.16f, 0, red), (1.12f, -6.14f, 2, white), (0.95f, -6.14f, 1, blue), (2.62f, -6.12f, 2, blue), (0.26f, -6.18f, 0, white), (2.18f, -0.96f, 1, red) })
            Potted(_first.ToGlobal(new Vector3(x, RoofHigh, z)), kind, flower);

        Around();
        _into = _cellar;
    }

    /// <summary>Four posts and beams, a vine over them, grapes hanging, bulbs strung through it and on to a pole.</summary>
    private void Pergola(Pieces p)
    {
        const float X0 = 1.15f, X1 = 3.3f, Z0 = -4.35f, Z1 = -1.9f, High = 1.55f, Post = 0.06f;
        var wood = Oak * 1.05f;
        foreach (float x in new[] { X0, X1 })
        {
            foreach (float z in new[] { Z0, Z1 })
            {
                p.Box(new Vector3(x, RoofHigh + High / 2f, z), new Vector3(Post, High, Post), wood * 0.85f);
                var body = new StaticBody3D { Position = new Vector3(x, RoofHigh + High / 2f, z) };
                body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(Post, High, Post) } });
                body.SetMeta(CatController.Leg, true);
                body.SetMeta(CatController.NoClimb, true);
                _roof.AddChild(body);
                _legs.Add(body);
            }
            p.Box(new Vector3(x, RoofHigh + High + 0.035f, (Z0 + Z1) / 2f), new Vector3(0.05f, 0.07f, Z1 - Z0 + 0.4f), wood);
        }
        for (int i = 0; i < 7; i++) p.Box(new Vector3((X0 + X1) / 2f, RoofHigh + High + 0.09f, Mathf.Lerp(Z0 - 0.1f, Z1 + 0.1f, i / 6f)), new Vector3(X1 - X0 + 0.4f, 0.045f, 0.035f), wood * (0.9f + 0.05f * (i % 3)));

        // The vine: up a post and out over the beams; its leaves one mesh, many times.
        var random = new RandomNumberGenerator { Seed = 61 };
        var stem = new Color(0.34f, 0.25f, 0.2f);
        float top = RoofHigh + High + 0.13f;
        p.Bent(0.02f, stem, new Vector3(X1 + 0.07f, RoofHigh, Z0 - 0.06f), new Vector3(X1 + 0.03f, RoofHigh + 0.5f, Z0 - 0.05f), new Vector3(X1 + 0.06f, RoofHigh + 1.05f, Z0 + 0.05f), new Vector3(X1 - 0.02f, top, Z0 + 0.12f));
        var tip = new Vector3(X1 - 0.02f, top, Z0 + 0.12f);
        foreach (var to in new Vector3[] { new(X0 + 0.5f, top, Z0 + 0.5f), new(X0 + 0.9f, top, Z1 - 0.7f), new(X1 - 0.3f, top, Z1 - 0.1f) })
            p.Bent(0.011f, stem, tip, tip.Lerp(to, 0.4f) + new Vector3(0.12f, 0.02f, -0.05f), tip.Lerp(to, 0.7f) + new Vector3(-0.06f, 0f, 0.06f), to);
        Vector3 L(float x, float y, float z) => new(x, y, z);
        var leaf = Folded([L(0f, 0f, 0f), L(-0.045f, 0.012f, 0.015f), L(-0.06f, 0.004f, 0.055f), L(-0.028f, 0.014f, 0.062f), L(0f, -0.006f, 0.105f), L(0.028f, 0.014f, 0.062f), L(0.06f, 0.004f, 0.055f), L(0.045f, 0.012f, 0.015f)]);
        foreach (var (count, colour) in new[] { (90, new Color(0.34f, 0.5f, 0.3f)), (80, new Color(0.44f, 0.56f, 0.32f)), (24, new Color(0.66f, 0.42f, 0.24f)) })
        {
            var many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = leaf, InstanceCount = count };
            for (int i = 0; i < count; i++)
            {
                // Thick over the corner it grows from, thinner the further off: sky between.
                float x = X1 + 0.1f - (X1 - X0 + 0.2f) * Mathf.Pow(random.Randf(), 1.5f), z = Z0 - 0.15f + (Z1 - Z0 + 0.3f) * Mathf.Pow(random.Randf(), 1.25f);
                var turn = Basis.FromEuler(new Vector3(random.RandfRange(-0.2f, 1.1f), random.Randf() * Mathf.Tau, random.RandfRange(-0.4f, 0.4f)));
                many.SetInstanceTransform(i, new Transform3D(turn.Scaled(Vector3.One * random.RandfRange(0.8f, 1.35f)), new Vector3(x, top + random.RandfRange(-0.06f, 0.05f), z)));
            }
            _roof.AddChild(new MultiMeshInstance3D { Multimesh = many, MaterialOverride = Plain(colour), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        foreach (var (x, z) in new[] { (3.05f, -4.05f), (2.7f, -3.95f), (3.1f, -3.4f), (2.45f, -3.45f), (2.9f, -2.75f), (2.1f, -4.1f) })
            for (int i = 0; i < 13; i++)
            {
                int row = i < 5 ? 0 : i < 9 ? 1 : i < 12 ? 2 : 3;
                float r = 0.03f - 0.009f * row;
                p.Turned(new Transform3D(Basis.Identity, new Vector3(x, RoofHigh + High - 0.09f - row * 0.026f, z) + new Vector3(row == 3 ? 0f : r, 0f, 0f).Rotated(Vector3.Up, i * 1.4f)), [new(0.006f, -0.014f), new(0.016f, 0f), new(0.006f, 0.014f)], 6, i % 3 == 0 ? Must * 1.7f : Must * 1.35f);
            }

        // The bulbs: to and fro under the beams, then over to a pole by the lane.
        float under = RoofHigh + High - 0.02f;
        Vector3 pole = new(0.35f, RoofHigh + 1.75f, CellarFront - 0.025f);
        p.Rod(pole with { Y = RoofHigh }, pole, 0.018f, Iron * 1.2f);
        var stand = new StaticBody3D { Position = pole with { Y = RoofHigh + 0.5f } };
        stand.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.04f, 1f, 0.04f) } });
        stand.SetMeta(CatController.Leg, true);
        stand.SetMeta(CatController.NoClimb, true);
        _roof.AddChild(stand);
        _legs.Add(stand);
        void String(Vector3 a, Vector3 b, int bulbs, float sag)
        {
            Night.Bulbs(_roof, a, b, bulbs, sag);
            Vector3 At(float t) => a.Lerp(b, t) + Vector3.Down * (sag * 4f * t * (1f - t) - 0.03f);
            for (int i = 0; i < 8; i++) p.Rod(At(i / 8f), At((i + 1) / 8f), 0.003f, Iron, 3);
        }
        String(new(X0, under, Z0), new(X1, under, Z0 + 0.8f), 9, 0.16f);
        String(new(X1, under, Z0 + 0.8f), new(X0, under, Z0 + 1.6f), 9, 0.16f);
        String(new(X0, under, Z0 + 1.6f), new(X1, under, Z1), 9, 0.16f);
        String(new(X0, under, Z1), pole, 6, 0.14f);
        String(new(X0, under, Z0), new(-0.6f, RoofHigh + 1.7f, -6.2f), 8, 0.2f);
        p.Rod(new Vector3(-0.6f, RoofHigh + ParapetHigh, -6.22f), new Vector3(-0.6f, RoofHigh + 1.72f, -6.22f), 0.018f, Iron * 1.2f);
        foreach (var (at, energy, range) in new[] { (new Vector3(2.2f, RoofHigh + 1.25f, -3.1f), 1.5f, 3.6f), (new Vector3(1.4f, RoofHigh + 1.2f, -5.1f), 0.9f, 2.8f), (new Vector3(0.7f, RoofHigh + 1.3f, -1.4f), 0.6f, 2.4f) })
            _roof.AddChild(new OmniLight3D { Position = at, LightColor = new Color(1f, 0.7f, 0.42f), LightEnergy = energy, OmniRange = range, OmniAttenuation = 1.1f, LightVolumetricFogEnergy = 0.4f });
    }

    /// <summary>The still's chimney, in the corner, with an old aerial on it; a thread of smoke.</summary>
    private void Chimney(Pieces p)
    {
        const float X = 3.24f, Z = CellarBack + 0.02f, High = 0.95f;
        var bricks = Night.Rough(new Color(0.46f, 0.3f, 0.26f), 0.07f, 0.16f, 3f, 0.22f, 0.003f);
        bricks.SetShaderParameter("brick", new Vector2(0.16f, 0.06f));
        bricks.SetShaderParameter("brick_vary", 0.16f);
        Box(new Vector3(X, RoofHigh, Z - 0.02f), new Vector3(CellarRight - X, High, 0.38f), bricks);
        p.Box(new Vector3(X + 0.18f, RoofHigh + High + 0.02f, Z + 0.17f), new Vector3(0.42f, 0.04f, 0.44f), Slate * 0.7f);
        p.Turned(new Transform3D(Basis.Identity, new Vector3(X + 0.18f, RoofHigh + High + 0.04f, Z + 0.17f)), [new(0.07f, 0f), new(0.055f, 0.16f), new(0.07f, 0.18f)], 9, Rust);
        var mast = new Vector3(X + 0.05f, RoofHigh + High, Z + 0.05f);
        p.Rod(mast, mast + Vector3.Up * 1.1f, 0.008f, Steel, 5);
        p.Rod(mast + new Vector3(-0.3f, 1.02f, 0f), mast + new Vector3(0.3f, 1.02f, 0f), 0.005f, Steel, 4);
        for (int i = 0; i < 6; i++) p.Rod(mast + new Vector3(-0.27f + i * 0.108f, 1.02f, -0.16f + 0.014f * i), mast + new Vector3(-0.27f + i * 0.108f, 1.02f, 0.16f - 0.014f * i), 0.0035f, Steel, 4);
        Steam(_first.ToGlobal(new Vector3(X + 0.18f, RoofHigh + High + 0.2f, Z + 0.17f)), 0.05f, 0.3f);
    }

    /// <summary>The cat on the stair or one of its landings: the view goes along with it softly there.</summary>
    private bool OnCellarStair()
    {
        var at = _first.ToLocal(_player.GlobalPosition);
        return at.Y > CellarFloor + 0.01f && at.Y < RoofHigh - 0.01f && at.Z < -1.5f && at.X > CellarLeft && at.X < CellarRight && (at.X > StairRight && at.Z < LandingFront + SlabsRight * Tread || at.Z < CellarBack + FlightWide || at.X < StairLeft);
    }

    // ---- For checking ----

    /// <summary>drive=parapet: right round on the parapet, then the other way (gait=; z= from there beside the stair): CORNER, ROUND, DOWN (off it), HELD.
    /// push=1: beside the stairwell, run and jumped at it from all along: WELL (down it: none).</summary>
    private void WalkParapet()
    {
        _player.View = null;
        const float X0 = CellarLeft - OuterWall / 2f, X1 = CellarRight + OuterWall / 2f, Z0 = CellarBack - OuterWall / 2f, Z1 = CellarFront + OuterWall / 2f, High = RoofHigh + ParapetHigh;
        Vector3[] corners = [new(X0, High, Z0), new(X1, High, Z0), new(X1, High, Z1), new(X0, High, Z1)];
        int leg = 0, dir = 1, done = 0;
        float began = 1f;
        _player.Position = _first.ToGlobal(new Vector3(1.95f, High + 0.01f, Z0));
        if (Shot.Args.ContainsKey("z")) (_player.Position, leg) = (_first.ToGlobal(new Vector3(X0, High + 0.01f, Shot.Number("z", 0f))), 3);
        if (Shot.Args.ContainsKey("push"))
        {
            int n = -1;
            _player.Driver = t =>
            {
                var at = _first.ToLocal(_player.GlobalPosition);
                if ((int)(t / 3f) > n)
                {
                    n = (int)(t / 3f);
                    _player.Position = _first.ToGlobal(new Vector3(X0 - 0.08f, High + 0.01f, Mathf.Lerp(LandingFront - 0.1f, HoleFront + 0.1f, n % 17 / 16f)));
                    _player.Velocity = Vector3.Zero;
                    Life.Heal(Life.Most);
                    GD.Print($"PUSH {n} z={Mathf.Lerp(LandingFront - 0.1f, HoleFront + 0.1f, n % 17 / 16f):0.00}");
                }
                else if (at.X > CellarLeft && at.X < StairLeft && at.Z > LandingFront && at.Z < HoleFront && at.Y < High - 0.05f) GD.Print($"WELL {t:0.0}s at={at:0.00}");
                var on = _first.GlobalBasis * Vector3.Right.Rotated(Vector3.Up, (n % 3 - 1) * 0.6f);
                return (new Vector2(-on.X, on.Z), 3, t % 0.7f < 0.017f);
            };
            return;
        }
        var spot = Vector3.Zero;
        float moved = 1f;
        _player.Driver = t =>
        {
            if (t < 1f || done >= 10) return (Vector2.Zero, 0, false);
            var at = _first.ToLocal(_player.GlobalPosition);
            var off = corners[leg] - at;
            if (at.DistanceTo(spot) > 0.1f) (spot, moved) = (at, t);
            if (at.Y < High - 0.08f) { GD.Print($"DOWN {t:0.0}s at={at:0.00}"); done = 99; }
            else if (new Vector2(off.X, off.Z).Length() < (Shot.Number("gait", 2f) < 3f ? 0.25f : 0.1f)) // (slowly it stops with its nose at the outer edge)
            {
                GD.Print($"CORNER {leg} {t - began:0.0}s at={at:0.00}");
                began = t;
                if (++done == 5) dir = -1;
                if (done is 5 or 10) GD.Print("ROUND");
                leg = (leg + dir + 4) % 4;
            }
            else if (t > moved + 6f) { GD.Print($"HELD {t:0.0}s at={at:0.00} toward {leg}"); done = 99; }
            var w = _first.GlobalBasis * off;
            return (new Vector2(-w.X, w.Z).Normalized(), (int)Shot.Number("gait", 2f), false);
        };
    }

    /// <summary>drive=wake: the beginning, asleep; after four seconds off its bed (way=&lt;degrees&gt; from the view's forward, gait=).</summary>
    private void WakeUp()
    {
        float said = 0f;
        var way = Vector2.Down.Rotated(Mathf.DegToRad(Shot.Number("way", 0f)));
        _player.Driver = t =>
        {
            if (t > said) { said = t + 0.5f; GD.Print($"WAKE {t:0.0}s {_player.Cat.CurrentPose.Name} asleep={_player.Idle.Asleep} at={_first.ToLocal(_player.GlobalPosition):0.00}"); }
            return t is > 4f and < 6.5f ? (way, (int)Shot.Number("gait", 3f), false) : (Vector2.Zero, 0, false);
        };
    }

    /// <summary>
    /// drive=roof: from the beginning down the stair, through the cellar, out under the shutter, and all the way back up
    /// (gait= 2 or 3); says each LEG, THERE or LATE. behind=1: the view comes round behind the cat, as a player has it (with bodylog=1: how evenly it goes). back=&lt;s&gt; turns back for so long, every five seconds.
    /// mad=1 (seed=): any way at all, set down in turn on the roof, the stair and in the cellar: STUCK (held there whichever way it is pushed), OUT.
    /// </summary>
    private void WalkRoof()
    {
        _player.View = null;
        const float First = CellarFloor + SlabsRight * Rise, Second = First + SlabsBack * Rise, Mid = (CellarLeft + StairLeft) / 2f;
        Vector3[] route =
        [
            RoofStarts, new(0.6f, RoofHigh, -4f), new(0.4f, RoofHigh, -1.5f), new(Mid, RoofHigh, -1.25f), new(Mid, Second, CellarBack + 0.33f), new(3.28f, First, CellarBack + 0.33f),
            new(3.28f, 0f, -1.9f), new(2.75f, 0f, -1.8f), new(1.5f, 0f, -2.2f), new(0.8f, 0f, -1.4f), new(0.8f, 0f, 0.6f),
        ];
        Vector2 Way(Vector3 off) { var w = _first.GlobalBasis * off; return new Vector2(-w.X, w.Z).Normalized(); }
        int gait = (int)Shot.Number("gait", 3f);
        if (Shot.Args.ContainsKey("mad"))
        {
            var random = new RandomNumberGenerator { Seed = (ulong)Shot.Number("seed", 1f) };
            Vector3[] places = [RoofStarts, new(Mid, RoofHigh, -1.25f), route[4], route[5], new(3.28f, First / 2f + 0.03f, -3.9f), new(1.4f, CellarFloor, -2f), new(2.5f, CellarFloor, -5f), new(2.6f, RoofHigh, -1.65f), new(0.3f, CellarFloor, -4.5f), new(1.6f, RoofHigh, -6.05f), new(3.42f, RoofHigh, -1.45f), new(3.15f, RoofHigh, -4.38f), new(0.1f, RoofHigh, -6f), new(2.2f, CellarFloor, -1.75f), new(2.35f, CellarFloor, -3.9f), new(-0.4f, CellarFloor, -1.4f), new(3f, CellarFloor + 0.55f, -1.15f), new(3.2f, RoofHigh + 0.36f, -5.2f), new(Mid, (Second + RoofHigh) / 2f + 0.03f, -3.7f)];
            if (Shot.Args.ContainsKey("kerb")) places = [new(0.4f, Pavement, 1.5f), new(1f, 0f, 0.8f), new(0.3f, 0f, 0.6f), new(1.2f, 0f, 1.8f)]; // about the pavement's round end
            float until = 0f, since = 0f, set = 0f;
            var (way, spot, going, place) = (Vector2.Zero, Vector3.Zero, 3, 0);
            _player.Driver = t =>
            {
                var at = _first.ToLocal(_player.GlobalPosition);
                if (at.DistanceTo(spot) > 0.3f) (spot, since) = (at, t);
                // Long about one spot: is it held there? Pushed eight ways, one after the other, it must get away.
                if (t > since + 6f)
                {
                    if (t > since + 18f) { GD.Print($"STUCK {t:0.0}s at={at:0.00}"); set = 0f; }
                    set = Mathf.Max(set, t + 1f);
                    return (Vector2.Up.Rotated(Mathf.Floor((t - since - 6f) / 1.5f) * Mathf.Pi * 0.75f), 3, false);
                }
                if (at.Y < -0.05f || at.Y > RoofHigh + 1.4f || at.X < CellarLeft - OuterWall || at.X > CellarRight + OuterWall && at.Z < EndWall || at.Z < CellarBack - OuterWall) { GD.Print($"OUT {t:0.0}s at={at:0.00}"); set = 0f; }
                if (t >= set && _player.Settled) { Life.Heal(Life.Most); (set, since) = (t + 9f, t); _player.Position = _first.ToGlobal(places[place++ % places.Length]) + Vector3.Up * 0.02f; }
                if (t > until) (until, way, going) = (t + random.RandfRange(0.4f, 1.5f), Vector2.Up.Rotated(random.Randf() * Mathf.Tau), random.Randf() < 0.3f ? 2 : 3);
                return (way, going, t % 0.4f < 0.017f);
            };
            return;
        }
        int leg = 1, dir = 1;
        float began = 1f, back = Shot.Number("back", 0f);
        _player.Position = _first.ToGlobal(RoofStarts);
        _player.Rotation = new Vector3(0f, Mathf.Pi / 2f, 0f);
        _player.Driver = t =>
        {
            if (Shot.Args.ContainsKey("behind")) _view.Yaw += Mathf.AngleDifference(_view.Yaw, _player.Rotation.Y + Mathf.Pi) * 0.04f;
            if (t < 1f || leg < 0) return (Vector2.Zero, 0, false);
            var at = _first.ToLocal(_player.GlobalPosition);
            var off = route[leg] - at;
            if (new Vector2(off.X, off.Z).Length() < 0.2f && Mathf.Abs(off.Y) < 0.2f)
            {
                GD.Print($"LEG {leg} {t - began:0.0}s at={at:0.00}");
                began = t;
                if (leg == route.Length - 1) dir = -1;
                leg += dir;
                if (leg < 0) GD.Print("THERE");
            }
            else if (t > began + (back > 0f ? 40f : 14f)) { GD.Print($"LATE {leg} at={at:0.00}"); leg = -1; }
            if (leg < 0) return (Vector2.Zero, 0, false);
            if (back > 0f && t % 5f > 5f - back) off = -off;
            return (Way(off), gait, false);
        };
    }
}
