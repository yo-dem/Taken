using System.Collections.Generic;
using Godot;

namespace Taken.Game;

/// <summary>
/// What there is over the cat's head, all cut from paper: washing on lines from wall to wall, shutters and
/// little balconies at the windows, signs with a picture for those who cannot read, gutters, chimneys, a
/// weathervane, a bird on its nest. Out of reach: only to look at. What hangs sways a little.
/// </summary>
public partial class Alley
{
    // Told by Buildings as it goes: the windows up the walls, the houses, and where a flower box already hangs.
    private readonly List<(int Side, float Front, Vector3 At)> _windows = [];
    private readonly List<(int Side, float Front, float Z, float Long, float High, Color Color)> _houses = [];
    private readonly List<(int Side, float Y, float Z)> _busy = [];
    private readonly List<(Node3D Node, Basis Still, Vector3 Axis, float Most, float Pace, float Phase)> _swaying = [];
    private readonly RandomNumberGenerator _above = new() { Seed = 5 }; // its own, so the rest stays as it was
    private float _swayT;

    private void Above()
    {
        Dress();
        Roofs();
        Washing(new Vector3(0f, 4.75f, 5.2f), new Vector3(Width, 4.6f, 5.7f), "shirt sheet socks trousers");
        Washing(new Vector3(0f, 3.35f, 7.5f), new Vector3(Width, 3.5f, 7.1f), "towel dress shirt towel");
        Washing(new Vector3(0f, 4.9f, 11.2f), new Vector3(Width, 4.7f, 10.8f), "sheet trousers shirt socks");
        Washing(new Vector3(0f, 3.4f, 15.2f), new Vector3(Width, 3.55f, 14.8f), "dress socks sheet");
        Sign(new Vector3(0.52f, 2.98f, 3.62f), Slate, Fish);
        Sign(new Vector3(0.52f, 2.95f, 8.62f), Rust, Teapot);
        Sign(new Vector3(Width - 0.52f, 2.95f, 12.75f), Mustard, Key);
        Nest(new Vector3(0.13f, 3.32f, 8.62f));
    }

    /// <summary>What hangs stirs, each at its own pace.</summary>
    private void Sway()
    {
        _swayT += (float)GetProcessDeltaTime();
        foreach (var (node, rest, axis, most, pace, phase) in _swaying)
            node.Basis = rest * new Basis(axis, most * (0.65f * Mathf.Sin(_swayT * pace + phase) + 0.35f * Mathf.Sin(_swayT * pace * 1.7f + phase * 2.3f)));
    }

    private void Swings(Node3D node, Vector3 axis, float degrees, float pace) =>
        _swaying.Add((node, node.Basis, axis, Mathf.DegToRad(degrees), pace * _above.RandfRange(0.85f, 1.2f), _above.Randf() * Mathf.Tau));

    // ---- Washing ----

    /// <summary>A line from wall to wall, sagging a little, with washing pegged on it.</summary>
    private void Washing(Vector3 a, Vector3 b, string things)
    {
        var names = things.Split(' ');
        const int Pieces = 10;
        Vector3 On(float t) => a.Lerp(b, t) + Vector3.Down * 0.14f * 4f * t * (1f - t);
        for (int i = 0; i < Pieces; i++) Stick(this, On((float)i / Pieces), On((i + 1f) / Pieces), 0.006f, Sheet_);
        Color[] cloths = [new(0.86f, 0.82f, 0.76f), new(0.76f, 0.5f, 0.45f), new(0.5f, 0.58f, 0.74f), new(0.84f, 0.7f, 0.46f), new(0.55f, 0.66f, 0.6f)];
        int c = _above.RandiRange(0, cloths.Length - 1);
        for (int i = 0; i < names.Length; i++)
        {
            float t = (i + 0.5f + _above.RandfRange(-0.06f, 0.06f)) / names.Length;
            t = Mathf.Lerp(0.09f, 0.91f, t);
            var along = (On(t + 0.03f) - On(t - 0.03f)).Normalized();
            // Its x along the line, its y up.
            var thing = new Node3D { Transform = new Transform3D(new Basis(along, along.Cross(Vector3.Forward).Normalized() * -1f, Vector3.Back).Orthonormalized(), On(t)) };
            if (thing.Basis.Y.Y < 0f) thing.Basis = new Basis(along, Vector3.Up, along.Cross(Vector3.Up)).Orthonormalized();
            AddChild(thing);
            var cloth = cloths[(c + i * 2) % cloths.Length];
            Cloth(thing, names[i], cloth, cloths[(c + i * 2 + 1) % cloths.Length]);
            Swings(thing, Vector3.Right, 7f, 1.1f);
        }
    }

