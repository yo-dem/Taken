using System.Collections.Generic;
using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// What one sees over the roof's parapet: right below, other people's terraces, lit and lived in, and the narrow street
/// between; then a little town like those round Tokyo, low houses under tiled roofs going down into a valley
/// and up its far side, poles and wires, lamps, a train going over now and then. None of it can be reached: it has no
/// bodies, and only the terraces have real light. (All in the first lane's own space; -z is the way one looks out.)
/// </summary>
public partial class Alley
{
    private static readonly Vector3 TownFrom = new(1.5f, 0f, -4f); // the town is laid out in rings about this
    private Node3D _train = null!;

    /// <summary>How high the town's ground is, so far from the roof: down into the valley, then up.</summary>
    private static float TownGround(float far) => far < 24f ? Mathf.Lerp(-0.4f, -2.6f, Mathf.SmoothStep(9f, 24f, far)) : -2.6f + (far - 24f) * 0.155f + 0.0003f * (far - 24f) * (far - 24f);

    private void Around()
    {
        Flanks();
        Street();
        Terraces();
        Town();
    }

    /// <summary>The flanks of the two houses by the lane look this way.</summary>
    private void Flanks()
    {
        foreach (var (x, y, lit) in new[] { (-1.9f, 3.9f, true), (-3.6f, 3.9f, false), (-1.9f, 6.2f, false), (4.4f, 3.7f, false), (6f, 3.7f, true) })
        {
            Pane(-2, new Vector3(x, y, EndWall - 0.012f), new Vector2(0.7f, 1f), lit ? 1 : 2, Warm, lit ? 0.6f : 0f, new Vector2(2f, 2f));
            Box(new Vector3(x - 0.4f, y - 0.55f, EndWall - 0.07f), new Vector3(0.8f, 0.05f, 0.07f), Plain(new Color(0.45f, 0.44f, 0.43f)), false);
        }
    }

    // ---- The street and the terraces, near by ----

    /// <summary>The street behind the house, narrow, a lamp in it, and the poles that carry the wires.</summary>
    private void Street()
    {
        Box(new Vector3(-9f, -0.3f, -14.5f), new Vector3(21f, 0.3f, 8.2f), Night.Rough(new Color(0.2f, 0.2f, 0.24f), 0.1f, 0.2f, 1.6f, 0.3f, 0.0015f), false);
        var p = new Pieces();
        var concrete = new Color(0.42f, 0.41f, 0.45f);
        var poles = new List<Vector3>();
        foreach (var (x, z, high) in new[] { (-8.5f, -7.25f, 5.6f), (-1.15f, -7.05f, 5.4f), (4.45f, -7.1f, 5.5f), (11.2f, -7.4f, 5.6f) })
        {
            var foot = new Vector3(x, 0f, z);
            poles.Add(foot + Vector3.Up * high);
            p.Rod(foot, foot + Vector3.Up * high, 0.085f, concrete, 9, 0.06f);
            foreach (float y in new[] { high - 0.2f, high - 0.65f })
            {
                p.Box(foot + new Vector3(0f, y, 0f), new Vector3(0.05f, 0.05f, 0.95f), Iron * 1.6f);
                foreach (float s in new[] { -0.42f, -0.2f, 0.2f, 0.42f }) p.Turned(new Transform3D(Basis.Identity, foot + new Vector3(0f, y + 0.02f, s)), [new(0.014f, 0f), new(0.026f, 0.03f), new(0.014f, 0.05f), new(0.022f, 0.075f), new(0.01f, 0.095f)], 6, new Color(0.8f, 0.8f, 0.78f));
            }
            // The transformer, like a pail, and rungs to climb by.
            p.Turned(new Transform3D(Basis.Identity, foot + new Vector3(0.19f, high - 1.45f, 0.03f)), [new(0.11f, 0f), new(0.125f, 0.03f), new(0.125f, 0.38f), new(0.09f, 0.43f)], 10, concrete * 0.9f);
            for (int i = 0; i < 7; i++) p.Rod(foot + new Vector3(0f, 1.7f + i * 0.35f, i % 2 == 0 ? 0.05f : -0.05f), foot + new Vector3(0f, 1.7f + i * 0.35f, i % 2 == 0 ? 0.17f : -0.17f), 0.008f, Iron, 4);
        }
        for (int k = 0; k + 1 < poles.Count; k++)
        {
            int n = 0;
            foreach (float y in new[] { -0.1f, -0.55f })
                foreach (float s in new[] { -0.42f, 0.42f }) Wire(p, poles[k] + new Vector3(0f, y, s), poles[k + 1] + new Vector3(0f, y, s), 0.18f + 0.05f * (n++ % 3), 0.004f);
            Wire(p, poles[k] + new Vector3(0f, -0.8f, 0.06f), poles[k + 1] + new Vector3(0f, -0.8f, 0.06f), 0.2f, 0.007f);
        }
        // Down to the houses.
        Wire(p, poles[1] + new Vector3(0f, -0.55f, 0.42f), new Vector3(CellarRight + 0.2f, RoofHigh + 0.95f, CellarBack + 0.3f), 0.25f, 0.005f);
        Wire(p, poles[2] + new Vector3(0f, -0.55f, 0.42f), new Vector3(6.6f, 2.95f, -3.3f), 0.2f, 0.005f);
        Wire(p, poles[1] + new Vector3(0f, -0.55f, -0.42f), new Vector3(-0.4f, 1.9f, -9.4f), 0.2f, 0.005f);
        // The street's lamp, on the second pole.
        var lamp = poles[2] with { Y = 3.15f };
        p.Rod(lamp, lamp + new Vector3(-0.45f, 0.1f, 0f), 0.014f, Iron * 1.5f);
        p.Box(lamp + new Vector3(-0.55f, 0.1f, 0f), new Vector3(0.3f, 0.05f, 0.12f), Iron * 1.5f);
        p.Into(_roof, Plain).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        Night.Panel(_roof, lamp + new Vector3(-0.56f, 0.07f, 0f), new Vector3(0.22f, 0.012f, 0.08f), new Color(0.85f, 0.95f, 1f), 2.5f);
        // (Only downward: with no shadows it would light our own roof through the parapet.)
        _roof.AddChild(new SpotLight3D { Position = lamp + new Vector3(-0.56f, 0f, 0f), RotationDegrees = new Vector3(-90f, 0f, 0f), SpotAngle = 58f, SpotRange = 5f, LightColor = new Color(0.75f, 0.88f, 1f), LightEnergy = 4f, LightVolumetricFogEnergy = 0.5f });
    }

