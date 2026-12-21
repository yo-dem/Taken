using Godot;

namespace Taken.Meadow;

/// <summary>
/// A few small glowing butterflies meandering over the grass round the cat, a hand above it, each on a
/// wandering course of its own; one that strays too far comes back in near the cat. Their wings beat
/// in scenes/meadow/butterfly.gdshader.
/// </summary>
public partial class Butterflies : Node3D
{
    private const int Count = 16;
    private const float Range = 7f;

    public Node3D? Around;
    private Terraces _land = null!;
    private MultiMesh _mesh = null!;
    private readonly Vector3[] _at = new Vector3[Count];
    private readonly float[] _heading = new float[Count], _turn = new float[Count], _height = new float[Count];
    private readonly RandomNumberGenerator _random = new() { Seed = 31 };
    private float _time;

    private static readonly Color[] Colors =
    [
        new(0.2f, 0.95f, 1f), new(1f, 0.35f, 0.9f), new(0.65f, 0.45f, 1f), new(1f, 0.7f, 0.3f), new(0.45f, 1f, 0.7f),
    ];

    public void Build(Terraces land)
    {
        _land = land;
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://scenes/meadow/butterfly.gdshader") };
        var wings = Wings();
        wings.SurfaceSetMaterial(0, material);
        _mesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = wings,
            InstanceCount = Count,
        };
        for (int i = 0; i < Count; i++)
        {
            var c = Colors[i % Colors.Length];
            _mesh.SetInstanceCustomData(i, new Color(c.R * 1.6f, c.G * 1.6f, c.B * 1.6f, _random.Randf()));
            Respawn(i, Vector3.Zero, true);
        }
        AddChild(new MultiMeshInstance3D { Multimesh = _mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 50f });
    }

    private void Respawn(int i, Vector3 near, bool anywhere)
    {
        float a = _random.RandfRange(0f, Mathf.Tau), r = anywhere ? _random.RandfRange(0.5f, Range) : Range * 0.9f;
        _at[i] = near + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
        _heading[i] = _random.RandfRange(0f, Mathf.Tau);
        _height[i] = _random.RandfRange(0.12f, 0.45f);
        _at[i].Y = _land.HeightAt(_at[i].X, _at[i].Z) + _height[i];
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        var centre = Around?.GlobalPosition ?? Vector3.Zero;
        for (int i = 0; i < Count; i++)
        {
            // A wandering course: the turn itself drifts, now one way, now the other.
            _turn[i] += _random.RandfRange(-1f, 1f) * dt * 4f;
            _turn[i] = Mathf.Clamp(_turn[i], -1.6f, 1.6f);
            _heading[i] += _turn[i] * dt;
            float speed = 0.35f + 0.15f * Mathf.Sin(_time * 1.3f + i);
            var move = new Vector3(Mathf.Cos(_heading[i]), 0f, Mathf.Sin(_heading[i])) * speed * dt;
            _at[i] += move;
            // Bobbing up and down a little over the ground, never into a step.
            float ground = _land.HeightAt(_at[i].X, _at[i].Z);
            float want = ground + _height[i] + 0.05f * Mathf.Sin(_time * 3.1f + i * 2f);
            _at[i].Y += (want - _at[i].Y) * (1f - Mathf.Exp(-dt * 3f));
            if (new Vector2(_at[i].X - centre.X, _at[i].Z - centre.Z).Length() > Range) Respawn(i, centre, false);
            var basis = new Basis(Vector3.Up, Mathf.Atan2(move.X, move.Z)).Scaled(Vector3.One);
            _mesh.SetInstanceTransform(i, new Transform3D(basis, _at[i]));
        }
    }

    /// <summary>Two wings, either side of the body, about 4 cm across; UV x: 0 at the body, 1 at the wing's edge.</summary>
    private static ArrayMesh Wings()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        void V(float x, float z, float edge) { st.SetUV(new Vector2(edge, 0f)); st.AddVertex(new Vector3(x, 0f, z)); }
        foreach (float s in new[] { -1f, 1f })
        {
            // A fore wing and a smaller hind wing.
            V(0f, 0.004f, 0f); V(s * 0.02f, 0.014f, 1f); V(s * 0.018f, -0.002f, 1f);
            V(0f, -0.002f, 0f); V(s * 0.014f, -0.006f, 1f); V(s * 0.008f, -0.014f, 1f);
        }
        return st.Commit();
    }
}