    private void Cloth(Node3D on, string what, Color cloth, Color trim)
    {
        void Peg(float x) => Part(on, new Vector3(x, -0.005f, 0f), new Vector3(0.016f, 0.055f, 0.022f), Wood);
        const float Thin = 0.007f;
        switch (what)
        {
            case "sheet":
                Part(on, new Vector3(0f, -0.36f, 0f), new Vector3(0.66f, 0.72f, Thin), cloth);
                Part(on, new Vector3(0f, -0.63f, 0f), new Vector3(0.655f, 0.05f, Thin + 0.004f), trim);
                Peg(-0.3f); Peg(0f); Peg(0.3f);
                break;
            case "towel":
                Part(on, new Vector3(0f, -0.24f, 0f), new Vector3(0.3f, 0.48f, Thin), cloth);
                foreach (float y in new[] { -0.38f, -0.42f }) Part(on, new Vector3(0f, y, 0f), new Vector3(0.296f, 0.02f, Thin + 0.004f), trim);
                Peg(-0.13f); Peg(0.13f);
                break;
            case "shirt": // hung by its hem, sleeves down
                Part(on, new Vector3(0f, -0.23f, 0f), new Vector3(0.36f, 0.46f, Thin), cloth);
                foreach (float s in new[] { -1f, 1f })
                {
                    Part(on, new Vector3(s * 0.215f, -0.5f, 0.001f), new Vector3(0.115f, 0.3f, Thin), cloth, new Vector3(0f, 0f, s * 16f));
                    Part(on, new Vector3(s * 0.256f, -0.63f, 0.001f), new Vector3(0.12f, 0.03f, Thin + 0.004f), trim, new Vector3(0f, 0f, s * 16f));
                }
                Part(on, new Vector3(0f, -0.455f, 0f), new Vector3(0.13f, 0.045f, Thin + 0.004f), trim);
                Part(on, new Vector3(0f, -0.21f, 0f), new Vector3(0.012f, 0.41f, Thin + 0.003f), trim);
                Peg(-0.15f); Peg(0.15f);
                break;
            case "trousers":
                Part(on, new Vector3(0f, -0.07f, 0f), new Vector3(0.32f, 0.14f, Thin), cloth);
                Part(on, new Vector3(0f, -0.02f, 0f), new Vector3(0.325f, 0.035f, Thin + 0.004f), trim);
                foreach (float s in new[] { -1f, 1f }) Part(on, new Vector3(s * 0.088f, -0.38f, 0.001f * s), new Vector3(0.14f, 0.52f, Thin), cloth, new Vector3(0f, 0f, s * 2.5f));
                Peg(-0.13f); Peg(0.13f);
                break;
            case "dress":
                Part(on, new Vector3(0f, -0.13f, 0f), new Vector3(0.24f, 0.26f, Thin), cloth);
                foreach (float s in new[] { -1f, 1f }) Part(on, new Vector3(s * 0.15f, -0.07f, 0f), new Vector3(0.11f, 0.1f, Thin - 0.002f), cloth, new Vector3(0f, 0f, s * 28f));
                on.AddChild(new MeshInstance3D { Mesh = Folded([new Vector3(-0.115f, -0.25f, 0f), new Vector3(0.115f, -0.25f, 0f), new Vector3(0.27f, -0.68f, 0f), new Vector3(0f, -0.71f, 0f), new Vector3(-0.27f, -0.68f, 0f)]), MaterialOverride = Plain(cloth) });
                Part(on, new Vector3(0f, -0.255f, 0f), new Vector3(0.25f, 0.035f, Thin + 0.004f), trim);
                Peg(-0.09f); Peg(0.09f);
                break;
            default: // socks, one pair and one alone
                foreach (float x in new[] { -0.2f, -0.07f, 0.14f })
                {
                    var sock = x > 0f ? trim : cloth;
                    Part(on, new Vector3(x, -0.1f, 0f), new Vector3(0.065f, 0.2f, Thin), sock);
                    Part(on, new Vector3(x + 0.03f, -0.215f, 0f), new Vector3(0.125f, 0.06f, Thin + 0.002f), sock);
                    Part(on, new Vector3(x, -0.03f, 0f), new Vector3(0.068f, 0.025f, Thin + 0.004f), x > 0f ? cloth : trim);
                    Peg(x);
                }
                break;
        }
    }

