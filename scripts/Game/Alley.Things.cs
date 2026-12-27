using System;
using System.Collections.Generic;
using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// The garage's small things: on wall shelves out of the cat's reach, only to look at (the sea in most of them), and on the bench, the
/// iron shelves and the tall barrel, where it can knock them down (<see cref="Thing"/>).
/// </summary>
public partial class Alley
{
    private readonly List<Thing> _things = [];

    // ---- What they are: each drawn standing at a point ----

    private static readonly Color Glass = new(0.24f, 0.38f, 0.32f), Clear = new(0.56f, 0.64f, 0.62f), Brass = new(0.62f, 0.47f, 0.26f), Shell = new(0.88f, 0.72f, 0.62f);

    private static Transform3D At(Vector3 at, float yaw = 0f) => new(new Basis(Vector3.Up, Mathf.DegToRad(yaw)), at);

    private static void Bottle(Pieces p, Vector3 at, Color colour, float size = 1f) => p.Turned(At(at),
        [new(0.034f * size, 0f), new(0.036f * size, 0.14f * size), new(0.013f * size, 0.195f * size), new(0.012f * size, 0.245f * size), new(0.015f * size, 0.247f * size), new(0.015f * size, 0.26f * size)], 9, colour);

    private static void LanternBase(Pieces p, Vector3 at)
    {
        p.Turned(At(at), [new(0.062f, 0f), new(0.062f, 0.04f), new(0.035f, 0.055f)], 10, Rust * 0.75f);
        p.Turned(At(at), [new(0.045f, 0.16f), new(0.03f, 0.19f), new(0.03f, 0.205f), new(0.012f, 0.215f)], 10, Rust * 0.75f);
        foreach (float s in new[] { -1f, 1f }) p.Rod(at + new Vector3(0f, 0.05f, s * 0.052f), at + new Vector3(0f, 0.165f, s * 0.044f), 0.0025f, Iron, 4);
        p.Ring(new Transform3D(Pieces.Upright(Vector3.Right), at + Vector3.Up * 0.17f), 0.075f, 0.0028f, 0.0028f, 16, Steel, 4, 90f, 270f);
    }

    private static void LanternGlass(Pieces p, Vector3 at) => p.Turned(At(at), [new(0.034f, 0.055f), new(0.05f, 0.1f), new(0.034f, 0.16f)], 10, Cream * 0.8f);

    private static void Book(Pieces p, Vector3 at, Vector3 size, Color cover, Vector3 turn = default)
    {
        var basis = Basis.FromEuler(turn * (Mathf.Pi / 180f));
        var middle = at + Vector3.Up * size.Y / 2f;
        // Covers and spine (toward -x), the pages between them a little smaller.
        foreach (float s in new[] { -1f, 1f }) p.Box(middle + basis * new Vector3(0f, 0f, s * (size.Z / 2f - 0.0015f)), new Vector3(size.X, size.Y, 0.003f), cover, turn);
        p.Box(middle + basis * new Vector3(-size.X / 2f + 0.002f, 0f, 0f), new Vector3(0.004f, size.Y, size.Z), cover * 0.9f, turn);
        p.Box(middle + basis * new Vector3(0.001f, 0f, 0f), new Vector3(size.X - 0.008f, size.Y - 0.01f, size.Z - 0.006f), Cream * 0.92f, turn);
        foreach (float y in new[] { -0.3f, 0.3f }) p.Box(middle + basis * new Vector3(-size.X / 2f - 0.0006f, y * size.Y, 0f), new Vector3(0.002f, 0.006f, size.Z * 0.96f), Mustard * 0.8f, turn);
    }

    private static void PaintTin(Pieces p, Vector3 at, float r, float h, Color colour)
    {
        p.Turned(At(at), [new(r, 0f), new(r, h), new(r * 1.05f, h + 0.002f), new(r * 1.05f, h + 0.008f), new(r * 0.9f, h + 0.008f)], 12, Steel);
        p.Turned(At(at), [new(r + 0.0015f, h * 0.15f), new(r + 0.0015f, h * 0.72f)], 12, colour, ends: false);
        for (int i = 0; i < 3; i++) p.Box(at + new Vector3((i - 1) * r * 0.3f, h * (0.9f - 0.06f * i), -r - 0.001f), new Vector3(0.008f, h * (0.2f + 0.1f * i), 0.004f), colour);
    }