    private static void Wire(Pieces p, Vector3 a, Vector3 b, float sag, float thick)
    {
        const int Steps = 10;
        Vector3 At(int i) { float t = i / (float)Steps; return a.Lerp(b, t) + Vector3.Down * (sag * 4f * t * (1f - t)); }
        for (int i = 0; i < Steps; i++) p.Rod(At(i), At(i + 1), thick, Iron * 0.8f, 3);
    }

    private void TerraceLight(Vector3 at, Color colour, float energy, float range) =>
        _roof.AddChild(new OmniLight3D { Position = at, LightColor = colour, LightEnergy = energy, OmniRange = range, OmniAttenuation = 1f, LightVolumetricFogEnergy = 0.3f, LightSpecular = 0.2f });

    /// <summary>
    /// The neighbours' terraces: one hung with washing, one a garden in pots with a table laid, one with a bath of goldfish and
    /// a low table, one bare but for its water tank. Nobody is there; the doors stand open and lit.
    /// </summary>
    private void Terraces()
    {
        var p = new Pieces();
        var amber = new Color(1f, 0.68f, 0.38f);
        Color cream = new(0.62f, 0.56f, 0.5f), green = new(0.42f, 0.5f, 0.46f), blue = new(0.42f, 0.46f, 0.58f), rose = new(0.58f, 0.44f, 0.42f);

        // To the left: washing and a deck chair.
        var a = Terrace(p, new Vector3(-6.5f, 1.75f, -6.7f), new Vector2(5.05f, 5.9f), cream, new Color(0.4f, 0.42f, 0.45f), new Vector3(-5.9f, 0f, -3.1f), 1);
        Drying(p, a + new Vector3(2.4f, 0f, 1.3f), 2.1f, [new Color(0.86f, 0.84f, 0.8f), new Color(0.55f, 0.66f, 0.8f), new Color(0.88f, 0.62f, 0.5f)]);
        Drying(p, a + new Vector3(2.4f, 0f, 2.1f), 2.1f, [new Color(0.8f, 0.76f, 0.6f), new Color(0.86f, 0.86f, 0.88f)]);
        Lounger(p, a + new Vector3(3.9f, 0f, 3.9f), -28f, new Color(0.8f, 0.42f, 0.32f));
        Plants(p, a + new Vector3(4.65f, 0f, 1.2f), Vector3.Back, 5, 3);
        Lights(p, a + new Vector3(0.2f, 1.5f, 0.2f), a + new Vector3(4.8f, 1.5f, 5.6f), 13);
        TerraceLight(a + new Vector3(3.2f, 1.2f, 3.2f), amber, 1.5f, 4f);

        // To the right: pots everywhere, a table laid under a paper lantern.
        var b = Terrace(p, new Vector3(4.35f, 1.95f, -5.2f), new Vector2(4.9f, 4.45f), green, new Color(0.45f, 0.35f, 0.3f), new Vector3(7.4f, 0f, -2.3f), 2);
        Table(p, b + new Vector3(1.6f, 0f, 1.9f), 0.45f, Oak, true);
        foreach (float t in new[] { 0.4f, 2.6f, 4.4f }) Stool(p, b + new Vector3(1.6f, 0f, 1.9f) + new Vector3(0.62f, 0f, 0f).Rotated(Vector3.Up, t), new Color(0.75f, 0.35f, 0.3f));
        Plants(p, b + new Vector3(0.3f, 0f, 0.35f), Vector3.Right, 8, 9);
        Plants(p, b + new Vector3(0.28f, 0f, 0.9f), Vector3.Back, 6, 4);
        Paper(p, b + new Vector3(1.6f, 1.35f, 1.9f), amber);
        Paper(p, b + new Vector3(3.1f, 1.45f, 0.9f), new Color(1f, 0.5f, 0.32f));
        p.Rod(b + new Vector3(0.05f, 0f, 1.9f), b + new Vector3(0.05f, 1.72f, 1.9f), 0.018f, Iron * 1.4f);
        p.Rod(b + new Vector3(4.8f, 0f, 0.1f), b + new Vector3(4.8f, 1.85f, 0.1f), 0.018f, Iron * 1.4f);
        Wire(p, b + new Vector3(0.05f, 1.7f, 1.9f), b + new Vector3(4.8f, 1.83f, 0.1f), 0.14f, 0.004f);
        TerraceLight(b + new Vector3(1.8f, 1.2f, 1.7f), amber, 1.6f, 3.8f);

        // Across the street: a low table with cushions, a tub with goldfish, a wind chime's corner of bamboo.
        var c = Terrace(p, new Vector3(-3.4f, 0.95f, -12.9f), new Vector2(6.6f, 5f), rose, new Color(0.5f, 0.4f, 0.3f), new Vector3(-2.7f, 0f, -12.1f), 1);
        p.Box(c + new Vector3(4.3f, 0.03f, 3.1f), new Vector3(2.1f, 0.05f, 1.7f), new Color(0.6f, 0.6f, 0.4f)); // straw mats
        foreach (float x in new[] { 3.6f, 4.3f, 5f }) p.Box(c + new Vector3(x, 0.058f, 3.1f), new Vector3(0.025f, 0.01f, 1.7f), new Color(0.25f, 0.33f, 0.3f));
        Table(p, c + new Vector3(4.3f, 0.05f, 3.1f), 0.2f, Oak * 1.1f, true);
        foreach (var (x, z, tint) in new[] { (3.65f, 3.1f, new Color(0.5f, 0.3f, 0.45f)), (4.95f, 3.2f, new Color(0.3f, 0.4f, 0.6f)) }) p.Turned(new Transform3D(Basis.Identity, c + new Vector3(x, 0.055f, z)), [new(0.18f, 0f), new(0.2f, 0.03f), new(0.17f, 0.07f)], 8, tint);
        p.Turned(new Transform3D(Basis.Identity, c + new Vector3(2.4f, 0f, 3.8f)), [new(0.32f, 0f), new(0.38f, 0.26f), new(0.34f, 0.26f), new(0.33f, 0.2f)], 12, new Color(0.3f, 0.42f, 0.55f));
        p.Disc(c + new Vector3(2.4f, 0.21f, 3.8f), Vector3.Up, 0.335f, 0.01f, new Color(0.18f, 0.32f, 0.42f), 12);
        foreach (var (x, z) in new[] { (2.3f, 3.7f), (2.52f, 3.85f), (2.36f, 3.95f) }) p.Box(c + new Vector3(x, 0.217f, z), new Vector3(0.07f, 0.008f, 0.025f), new Color(0.95f, 0.4f, 0.2f), new Vector3(0f, x * 400f, 0f));
        Plants(p, c + new Vector3(6.2f, 0f, 0.5f), Vector3.Back, 7, 21);
        Lights(p, c + new Vector3(6.4f, 1.5f, 4.8f), c + new Vector3(1.5f, 1.6f, 0.5f), 14);
        Lights(p, c + new Vector3(6.4f, 1.5f, 0.3f), c + new Vector3(1.9f, 1.6f, 4.7f), 14);
        TerraceLight(c + new Vector3(4.1f, 1.2f, 3f), amber, 1.8f, 4.2f);

        // Further right: its tank, its air conditioners, futons left out, a few bulbs.
        var d = Terrace(p, new Vector3(4.7f, 0.7f, -13f), new Vector2(5.2f, 5.1f), blue, new Color(0.36f, 0.38f, 0.42f), new Vector3(7.7f, 0f, -12.2f), 2);
        Tank(p, d + new Vector3(0.9f, 0f, 1f));
        foreach (float x in new[] { 1.9f, 2.6f }) Cooler(p, d + new Vector3(x, 0f, 0.4f));
        for (int i = 0; i < 3; i++) p.Box(d + new Vector3(1.2f + i * 0.85f, 0.2f, 5.02f), new Vector3(0.75f, 0.36f, 0.26f), new[] { new Color(0.8f, 0.78f, 0.84f), new Color(0.72f, 0.5f, 0.56f), new Color(0.78f, 0.8f, 0.7f) }[i]); // futons over the parapet
        Lounger(p, d + new Vector3(3.3f, 0f, 3.6f), 200f, new Color(0.42f, 0.55f, 0.5f));
        TerraceLight(d + new Vector3(2.8f, 1.3f, 2.7f), new Color(1f, 0.74f, 0.46f), 1.7f, 4.2f);
        Lights(p, d + new Vector3(0.4f, 1.5f, 4.6f), d + new Vector3(4.8f, 1.6f, 3.2f), 11);
        p.Into(_roof, Plain).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    /// <summary>A house with a flat roof one sees down onto (its corner, its deck's height; how wide and deep), parapet and all, and a stair's head with its door open and lit. Gives the deck's corner.</summary>
    private Vector3 Terrace(Pieces p, Vector3 min, Vector2 size, Color wall, Color deck, Vector3 hut, int door)
    {
        const float Thick = 0.14f, High = 0.3f;
        var walls = Night.Rough(wall, 0.12f, 0.2f, 2.5f, 0.3f, 0.002f);
        walls.SetShaderParameter("age", 0.6f);
        var floor = Night.Rough(deck, 0.1f, 0.2f, 2f, 0.3f, 0.0015f);
        floor.SetShaderParameter("slab", 0.45f);
        Box(new Vector3(min.X, 0f, min.Z), new Vector3(size.X, min.Y, size.Y), walls, false);
        Box(min + new Vector3(0.05f, 0f, 0.05f), new Vector3(size.X - 0.1f, 0.012f, size.Y - 0.1f), floor, false);
        foreach (var (at, long_) in new[]
        {
            (min, new Vector3(size.X, High, Thick)), (min + new Vector3(0f, 0f, size.Y - Thick), new Vector3(size.X, High, Thick)),
            (min + new Vector3(0f, 0f, Thick), new Vector3(Thick, High, size.Y - 2f * Thick)), (min + new Vector3(size.X - Thick, 0f, Thick), new Vector3(Thick, High, size.Y - 2f * Thick)),
        })
        {
            Box(at, long_, walls, false);
            p.Box(at + new Vector3(long_.X / 2f, High + 0.02f, long_.Z / 2f), new Vector3(long_.X + 0.04f, 0.04f, long_.Z + 0.04f), wall * 0.85f);
        }
        // The stair's head: its door toward our roof (1: +x, 2: -x), light falling out of it.
        const float W = 1.1f, H = 1.75f;
        hut.Y = min.Y;
        Box(hut, new Vector3(W, H, W), walls, false);
        p.Box(hut + new Vector3(W / 2f, H + 0.03f, W / 2f), new Vector3(W + 0.2f, 0.06f, W + 0.2f), wall * 0.7f);
        float out_ = door == 1 ? 1f : -1f;
        var face = hut + new Vector3(door == 1 ? W : 0f, 0f, W / 2f);
        Night.Panel(_roof, face + new Vector3(out_ * 0.004f, 0.72f, 0f), new Vector3(0.012f, 1.36f, 0.62f), new Color(1f, 0.62f, 0.3f), 0.9f);
        foreach (float z in new[] { -0.33f, 0.33f }) p.Box(face + new Vector3(out_ * 0.012f, 0.72f, z), new Vector3(0.04f, 1.44f, 0.05f), wall * 0.6f);
        p.Box(face + new Vector3(out_ * 0.012f, 1.43f, 0f), new Vector3(0.04f, 0.05f, 0.7f), wall * 0.6f);
        // A short curtain in it, in strips.
        for (int i = 0; i < 3; i++) p.Box(face + new Vector3(out_ * 0.02f, 1.24f, (i - 1) * 0.2f), new Vector3(0.012f, 0.3f, 0.185f), new Color(0.2f, 0.26f, 0.45f), new Vector3(0f, 0f, out_ * (3f + 3f * i)));
        TerraceLight(face + new Vector3(out_ * 0.35f, 0.9f, 0f), new Color(1f, 0.66f, 0.36f), 0.8f, 2f);
        // A window lower down, over the street.
        Pane(-2, new Vector3(min.X + size.X * 0.4f, min.Y * 0.5f, min.Z + size.Y + 0.012f), new Vector2(0.9f, 0.7f), 1, Warm, 0.6f, new Vector2(2f, 1f));
        return min;
    }

    private void Lights(Pieces p, Vector3 a, Vector3 b, int bulbs)
    {
        foreach (var end in new[] { a, b }) p.Rod(end + Vector3.Down * 1.6f, end, 0.016f, Iron * 1.4f);
        Night.Bulbs(_roof, a, b, bulbs, 0.18f);
        Wire(p, a, b, 0.15f, 0.003f);
    }

    /// <summary>Washing on a pole between two stands.</summary>
    private static void Drying(Pieces p, Vector3 at, float wide, Color[] cloths)
    {
        var steel = Steel * 1.1f;
        foreach (float s in new[] { -1f, 1f })
        {
            var foot = at + new Vector3(s * wide / 2f, 0f, 0f);
            p.Rod(foot, foot + Vector3.Up * 1.12f, 0.014f, steel, 5);
            p.Rod(foot + new Vector3(0f, 0.02f, -0.22f), foot + new Vector3(0f, 0.02f, 0.22f), 0.016f, steel, 5);
        }
        p.Rod(at + new Vector3(-wide / 2f - 0.1f, 1.12f, 0f), at + new Vector3(wide / 2f + 0.1f, 1.12f, 0f), 0.013f, new Color(0.62f, 0.7f, 0.5f), 5);
        for (int i = 0; i < cloths.Length; i++)
        {
            float w = wide / cloths.Length - 0.14f, x = -wide / 2f + (i + 0.5f) * wide / cloths.Length, h = i % 2 == 0 ? 0.8f : 0.55f;
            foreach (float s in new[] { -1f, 1f }) p.Box(at + new Vector3(x, 1.13f - h * 0.5f, s * 0.028f), new Vector3(w, h * (s > 0f ? 1f : 0.86f), 0.008f), cloths[i], new Vector3(s * 2.5f, 0f, 0f));
        }
    }

    private static void Lounger(Pieces p, Vector3 at, float turn, Color cloth)
    {
        var basis = Basis.FromEuler(new Vector3(0f, Mathf.DegToRad(turn), 0f));
        Vector3 V(float x, float y, float z) => at + basis * new Vector3(x, y, z);
        foreach (float s in new[] { -0.26f, 0.26f })
        {
            p.Rod(V(s, 0.02f, -0.45f), V(s, 0.82f, 0.42f), 0.016f, Oak);
            p.Rod(V(s, 0.02f, 0.4f), V(s, 0.42f, -0.4f), 0.016f, Oak);
        }
        Vector3[] sag = [V(0f, 0.8f, 0.4f), V(0f, 0.45f, 0.16f), V(0f, 0.27f, -0.08f), V(0f, 0.4f, -0.38f)];
        var rings = new List<Vector3[]>();
        foreach (var c in sag) rings.Add([c + basis * new Vector3(-0.24f, 0f, 0f), c + basis * new Vector3(0.24f, 0f, 0f), c + basis * new Vector3(0.24f, -0.012f, -0.008f), c + basis * new Vector3(-0.24f, -0.012f, -0.008f)]);
        p.Loft(rings, cloth);
    }

    private static void Table(Pieces p, Vector3 at, float high, Color wood, bool laid)
    {
        p.Box(at + new Vector3(0f, high, 0f), new Vector3(0.75f, 0.035f, 0.55f), wood);
        foreach (float x in new[] { -0.32f, 0.32f }) foreach (float z in new[] { -0.22f, 0.22f }) p.Box(at + new Vector3(x, high / 2f, z), new Vector3(0.04f, high, 0.04f), wood * 0.8f);
        if (!laid) return;
        float top = high + 0.018f;
        p.Turned(new Transform3D(Basis.Identity, at + new Vector3(0.05f, top, 0.05f)), [new(0.05f, 0f), new(0.075f, 0.04f), new(0.06f, 0.085f), new(0.02f, 0.1f)], 9, new Color(0.35f, 0.45f, 0.4f)); // the teapot
        foreach (var (x, z) in new[] { (-0.2f, 0.12f), (0.24f, -0.1f), (-0.12f, -0.16f) }) p.Turned(new Transform3D(Basis.Identity, at + new Vector3(x, top, z)), [new(0.018f, 0f), new(0.028f, 0.045f), new(0.022f, 0.045f)], 7, new Color(0.85f, 0.82f, 0.75f));
        p.Disc(at + new Vector3(-0.02f, top + 0.006f, -0.02f), Vector3.Up, 0.07f, 0.012f, new Color(0.6f, 0.4f, 0.5f), 9);
    }

    private static void Stool(Pieces p, Vector3 at, Color seat)
    {
        p.Disc(at + Vector3.Up * 0.27f, Vector3.Up, 0.14f, 0.035f, seat, 9);
        for (int i = 0; i < 3; i++) p.Rod(at + new Vector3(0.12f, 0f, 0f).Rotated(Vector3.Up, i * 2.09f), at + new Vector3(0.07f, 0.26f, 0f).Rotated(Vector3.Up, i * 2.09f), 0.012f, Iron * 1.5f, 5);
    }

    /// <summary>Pots in a row, each with something else in it.</summary>
    private static void Plants(Pieces p, Vector3 at, Vector3 along, int count, ulong seed)
    {
        var random = new RandomNumberGenerator { Seed = seed };
        for (int i = 0; i < count; i++)
        {
            float r = random.RandfRange(0.07f, 0.13f), h = r * 1.7f;
            at += along * (r + 0.05f);
            var foot = at + new Vector3(random.RandfRange(-0.04f, 0.04f), 0f, random.RandfRange(-0.04f, 0.04f));
            p.Turned(new Transform3D(Basis.Identity, foot), [new(r * 0.7f, 0f), new(r, h), new(r * 0.85f, h), new(r * 0.8f, h * 0.85f)], 8, i % 3 == 0 ? new Color(0.4f, 0.46f, 0.6f) : new Color(0.68f, 0.38f, 0.28f));
            var leaf = new Color(0.28f, 0.45f, 0.3f).Lerp(new Color(0.45f, 0.55f, 0.32f), random.Randf());
            var crown = foot + Vector3.Up * h;
            if (i % 3 == 2) p.Turned(new Transform3D(Basis.Identity, crown), [new(0.02f, 0f), new(r * 1.5f, r * 1.2f), new(r * 1.2f, r * 2.4f), new(0.01f, r * 3.4f)], 7, leaf); // a little bush
            else for (int k = 0; k < 8; k++)
            {
                var way = new Vector3(Mathf.Cos(k * 0.79f), 0f, Mathf.Sin(k * 0.79f));
                float reach = random.RandfRange(0.8f, 1.6f) * r, tall = random.RandfRange(1.5f, 4f) * r;
                p.Rod(crown, crown + way * reach + Vector3.Up * tall, r * 0.16f, leaf, 4, 0.002f);
                if (i % 3 == 1 && k % 2 == 0) p.Turned(new Transform3D(Basis.Identity, crown + way * reach + Vector3.Up * tall), [new(0.004f, -0.02f), new(0.03f, 0f), new(0.004f, 0.02f)], 6, k % 4 == 0 ? new Color(0.92f, 0.5f, 0.55f) : new Color(0.92f, 0.84f, 0.6f));
            }
            at += along * (r + 0.05f);
        }
    }

    /// <summary>A round paper lantern hanging from a wire, ribbed.</summary>
    private void Paper(Pieces p, Vector3 at, Color colour)
    {
        var own = new Pieces();
        var profile = new List<Vector2>();
        for (int i = 0; i <= 8; i++) profile.Add(new Vector2(0.05f + 0.11f * Mathf.Sin(i / 8f * Mathf.Pi) - (i % 2 == 1 ? 0.004f : 0f), i * 0.03f));
        own.Turned(new Transform3D(Basis.Identity, at), profile, 10, colour);
        own.Into(_roof, c => new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = c * 1.25f }).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        foreach (float y in new[] { -0.01f, 0.245f }) p.Disc(at + Vector3.Up * y, Vector3.Up, 0.052f, 0.02f, Iron, 10);
        p.Rod(at + Vector3.Up * 0.25f, at + Vector3.Up * 0.36f, 0.003f, Iron, 3);
    }