    // ---- Windows ----

    /// <summary>At some windows shutters, open or half closed, one hanging askew; at a few a balcony.</summary>
    private void Dress()
    {
        Color[] paints = [new(0.42f, 0.56f, 0.56f), new(0.66f, 0.4f, 0.36f), new(0.5f, 0.52f, 0.7f), new(0.72f, 0.6f, 0.42f)];
        bool Clear(int side, Vector3 at)
        {
            foreach (var (s, y, z) in _busy) if (s == side && Mathf.Abs(y - at.Y) < 1.1f && Mathf.Abs(z - at.Z) < 0.95f) return false;
            // Nor where strings, washing, lanterns and signs are tied.
            if (at.Y > 4.5f) return true;
            float[] tied = side < 0 ? [3f, 3.62f, 6.4f, 7.5f, 8.62f, 9.8f, 13.35f, 15.2f, 16.6f] : [4.6f, 5.2f, 7.1f, 8f, 11.4f, 12f, 12.75f, 14.8f, 18.2f];
            foreach (float z in tied) if (Mathf.Abs(z - at.Z) < 0.72f) return false;
            return true;
        }
        int n = 0;
        foreach (var (side, front, at) in _windows)
        {
            var paint = paints[Mathf.PosMod((int)(at.Z * 0.37f) + (side > 0 ? 2 : 0), paints.Length)];
            bool balcony = _above.Randf() < 0.45f && Clear(side, at) && Clear(side, at + Vector3.Down * 0.5f);
            if (_above.Randf() < 0.75f)
                foreach (float s in new[] { -1f, 1f })
                {
                    if (_above.Randf() < 0.08f) continue; // gone
                    float open = _above.Randf() < 0.75f ? _above.RandfRange(4f, 16f) : _above.RandfRange(50f, 95f); // from the wall
                    float askew = n++ % 9 == 4 ? 9f : 0f;
                    // Hinged at the window's edge: out along the wall, or half closed over it.
                    var hinge = new Node3D { Position = new Vector3(front - side * 0.02f, at.Y, at.Z + s * 0.36f), Rotation = new Vector3(Mathf.DegToRad(askew), -side * s * Mathf.DegToRad(open), 0f) };
                    AddChild(hinge);
                    Part(hinge, new Vector3(0f, 0f, s * 0.165f), new Vector3(0.018f, 1f, 0.33f), paint);
                    for (int k = 0; k < 5; k++) Part(hinge, new Vector3(-side * 0.004f, -0.36f + k * 0.18f, s * 0.165f), new Vector3(0.022f, 0.06f, 0.25f), new Color(paint.R * 0.82f, paint.G * 0.82f, paint.B * 0.82f));
                }
            if (balcony) Balcony(side, front, at, paint);
        }
    }