    private static void Mug(Pieces p, Vector3 at, Color colour)
    {
        p.Turned(At(at), [new(0.03f, 0f), new(0.036f, 0.01f), new(0.037f, 0.075f), new(0.032f, 0.075f), new(0.031f, 0.06f)], 10, colour);
        p.Disc(at + Vector3.Up * 0.061f, Vector3.Up, 0.031f, 0.003f, Leather * 0.6f);
        p.Ring(new Transform3D(Pieces.Upright(Vector3.Back), at + new Vector3(0.036f, 0.038f, 0f)), 0.021f, 0.004f, 0.005f, 12, colour, 5, 10f, 170f);
        p.Turned(At(at), [new(0.0378f, 0.05f), new(0.038f, 0.058f)], 10, Rust, ends: false);
    }

    /// <summary>A small lighthouse, carved, red and white.</summary>
    private static void Lighthouse(Pieces p, Vector3 at)
    {
        p.Turned(At(at), [new(0.085f, 0f), new(0.075f, 0.02f), new(0.05f, 0.03f)], 9, Slate * 0.7f);
        for (int i = 0; i < 5; i++) p.Turned(At(at), [new(0.043f - i * 0.0035f, 0.03f + i * 0.045f), new(0.0395f - i * 0.0035f, 0.075f + i * 0.045f)], 10, i % 2 == 0 ? Cream : Rust * 1.05f);
        p.Turned(At(at), [new(0.036f, 0.255f), new(0.036f, 0.262f)], 10, Iron);
        p.Turned(At(at), [new(0.019f, 0.262f), new(0.019f, 0.295f)], 8, Mustard * 1.15f);
        p.Turned(At(at), [new(0.028f, 0.295f), new(0.004f, 0.325f)], 9, Rust);
    }

    /// <summary>A ship in a bottle, on a cradle.</summary>
    private static void ShipInBottle(Pieces p, Vector3 at)
    {
        foreach (float x in new[] { -0.07f, 0.07f }) p.Box(at + new Vector3(x, 0.014f, 0f), new Vector3(0.014f, 0.028f, 0.08f), Oak);
        // The glass, only its lines: so one sees in.
        var lying = new Transform3D(new Basis(Vector3.Back, -Mathf.Pi / 2f), at + new Vector3(-0.13f, 0.078f, 0f));
        for (int i = 0; i < 8; i++)
        {
            Vector3 L(float r, float x) => lying * new Vector3(0f, x, r).Rotated(Vector3.Up, i * Mathf.Tau / 8f);
            p.Bent(0.0013f, Clear, L(0.048f, 0f), L(0.052f, 0.03f), L(0.052f, 0.18f), L(0.017f, 0.225f), L(0.016f, 0.27f));
        }
        foreach (var (r, x) in new[] { (0.048f, 0f), (0.052f, 0.03f), (0.052f, 0.18f), (0.016f, 0.27f) }) p.Ring(lying * new Transform3D(Basis.Identity, new Vector3(0f, x, 0f)), r, 0.0014f, 0.0014f, 14, Clear, 4);
        p.Turned(lying, [new(0.013f, 0.262f), new(0.015f, 0.295f)], 8, Oak * 1.4f);
        p.Box(at + new Vector3(-0.03f, 0.042f, 0f), new Vector3(0.17f, 0.012f, 0.062f), Slate); // the sea
        var hull = at + new Vector3(-0.03f, 0.048f, 0f);
        p.Loft([[hull + new Vector3(-0.055f, 0.022f, -0.012f), hull + new Vector3(-0.045f, 0f, 0f), hull + new Vector3(-0.055f, 0.022f, 0.012f)], [hull + new Vector3(0f, 0.018f, -0.017f), hull + new Vector3(0f, 0f, 0f), hull + new Vector3(0f, 0.018f, 0.017f)], [hull + new Vector3(0.062f, 0.024f, -0.001f), hull + new Vector3(0.05f, 0f, 0f), hull + new Vector3(0.062f, 0.024f, 0.001f)]], Rust * 0.8f);
        foreach (var (x, h) in new[] { (-0.028f, 0.05f), (0.012f, 0.058f) })
        {
            p.Rod(hull + new Vector3(x, 0.015f, 0f), hull + new Vector3(x, 0.02f + h, 0f), 0.0015f, Oak, 4);
            p.Box(hull + new Vector3(x + 0.004f, 0.022f + h * 0.55f, 0f), new Vector3(0.002f, h * 0.6f, 0.036f), Sheet_);
        }
    }