    private static void Tank(Pieces p, Vector3 at)
    {
        foreach (float x in new[] { -0.3f, 0.3f }) foreach (float z in new[] { -0.3f, 0.3f }) p.Rod(at + new Vector3(x, 0f, z), at + new Vector3(x * 0.9f, 0.75f, z * 0.9f), 0.022f, Iron * 1.6f, 5);
        p.Turned(new Transform3D(Basis.Identity, at + Vector3.Up * 0.75f), [new(0.42f, 0f), new(0.44f, 0.05f), new(0.44f, 0.75f), new(0.4f, 0.8f), new(0.1f, 0.92f)], 12, new Color(0.6f, 0.62f, 0.66f));
        p.Bent(0.02f, Iron * 1.6f, at + new Vector3(0.4f, 0f, 0f), at + new Vector3(0.4f, 0.6f, 0f), at + new Vector3(0.3f, 0.78f, 0f));
    }

    private static void Cooler(Pieces p, Vector3 at)
    {
        p.Box(at + new Vector3(0f, 0.27f, 0f), new Vector3(0.55f, 0.44f, 0.24f), new Color(0.7f, 0.69f, 0.66f));
        p.Disc(at + new Vector3(-0.08f, 0.27f, 0.125f), Vector3.Back, 0.17f, 0.012f, new Color(0.3f, 0.31f, 0.34f), 12);
        foreach (float x in new[] { -0.2f, 0.2f }) p.Box(at + new Vector3(x, 0.025f, 0f), new Vector3(0.06f, 0.05f, 0.28f), new Color(0.4f, 0.4f, 0.42f));
    }

