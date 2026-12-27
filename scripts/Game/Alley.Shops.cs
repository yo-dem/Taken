using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Taken.Game;

/// <summary>
/// What the shops hold: real things, modelled, in a room behind the glass (scenes/alley/behind_glass.gdshader shows them through the
/// solid wall), with the shadows their lamps throw worked out once as the level is built.
/// </summary>
public partial class Alley
{
    private static Shader? _behindGlass;

    /// <summary>A shop's window and the shop: 0 a bar, 1 a store room, 2 a workshop, 3 a laundry, 4 clothes, 5 a florist.</summary>
    private void Shop(int side, Vector3 at, Vector2 size, Color glow, float energy, Vector2 panes, int what)
    {
        Pane(side, at, size, 0, glow, energy, panes);
        var luck = new RandomNumberGenerator { Seed = (ulong)(100 + what * 7 + _rooms++) };
        int lamps = Mathf.Clamp(Mathf.RoundToInt(size.X / 0.95f), 1, 4);
        float drop = luck.RandfRange(0.8f, 0.88f);

        var p = new Pieces();
        for (int i = 0; i < lamps; i++)
        {
            var lamp = new Vector3(Beside + (i + 0.5f) / lamps * size.X, size.Y * drop, -0.8f);
            p.Rod(lamp + Vector3.Up * 0.07f, new Vector3(lamp.X, size.Y + 0.1f, lamp.Z), 0.005f, Ink, 4);
            p.Turned(new Transform3D(Basis.Identity, lamp), [new(0.1f, 0f), new(0.085f, 0.025f), new(0.03f, 0.065f), new(0.018f, 0.09f)], 14, new Color(0.24f, 0.27f, 0.27f));
            p.Turned(new Transform3D(Basis.Identity, lamp), [new(0.02f, -0.03f), new(0.034f, -0.016f), new(0.034f, 0.002f)], 10, new Color(1f, 0.95f, 0.85f, 0f));
        }
        Action<Pieces, Vector2, RandomNumberGenerator> fill = what switch { 0 => Bar, 1 => Store, 2 => Workshop, 3 => Laundry, 4 => Clothes, _ => Florist };
        fill(p, size + new Vector2(2f * Beside, 0f), luck);

        var material = new ShaderMaterial { Shader = _behindGlass ??= GD.Load<Shader>("res://scenes/alley/behind_glass.gdshader") };
        var mesh = p.Painted(material, Vector3.Left * Beside);
        var shadows = Shadows(mesh, size, lamps, drop);
        foreach (var name in new[] { "glow", "energy", "size", "panes", "seed" }) material.SetShaderParameter(name, _lastPane!.GetShaderParameter(name));
        foreach (var one in new[] { material, _lastPane! })
        {
            one.SetShaderParameter("lamps", lamps);
            one.SetShaderParameter("drop", drop);
            one.SetShaderParameter("shadows", shadows);
        }
        var basis = Basis.FromEuler(new Vector3(0f, -side * Mathf.Pi / 2f, 0f));
        _into.AddChild(new MeshInstance3D
        {
            Mesh = mesh,
            Transform = new Transform3D(basis, at - basis * new Vector3(size.X / 2f, size.Y / 2f, 0f)),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    private int _rooms;

    /// <summary>
    /// How much of its lamps' light reaches each place of a shop, and how open it is there: the things are marked in a grid of small cells,
    /// and from each place one looks along that grid toward the lamps and all round.
    /// </summary>
    private static ImageTexture3D Shadows(ArrayMesh mesh, Vector2 size, int lamps, float drop)
    {
        const float Fine = 0.025f, Coarse = 0.05f, Deep = 1.3f;
        var lo = new Vector3(-0.2f, -0.5f, 0f);
        var wide = new Vector3(size.X + 0.4f, size.Y + 0.6f, Deep);
        int fx = Mathf.CeilToInt(wide.X / Fine), fy = Mathf.CeilToInt(wide.Y / Fine), fz = Mathf.CeilToInt(wide.Z / Fine);
        var full = new bool[fx * fy * fz];
        bool Full(Vector3 q)
        {
            int x = (int)((q.X - lo.X) / Fine), y = (int)((q.Y - lo.Y) / Fine), z = (int)((q.Z - lo.Z) / Fine);
            return x >= 0 && y >= 0 && z >= 0 && x < fx && y < fy && z < fz && full[(z * fy + y) * fx + x];
        }
        var arrays = mesh.SurfaceGetArrays(0);
        var corners = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var colours = arrays[(int)Mesh.ArrayType.Color].AsColorArray();
        for (int i = 0; i + 2 < corners.Length; i += 3)
        {
            // (The lamps themselves stand in nobody's light.)
            if (colours[i].A < 0.5f || Mathf.Abs(corners[i].Z + 0.8f) < 0.11f && corners[i].Y > size.Y * drop - 0.02f) continue;
            Vector3 a = corners[i], b = corners[i + 1] - a, c = corners[i + 2] - a;
            int n = Mathf.CeilToInt(Mathf.Max(b.Length(), Mathf.Max(c.Length(), (b - c).Length())) / 0.018f) + 1;
            for (int u = 0; u <= n; u++)
                for (int v = 0; u + v <= n; v++)
                {
                    var q = a + b * (u / (float)n) + c * (v / (float)n);
                    int x = (int)((q.X - lo.X) / Fine), y = (int)((q.Y - lo.Y) / Fine), z = (int)((-q.Z - lo.Z) / Fine);
                    if (x >= 0 && y >= 0 && z >= 0 && x < fx && y < fy && z < fz) full[(z * fy + y) * fx + x] = true;
                }
        }
        int nx = Mathf.CeilToInt(wide.X / Coarse), ny = Mathf.CeilToInt(wide.Y / Coarse), nz = Mathf.CeilToInt(wide.Z / Coarse);
        var lit = new Vector2[nx * ny * nz];
        var round = new Vector3[14];
        for (int k = 0; k < round.Length; k++)
        {
            float y = 1f - 2f * (k + 0.5f) / round.Length, r = Mathf.Sqrt(1f - y * y), a = k * 2.39996f;
            round[k] = new Vector3(r * Mathf.Cos(a), y, r * Mathf.Sin(a));
        }
        Parallel.For(0, nz, z =>
        {
            for (int y = 0; y < ny; y++)
                for (int x = 0; x < nx; x++)
                {
                    var q = lo + new Vector3((x + 0.5f) / nx * wide.X, (y + 0.5f) / ny * wide.Y, (z + 0.5f) / nz * wide.Z);
                    if (Full(q)) { lit[(z * ny + y) * nx + x] = new Vector2(-1f, 0f); continue; }
                    float sum = 0f, seen = 0f, open = 0f;
                    for (int i = 0; i < lamps; i++)
                    {
                        var to = new Vector3((i + 0.5f) / lamps * size.X, size.Y * drop - 0.04f, 0.8f) - q;
                        float far = to.Length(), much = 1f / (0.16f + far * far * 1.5f), left = 1f;
                        for (float s = 0.04f; s < far - 0.03f && left > 0f; s += Fine) if (Full(q + to / far * s)) left -= 0.5f;
                        sum += much;
                        seen += much * Mathf.Max(left, 0f);
                    }
                    foreach (var way in round)
                    {
                        float s = 0.04f;
                        while (s < 0.4f && !Full(q + way * s)) s += Fine * 1.4f;
                        open += Mathf.Min(s / 0.4f, 1f) / round.Length;
                    }
                    lit[(z * ny + y) * nx + x] = new Vector2(seen / sum, open);
                }
        });
        var images = new Godot.Collections.Array<Image>();
        for (int z = 0; z < nz; z++)
        {
            var bytes = new byte[nx * ny * 2];
            for (int y = 0; y < ny; y++)
                for (int x = 0; x < nx; x++)
                {
                    var one = lit[(z * ny + y) * nx + x];
                    if (one.X < 0f)
                    {
                        // Inside a thing: as round it, so that no dark comes through its faces.
                        var sum = Vector2.Zero;
                        int n = 0;
                        for (int c = -1; c <= 1; c++) for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++)
                        {
                            int X = x + a, Y = y + b, Z = z + c;
                            if (X < 0 || Y < 0 || Z < 0 || X >= nx || Y >= ny || Z >= nz || lit[(Z * ny + Y) * nx + X].X < 0f) continue;
                            sum += lit[(Z * ny + Y) * nx + X];
                            n++;
                        }
                        one = n > 0 ? sum / n : Vector2.Zero;
                    }
                    bytes[(y * nx + x) * 2] = (byte)(Mathf.Clamp(one.X, 0f, 1f) * 255f);
                    bytes[(y * nx + x) * 2 + 1] = (byte)(Mathf.Clamp(one.Y, 0f, 1f) * 255f);
                }
            images.Add(Image.CreateFromData(nx, ny, false, Image.Format.Rg8, bytes));
        }
        var texture = new ImageTexture3D();
        texture.Create(Image.Format.Rg8, nx, ny, nz, false, images);
        return texture;
    }

    // ---- Things ---- (places: x from the room's left wall, y from its bottom, z below 0 inward; the floor is at Low)

    private const float Low = -0.5f, Beside = 0.2f; // (the room goes on that far beyond the glass at each side; the things are placed from its wall)
    private static readonly Color Ink = new(0.16f, 0.15f, 0.16f), Beech = new(0.55f, 0.38f, 0.25f), Walnut = new(0.36f, 0.24f, 0.18f), Linen = new(0.88f, 0.84f, 0.74f), Tin = new(0.6f, 0.62f, 0.64f);
    private static readonly Color[] Cloths = [new(0.72f, 0.3f, 0.24f), new(0.28f, 0.44f, 0.5f), new(0.85f, 0.68f, 0.38f), new(0.42f, 0.5f, 0.34f), new(0.86f, 0.8f, 0.7f), new(0.45f, 0.33f, 0.46f), new(0.24f, 0.28f, 0.4f)];

    private static T Any<T>(RandomNumberGenerator luck, T[] of) => of[luck.RandiRange(0, of.Length - 1)];
    private static Transform3D Stood(float x, float y, float z, float turn = 0f) => new(new Basis(Vector3.Up, turn), new Vector3(x, y, z));

    private static void Shelf(Pieces p, float from, float to, float y, float z, float deep, Color wood)
    {
        p.Box(new Vector3((from + to) / 2f, y - 0.0125f, z), new Vector3(to - from, 0.025f, deep), wood);
        for (float x = from + 0.15f; x < to; x += 0.8f) p.Box(new Vector3(x, y - 0.06f, z - deep * 0.1f), new Vector3(0.025f, 0.07f, deep * 0.75f), wood * 0.8f);
    }

    private static void Table(Pieces p, Vector3 top, Vector2 size, Color wood)
    {
        p.Box(top - new Vector3(0f, 0.015f, 0f), new Vector3(size.X, 0.03f, size.Y), wood);
        p.Box(top - new Vector3(0f, 0.06f, 0f), new Vector3(size.X - 0.07f, 0.06f, size.Y - 0.07f), wood * 0.85f);
        foreach (float a in new[] { -1f, 1f }) foreach (float b in new[] { -1f, 1f })
        {
            var leg = new Vector3(top.X + a * (size.X / 2f - 0.04f), Low, top.Z + b * (size.Y / 2f - 0.04f));
            p.Box(new Vector3(leg.X, (Low + top.Y) / 2f - 0.02f, leg.Z), new Vector3(0.04f, top.Y - Low - 0.04f, 0.04f), wood * 0.9f);
        }
    }

    private static void Stool(Pieces p, float x, float y, float z, Color seat)
    {
        p.Turned(Stood(x, y, z), [new(0.12f, -0.02f), new(0.135f, 0.005f), new(0.13f, 0.03f), new(0.09f, 0.042f)], 14, seat);
        for (int k = 0; k < 4; k++)
        {
            var way = new Vector3(Mathf.Cos(k * Mathf.Pi / 2f + 0.6f), 0f, Mathf.Sin(k * Mathf.Pi / 2f + 0.6f));
            p.Rod(new Vector3(x, y - 0.02f, z) + way * 0.08f, new Vector3(x, Low, z) + way * 0.16f, 0.012f, Walnut);
        }
        p.Ring(Stood(x, Mathf.Lerp(y, Low, 0.6f), z), 0.125f, 0.008f, 0.008f, 14, Tin, 5);
    }

    private static void Bottle(Pieces p, float x, float y, float z, float high, float round, Color glass, bool label = true)
    {
        p.Turned(Stood(x, y, z), [new(round * 0.9f, 0f), new(round, 0.01f), new(round, high * 0.55f), new(round * 0.75f, high * 0.65f), new(round * 0.32f, high * 0.75f), new(round * 0.3f, high * 0.94f)], 9, glass);
        p.Turned(Stood(x, y, z), [new(round * 0.38f, high * 0.92f), new(round * 0.38f, high)], 7, Beech);
        if (label) p.Turned(Stood(x, y, z), [new(round * 1.03f, high * 0.16f), new(round * 1.03f, high * 0.42f)], 9, Linen, false);
    }

    private static void Tumbler(Pieces p, float x, float y, float z, Color colour, float s = 1f) =>
        p.Turned(Stood(x, y, z), [new(0.024f * s, 0f), new(0.03f * s, 0.07f * s), new(0.026f * s, 0.07f * s), new(0.02f * s, 0.012f * s)], 9, colour);

    private static void Carton(Pieces p, Vector3 low, Vector3 size, float turn, Color card)
    {
        var way = new Vector3(0f, turn, 0f);
        var basis = new Basis(Vector3.Up, Mathf.DegToRad(turn));
        var middle = low + new Vector3(0f, size.Y / 2f, 0f);
        p.Box(middle, size, card, way);
        p.Box(middle, new Vector3(0.045f, size.Y + 0.003f, size.Z + 0.003f), card * 1.25f, way);
        p.Box(middle + basis * new Vector3(size.X * 0.24f, -size.Y * 0.1f, size.Z / 2f), new Vector3(size.X * 0.26f, size.Y * 0.3f, 0.003f), Linen, way);
    }

    /// <summary>A leaf, or a petal: thin, folded along its middle.</summary>
    private static void Leaf(Pieces p, Vector3 from, Vector3 to, float wide, Color green)
    {
        var along = to - from;
        var side = along.Cross(Vector3.Up);
        side = (side.LengthSquared() < 1e-6f ? Vector3.Right : side.Normalized()) * wide / 2f;
        var up = side.Cross(along).Normalized() * wide * 0.12f;
        Vector3[] Ring(float t, float w) { var m = from + along * t; return [m - side * w, m + up * (w + 0.1f), m + side * w, m - up * 0.4f]; }
        p.Loft([Ring(0f, 0.12f), Ring(0.4f, 1f), Ring(0.75f, 0.7f), Ring(1f, 0.03f)], green);
    }

    private static void Pot(Pieces p, float x, float y, float z, float s, Color clay)
    {
        p.Turned(Stood(x, y, z), [new(0.045f * s, 0f), new(0.062f * s, 0.085f * s), new(0.07f * s, 0.085f * s), new(0.07f * s, 0.108f * s), new(0.058f * s, 0.108f * s)], 11, clay);
        p.Disc(new Vector3(x, y + 0.1f * s, z), Vector3.Up, 0.057f * s, 0.006f, new Color(0.2f, 0.14f, 0.11f));
    }

    private static readonly Color[] Greens = [new(0.3f, 0.48f, 0.26f), new(0.24f, 0.4f, 0.3f), new(0.45f, 0.55f, 0.28f), new(0.36f, 0.5f, 0.38f)];
    private static readonly Color[] Blooms = [new(0.9f, 0.45f, 0.45f), new(0.95f, 0.78f, 0.4f), new(0.93f, 0.9f, 0.86f), new(0.72f, 0.5f, 0.78f), new(0.85f, 0.32f, 0.3f)];

    private static void Potted(Pieces p, RandomNumberGenerator luck, float x, float y, float z, float s)
    {
        Pot(p, x, y, z, s, Any(luck, [new Color(0.72f, 0.4f, 0.28f), new Color(0.8f, 0.76f, 0.68f), new Color(0.3f, 0.42f, 0.46f)]));
        var foot = new Vector3(x, y + 0.1f * s, z);
        var green = Any(luck, Greens);
        int kind = luck.RandiRange(0, 2), many = kind == 0 ? 9 : 12;
        for (int k = 0; k < many; k++)
        {
            float a = k * 2.4f + luck.Randf() * 0.5f, out_ = kind == 0 ? luck.RandfRange(0.25f, 0.55f) : luck.RandfRange(0.5f, 1f), up = kind == 0 ? luck.RandfRange(0.8f, 1.2f) : luck.RandfRange(0.15f, 0.85f);
            var way = new Vector3(Mathf.Cos(a) * out_, up, Mathf.Sin(a) * out_) * 0.17f * s;
            Leaf(p, foot + (kind == 2 ? way * 0.35f : Vector3.Zero), foot + way, (kind == 0 ? 0.022f : 0.06f) * s, k % 3 == 0 ? green * 1.2f : green);
            if (kind == 2 && k % 3 == 0) Flower(p, foot + way * 1.1f, 0.022f * s, Any(luck, Blooms));
        }
    }

    private static void Flower(Pieces p, Vector3 at, float round, Color petal)
    {
        p.Turned(new Transform3D(new Basis(Vector3.Right, 0.4f), at), [new(round * 0.2f, -round * 0.8f), new(round, round * 0.1f), new(round * 0.85f, round * 0.45f), new(round * 0.4f, round * 0.3f)], 7, petal);
        p.Turned(new Transform3D(new Basis(Vector3.Right, 0.4f), at), [new(round * 0.4f, round * 0.3f), new(round * 0.25f, round * 0.65f)], 6, new Color(0.9f, 0.7f, 0.3f));
    }

    private static void Bar(Pieces p, Vector2 size, RandomNumberGenerator luck)
    {
        // Behind the counter, a cupboard with bottles on three boards.
        float l = 0.05f, r = size.X - 0.05f;
        for (int i = 0; i <= 3; i++) p.Box(new Vector3(Mathf.Lerp(l, r, i / 3f), 0.4f, -1.2f), new Vector3(0.035f, 1.4f, 0.19f), Walnut);
        for (int row = 0; row < 3; row++)
        {
            float y = 0.4f + row * 0.27f;
            p.Box(new Vector3((l + r) / 2f, y - 0.0125f, -1.2f), new Vector3(r - l, 0.025f, 0.19f), Walnut * 1.15f);
            if (row == 2) { for (float x = l + 0.1f; x < r - 0.05f; x += 0.085f) if (luck.Randf() < 0.75f) Tumbler(p, x, y, -1.19f, new Color(0.72f, 0.8f, 0.8f)); continue; }
            for (float x = l + 0.075f; x < r - 0.05f; x += luck.RandfRange(0.075f, 0.12f))
            {
                if (luck.Randf() < 0.12f) continue;
                Bottle(p, x, y, -1.2f + luck.RandfRange(-0.03f, 0.04f), luck.RandfRange(0.15f, 0.23f), luck.RandfRange(0.022f, 0.032f), Any(luck, [new Color(0.24f, 0.42f, 0.28f), new Color(0.55f, 0.3f, 0.13f), new Color(0.65f, 0.7f, 0.68f), new Color(0.5f, 0.16f, 0.15f), new Color(0.22f, 0.34f, 0.46f)]), luck.Randf() < 0.75f);
            }
        }
        // The counter: panels on its front, a thick top, a brass rail for the feet.
        const float Top = 0.3f, Z = -0.72f;
        p.Box(new Vector3(size.X / 2f, (Low + Top) / 2f, Z), new Vector3(size.X + 0.3f, Top - Low, 0.26f), Beech * 0.8f);
        p.Box(new Vector3(size.X / 2f, Top + 0.02f, Z + 0.02f), new Vector3(size.X + 0.34f, 0.045f, 0.36f), Walnut * 1.1f);
        for (float x = 0.02f; x < size.X; x += 0.42f) p.Box(new Vector3(x + 0.18f, -0.07f, Z + 0.135f), new Vector3(0.32f, 0.5f, 0.02f), Beech);
        p.Rod(new Vector3(-0.1f, -0.3f, Z + 0.24f), new Vector3(size.X + 0.1f, -0.3f, Z + 0.24f), 0.014f, new Color(0.75f, 0.58f, 0.3f), 8);
        const float On = Top + 0.0425f;
        // On it: taps, a till, a tray of glasses, a dish, a plant.
        float tap = size.X * 0.3f;
        p.Rod(new Vector3(tap, On, Z), new Vector3(tap, On + 0.2f, Z), 0.022f, new Color(0.78f, 0.62f, 0.34f), 10);
        p.Rod(new Vector3(tap - 0.1f, On + 0.2f, Z), new Vector3(tap + 0.1f, On + 0.2f, Z), 0.022f, new Color(0.78f, 0.62f, 0.34f), 10);
        foreach (float s in new[] { -0.07f, 0f, 0.07f })
        {
            p.Bent(0.009f, Tin, new Vector3(tap + s, On + 0.2f, Z + 0.02f), new Vector3(tap + s, On + 0.2f, Z + 0.07f), new Vector3(tap + s, On + 0.15f, Z + 0.075f));
            p.Rod(new Vector3(tap + s, On + 0.215f, Z), new Vector3(tap + s, On + 0.3f, Z + 0.015f), 0.008f, s == 0f ? Cloths[0] : Ink, 6, 0.013f);
        }
        float till = size.X * 0.68f;
        p.Loft([[new(till - 0.12f, On, Z - 0.1f), new(till + 0.12f, On, Z - 0.1f), new(till + 0.12f, On, Z + 0.13f), new(till - 0.12f, On, Z + 0.13f)],
            [new(till - 0.12f, On + 0.07f, Z - 0.1f), new(till + 0.12f, On + 0.07f, Z - 0.1f), new(till + 0.12f, On + 0.07f, Z + 0.13f), new(till - 0.12f, On + 0.07f, Z + 0.13f)],
            [new(till - 0.11f, On + 0.2f, Z - 0.1f), new(till + 0.11f, On + 0.2f, Z - 0.1f), new(till + 0.11f, On + 0.2f, Z - 0.02f), new(till - 0.11f, On + 0.2f, Z - 0.02f)]], new Color(0.42f, 0.2f, 0.18f));
        p.Box(new Vector3(till, On + 0.235f, Z - 0.06f), new Vector3(0.17f, 0.08f, 0.05f), new Color(0.75f, 0.58f, 0.3f));
        for (int i = 0; i < 12; i++) p.Disc(new Vector3(till - 0.06f + i % 4 * 0.04f, On + 0.105f + i / 4 * 0.03f, Z + 0.093f - i / 4 * 0.035f), new Vector3(0f, 0.75f, 0.65f), 0.011f, 0.016f, Linen, 8);
        p.Disc(new Vector3(size.X * 0.48f, On + 0.006f, Z + 0.05f), Vector3.Up, 0.11f, 0.012f, Tin, 16);
        for (int i = 0; i < 4; i++) Tumbler(p, size.X * 0.48f + Mathf.Cos(i * 1.6f) * 0.055f, On + 0.012f, Z + 0.05f + Mathf.Sin(i * 1.6f) * 0.055f, i == 1 ? new Color(0.85f, 0.6f, 0.25f) : new Color(0.72f, 0.8f, 0.8f), 1.1f);
        Potted(p, luck, size.X - 0.14f, On, Z + 0.02f, 1.2f);
        Bottle(p, 0.12f, On, Z + 0.05f, 0.24f, 0.034f, new Color(0.2f, 0.34f, 0.24f));
        for (float x = 0.4f; x < size.X - 0.2f; x += 0.55f) Stool(p, x + luck.RandfRange(-0.06f, 0.06f), 0.1f, -0.32f + luck.RandfRange(-0.04f, 0.04f), Cloths[0] * 0.9f);
    }

    private static void Store(Pieces p, Vector2 size, RandomNumberGenerator luck)
    {
        Color[] cards = [new(0.72f, 0.52f, 0.34f), new(0.62f, 0.44f, 0.3f), new(0.78f, 0.6f, 0.42f), new(0.5f, 0.4f, 0.33f)];
        // A rack of iron all along the back, laden.
        for (float x = 0.04f; ; x = Mathf.Min(x + 0.95f, size.X - 0.04f))
        {
            foreach (float z in new[] { -0.92f, -1.26f }) p.Box(new Vector3(x, 0.4f, z), new Vector3(0.035f, 1.8f, 0.035f), Tin * 0.7f);
            if (x > size.X - 0.05f) break;
        }
        for (int row = 0; row < 4; row++)
        {
            float y = -0.1f + row * 0.36f;
            p.Box(new Vector3(size.X / 2f, y - 0.015f, -1.09f), new Vector3(size.X, 0.03f, 0.36f), Tin * 0.85f);
            for (float x = 0.12f; x < size.X - 0.12f;)
            {
                float what = luck.Randf();
                if (what < 0.62f)
                {
                    float w = Mathf.Min(luck.RandfRange(0.16f, 0.32f), size.X - 0.07f - x), h = luck.RandfRange(0.1f, 0.25f);
                    if (w > 0.1f) Carton(p, new Vector3(x + w / 2f, y, -1.08f), new Vector3(w, h, luck.RandfRange(0.2f, 0.3f)), luck.RandfRange(-7f, 7f), Any(luck, cards));
                    x += w + 0.05f;
                }
                else if (what < 0.78f)
                {
                    for (int k = 0; k < 2; k++, x += 0.12f) p.Turned(Stood(x + 0.05f, y, -1f), [new(0.05f, 0f), new(0.05f, 0.11f), new(0.053f, 0.11f), new(0.053f, 0.13f)], 12, Any(luck, Cloths));
                }
                else if (what < 0.9f)
                {
                    // Rolls of cloth, lying.
                    for (int k = 0; k < 3; k++) p.Rod(new Vector3(x + 0.055f + (k == 2 ? 0.05f : k * 0.1f), y + (k == 2 ? 0.135f : 0.05f), -0.93f), new Vector3(x + 0.055f + (k == 2 ? 0.05f : k * 0.1f), y + (k == 2 ? 0.135f : 0.05f), -1.24f), 0.048f, Any(luck, Cloths), 12);
                    x += 0.26f;
                }
                else x += 0.16f;
            }
        }
        // Stacks on the floor, none quite square.
        for (int s = 0; s < 2; s++)
        {
            float x = size.X * (s == 0 ? 0.24f : 0.78f), y = Low;
            for (int k = 0; k < (s == 0 ? 4 : 3); k++)
            {
                var one = new Vector3(luck.RandfRange(0.34f, 0.46f), luck.RandfRange(0.2f, 0.3f), luck.RandfRange(0.28f, 0.36f));
                Carton(p, new Vector3(x + luck.RandfRange(-0.03f, 0.03f), y, -0.55f), one, luck.RandfRange(-14f, 14f), Any(luck, cards));
                y += one.Y;
            }
        }
        // An open one by the glass, with paper in it, on a stool of planks; a sack truck behind.
        float ox = size.X * 0.52f;
        Table(p, new Vector3(ox, -0.08f, -0.32f), new Vector2(0.55f, 0.36f), Beech);
        foreach (float s in new[] { -1f, 1f })
        {
            p.Box(new Vector3(ox + s * 0.17f, 0.02f, -0.32f), new Vector3(0.012f, 0.2f, 0.26f), cards[0]);
            p.Box(new Vector3(ox, 0.02f, -0.32f + s * 0.13f), new Vector3(0.34f, 0.2f, 0.012f), cards[0] * 0.92f);
            p.Box(new Vector3(ox + s * 0.225f, 0.145f, -0.32f), new Vector3(0.13f, 0.01f, 0.25f), cards[2], new Vector3(0f, 0f, s * 28f));
        }
        for (int k = 0; k < 7; k++) p.Box(new Vector3(ox + luck.RandfRange(-0.12f, 0.12f), 0.08f + luck.Randf() * 0.04f, -0.32f + luck.RandfRange(-0.08f, 0.08f)), new Vector3(0.09f, 0.05f, 0.07f), Linen, new Vector3(luck.RandfRange(0f, 90f), luck.RandfRange(0f, 90f), luck.RandfRange(0f, 90f)));
        p.Box(new Vector3(ox, -0.05f, -0.32f), new Vector3(0.33f, 0.06f, 0.25f), cards[1]);
    }

    private static void Workshop(Pieces p, Vector2 size, RandomNumberGenerator luck)
    {
        // Tools hung on a board: a hammer, a spanner, a saw, a coil of rope, pliers.
        const float Z = -1.24f;
        p.Box(new Vector3(size.X / 2f, 0.72f, -1.28f), new Vector3(size.X - 0.2f, 0.75f, 0.03f), new Color(0.6f, 0.5f, 0.36f));
        p.Box(new Vector3(size.X / 2f, 1.11f, -1.27f), new Vector3(size.X - 0.14f, 0.04f, 0.05f), Walnut);
        int which = luck.RandiRange(0, 4);
        for (float x = 0.28f; x < size.X - 0.2f; x += 0.25f, which++)
        {
            float y = 0.95f + luck.RandfRange(-0.03f, 0.03f);
            p.Rod(new Vector3(x, y + 0.02f, -1.27f), new Vector3(x, y + 0.03f, -1.2f), 0.005f, Ink, 4);
            switch (which % 5)
            {
                case 0:
                    p.Rod(new Vector3(x, y, Z), new Vector3(x, y - 0.32f, Z), 0.013f, Beech * 1.2f, 7, 0.018f);
                    p.Box(new Vector3(x + 0.01f, y + 0.01f, Z), new Vector3(0.1f, 0.04f, 0.04f), Tin * 0.7f);
                    p.Loft([[new(x + 0.06f, y - 0.008f, Z - 0.018f), new(x + 0.06f, y + 0.028f, Z - 0.018f), new(x + 0.06f, y + 0.028f, Z + 0.018f), new(x + 0.06f, y - 0.008f, Z + 0.018f)],
                        [new(x + 0.12f, y - 0.006f, Z - 0.004f), new(x + 0.12f, y, Z - 0.004f), new(x + 0.12f, y, Z + 0.004f), new(x + 0.12f, y - 0.006f, Z + 0.004f)]], Tin * 0.7f);
                    break;
                case 1:
                    p.Box(new Vector3(x, y - 0.14f, Z), new Vector3(0.03f, 0.24f, 0.014f), Tin);
                    foreach (float s in new[] { 0f, -0.28f }) p.Ring(new Transform3D(Pieces.Upright(Vector3.Back), new Vector3(x, y + s, Z)), 0.027f, 0.012f, 0.009f, 12, Tin, 5, s == 0f ? 125f : -55f, s == 0f ? 415f : 235f);
                    break;
                case 2:
                    p.Loft([[new(x - 0.05f, y - 0.05f, Z - 0.003f), new(x + 0.06f, y - 0.05f, Z - 0.003f), new(x + 0.06f, y - 0.05f, Z + 0.003f), new(x - 0.05f, y - 0.05f, Z + 0.003f)],
                        [new(x - 0.05f, y - 0.42f, Z - 0.003f), new(x - 0.015f, y - 0.42f, Z - 0.003f), new(x - 0.015f, y - 0.42f, Z + 0.003f), new(x - 0.05f, y - 0.42f, Z + 0.003f)]], Tin * 1.1f);
                    p.Ring(new Transform3D(Pieces.Upright(Vector3.Back), new Vector3(x + 0.005f, y, Z)), 0.042f, 0.014f, 0.014f, 12, Cloths[0], 6);
                    break;
                case 3:
                    for (int k = 0; k < 4; k++) p.Ring(new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2f + 0.05f * k), new Vector3(x, y - 0.09f - 0.006f * k, Z - 0.012f + 0.012f * k)), 0.085f + 0.005f * (k % 2), 0.008f, 0.008f, 18, new Color(0.78f, 0.66f, 0.46f), 5);
                    break;
                default:
                    foreach (float s in new[] { -1f, 1f })
                    {
                        p.Bent(0.011f, Cloths[2], new Vector3(x, y - 0.05f, Z), new Vector3(x + s * 0.035f, y - 0.12f, Z), new Vector3(x + s * 0.03f, y - 0.24f, Z));
                        p.Rod(new Vector3(x, y - 0.05f, Z), new Vector3(x + s * 0.006f, y + 0.03f, Z), 0.013f, Tin * 0.8f, 6, 0.005f);
                    }
                    break;
            }
        }
        // A step ladder, open.
        float lx = size.X * 0.74f;
        foreach (float s in new[] { -1f, 1f })
        {
            p.Rod(new Vector3(lx + s * 0.2f, Low, -0.55f), new Vector3(lx + s * 0.12f, 0.95f, -0.85f), 0.018f, Beech * 1.15f, 4);
            p.Rod(new Vector3(lx + s * 0.18f, Low, -1.15f), new Vector3(lx + s * 0.11f, 0.95f, -0.88f), 0.014f, Beech * 0.95f, 4);
        }
        for (int k = 1; k < 6; k++)
        {
            float t = k / 6f;
            p.Box(new Vector3(lx, Mathf.Lerp(Low, 0.95f, t), Mathf.Lerp(-0.55f, -0.85f, t) - 0.01f), new Vector3(2f * Mathf.Lerp(0.2f, 0.12f, t), 0.02f, 0.08f), Beech * 1.25f);
        }
        p.Box(new Vector3(lx, 0.965f, -0.87f), new Vector3(0.3f, 0.025f, 0.16f), Beech * 1.25f);
        // The bench by the glass: a vice, a bird's house half painted, tins, a plank, shavings.
        float bx = size.X * 0.32f, wide = Mathf.Min(1.5f, size.X * 0.6f);
        const float On = 0.18f;
        Table(p, new Vector3(bx, On, -0.4f), new Vector2(wide, 0.44f), Beech);
        float vx = bx + wide * 0.32f;
        p.Box(new Vector3(vx, On + 0.035f, -0.35f), new Vector3(0.09f, 0.07f, 0.14f), new Color(0.24f, 0.36f, 0.42f));
        foreach (float z in new[] { -0.3f, -0.24f }) p.Box(new Vector3(vx, On + 0.1f, z), new Vector3(0.12f, 0.07f, 0.028f), new Color(0.24f, 0.36f, 0.42f) * 1.2f);
        p.Rod(new Vector3(vx, On + 0.05f, -0.24f), new Vector3(vx, On + 0.05f, -0.16f), 0.012f, Tin);
        p.Rod(new Vector3(vx - 0.06f, On + 0.05f, -0.165f), new Vector3(vx + 0.06f, On + 0.05f, -0.165f), 0.006f, Tin);
        float hx = bx - wide * 0.05f;
        p.Loft([House(-0.48f), House(-0.34f)], Linen);
        Vector3[] House(float z) => [new(hx - 0.07f, On, z), new(hx + 0.07f, On, z), new(hx + 0.07f, On + 0.13f, z), new(hx, On + 0.2f, z), new(hx - 0.07f, On + 0.13f, z)];
        foreach (float s in new[] { -1f, 1f }) p.Box(new Vector3(hx + s * 0.045f, On + 0.172f, -0.41f), new Vector3(0.13f, 0.012f, 0.19f), Cloths[0], new Vector3(0f, 0f, -s * 45f));
        p.Disc(new Vector3(hx, On + 0.1f, -0.339f), Vector3.Back, 0.026f, 0.004f, Ink, 12);
        p.Rod(new Vector3(hx, On + 0.05f, -0.34f), new Vector3(hx, On + 0.05f, -0.3f), 0.005f, Beech);
        for (int k = 0; k < 3; k++)
        {
            float x = bx - wide * 0.4f + k * 0.095f, h = 0.085f + 0.02f * (k % 2);
            p.Turned(Stood(x, On, -0.46f + 0.06f * (k % 2)), [new(0.04f, 0f), new(0.04f, h), new(0.043f, h), new(0.043f, h + 0.008f)], 12, k == 1 ? Cloths[1] : Tin);
            if (k == 0) for (int b = 0; b < 4; b++) p.Rod(new Vector3(x, On + 0.05f, -0.46f), new Vector3(x + Mathf.Cos(b * 1.7f) * 0.05f, On + 0.21f, -0.46f + Mathf.Sin(b * 1.7f) * 0.04f), 0.005f, Any(luck, Cloths), 5, 0.011f);
        }
        p.Box(new Vector3(bx + wide * 0.08f, On + 0.012f, -0.26f), new Vector3(0.5f, 0.022f, 0.08f), Beech * 1.35f, new Vector3(0f, 9f, 0f));
        for (int k = 0; k < 6; k++) p.Ring(new Transform3D(new Basis(new Vector3(luck.Randf(), 0.3f, luck.Randf()).Normalized(), luck.Randf() * 3f), new Vector3(bx + luck.RandfRange(-0.15f, 0.2f), On + 0.012f, luck.RandfRange(-0.3f, -0.22f))), 0.011f, 0.002f, 0.006f, 8, Beech * 1.6f, 4, 0f, 280f);
        Stool(p, size.X - 0.2f, -0.02f, -0.35f, Walnut);
    }

