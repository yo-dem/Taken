using System.Collections.Generic;
using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// A ball of wool: the paw key near one and the cat bats at it, and, held, goes after it. It rolls, bounces off what it meets,
/// hops down steps and kerbs, and leaves its thread behind it; the cat walking into it sends it along too. It bars no way (the cat's
/// body takes no notice of it), never breaks, and can be played with for ever. Alley.Wool.cs draws and places them.
/// </summary>
public partial class Wool : CharacterBody3D, IBatted
{
    public const float Radius = 0.038f;

    /// <summary>What is seen of it, rolling; its thread (its points in the world's space).</summary>
    public required Node3D Ball;
    public required Material Thread;

    /// <summary>What lies flat on the floor without a body, a rug, a mat: where its middle is, how large (half), how thick. The ball and its thread go over it.</summary>
    public required List<(Transform3D At, Vector2 Half, float Thick)> Mats;

    /// <summary>The cat, that sends it along by walking into it.</summary>
    public CatController? Cat;

    public bool Stands => true;
    public Vector3 Place => GlobalPosition + Vector3.Down * Radius;
    public float Reach(Vector3 way) => Radius;

    private const float Drag = 0.75f, Bounce = 0.42f, Most = 2.2f;     // how it slows, rolling (m/s²); what is left of its speed after meeting something; its greatest speed
    private const float Every = 0.02f, Thick = 0.0016f;                // its thread: a point so often (metres), how thick (half)
    private const int Points = 130;
    private readonly List<Vector3> _thread = [];
    private readonly RandomNumberGenerator _random = new() { Seed = 7 };
    private MeshInstance3D _line = null!;
    private Vector3 _speed, _began;
    private float _wave;
    private bool _on, _rests;

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask) = (0u, uint.MaxValue ^ CatController.SlopeLayer ^ CatController.PawLayer ^ CatController.StairLayer); // the slabs of a stair, not the incline
        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = Radius } });
        if (Cat is not null) AddCollisionExceptionWith(Cat);
        AddChild(_line = new MeshInstance3D { TopLevel = true, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _line.GlobalTransform = Transform3D.Identity;
        _began = GlobalPosition;
        // A first end of it, curled up beside it.
        for (int i = 0; i < 16; i++) _thread.Add(Place + new Vector3(0.2f - 0.0125f * i, Thick, 0f) + new Vector3(0f, 0f, 0.034f * Mathf.Sin(i * 0.75f) * (1f - i / 16f)));
        Spin();
    }

    /// <summary>Struck that way: a tap only rocks it, a blow sends it rolling, a little up and never quite straight.</summary>
    public void Hit(Vector3 way, float far)
    {
        if (far < 0.02f) _speed += way * 0.09f;
        else _speed = way.Rotated(Vector3.Up, _random.RandfRange(-0.35f, 0.35f)) * _random.RandfRange(1.1f, 1.45f) + Vector3.Up * _random.RandfRange(0.25f, 0.6f);
        _rests = false;
    }

    /// <summary>Sent off so (for checking).</summary>
    public void Send(Vector3 speed) => (_speed, _rests) = (speed, false);

    public bool Rests => _rests;

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        Nudge();
        if (_rests) return;
        _speed += Vector3.Down * 9.8f * dt;
        var was = GlobalPosition;
        var motion = _speed * dt;
        bool on = false;
        for (int i = 0; i < 4 && MoveAndCollide(motion) is { } met; i++)
        {
            var n = met.GetNormal();
            float into = _speed.Dot(n);
            on |= n.Y > 0.6f;
            if (into < 0f) _speed -= n * into * (into < -0.45f || n.Y < 0.6f ? 1f + Bounce : 1f);
            motion = met.GetRemainder().Slide(n);
        }
        _on = on;
        var flat = _speed with { Y = 0f };
        if (on) flat = flat.MoveToward(Vector3.Zero, Drag * dt);
        flat = flat.LimitLength(Most);
        _speed = flat with { Y = _speed.Y };

        // It turns as far as it goes.
        var gone = (GlobalPosition - was) with { Y = 0f };
        if (gone.LengthSquared() > 1e-10f) Ball.Quaternion = (new Quaternion(Vector3.Up.Cross(gone).Normalized(), gone.Length() / Radius) * Ball.Quaternion).Normalized();
        if (on && flat.Length() < 0.015f && Mathf.Abs(_speed.Y) < 0.2f) (_rests, _speed) = (true, Vector3.Zero);
        if (GlobalPosition.Y < _began.Y - 6f) // (out of the world: back where it was)
        {
            if (Shot.Args.ContainsKey("jumplog")) GD.Print($"LOST {Name} at={GlobalPosition:0.00}");
            (GlobalPosition, _speed) = (_began, Vector3.Zero);
            _thread.Clear();
        }
        Unwind(was);
    }

    /// <summary>The cat going against it: along before it, or aside.</summary>
    private void Nudge()
    {
        if (Cat is null || Cat.Cat.Speed < 0.03f) return;
        var ahead = Cat.GlobalBasis.Z;
        var off = GlobalPosition - Cat.GlobalPosition;
        if (off.LengthSquared() > 0.09f || off.Y is < -0.03f or > 0.12f) return;
        off.Y = 0f;
        var from = off - ahead * Mathf.Clamp(off.Dot(ahead), -0.08f, 0.06f);
        float far = from.Length();
        if (far > Radius + 0.035f) return;
        var way = far < 0.003f ? ahead.Cross(Vector3.Up) : from / far;
        float want = Mathf.Max(0f, ahead.Dot(way)) * Cat.Cat.Speed * 1.25f + 0.12f, has = _speed.Dot(way);
        if (has >= want) return;
        _speed += way * (want - has);
        _rests = false;
    }

    /// <summary>How thick what lies on the floor there is.</summary>
    private float Over(Vector3 foot)
    {
        foreach (var (at, half, thick) in Mats)
            if (at.AffineInverse() * foot is var p && Mathf.Abs(p.X) < half.X && Mathf.Abs(p.Z) < half.Y && p.Y is > -0.02f and < 0.03f) return thick;
        return 0f;
    }

    // ---- Its thread ----

    /// <summary>On the floor behind it, not quite straight; what is oldest of it comes along at the far end.</summary>
    private void Unwind(Vector3 was)
    {
        float over = Over(Place);
        Ball.Position = Vector3.Up * over;
        var at = Place + Vector3.Up * (Thick + over);
        if (_on && (_thread.Count == 0 || at.DistanceTo(_thread[^1]) > Every))
        {
            var side = (GlobalPosition - was) with { Y = 0f };
            _wave += _random.RandfRange(0.25f, 0.75f);
            if (side.LengthSquared() > 1e-10f) at += side.Normalized().Cross(Vector3.Up) * 0.006f * Mathf.Sin(_wave);
            _thread.Add(at);
            if (_thread.Count > Points) _thread.RemoveAt(0);
        }
        Spin();
    }

    private void Spin()
    {
        int n = _thread.Count + 1;
        if (n < 3) { _line.Mesh = null; return; }
        var corners = new Vector3[n * 3];
        var normals = new Vector3[n * 3];
        var faces = new int[(n - 1) * 18];
        Vector3 P(int i) => i < n - 1 ? _thread[i] : Place + Vector3.Up * Thick + Ball.Position;
        for (int i = 0; i < n; i++)
        {
            var along = P(Mathf.Min(i + 1, n - 1)) - P(Mathf.Max(i - 1, 0));
            var side = along.Cross(Vector3.Up);
            side = side.LengthSquared() < 1e-9f ? Vector3.Right : side.Normalized();
            for (int k = 0; k < 3; k++)
            {
                float a = Mathf.Pi / 2f + k * Mathf.Tau / 3f;
                var out_ = side * Mathf.Cos(a) + Vector3.Up * Mathf.Sin(a);
                (corners[i * 3 + k], normals[i * 3 + k]) = (P(i) + out_ * Thick, (out_ + Vector3.Up * 0.6f).Normalized());
            }
        }
        for (int i = 0, f = 0; i + 1 < n; i++)
            for (int k = 0; k < 3; k++)
            {
                int a = i * 3 + k, b = i * 3 + (k + 1) % 3;
                foreach (int v in new[] { a, b, a + 3, b, b + 3, a + 3 }) faces[f++] = v;
            }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        (arrays[(int)Mesh.ArrayType.Vertex], arrays[(int)Mesh.ArrayType.Normal], arrays[(int)Mesh.ArrayType.Index]) = (corners, normals, faces);
        var mesh = _line.Mesh as ArrayMesh ?? new ArrayMesh();
        mesh.ClearSurfaces();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, Thread);
        _line.Mesh = mesh;
    }
}