    private void Balcony(int side, float front, Vector3 at, Color paint)
    {
        float X(float depth) => front - side * depth;
        const float Deep = 0.42f, Wide = 1.16f, High = 0.42f;
        float floor = at.Y - 0.66f;
        var iron = new Color(0.34f, 0.32f, 0.42f);
        Part(this, new Vector3(X(Deep / 2f), floor, at.Z), new Vector3(Deep, 0.05f, Wide), new Color(0.62f, 0.56f, 0.58f));
        foreach (float s in new[] { -1f, 1f })
        {
            float z = at.Z + s * (Wide / 2f - 0.02f);
            Stick(this, new Vector3(X(0.01f), floor - 0.34f, z - s * 0.1f), new Vector3(X(Deep - 0.05f), floor - 0.03f, z - s * 0.1f), 0.03f, iron);
            Part(this, new Vector3(X(Deep / 2f), floor + High, z), new Vector3(Deep, 0.024f, 0.024f), iron);
            for (int k = 1; k < 4; k++) Part(this, new Vector3(X(Deep * k / 3f - 0.012f), floor + High / 2f, z), new Vector3(0.012f, High, 0.012f), iron);
        }
        Part(this, new Vector3(X(Deep - 0.012f), floor + High, at.Z), new Vector3(0.026f, 0.026f, Wide), iron);
        for (float z = -Wide / 2f + 0.12f; z < Wide / 2f - 0.05f; z += 0.115f) Part(this, new Vector3(X(Deep - 0.012f), floor + High / 2f, at.Z + z), new Vector3(0.012f, High, 0.012f), iron);
        if (_above.Randf() < 0.5f)
        {
            // A rug left out over the rail.
            float z = at.Z + _above.RandfRange(-0.2f, 0.2f);
            Part(this, new Vector3(X(Deep + 0.008f), floor + High - 0.16f, z), new Vector3(0.01f, 0.36f, 0.42f), Rust);
            Part(this, new Vector3(X(Deep + 0.009f), floor + High - 0.16f, z), new Vector3(0.012f, 0.22f, 0.27f), Mustard);
            Part(this, new Vector3(X(Deep - 0.012f), floor + High + 0.018f, z), new Vector3(0.05f, 0.01f, 0.42f), Rust);
        }
        else
        {
            // Pots, and what grew in them hanging down through the rail.
            foreach (float off in new[] { -0.34f, 0.3f })
            {
                var pot = new Vector3(X(Deep - 0.13f), floor + 0.025f, at.Z + off);
                Tube(this, pot, 0.085f, 0.06f, 0.14f, off < 0f ? Rust : paint, 8);
                for (int k = 0; k < 5; k++)
                {
                    float a = k * 1.26f;
                    var out_ = new Vector3(Mathf.Cos(a) * 0.07f, 0f, Mathf.Sin(a) * 0.09f);
                    Part(this, pot + Vector3.Up * 0.2f + out_, new Vector3(0.035f, 0.17f, 0.01f), k % 2 == 0 ? new Color(0.42f, 0.55f, 0.46f) : Straw, new Vector3(out_.Z * 400f, k * 70f, -out_.X * 400f));
                }
                for (int k = 0; k < 4; k++)
                    Part(this, new Vector3(X(Deep + 0.012f), floor + 0.12f - k * 0.09f, pot.Z + 0.022f * (k % 2 == 0 ? 1f : -1f)), new Vector3(0.008f, 0.085f, 0.045f), new Color(0.42f, 0.55f, 0.46f), new Vector3(k % 2 == 0 ? 24f : -24f, 0f, 0f));
            }
        }
    }

    // ---- Roofs ----