    private static void Laundry(Pieces p, Vector2 size, RandomNumberGenerator luck)
    {
        Color white = new(0.86f, 0.87f, 0.85f), rim = new(0.66f, 0.68f, 0.7f);
        void Machine(float x, float top, float z)
        {
            const float W = 0.44f, D = 0.42f;
            float high = top - Low, front = z + D / 2f;
            p.Box(new Vector3(x, Low + high / 2f + 0.02f, z), new Vector3(W, high - 0.04f, D), white);
            p.Box(new Vector3(x, Low + 0.03f, z), new Vector3(W - 0.05f, 0.06f, D - 0.05f), Ink);
            p.Box(new Vector3(x, top - 0.05f, front + 0.004f), new Vector3(W - 0.03f, 0.075f, 0.012f), new Color(0.34f, 0.46f, 0.5f));
            p.Box(new Vector3(x - 0.13f, top - 0.05f, front + 0.012f), new Vector3(0.11f, 0.045f, 0.012f), white * 0.9f);
            for (int k = 0; k < 3; k++) p.Disc(new Vector3(x + 0.02f + k * 0.065f, top - 0.05f, front + 0.018f), Vector3.Back, k == 2 ? 0.024f : 0.016f, 0.026f, k == 2 ? Linen : rim, 12);
            // The door: a dished rim, dark glass with washing behind it.
            var door = new Vector3(x, top - 0.28f, front);
            var axis = new Transform3D(Pieces.Upright(Vector3.Back), door);
            p.Disc(door, Vector3.Back, 0.125f, 0.006f, new Color(0.14f, 0.17f, 0.2f), 20);
            var wash = Any(luck, Cloths);
            for (int k = 0; k < 5; k++) p.Turned(new Transform3D(new Basis(Vector3.Forward, luck.Randf() * 3f), door + new Vector3(luck.RandfRange(-0.06f, 0.06f), -0.035f - luck.Randf() * 0.045f, 0.004f)), [new(0.01f, -0.018f), new(0.042f, 0f), new(0.012f, 0.016f)], 7, k % 2 == 0 ? wash : Any(luck, Cloths));
            p.Ring(axis, 0.14f, 0.022f, 0.022f, 24, rim, 7);
            p.Box(door + new Vector3(0.155f, 0f, 0.02f), new Vector3(0.022f, 0.06f, 0.03f), rim * 0.8f);
        }
        float first = (size.X % 0.46f) / 2f + 0.23f;
        for (float x = first; x < size.X; x += 0.46f) Machine(x, 0.35f, -1.06f);
        // Soap over them, and folded towels.
        Shelf(p, 0f, size.X, 0.66f, -1.2f, 0.19f, Beech);
        for (float x = 0.08f; x < size.X - 0.1f;)
        {
            float what = luck.Randf();
            if (what < 0.35f) { p.Box(new Vector3(x + 0.045f, 0.66f + 0.075f, -1.2f), new Vector3(0.09f, 0.15f, 0.055f), Any(luck, Cloths), new Vector3(0f, luck.RandfRange(-15f, 15f), 0f)); p.Box(new Vector3(x + 0.045f, 0.75f, -1.171f), new Vector3(0.06f, 0.04f, 0.004f), Linen); x += 0.12f; }
            else if (what < 0.65f) { Bottle(p, x + 0.035f, 0.66f, -1.2f, 0.16f, 0.034f, Any(luck, Cloths)); x += 0.09f; }
            else if (what < 0.85f) { for (int k = 0; k < 3; k++) p.Box(new Vector3(x + 0.1f, 0.685f + k * 0.045f, -1.2f), new Vector3(0.19f - 0.01f * k, 0.04f, 0.15f), Any(luck, Cloths)); x += 0.24f; }
            else x += 0.12f;
        }
        // One nearer the glass; a table with a basket; a chair.
        float side = luck.Randf() < 0.5f ? 0.26f : size.X - 0.26f, away = side < size.X / 2f ? 1f : -1f;
        Machine(side, 0.3f, -0.36f);
        for (int k = 0; k < 3; k++) p.Box(new Vector3(side + 0.05f, 0.323f + k * 0.045f, -0.36f), new Vector3(0.24f - 0.02f * k, 0.042f, 0.2f), Cloths[(k * 2 + 1) % 7], new Vector3(0f, k * 6f, 0f));
        float tx = Mathf.Clamp(side + away * size.X * 0.5f, 0.4f, size.X - 0.4f);
        Table(p, new Vector3(tx, 0.12f, -0.5f), new Vector2(0.62f, 0.36f), Beech * 1.1f);
        p.Turned(Stood(tx - 0.08f, 0.12f, -0.5f), [new(0.1f, 0f), new(0.135f, 0.13f), new(0.145f, 0.13f), new(0.145f, 0.15f), new(0.125f, 0.15f)], 14, new Color(0.74f, 0.56f, 0.34f));
        for (int k = 1; k < 4; k++) p.Ring(Stood(tx - 0.08f, 0.12f + 0.033f * k, -0.5f), 0.105f + 0.009f * k, 0.005f, 0.005f, 14, Walnut, 4);
        for (int k = 0; k < 7; k++) p.Turned(new Transform3D(new Basis(new Vector3(luck.Randf(), 1f, luck.Randf()).Normalized(), luck.Randf() * 6f), new Vector3(tx - 0.08f + Mathf.Cos(k * 2.4f) * 0.06f, 0.275f + luck.Randf() * 0.03f, -0.5f + Mathf.Sin(k * 2.4f) * 0.06f)), [new(0.02f, -0.03f), new(0.065f, 0f), new(0.02f, 0.035f)], 7, Any(luck, Cloths));
        Bottle(p, tx + 0.2f, 0.12f, -0.47f, 0.18f, 0.034f, Cloths[1]);
        // The chair, its back to the wall.
        float cx = tx + away * (tx + away * 0.55f is > 0.2f and < 9f && tx + away * 0.55f < size.X - 0.1f ? 0.55f : -0.52f);
        p.Box(new Vector3(cx, -0.06f, -0.5f), new Vector3(0.28f, 0.025f, 0.28f), Cloths[0]);
        foreach (float a in new[] { -1f, 1f })
        {
            p.Rod(new Vector3(cx + a * 0.12f, -0.06f, -0.38f), new Vector3(cx + a * 0.13f, Low, -0.36f), 0.012f, Walnut);
            p.Rod(new Vector3(cx + a * 0.12f, 0.36f, -0.67f), new Vector3(cx + a * 0.13f, Low, -0.62f), 0.013f, Walnut);
        }
        for (int k = 0; k < 3; k++) p.Box(new Vector3(cx, 0.12f + k * 0.1f, -0.65f), new Vector3(0.25f, 0.045f, 0.014f), Walnut * 1.2f);
    }

