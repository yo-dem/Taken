using System.Collections.Generic;
using Godot;

namespace Taken.Game;

/// <summary>
/// Washing on lines from wall to wall, over the cat's head: out of reach, it sways a little.
/// </summary>
public partial class Alley
{
    private readonly List<(Node3D Node, Basis Still, Vector3 Axis, float Most, float Pace, float Phase)> _swaying = [];
    private readonly RandomNumberGenerator _above = new() { Seed = 5 }; // its own, so the rest stays as it was
    private float _swayT;

    private void Lines()
    {
        Washing(new Vector3(0f, 4.75f, 5.2f), new Vector3(Width, 4.6f, 5.7f), "trousers sheet socks tablecloth");
        Washing(new Vector3(0f, 3.35f, 7.5f), new Vector3(Width, 3.5f, 7.1f), "towel tablecloth trousers towel");
        Washing(new Vector3(0f, 4.9f, 11.2f), new Vector3(Width, 4.7f, 10.8f), "sheet trousers tablecloth socks");
        Washing(new Vector3(0f, 3.4f, 15.2f), new Vector3(Width, 3.55f, 14.8f), "tablecloth trousers sheet");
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
            case "tablecloth": // checked, with a border and a hem cut in points
                Part(on, new Vector3(0f, -0.27f, 0f), new Vector3(0.56f, 0.54f, Thin), cloth);
                var pale = cloth.Lerp(trim, 0.45f); // where one stripe lies, half the colour; where two cross, all of it
                float[] across = [-0.21f, -0.07f, 0.07f, 0.21f], down = [-0.09f, -0.23f, -0.37f];
                foreach (float x in across) Part(on, new Vector3(x, -0.27f, 0f), new Vector3(0.07f, 0.538f, Thin + 0.0015f), pale);
                foreach (float y in down)
                {
                    Part(on, new Vector3(0f, y, 0f), new Vector3(0.558f, 0.07f, Thin + 0.003f), pale);
                    foreach (float x in across) Part(on, new Vector3(x, y, 0f), new Vector3(0.07f, 0.07f, Thin + 0.0045f), trim);
                }
                Part(on, new Vector3(0f, -0.515f, 0f), new Vector3(0.562f, 0.035f, Thin + 0.006f), trim);
                for (int k = 0; k < 7; k++)
                {
                    float x = -0.24f + k * 0.08f;
                    on.AddChild(new MeshInstance3D { Mesh = Folded([new Vector3(x - 0.04f, -0.53f, 0f), new Vector3(x + 0.04f, -0.53f, 0f), new Vector3(x, -0.585f, 0f)]), MaterialOverride = Plain(trim) });
                }
                Peg(-0.25f); Peg(0f); Peg(0.25f);
                break;
            case "trousers":
                Part(on, new Vector3(0f, -0.07f, 0f), new Vector3(0.32f, 0.14f, Thin), cloth);
                Part(on, new Vector3(0f, -0.02f, 0f), new Vector3(0.325f, 0.035f, Thin + 0.004f), trim);
                foreach (float s in new[] { -1f, 1f }) Part(on, new Vector3(s * 0.088f, -0.38f, 0.001f * s), new Vector3(0.14f, 0.52f, Thin), cloth, new Vector3(0f, 0f, s * 2.5f));
                Peg(-0.13f); Peg(0.13f);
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
}