    /// <summary>Along the eaves a gutter; chimneys with a cap; on one house a weathervane, turning.</summary>
    private void Roofs()
    {
        int n = 0;
        foreach (var (side, front, z, long_, high, color) in _houses)
        {
            Part(this, new Vector3(front - side * 0.12f, high - 0.05f, z + long_ / 2f), new Vector3(0.13f, 0.09f, long_ - 0.02f), new Color(0.36f, 0.38f, 0.5f));
            float at = z + (n % 2 == 0 ? 0.5f : long_ - 0.5f), up = high + 0.75f + 0.25f * (n % 3);
            var stack = new Vector3(front + side * 0.34f, up, at);
            Part(this, stack, new Vector3(0.34f, 1.5f, 0.4f), new Color(color.R * 0.8f + 0.1f, color.G * 0.65f + 0.04f, color.B * 0.65f + 0.04f));
            Part(this, stack + Vector3.Up * 0.78f, new Vector3(0.42f, 0.09f, 0.48f), DarkWood);
            foreach (float s in new[] { -0.09f, 0.1f }) Tube(this, stack + new Vector3(0f, 0.82f, s), 0.055f, 0.07f, 0.2f, Rust, 7);
            if (n == 3 || n == 7)
            {
                var foot = new Vector3(front, high + 0.5f, z + long_ / 2f);
                Stick(this, foot, foot + Vector3.Up * 1.75f, 0.025f, DarkWood);
                var vane = new Node3D { Position = foot + Vector3.Up * 1.62f };
                AddChild(vane);
                Part(vane, Vector3.Zero, new Vector3(0.02f, 0.02f, 0.62f), DarkWood);
                Vector3 P(float y, float along) => new(0f, y, along);
                void Shape(Color c, params Vector3[] ring) => vane.AddChild(new MeshInstance3D { Mesh = Folded(ring), MaterialOverride = Plain(c) });
                Shape(DarkWood, P(0f, 0.42f), P(0.06f, 0.29f), P(-0.06f, 0.29f));
                // A cockerel.
                Shape(Mustard, P(0.08f, 0f), P(0.13f, 0.12f), P(0.27f, 0.17f), P(0.24f, 0.08f), P(0.2f, -0.08f), P(0.12f, -0.1f));
                Shape(Rust, P(0.13f, -0.06f), P(0.3f, -0.13f), P(0.27f, -0.24f), P(0.14f, -0.22f));
                Shape(Rust, P(0.25f, 0.12f), P(0.33f, 0.11f), P(0.32f, 0.17f), P(0.27f, 0.18f));
                Shape(DarkWood, P(0.25f, 0.165f), P(0.23f, 0.215f), P(0.215f, 0.155f));
                Swings(vane, Vector3.Up, 50f, 0.22f);
            }
            n++;
        }
    }

    // ---- Signs ----

    private delegate void Picture(Node3D on);

    /// <summary>A board hung from a bracket over the lane, the same picture on both its faces.</summary>
    private void Sign(Vector3 at, Color board, Picture picture)
    {
        bool left = at.X < Width / 2f;
        float wall = left ? 0f : Width, y = at.Y + 0.31f;
        float end = left ? at.X + 0.24f : at.X - 0.24f;
        Stick(this, new Vector3(wall, y, at.Z), new Vector3(end, y, at.Z), 0.026f, DarkWood);
        Stick(this, new Vector3(wall, y - 0.3f, at.Z), new Vector3(Mathf.Lerp(wall, end, 0.4f), y, at.Z), 0.018f, DarkWood);
        var sign = new Node3D { Position = new Vector3(at.X, y, at.Z) };
        AddChild(sign);
        foreach (float x in new[] { -0.16f, 0.16f }) Part(sign, new Vector3(x, -0.05f, 0f), new Vector3(0.008f, 0.1f, 0.008f), Sheet_);
        var plate = new Node3D { Position = new Vector3(0f, -0.31f, 0f) };
        sign.AddChild(plate);
        Part(plate, Vector3.Zero, new Vector3(0.46f, 0.42f, 0.02f), DarkWood);
        Part(plate, Vector3.Zero, new Vector3(0.42f, 0.38f, 0.026f), board);
        picture(plate);
        Swings(sign, Vector3.Right, 5f, 0.8f);
    }