    /// <summary>Something of cloth hung by its shoulders: widths and thickness from the neck down, folds along its hem.</summary>
    private static void Garment(Pieces p, Vector3 neck, float turn, float length, float flare, Color cloth, bool sleeves, float phase)
    {
        var basis = new Basis(Vector3.Up, turn);
        const int Round = 22;
        Vector3[] Ring(float y, float wide, float deep, float folds)
        {
            var ring = new Vector3[Round];
            for (int i = 0; i < Round; i++)
            {
                float a = i * Mathf.Tau / Round, f = 1f + folds * Mathf.Sin(a * 6f + phase);
                ring[i] = neck + basis * new Vector3(Mathf.Cos(a) * wide * (1f + folds * 0.3f * Mathf.Sin(a * 6f + phase)), y, Mathf.Sin(a) * deep * f);
            }
            return ring;
        }
        p.Loft([Ring(0f, 0.045f, 0.02f, 0f), Ring(-0.025f, 0.1f, 0.03f, 0f), Ring(-0.07f, 0.15f, 0.04f, 0f), Ring(-0.2f, 0.135f, 0.045f, 0.05f), Ring(-length * 0.55f - 0.05f, 0.125f + flare * 0.35f, 0.045f + flare * 0.25f, 0.18f), Ring(-length, 0.14f + flare, 0.05f + flare * 0.6f, 0.3f)], cloth);
        if (sleeves) foreach (float s in new[] { -1f, 1f })
        {
            Vector3 a = neck + basis * new Vector3(s * 0.125f, -0.065f, 0f), b = neck + basis * new Vector3(s * 0.185f, -0.24f, 0.012f), c = neck + basis * new Vector3(s * 0.18f, -0.4f, 0.03f);
            p.Rod(a, b, 0.038f, cloth * 0.93f, 8, 0.033f);
            p.Rod(b, c, 0.033f, cloth * 0.93f, 8, 0.028f);
            p.Rod(c, c + (c - b).Normalized() * 0.02f, 0.031f, cloth * 1.2f, 8);
        }
        p.Bent(0.004f, Tin, neck + Vector3.Down * 0.01f, neck + Vector3.Up * 0.035f, neck + new Vector3(0f, 0.055f, 0.015f));
    }