    // ---- The town, further off: drawn without light, each kind of thing once, many times over ----

    private void Town()
    {
        var shader = GD.Load<Shader>("res://scenes/alley/skyline.gdshader");
        var look = new ShaderMaterial { Shader = shader };
        var flat = new ShaderMaterial { Shader = shader };
        flat.SetShaderParameter("flats", 1f);
        var random = new RandomNumberGenerator { Seed = 77 };
        List<Transform3D> houses = [], blocks = [], lamps = [];
        const float Most = 2.2f; // how far round it goes, either way (radians): beyond are the houses by the lane
        Vector3 Out(float turn, float far) => new(TownFrom.X + Mathf.Sin(turn) * far, 0f, TownFrom.Z - Mathf.Cos(turn) * far);
        int ring = 0;
        for (float far = 13.5f; far < 74f; ring++)
        {
            // Smaller the further, so that the valley seems wider than it is.
            float small = Mathf.Lerp(1f, 0.5f, Mathf.Clamp((far - 14f) / 60f, 0f, 1f));
            for (float turn = -Most + random.Randf() * 0.1f; turn < Most;)
            {
                float wide = random.RandfRange(3.2f, 4.8f) * small, deep = random.RandfRange(2.6f, 3.4f) * small, high = random.RandfRange(2.3f, 3.2f) * small;
                float step = (wide + random.RandfRange(0.3f, 0.9f) * small) / far;
                var at = Out(turn + step / 2f, far + random.RandfRange(-0.3f, 0.3f) * small) + Vector3.Up * TownGround(far);
                turn += step + (random.Randf() < 0.12f ? 1.8f * small / far : 0f); // a side street now and then
                float yaw = -(turn - step / 2f) + random.RandfRange(-0.05f, 0.05f) + (random.Randf() < 0.3f ? Mathf.Pi / 2f : 0f);
                bool block = far > 26f && random.Randf() < 0.045f;
                if (block) (wide, deep, high) = (6.5f * small, 2.4f * small, 5.6f * small);
                (block ? blocks : houses).Add(new Transform3D(new Basis(Vector3.Up, yaw).ScaledLocal(new Vector3(wide, high, deep)), at + Vector3.Down * 0.3f));
            }
            far += (ring % 3 == 2 ? 5.4f : 3.7f) * small;
            if (ring % 3 != 2) continue;
            // Along the wider streets, lamps.
            for (float turn = -Most; turn < Most; turn += 5.5f * small / far)
            {
                var at = Out(turn, far - 2.3f * small) + Vector3.Up * (TownGround(far) + 2.6f * small);
                lamps.Add(new Transform3D(Basis.FromScale(Vector3.One * small), at));
            }
        }
        void Many(string name, Mesh mesh, List<Transform3D> where, Material material)
        {
            var many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = where.Count };
            for (int i = 0; i < where.Count; i++) many.SetInstanceTransform(i, where[i]);
            _roof.AddChild(new MultiMeshInstance3D { Name = name, Multimesh = many, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        Many("Houses", House(), houses, look);
        Many("Flats", House(true), blocks, flat);
        Many("Lamps", new BoxMesh { Size = new Vector3(0.16f, 0.1f, 0.16f) }, lamps, new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1f, 0.8f, 0.52f) * 1.6f, DisableFog = true });

        // The ground they stand on.
        var ground = new SurfaceTool();
        ground.Begin(Mesh.PrimitiveType.Triangles);
        ground.SetColor(new Color(0f, 1f, 0f));
        const int Round = 26, Rings = 14;
        Vector3 On(int i, int k) { float far = Mathf.Lerp(9f, 78f, k / (float)Rings); return Out(Mathf.Lerp(-2.4f, 2.4f, i / (float)Round), far) + Vector3.Up * (TownGround(far) - 0.05f); }
        for (int i = 0; i < Round; i++)
            for (int k = 0; k < Rings; k++)
                foreach (var v in new[] { On(i, k), On(i, k + 1), On(i + 1, k + 1), On(i, k), On(i + 1, k + 1), On(i + 1, k) }) { ground.SetNormal(Vector3.Up); ground.AddVertex(v); }
        _roof.AddChild(new MeshInstance3D { Name = "Valley", Mesh = ground.Commit(), MaterialOverride = look, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });

        // The railway on its pillars, and poles standing out here and there: dark shapes, a little paler far off.
        var p = new Pieces();
        Color dark = new(0.1f, 0.075f, 0.18f), paler = new(0.16f, 0.11f, 0.24f);
        p.Box(new Vector3(0f, RailAt.Y - 0.2f, RailAt.Z), new Vector3(110f, 0.3f, 1.1f), paler);
        for (float x = -54f; x < 55f; x += 4.5f)
        {
            p.Box(new Vector3(x, RailAt.Y - 3f, RailAt.Z), new Vector3(0.35f, 5.6f, 0.6f), paler * 0.85f);
            p.Rod(new Vector3(x + 2f, RailAt.Y, RailAt.Z + 0.5f), new Vector3(x + 2f, RailAt.Y + 1.5f, RailAt.Z + 0.5f), 0.03f, paler, 4);
        }
        foreach (var (turn, far) in new[] { (-0.75f, 15.3f), (-0.38f, 16.4f), (0.02f, 15.6f), (0.42f, 16.2f), (0.8f, 15.4f) })
        {
            var foot = Out(turn, far) + Vector3.Up * TownGround(far);
            var next = Out(turn + 0.4f, far) + Vector3.Up * (TownGround(far) + 5.4f);
            p.Rod(foot, foot + Vector3.Up * 5.6f, 0.08f, dark, 6, 0.05f);
            foreach (float y in new[] { 5.4f, 5f })
            {
                var side = Out(turn, 1f) - TownFrom;
                p.Rod(foot + Vector3.Up * y - side * 0.45f, foot + Vector3.Up * y + side * 0.45f, 0.022f, dark, 4);
                foreach (float s in new[] { -0.4f, 0.4f }) if (turn < 0.7f) Wire(p, foot + Vector3.Up * y + side * s, next + Vector3.Up * (y - 5.4f) + side * s, 0.35f, 0.011f);
            }
        }
        p.Into(_roof, c => new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = c, DisableFog = true }).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        Train();
    }

    private static readonly Vector3 RailAt = new(0f, 3.35f, -36f);

    /// <summary>A train of five cars, its windows lit, going over from one side to the other now and then.</summary>
    private void Train()
    {
        _train = new Node3D { Name = "Train", Position = RailAt, Visible = false };
        _roof.AddChild(_train);
        var (body, lit) = (new Pieces(), new Pieces());
        for (int i = 0; i < 5; i++)
        {
            float x = i * 4.1f;
            body.Box(new Vector3(x, 0.55f, 0f), new Vector3(3.95f, 0.95f, 0.8f), new Color(0.3f, 0.27f, 0.42f));
            body.Box(new Vector3(x, 0.32f, 0.403f), new Vector3(3.95f, 0.07f, 0.01f), new Color(0.62f, 0.36f, 0.3f));
            for (int k = 0; k < 8; k++) lit.Box(new Vector3(x - 1.66f + k * 0.475f, 0.66f, 0.404f), new Vector3(k % 3 == 1 ? 0.24f : 0.38f, 0.34f, 0.01f), new Color(1f, 0.86f, 0.62f));
        }
        foreach (var (pieces, bright) in new[] { (body, 1f), (lit, 1.25f) })
            pieces.Into(_train, c => new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = c * bright, DisableFog = true }).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    /// <summary>It goes over every 48 seconds, one way and then the other.</summary>
    private void RunTrain()
    {
        const float Every = 48f, Speed = 8.5f, Half = 62f;
        float now = Time.GetTicksMsec() / 1000f + 38f, t = now % Every;
        float x = t * Speed - Half;
        _train.Visible = x < Half;
        _train.Position = RailAt with { X = (int)(now / Every) % 2 == 0 ? x - 8f : -x - 8f };
    }

    /// <summary>A house a metre each way, up to its eaves; its roof over them (a gable, the ridge along x), or flat with a rim and a hut on it.</summary>
    private static ArrayMesh House(bool flat = false)
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        void Face(Color colour, params Vector3[] v)
        {
            var normal = (v[2] - v[0]).Cross(v[1] - v[0]).Normalized();
            for (int i = 1; i + 1 < v.Length; i++) foreach (var at in new[] { v[0], v[i], v[i + 1] }) { tool.SetColor(colour); tool.SetNormal(normal); tool.AddVertex(at); }
        }
        void Walls(Vector3 a, Vector3 b, Color c)
        {
            Face(c, new(a.X, a.Y, b.Z), new(a.X, b.Y, b.Z), new(b.X, b.Y, b.Z), new(b.X, a.Y, b.Z));
            Face(c, new(b.X, a.Y, a.Z), new(b.X, b.Y, a.Z), new(a.X, b.Y, a.Z), new(a.X, a.Y, a.Z));
            Face(c, new(b.X, a.Y, b.Z), new(b.X, b.Y, b.Z), new(b.X, b.Y, a.Z), new(b.X, a.Y, a.Z));
            Face(c, new(a.X, a.Y, a.Z), new(a.X, b.Y, a.Z), new(a.X, b.Y, b.Z), new(a.X, a.Y, b.Z));
        }
        Color wall = Colors.Black, roof = new(1f, 0f, 0f);
        Walls(new(-0.5f, 0f, -0.5f), new(0.5f, 1f, 0.5f), wall);
        if (flat)
        {
            Walls(new(-0.52f, 1f, -0.53f), new(0.52f, 1.05f, 0.53f), roof);
            Face(roof, new(-0.52f, 1.05f, 0.53f), new(-0.52f, 1.05f, -0.53f), new(0.52f, 1.05f, -0.53f), new(0.52f, 1.05f, 0.53f));
            Walls(new(0.18f, 1.05f, -0.3f), new(0.36f, 1.25f, 0.25f), roof);
            Face(roof, new(0.18f, 1.25f, 0.25f), new(0.18f, 1.25f, -0.3f), new(0.36f, 1.25f, -0.3f), new(0.36f, 1.25f, 0.25f));
        }
        else
        {
            const float X = 0.57f, Z = 0.63f, Eaves = 0.93f, Ridge = 1.42f;
            Face(roof, new(-X, Eaves, Z), new(-X, Ridge, 0f), new(X, Ridge, 0f), new(X, Eaves, Z));
            Face(roof, new(X, Eaves, -Z), new(X, Ridge, 0f), new(-X, Ridge, 0f), new(-X, Eaves, -Z));
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 a = new(s * 0.5f, 1f, 0.5f), b = new(s * 0.5f, 1f, -0.5f), top = new(s * 0.5f, Ridge - 0.04f, 0f);
                Face(roof, s > 0f ? [a, top, b] : [b, top, a]);
            }
        }
        return tool.Commit();
    }
}