    /// <summary>A globe on its foot: seas, and lands in patches.</summary>
    private static void Globe(Pieces p, Vector3 at)
    {
        const float R = 0.075f;
        p.Turned(At(at), [new(0.055f, 0f), new(0.05f, 0.012f), new(0.012f, 0.02f), new(0.01f, 0.045f)], 10, Oak);
        var axis = new Vector3(0.4f, 1f, 0f).Normalized();
        var ball = new Transform3D(Pieces.Upright(axis), at + Vector3.Up * (0.055f + R));
        var profile = new Vector2[9];
        for (int i = 0; i < 9; i++) { float a = Mathf.Pi * (i / 8f - 0.5f); profile[i] = new(Mathf.Max(0.002f, R * Mathf.Cos(a)), R * Mathf.Sin(a)); }
        p.Turned(ball, profile, 14, Slate * 1.1f);
        foreach (var (lon, lat, size) in new[] { (0.2f, 0.5f, 0.034f), (0.65f, 0.15f, 0.026f), (0.5f, -0.35f, 0.024f), (2.4f, 0.55f, 0.03f), (2.7f, -0.15f, 0.03f), (3.9f, 0.4f, 0.036f), (4.4f, 0.05f, 0.022f), (5.3f, -0.45f, 0.028f) })
        {
            var out_ = new Vector3(Mathf.Cos(lat) * Mathf.Sin(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Cos(lon));
            p.Disc(ball * (out_ * (R - 0.0015f)), ball.Basis * out_, size, 0.007f, Mustard * 0.85f, 6);
        }
        p.Ring(new Transform3D(Pieces.Upright(Vector3.Back), at + Vector3.Up * (0.055f + R)), R + 0.01f, 0.003f, 0.005f, 20, Brass, 4, -20f, 175f);
    }

    /// <summary>A scooter rider's helmet, goggles pushed up on it.</summary>
    private static void Helmet(Pieces p, Vector3 at)
    {
        p.Turned(At(at), [new(0.1f, 0f), new(0.108f, 0.04f), new(0.104f, 0.085f), new(0.082f, 0.125f), new(0.045f, 0.148f), new(0.01f, 0.153f)], 12, Cream);
        p.Turned(At(at), [new(0.1095f, 0.034f), new(0.1095f, 0.05f)], 12, Leather, ends: false);
        p.Loft([[at + new Vector3(-0.075f, 0.03f, 0.08f), at + new Vector3(-0.075f, 0.036f, 0.08f), at + new Vector3(0.075f, 0.036f, 0.08f), at + new Vector3(0.075f, 0.03f, 0.08f)], [at + new Vector3(-0.055f, 0.016f, 0.15f), at + new Vector3(-0.055f, 0.021f, 0.15f), at + new Vector3(0.055f, 0.021f, 0.15f), at + new Vector3(0.055f, 0.016f, 0.15f)]], Leather);
        foreach (float s in new[] { -1f, 1f })
        {
            p.Disc(at + new Vector3(s * 0.036f, 0.085f, 0.1f), new Vector3(s * 0.25f, 0.35f, 1f), 0.03f, 0.018f, Iron, 9);
            p.Disc(at + new Vector3(s * 0.038f, 0.089f, 0.109f), new Vector3(s * 0.25f, 0.35f, 1f), 0.023f, 0.006f, Slate * 1.3f, 9);
            p.Bent(0.004f, Leather, at + new Vector3(s * 0.1f, 0.01f, 0.01f), at + new Vector3(s * 0.09f, -0.0f, 0.05f), at + new Vector3(s * 0.05f, 0.002f, 0.13f));
        }
    }

    /// <summary>An alarm clock stopped at some hour: two bells, no figures on its face.</summary>
    private static void Clock(Pieces p, Vector3 at)
    {
        var middle = at + Vector3.Up * 0.075f;
        p.Disc(middle, Vector3.Back, 0.06f, 0.045f, OldTeal, 14);
        p.Disc(middle + Vector3.Back * 0.0235f, Vector3.Back, 0.05f, 0.003f, Cream, 14);
        for (int i = 0; i < 12; i++) p.Box(middle + new Vector3(0f, 0.043f, 0.0255f).Rotated(Vector3.Back, i * Mathf.Tau / 12f), new Vector3(0.003f, i % 3 == 0 ? 0.011f : 0.006f, 0.002f), Iron, new Vector3(0f, 0f, i * 30f));
        p.Rod(middle + Vector3.Back * 0.027f, middle + new Vector3(-0.022f, 0.014f, 0.027f), 0.002f, Iron, 4);
        p.Rod(middle + Vector3.Back * 0.028f, middle + new Vector3(0.016f, 0.035f, 0.028f), 0.0015f, Iron, 4);
        foreach (float s in new[] { -1f, 1f })
        {
            p.Rod(middle + new Vector3(s * 0.035f, -0.045f, 0f), at + new Vector3(s * 0.05f, 0f, 0f), 0.005f, Brass);
            p.Turned(new Transform3D(Pieces.Upright(new Vector3(s * 0.6f, 1f, 0f)), middle + new Vector3(s * 0.034f, 0.056f, 0f)), [new(0.024f, 0f), new(0.02f, 0.012f), new(0.006f, 0.019f)], 9, Brass);
        }
    }

    private static void Carton(Pieces p, Vector3 at, Vector3 size, float yaw)
    {
        p.Box(at + Vector3.Up * size.Y / 2f, size, Cards[2], new Vector3(0f, yaw, 0f));
        p.Box(at + Vector3.Up * (size.Y + 0.0005f), new Vector3(size.X * 0.17f, 0.003f, size.Z + 0.003f), new Color(0.76f, 0.68f, 0.55f), new Vector3(0f, yaw, 0f));
    }

    private static void Jug(Pieces p, Vector3 at, Color colour)
    {
        p.Turned(At(at), [new(0.045f, 0f), new(0.075f, 0.05f), new(0.078f, 0.1f), new(0.04f, 0.165f), new(0.034f, 0.19f), new(0.044f, 0.21f), new(0.036f, 0.21f)], 11, colour);
        p.Turned(At(at), [new(0.0785f, 0.075f), new(0.0795f, 0.09f)], 11, Cream * 0.85f, ends: false);
        p.Bent(0.007f, colour * 0.9f, at + new Vector3(0.036f, 0.19f, 0f), at + new Vector3(0.09f, 0.18f, 0f), at + new Vector3(0.1f, 0.13f, 0f), at + new Vector3(0.07f, 0.1f, 0f));
    }

    private static void SeaShell(Pieces p, Vector3 at)
    {
        for (int i = 0; i < 7; i++)
        {
            float a = -1.05f + i * 0.35f;
            var tip = at + new Vector3(Mathf.Sin(a) * 0.055f, 0.012f + Mathf.Cos(a) * 0.062f, -0.012f);
            p.Rod(at + new Vector3(0f, 0.008f, 0.008f), tip, 0.006f, i % 2 == 0 ? Shell : Shell * 0.88f, 5, 0.013f);
        }
    }

    // ---- The wall shelves ----

    /// <summary>A board on two iron brackets on a wall (its middle on the wall, its front turned by yaw), with what is on it; solid, and out of reach.</summary>
    private void WallShelf(Node3D into, Vector3 at, float yaw, float wide, float room, Action<Pieces> on)
    {
        const float Deep = 0.22f, T = 0.026f;
        var shelf = new Node3D { Name = "WallShelf", Position = at, RotationDegrees = new Vector3(0f, yaw, 0f) };
        into.AddChild(shelf);
        Part(shelf, new Vector3(0f, -T / 2f, Deep / 2f + 0.002f), new Vector3(wide, T, Deep), Oak * 1.02f);
        var p = new Pieces();
        foreach (float s in new[] { -1f, 1f })
        {
            float x = s * (wide / 2f - 0.12f);
            p.Box(new Vector3(x, -T - 0.075f, 0.006f), new Vector3(0.022f, 0.15f, 0.008f), Iron);
            p.Box(new Vector3(x, -T - 0.004f, Deep * 0.45f), new Vector3(0.022f, 0.008f, Deep * 0.86f), Iron);
            p.Bent(0.006f, Iron, new Vector3(x, -T - 0.13f, 0.01f), new Vector3(x, -T - 0.09f, 0.075f), new Vector3(x, -T - 0.008f, Deep * 0.78f));
        }
        on(p);
        p.Into(shelf, Plain);
        // (For the camera; nothing gets up there.)
        var body = new StaticBody3D { Position = new Vector3(0f, room / 2f - T, Deep / 2f) };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(wide, room, Deep) } });
        body.SetMeta(CatController.NoClimb, true);
        shelf.AddChild(body);
    }

    private void WallShelves(Node3D room)
    {
        static Vector3 X(float x, float z = 0.11f) => new(x, 0f, z);
        // Over the drawings: what is left of the sea.
        WallShelf(room, new Vector3(0.95f, 1.34f, RoomBack), 0f, 1.3f, 0.34f, p =>
        {
            Lighthouse(p, X(-0.5f));
            ShipInBottle(p, X(-0.2f, 0.12f));
            SeaShell(p, X(0.08f, 0.13f));
            Globe(p, X(0.27f));
            float at = 0.41f;
            foreach (var (thick, high, cover) in new[] { (0.034f, 0.2f, Slate), (0.028f, 0.17f, Rust), (0.04f, 0.21f, OldTeal), (0.026f, 0.18f, Mustard) })
            {
                Book(p, new Vector3(at + thick / 2f, 0f, 0.1f), new Vector3(0.15f, high, thick - 0.002f), cover * 0.9f, new Vector3(0f, 90f, 0f));
                at += thick;
            }
            p.Bent(0.006f, Mustard * 0.9f, X(-0.05f, 0.05f), X(0f, 0.045f) + Vector3.Up * 0.004f, X(0.05f, 0.06f)); // an end of rope
        });
        // Over the scooter: what one rode it with.
        WallShelf(room, new Vector3(RoomRight, 1.42f, -2.75f), -90f, 1.25f, 0.3f, p =>
        {
            Helmet(p, X(-0.44f, 0.09f));
            Bottle(p, X(-0.25f), Glass);
            Bottle(p, X(-0.17f, 0.08f), Rust * 0.7f, 0.85f);
            PaintTin(p, X(-0.03f, 0.1f), 0.06f, 0.13f, Mustard);
            Clock(p, X(0.15f, 0.12f));
            Carton(p, X(0.42f), new Vector3(0.28f, 0.17f, 0.18f), 4f);
            Carton(p, X(0.4f) + Vector3.Up * 0.173f, new Vector3(0.17f, 0.09f, 0.13f), -9f);
        });
        // Over the barrels: what one drew from them with.
        WallShelf(room, new Vector3(RoomLeft, 1.46f, RoomBack + 0.72f), 90f, 1.1f, 0.3f, p =>
        {
            Jug(p, X(-0.42f), OldTeal * 0.9f);
            for (int i = 0; i < 4; i++) Bottle(p, X(-0.24f + i * 0.085f, 0.1f + 0.03f * (i % 2)), i == 2 ? Leather * 1.3f : Glass * (0.9f + 0.1f * i), 0.9f + 0.05f * (i % 3));
            // A funnel, upside down; mugs, one in the other.
            p.Turned(At(X(0.2f)), [new(0.07f, 0f), new(0.066f, 0.006f), new(0.014f, 0.07f), new(0.009f, 0.13f)], 11, Steel * 0.85f);
            foreach (var (x, colour) in new[] { (0.33f, Cream), (0.43f, Slate) }) Mug(p, X(x, 0.12f), colour);
        });
        // Over the iron shelves, high up.
        WallShelf(room, new Vector3(RoomRight, 1.66f, RoomBack + 0.45f), -90f, 0.8f, 0.3f, p =>
        {
            LanternBase(p, X(0.28f));
            LanternGlass(p, X(0.28f));
            Carton(p, X(0.03f), new Vector3(0.24f, 0.2f, 0.17f), -5f);
            PaintTin(p, X(-0.17f, 0.09f), 0.055f, 0.12f, OldTeal);
            PaintTin(p, X(-0.3f, 0.12f), 0.055f, 0.12f, Rust);
        });
    }

    // ---- What can be knocked down ----

    /// <summary>A thing by its middle on what it stands on, half as wide, high and deep as told; drawn round its own foot.</summary>
    private Thing Loose(Node3D into, string name, Vector3 at, Vector3 half, bool round, Action<Pieces> draw, float yaw = 0f, float mast = 0f)
    {
        var thing = new Thing { Name = name, Position = at, RotationDegrees = new Vector3(0f, yaw, 0f), Half = half, Round = round, Mast = mast };
        into.AddChild(thing);
        var p = new Pieces();
        draw(p);
        p.Into(thing, Plain);
        _things.Add(thing);
        return thing;
    }

    /// <summary>What a thing breaks into: chips of its colours, and small things that were in it.</summary>
    private void Breaks(Thing thing, int chips, Color colour, float size, bool whole = false, Action<Pieces>? brittle = null, params (int Many, Vector3 Size, Color Colour)[] spills)
    {
        thing.Whole = whole;
        if (brittle is not null)
        {
            var p = new Pieces();
            brittle(p);
            thing.Brittle = p.Into(thing, Plain);
        }
        var random = new RandomNumberGenerator { Seed = (ulong)(71 + _things.Count) };
        Node3D Bit()
        {
            var bit = new Node3D { Visible = false };
            thing.GetParent().AddChild(bit);
            thing.Bits.Add(bit);
            return bit;
        }
        for (int i = 0; i < chips; i++)
        {
            float a = size * random.RandfRange(0.6f, 1.2f), b = size * random.RandfRange(0.5f, 1.1f);
            Bit().AddChild(new MeshInstance3D { Mesh = Folded([new(-a, 0f, -b), new(a * 0.7f, 0.005f, -b * 0.8f), new(a, 0.002f, b * 0.4f), new(-a * 0.2f, 0.006f, b)]), MaterialOverride = Plain(i % 3 == 0 ? colour * 1.12f : colour) });
        }
        foreach (var (many, each, tint) in spills)
            for (int i = 0; i < many; i++) Part(Bit(), Vector3.Zero, each * random.RandfRange(0.85f, 1.1f), tint);
    }

    /// <summary>What runs out of it on the floor.</summary>
    private void Spills(Thing thing, Color colour, float wide)
    {
        var p = new Pieces();
        void Pool(float x, float z, float r, float high) => p.Turned(new Transform3D(new Basis(Vector3.Up, x * 40f).Scaled(new Vector3(1f, 1f, 0.72f)), new Vector3(x, 0f, z)), [new(r, 0f), new(r * 0.96f, high)], 11, colour);
        Pool(0f, 0f, wide, 0.002f);
        Pool(wide * 0.8f, wide * 0.3f, wide * 0.5f, 0.0016f);
        Pool(-wide * 0.5f, -wide * 0.7f, wide * 0.4f, 0.0013f);
        Pool(wide * 1.35f, -wide * 0.35f, wide * 0.16f, 0.0012f);
        thing.Stain = new Node3D { Visible = false };
        thing.GetParent().AddChild(thing.Stain);
        p.Into(thing.Stain, Plain);
    }

    private void LooseThings(Node3D room)
    {
        const float Edge = BenchFace + 0.085f, Top = BenchHigh, Wall = -0.715f;
        // On the bench. By its front edge what was last in hand; the rest along the wall.
        var brushes = Loose(room, "Brushes", new Vector3(1.93f, Top, Edge), new Vector3(0.04f, 0.085f, 0.04f), true, p =>
        {
            for (int i = 0; i < 6; i++)
            {
                var lean = new Vector3(Mathf.Cos(i * 1.05f), 0f, Mathf.Sin(i * 1.05f)) * 0.028f;
                var tip = lean + Vector3.Up * (0.15f + 0.012f * (i % 3));
                p.Rod(new Vector3(0f, 0.02f, 0f), tip, 0.0045f, i % 2 == 0 ? Mustard : Oak * 1.2f, 5);
                if (i % 2 == 1) p.Rod(tip, tip + lean * 0.2f + Vector3.Up * 0.03f, 0.007f, Leather, 5, 0.003f);
            }
            p.Turned(At(Vector3.Zero), [new(0.038f, 0f), new(0.04f, 0.09f)], 10, new Color(0.5f, 0.6f, 0.58f));
        });
        Breaks(brushes, 7, new Color(0.5f, 0.6f, 0.58f), 0.02f, spills: [(3, new Vector3(0.008f, 0.008f, 0.16f), Mustard), (3, new Vector3(0.008f, 0.008f, 0.17f), Oak * 1.2f)]);

        var paint = Loose(room, "Paint", new Vector3(2.07f, Top, Edge), new Vector3(0.036f, 0.03f, 0.036f), true, p =>
        {
            p.Turned(At(Vector3.Zero), [new(0.034f, 0f), new(0.036f, 0.058f)], 10, Steel);
            p.Disc(new Vector3(0f, 0.0585f, 0f), Vector3.Up, 0.031f, 0.003f, Rust * 1.05f, 10);
            p.Box(new Vector3(0.012f, 0.035f, -0.034f), new Vector3(0.012f, 0.045f, 0.006f), Rust * 1.05f);
            p.Rod(new Vector3(-0.055f, 0.064f, -0.012f), new Vector3(0.1f, 0.07f, 0.02f), 0.005f, Oak * 1.2f);
        });
        Spills(paint, Rust * 1.05f, 0.085f);

        var mug = Loose(room, "Mug", new Vector3(3.02f, Top, Edge), new Vector3(0.037f, 0.0375f, 0.037f), true, p => Mug(p, Vector3.Zero, Cream), -40f);
        Breaks(mug, 7, Cream, 0.021f);
        Spills(mug, Leather * 0.55f, 0.05f);

        Loose(room, "OilCan", new Vector3(2.79f, Top, Wall - 0.08f), new Vector3(0.05f, 0.05f, 0.05f), true, p =>
        {
            p.Turned(At(Vector3.Zero), [new(0.05f, 0f), new(0.05f, 0.02f), new(0.018f, 0.075f), new(0.007f, 0.09f)], 10, Steel * 0.8f);
            p.Rod(new Vector3(0f, 0.085f, 0f), new Vector3(-0.07f, 0.17f, -0.02f), 0.006f, Steel * 0.8f, 6, 0.0025f);
        });

        // The boat: it does not break. (By the edge: from the wall, long as it is, it hardly came away.)
        Loose(room, "Boat", new Vector3(2.7f, Top, BenchFace + 0.09f), new Vector3(0.17f, 0.055f, 0.055f), false, Boat, mast: 0.26f);

        // On the iron shelves: books, then the lantern before them; and on the tall barrel a bottle.
        float x = 3.05f, top = ShelvesHigh, z0 = RoomBack + 0.045f;
        for (int i = 0; i < 6; i++)
        {
            var size = new Vector3(0.15f + 0.012f * (i % 3), 0.17f + 0.02f * (i * 5 % 4), 0.034f);
            var cover = new[] { Rust, Slate, Mustard, OldTeal, Leather, Cream * 0.9f }[i] * 0.85f;
            Loose(room, "Book" + i, new Vector3(x, top, z0 + 0.02f + i * 0.0385f), size / 2f, false, p => Book(p, Vector3.Zero, size, cover));
        }
        var lantern = Loose(room, "Lantern", new Vector3(2.98f, top, z0 + 0.32f), new Vector3(0.062f, 0.1075f, 0.062f), true, p => LanternBase(p, Vector3.Zero));
        Breaks(lantern, 9, Cream * 0.85f, 0.018f, whole: true, brittle: p => LanternGlass(p, Vector3.Zero));

        var bottle = Loose(room, "Bottle", new Vector3(-0.2f, 0.76f, RoomBack + 0.18f), new Vector3(0.036f, 0.12f, 0.036f), true, p => Bottle(p, Vector3.Zero, Glass));
        Breaks(bottle, 9, Glass * 1.15f, 0.022f);
    }

    private static void Boat(Pieces p)
    {
        var boat = new Vector3(0f, 0.035f, 0f);
        Vector3[] Rib(float x, float half, float keel, float rail) => [boat + new Vector3(x, keel, 0f), boat + new Vector3(x, Mathf.Lerp(keel, rail, 0.45f), half * 0.8f), boat + new Vector3(x, rail, half), boat + new Vector3(x, rail, -half), boat + new Vector3(x, Mathf.Lerp(keel, rail, 0.45f), -half * 0.8f)];
        p.Loft([Rib(-0.17f, 0.034f, 0.03f, 0.082f), Rib(-0.09f, 0.052f, 0.006f, 0.074f), Rib(0.02f, 0.056f, 0f, 0.07f), Rib(0.12f, 0.036f, 0.012f, 0.078f), Rib(0.2f, 0.004f, 0.045f, 0.096f)], Rust * 1.05f);
        p.Loft([Deck(-0.165f, 0.03f, 0.084f), Deck(-0.09f, 0.047f, 0.076f), Deck(0.02f, 0.051f, 0.072f), Deck(0.12f, 0.032f, 0.08f), Deck(0.185f, 0.006f, 0.094f)], Cream);
        Vector3[] Deck(float x, float half, float y) => [boat + new Vector3(x, y, -half), boat + new Vector3(x, y + 0.004f, -half), boat + new Vector3(x, y + 0.004f, half), boat + new Vector3(x, y, half)];
        p.Box(boat + new Vector3(-0.07f, 0.097f, 0f), new Vector3(0.08f, 0.04f, 0.056f), OldTeal);
        p.Rod(boat + new Vector3(0.04f, 0.07f, 0f), boat + new Vector3(0.035f, 0.36f, 0f), 0.006f, Oak * 1.3f, 6, 0.003f);
        p.Rod(boat + new Vector3(0.036f, 0.13f, 0f), boat + new Vector3(-0.13f, 0.14f, 0.02f), 0.004f, Oak * 1.3f, 5);
        foreach (var end in new[] { new Vector3(0.19f, 0.096f, 0f), new Vector3(-0.16f, 0.086f, 0f) }) p.Rod(boat + new Vector3(0.035f, 0.35f, 0f), boat + end, 0.0014f, Cream, 3);
        foreach (float x in new[] { -0.09f, 0.09f }) p.Box(boat + new Vector3(x, -0.008f, 0f), new Vector3(0.016f, 0.05f, 0.11f), Oak);
    }

    // ---- For checking ----

    /// <summary>
    /// drive=knock: set down by each thing in turn from four sides, where there is room (n=<which> alone, off=<metres>), the paw key held till it falls: KNOCK
    /// how long that took, or STILL; tap=1 pressed once each time; for=<s> how long it may take.
    /// </summary>
    private void KnockThings()
    {
        _player.View = null;
        int k = (int)Shot.Number("n", 0f) * 4 - 1, last = Shot.Args.ContainsKey("n") ? k + 4 : _things.Count * 4 - 1;
        float since = -99f, off = Shot.Number("off", 0.27f), pressed = 0f;
        bool on = false;
        var spots = new List<Vector3>();
        foreach (var thing in _things) spots.Add(thing.GlobalPosition);
        _player.Driver = t =>
        {
            float into = t - since;
            var thing = k >= 0 && k <= last ? _things[k / 4] : null;
            if (on && thing is not null && (!thing.Stands || into > Shot.Number("for", 14f)))
            {
                GD.Print($"KNOCK {thing.Name} side={k % 4} {(thing.Stands ? "STILL" : "FELL")} after={into:0.0} at={_end.ToLocal(thing.GlobalPosition):0.00} cat={_end.ToLocal(_player.GlobalPosition):0.00}");
                (on, since) = (false, t - 14f);
                _player.PawHeld = false;
            }
            if (!on && into > 15.5f && k < last)
            {
                k++;
                thing = _things[k / 4];
                if (!thing.Stands) { since = t - 99f; return (Vector2.Zero, 0, false); }
                var way = Vector3.Back.Rotated(Vector3.Up, k % 4 * Mathf.Pi / 2f);
                var at = spots[k / 4] + way * (off + thing.Reach(way)) + Vector3.Up * 0.005f;
                using var down = PhysicsRayQueryParameters3D.Create(at + Vector3.Up * 0.2f, at + Vector3.Down * 0.05f);
                if (GetWorld3D().DirectSpaceState.IntersectRay(down) is not { Count: > 0 } floor || Mathf.Abs(((Vector3)floor["position"]).Y - at.Y) > 0.02f) { since = t - 99f; return (Vector2.Zero, 0, false); }
                _player.Position = at;
                _player.Rotation = new Vector3(0f, Mathf.Atan2(-way.X, -way.Z), 0f);
                _player.Velocity = Vector3.Zero;
                (on, since, pressed) = (true, t, t + 0.6f);
            }
            if (on && t > pressed) { pressed = t + (Shot.Args.ContainsKey("tap") ? 99f : 3f); _player.Paw(); _player.PawHeld = !Shot.Args.ContainsKey("tap"); }
            return (Vector2.Zero, 0, false);
        };
    }
}
