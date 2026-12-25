using System.Collections.Generic;
using Godot;

namespace Taken.Game;

/// <summary>
/// Little hearts of folded paper that rise from two cats fond of each other: each comes up small, sways, drifts its own way,
/// and is gone. Left in the air as they are when the two part, until the last has gone.
/// </summary>
public sealed partial class Hearts : Node3D
{
    private sealed class One
    {
        public required MeshInstance3D Body;
        public Vector3 At, Way;
        public float Age, Lasts, Big, Sway, Turn;
    }

    private const int Most = 16;
    private static readonly Color[] Papers = [new(0.8f, 0.12f, 0.2f), new(0.88f, 0.24f, 0.34f), new(0.92f, 0.42f, 0.5f)];
    private static ArrayMesh? _fold;

    private readonly List<One> _flying = [];
    private readonly RandomNumberGenerator _rng = new();

    public Hearts() => TopLevel = true;

    /// <summary>One more, from there.</summary>
    public void Give(Vector3 from)
    {
        if (_flying.Count >= Most) return;
        var paper = Papers[_rng.RandiRange(0, Papers.Length - 1)];
        var body = new MeshInstance3D
        {
            Mesh = _fold ??= Fold(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = paper, Roughness = 0.9f, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                EmissionEnabled = true, Emission = paper, EmissionEnergyMultiplier = 0.45f, // (seen by night, in the shade of a wall too)
            },
        };
        AddChild(body);
        float way = _rng.Randf() * Mathf.Tau;
        var one = new One
        {
            Body = body, At = from + new Vector3(_rng.RandfRange(-0.02f, 0.02f), 0f, _rng.RandfRange(-0.02f, 0.02f)),
            Way = new Vector3(Mathf.Sin(way), 0f, Mathf.Cos(way)) * _rng.RandfRange(0.02f, 0.055f) + Vector3.Up * _rng.RandfRange(0.07f, 0.11f),
            Lasts = _rng.RandfRange(2.6f, 4f), Big = _rng.RandfRange(0.017f, 0.031f), Sway = _rng.Randf() * Mathf.Tau, Turn = _rng.RandfRange(-0.5f, 0.5f),
        };
        _flying.Add(one);
        Place(one);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        for (int i = _flying.Count - 1; i >= 0; i--)
        {
            var it = _flying[i];
            it.Age += dt;
            if (it.Age >= it.Lasts)
            {
                it.Body.QueueFree();
                _flying.RemoveAt(i);
                continue;
            }
            // They scatter: further aside the higher they are.
            it.At += new Vector3(it.Way.X, 0f, it.Way.Z) * ((0.4f + it.Age * 0.7f) * dt) + Vector3.Up * (it.Way.Y * dt);
            Place(it);
        }
    }

    private void Place(One it)
    {
        float u = it.Age / it.Lasts, sway = Mathf.Sin(it.Age * 2.6f + it.Sway);
        float grown = Mathf.SmoothStep(0f, 0.14f, u) * (1f + 0.25f * Mathf.Exp(-it.Age * 5f) * Mathf.Sin(it.Age * 16f)) * Mathf.Lerp(1f, 0.55f, Mathf.SmoothStep(0.6f, 1f, u));
        // More or less toward the view, rocking as paper does in the air.
        float yaw = GetViewport()?.GetCamera3D() is { } eye ? Mathf.Atan2(eye.GlobalPosition.X - it.At.X, eye.GlobalPosition.Z - it.At.Z) : 0f;
        var basis = Basis.FromEuler(new Vector3(-0.15f + 0.2f * Mathf.Cos(it.Age * 2.1f + it.Sway), yaw + it.Turn + 0.45f * sway, -0.3f * sway)).Scaled(Vector3.One * Mathf.Max(0.001f, it.Big * grown));
        var aside = Vector3.Right.Rotated(Vector3.Up, yaw) * (0.012f * sway * Mathf.Min(1f, it.Age));
        it.Body.GlobalTransform = new Transform3D(basis, it.At + aside);
        it.Body.Transparency = Mathf.SmoothStep(0.62f, 1f, u);
    }

    /// <summary>A heart a unit wide, folded down its middle.</summary>
    private static ArrayMesh Fold()
    {
        Vector2[] half = [new(0f, 0.27f), new(0.13f, 0.44f), new(0.3f, 0.47f), new(0.46f, 0.34f), new(0.48f, 0.13f), new(0.3f, -0.17f), new(0f, -0.5f)];
        var made = new SurfaceTool();
        made.Begin(Mesh.PrimitiveType.Triangles);
        made.SetSmoothGroup(uint.MaxValue); // flat: each side of the fold in its own light
        foreach (float side in new[] { 1f, -1f })
            for (int i = 1; i < half.Length - 1; i++)
            {
                int a = i, b = i + 1;
                if (side > 0f) (a, b) = (b, a);
                foreach (var p in new[] { half[0], half[side > 0f ? b : a], half[side > 0f ? a : b] })
                    made.AddVertex(new Vector3(p.X * side, p.Y, -0.45f * p.X));
            }
        made.GenerateNormals();
        return made.Commit();
    }
}