    /// <summary>A disc or an oval standing in a sign's plane, seen on both its faces.</summary>
    private void Oval(Node3D on, Vector3 at, float wide, float high, Color color, float thick = 0.036f, float turn = 0f) => on.AddChild(new MeshInstance3D
    {
        Mesh = new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 1f, RadialSegments = 14, Rings = 1 },
        MaterialOverride = Plain(color),
        Transform = new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(turn)) * new Basis(Vector3.Right * wide, Vector3.Back * thick, Vector3.Down * high), at),
    });

    private void Fish(Node3D on)
    {
        Oval(on, new Vector3(-0.03f, 0f, 0f), 0.25f, 0.14f, Sheet_);
        foreach (float s in new[] { -1f, 1f }) Part(on, new Vector3(0.12f, s * 0.035f, 0f), new Vector3(0.1f, 0.05f, 0.034f), Sheet_, new Vector3(0f, 0f, s * 38f));
        Part(on, new Vector3(-0.03f, 0.075f, 0f), new Vector3(0.09f, 0.03f, 0.032f), Sheet_, new Vector3(0f, 0f, -12f));
        Oval(on, new Vector3(-0.1f, 0.018f, 0f), 0.024f, 0.024f, DarkWood, 0.042f);
        foreach (float x in new[] { -0.045f, 0f, 0.045f }) Part(on, new Vector3(x, 0f, 0f), new Vector3(0.007f, 0.07f, 0.04f), Slate, new Vector3(0f, 0f, 14f));
    }

    private void Key(Node3D on)
    {
        on.AddChild(new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 0.034f, OuterRadius = 0.066f, Rings = 14, RingSegments = 4 }, MaterialOverride = Plain(DarkWood), Position = new Vector3(-0.1f, 0f, 0f), RotationDegrees = new Vector3(90f, 0f, 0f) });
        Part(on, new Vector3(0.05f, 0f, 0f), new Vector3(0.2f, 0.026f, 0.036f), DarkWood);
        Part(on, new Vector3(0.135f, -0.035f, 0f), new Vector3(0.024f, 0.055f, 0.034f), DarkWood);
        Part(on, new Vector3(0.095f, -0.028f, 0f), new Vector3(0.022f, 0.04f, 0.034f), DarkWood);
    }

    private void Teapot(Node3D on)
    {
        on.AddChild(new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 0.034f, OuterRadius = 0.054f, Rings = 12, RingSegments = 4 }, MaterialOverride = Plain(Sheet_), Position = new Vector3(0.1f, -0.005f, 0f), RotationDegrees = new Vector3(90f, 0f, 0f) });
        Oval(on, new Vector3(0f, -0.02f, 0f), 0.2f, 0.17f, Sheet_, 0.038f);
        Part(on, new Vector3(-0.115f, 0.01f, 0f), new Vector3(0.1f, 0.03f, 0.034f), Sheet_, new Vector3(0f, 0f, -42f));
        Part(on, new Vector3(0f, 0.066f, 0f), new Vector3(0.1f, 0.018f, 0.041f), Slate);
        Oval(on, new Vector3(0f, 0.088f, 0f), 0.03f, 0.03f, Sheet_);
        Part(on, new Vector3(0f, -0.105f, 0f), new Vector3(0.12f, 0.018f, 0.036f), Sheet_);
    }

    /// <summary>On a bracket by the wall a nest of twigs, a bird sitting in it.</summary>
    private void Nest(Vector3 at)
    {
        for (int k = 0; k < 14; k++)
        {
            float a = k * 0.9f, r = 0.085f, y = 0.018f * (k % 4) + 0.0011f * k;
            Vector3 P(float to) => at + new Vector3(Mathf.Cos(to) * r, y, Mathf.Sin(to) * r);
            Stick(this, P(a), P(a + 1.15f) + Vector3.Up * 0.012f, 0.01f, k % 3 == 0 ? DarkWood : Straw);
        }
        Tube(this, at, 0.08f, 0.05f, 0.03f, Straw, 8);
        var bird = new Node3D { Position = at + new Vector3(0f, 0.085f, 0f), RotationDegrees = new Vector3(0f, 25f, 0f) };
        AddChild(bird);
        Part(bird, Vector3.Zero, new Vector3(0.06f, 0.055f, 0.1f), Slate, new Vector3(-12f, 0f, 0f));
        Part(bird, new Vector3(0f, 0.012f, 0.075f), new Vector3(0.035f, 0.01f, 0.08f), Slate, new Vector3(-20f, 0f, 0f));
        Part(bird, new Vector3(0f, 0.045f, -0.045f), new Vector3(0.046f, 0.045f, 0.046f), Slate);
        Part(bird, new Vector3(0f, 0.04f, -0.076f), new Vector3(0.012f, 0.01f, 0.024f), Mustard);
        Part(bird, new Vector3(0f, -0.008f, -0.044f), new Vector3(0.048f, 0.036f, 0.03f), Sheet_);
    }
}