    private static void Clothes(Pieces p, Vector2 size, RandomNumberGenerator luck)
    {
        // A rail along the back, the clothes on it turned half away, as they hang.
        const float Rail = 0.98f;
        p.Rod(new Vector3(-0.1f, Rail, -1.05f), new Vector3(size.X + 0.1f, Rail, -1.05f), 0.012f, Tin, 8);
        for (float x = 0.14f; x < size.X - 0.08f; x += luck.RandfRange(0.13f, 0.2f))
        {
            if (luck.Randf() < 0.1f) continue;
            bool dress = luck.Randf() < 0.4f;
            Garment(p, new Vector3(x, Rail - 0.055f, -1.05f), luck.RandfRange(0.75f, 1.15f), dress ? luck.RandfRange(0.75f, 0.95f) : luck.RandfRange(0.48f, 0.6f), dress ? 0.07f : 0.01f, Any(luck, Cloths), !dress, luck.Randf() * 6f);
        }
        Shelf(p, 0f, size.X, 1.12f, -1.18f, 0.2f, Beech);
        for (float x = 0.2f; x < size.X - 0.15f; x += luck.RandfRange(0.32f, 0.5f))
        {
            // Hats.
            var felt = Any(luck, Cloths);
            p.Turned(Stood(x, 1.12f, -1.16f), [new(0.125f, 0f), new(0.13f, 0.008f), new(0.075f, 0.014f), new(0.072f, 0.07f), new(0.055f, 0.1f), new(0.02f, 0.095f)], 16, felt);
            p.Turned(Stood(x, 1.12f, -1.16f), [new(0.077f, 0.014f), new(0.076f, 0.034f)], 16, Ink, false);
        }
        // A dummy in a dress, a scarf round its neck.
        float dx = size.X * 0.3f;
        var gown = new Color(0.66f, 0.24f, 0.24f);
        p.Turned(Stood(dx, 0f, -0.5f), [new(0.03f, 0.86f), new(0.034f, 0.93f), new(0.05f, 0.965f), new(0.062f, 1.01f), new(0.06f, 1.06f), new(0.04f, 1.1f), new(0.01f, 1.115f)], 14, Linen);
        Garment(p, new Vector3(dx, 0.87f, -0.5f), 0.25f, 0.95f, 0.17f, gown, true, 1f);
        p.Ring(new Transform3D(new Basis(Vector3.Right, 0.25f), new Vector3(dx, 0.875f, -0.49f)), 0.045f, 0.022f, 0.02f, 14, Cloths[2], 7);
        p.Loft([Tail(0.86f, 0.02f), Tail(0.7f, 0.03f), Tail(0.55f, 0.034f)], Cloths[2]);
        Vector3[] Tail(float y, float w) => [new(dx + 0.03f - w, y, -0.425f - y * 0.02f + 0.02f), new(dx + 0.03f + w, y, -0.435f), new(dx + 0.03f + w, y, -0.445f), new(dx + 0.03f - w, y, -0.44f)];
        p.Turned(Stood(dx, 0.62f, -0.5f), [new(0.135f, 0f), new(0.133f, 0.03f)], 16, Ink, false);
        p.Rod(new Vector3(dx, 0f, -0.5f), new Vector3(dx, Low, -0.5f), 0.016f, Walnut);
        p.Turned(Stood(dx, Low, -0.5f), [new(0.16f, 0f), new(0.15f, 0.025f), new(0.03f, 0.05f)], 14, Walnut);
        // A table with what is folded, and shoes.
        float tx = size.X * 0.7f;
        Table(p, new Vector3(tx, 0.1f, -0.45f), new Vector2(Mathf.Min(0.85f, size.X * 0.45f), 0.4f), Beech);
        for (int s = 0; s < 3; s++)
        {
            float x = tx - 0.26f + s * 0.24f, y = 0.1f;
            for (int k = 0; k < 2 + (s * 2 + 1) % 4; k++, y += 0.036f)
                p.Loft([Fold(x - 0.095f, y), Fold(x + 0.095f, y)], Any(luck, Cloths));
        }
        static Vector3[] Fold(float x, float y) => [new(x, y + 0.004f, -0.6f), new(x, y + 0.034f, -0.6f), new(x, y + 0.035f, -0.41f), new(x, y + 0.018f, -0.395f), new(x, y + 0.002f, -0.41f)];
        foreach (float s in new[] { -0.045f, 0.045f })
        {
            float x = tx + 0.1f + s;
            p.Loft([Sole(-0.36f, 0.02f, 0.055f), Sole(-0.31f, 0.024f, 0.05f), Sole(-0.27f, 0.027f, 0.032f), Sole(-0.245f, 0.018f, 0.018f)], new Color(0.42f, 0.22f, 0.15f));
            Vector3[] Sole(float z, float w, float h) => [new(x - w, 0.1f, z), new(x + w, 0.1f, z), new(x + w * 0.8f, 0.1f + h, z), new(x - w * 0.8f, 0.1f + h, z)];
        }
    }

    private static void Florist(Pieces p, Vector2 size, RandomNumberGenerator luck)
    {
        // Steps of planks up the back, pots on each.
        for (int row = 0; row < 4; row++)
        {
            float y = -0.1f + row * 0.28f, z = -0.85f - row * 0.12f;
            p.Box(new Vector3(size.X / 2f, y - 0.015f, z), new Vector3(size.X + 0.2f, 0.03f, 0.19f), Beech);
            for (float x = 0.1f + luck.Randf() * 0.1f; x < size.X; x += luck.RandfRange(0.17f, 0.27f)) Potted(p, luck, x, y, z, luck.RandfRange(0.8f, 1.15f));
        }
        for (float x = 0.05f; x < size.X; x += size.X * 0.45f) p.Rod(new Vector3(x, Low, -0.78f), new Vector3(x, 0.85f, -1.25f), 0.02f, Walnut, 4);
        // Buckets of cut flowers.
        for (int i = 0; i < 3; i++)
        {
            float x = size.X * (0.2f + 0.28f * i), z = -0.42f - 0.06f * (i % 2);
            p.Turned(Stood(x, -0.15f, z), [new(0.085f, 0f), new(0.12f, 0.26f), new(0.128f, 0.26f), new(0.128f, 0.275f), new(0.11f, 0.275f)], 14, i == 1 ? Cloths[1] : Tin);
            p.Box(new Vector3(x, -0.33f, z), new Vector3(0.3f, 0.36f, 0.28f), Beech * 0.8f);
            Color bloom = Blooms[(i * 2 + 1) % 5], other = Blooms[(i + 2) % 5];
            for (int k = 0; k < 13; k++)
            {
                float a = k * 2.4f, r = 0.035f * Mathf.Sqrt(k);
                var top = new Vector3(x + Mathf.Cos(a) * r * 1.2f, 0.36f + luck.RandfRange(-0.05f, 0.09f) - r * 0.4f, z + Mathf.Sin(a) * r);
                var root = new Vector3(x + Mathf.Cos(a) * r * 0.5f, 0.1f, z + Mathf.Sin(a) * r * 0.5f);
                p.Rod(root, top, 0.004f, Greens[0], 4);
                Leaf(p, root.Lerp(top, 0.4f), root.Lerp(top, 0.6f) + new Vector3(Mathf.Cos(a), 0.4f, Mathf.Sin(a)) * 0.06f, 0.028f, Any(luck, Greens));
                Flower(p, top, luck.RandfRange(0.026f, 0.036f), k % 4 == 0 ? other : bloom);
            }
        }
        // By the glass a big one, its leaves arching.
        float bx = size.X - 0.24f;
        Pot(p, bx, -0.14f, -0.32f, 2.1f, new Color(0.34f, 0.46f, 0.48f));
        p.Box(new Vector3(bx, -0.32f, -0.32f), new Vector3(0.28f, 0.36f, 0.28f), Beech * 0.8f);
        for (int k = 0; k < 11; k++)
        {
            float a = k * 2.4f, r = luck.RandfRange(0.1f, 0.2f), h = luck.RandfRange(0.3f, 0.62f);
            Vector3 root = new(bx, 0.07f, -0.32f), bend = root + new Vector3(Mathf.Cos(a) * r * 0.5f, h * 0.7f, Mathf.Sin(a) * r * 0.5f), tip = root + new Vector3(Mathf.Cos(a) * r * 1.4f, h, Mathf.Sin(a) * r);
            p.Rod(root, bend, 0.007f, Greens[1], 5);
            Leaf(p, bend, tip, 0.09f, Any(luck, Greens));
        }
    }
}
