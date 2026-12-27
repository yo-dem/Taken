using System.Collections.Generic;
using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// A ball of wool: the paw key near one and the cat bats at it, and, held, goes after it. It rolls, bounces off what it meets,
/// hops down steps and kerbs, a short loose end of its thread drawn along behind it; the cat walking into it sends it along too. It bars no way (the cat's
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

    /// <summary>Railings: solid to the cat, but open between their bars, so the ball goes through.</summary>
    public required List<StaticBody3D> Rails;

    public bool Stands => true;
    public Vector3 Place => GlobalPosition + Vector3.Down * Radius;
    public float Reach(Vector3 way) => Radius;

    private const float Drag = 0.75f, Bounce = 0.42f, Most = 2.2f;     // how it slows, rolling (m/s²); what is left of its speed after meeting something; its greatest speed
    private const float Every = 0.02f, Thick = 0.0016f;                // its loose end: so far from one point of it to the next (metres), how thick (half)
    private const int Points = 17;                                     // about 30 cm of it
    private readonly Vector3[] _thread = new Vector3[Points];
    private bool _trails; // it is still coming to lie
    private readonly RandomNumberGenerator _random = new() { Seed = 7 };
    private MeshInstance3D _line = null!;
    private Vector3 _speed, _began;
    private bool _rests;

    public override void _Ready()
    {
        (CollisionLayer, CollisionMask) = (0u, uint.MaxValue ^ CatController.SlopeLayer ^ CatController.PawLayer ^ CatController.StairLayer); // the slabs of a stair, not the incline
        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = Radius } });
        if (Cat is not null) AddCollisionExceptionWith(Cat);
        foreach (var rail in Rails) AddCollisionExceptionWith(rail);
        AddChild(_line = new MeshInstance3D { TopLevel = true, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _line.GlobalTransform = Transform3D.Identity;
        _began = GlobalPosition;
        Curl();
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

    /// <summary>Set down there, its loose end by it (for checking).</summary>
    public void Put(Vector3 at) { GlobalPosition = at; Curl(); }

    public bool Rests => _rests;

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        Nudge();
        if (_rests)
        {
            if (_trails) Trail(dt);
            return;
        }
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
            Curl();
        }
        Trail(dt);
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

    /// <summary>The loose end wound in again, lying curled up beside the ball.</summary>
    private void Curl()
    {
        for (int i = 0; i < Points; i++)
            _thread[i] = Place + new Vector3(0.05f + 0.0105f * i, Thick, 0.034f * Mathf.Sin(i * 0.75f) * i / Points);
        Spin();
    }

    /// <summary>The loose end drawn along behind the ball: each bit follows the one before it, falls, and lies on what is under it.</summary>
    private void Trail(float dt)
    {
        float over = Over(Place);
        Ball.Position = Vector3.Up * over;
        var before = Place + Vector3.Up * (Thick + over);
        _thread[0] = before;
        _trails = false;
        for (int i = 1; i < Points; i++)
        {
            var was = _thread[i];
            var at = Down(was, was.Y, was.Y - 1.5f * dt);
            var off = at - before;
            // (Looked for from above both where it was and what draws it: never through a step, up or down.)
            if (off.Length() > Every)
            {
                at = before + off.Normalized() * Every;
                at = Down(at, Mathf.Max(was.Y, before.Y), at.Y);
            }
            _trails |= (at - was).LengthSquared() > 1e-9f;
            _thread[i] = before = at;
        }
        Spin();
    }

    /// <summary>There, at that height, or on what is there above it, looked for from <paramref name="high"/>.</summary>
    private Vector3 Down(Vector3 at, float high, float low) => at with { Y = Mathf.Max(low, Floor(at with { Y = high + 0.01f }, low)) };

    /// <summary>How high a bit of thread lies there, looking down from that far up; <paramref name="none"/> if there is nothing near under it.</summary>
    private float Floor(Vector3 from, float none)
    {
        using var query = PhysicsRayQueryParameters3D.Create(from, new Vector3(from.X, none - 0.02f, from.Z), CollisionMask);
        query.Exclude = Not();
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
        if (hit.Count == 0) return none;
        var foot = (Vector3)hit["position"];
        return foot.Y + Thick + Over(foot);
    }

    /// <summary>What the thread takes no notice of.</summary>
    private Godot.Collections.Array<Rid> Not()
    {
        var past = new Godot.Collections.Array<Rid> { GetRid() };
        if (Cat is not null) past.Add(Cat.GetRid());
        foreach (var rail in Rails) past.Add(rail.GetRid());
        return past;
    }

    /// <summary>How many bits of its thread go through something solid, and how long it is drawn out (for checking).</summary>
    public (int Through, float Long) Checked()
    {
        var (through, far) = (0, 0f);
        for (int i = 1; i < Points; i++)
        {
            using var query = PhysicsRayQueryParameters3D.Create(_thread[i - 1], _thread[i], CollisionMask);
            query.Exclude = Not();
            if (GetWorld3D().DirectSpaceState.IntersectRay(query).Count > 0) through++;
            far += (_thread[i] - _thread[i - 1]).Length();
        }
        return (through, far);
    }

    private void Spin()
    {
        const int n = Points;
        var corners = new Vector3[n * 3];
        var normals = new Vector3[n * 3];
        var faces = new int[(n - 1) * 18];
        // Not quite straight, the less so toward its end.
        Vector3 P(int i)
        {
            var along = (_thread[Mathf.Min(i + 1, n - 1)] - _thread[Mathf.Max(i - 1, 0)]) with { Y = 0f };
            return along.LengthSquared() < 1e-8f ? _thread[i] : _thread[i] + along.Normalized().Cross(Vector3.Up) * 0.007f * Mathf.Sin(i * 0.9f) * i / n;
        }
        for (int i = 0; i < n; i++)
        {
            var along = P(Mathf.Min(i + 1, n - 1)) - P(Mathf.Max(i - 1, 0));
            var side = along.Cross(Vector3.Up);
            side = side.LengthSquared() < 1e-9f ? Vector3.Right : side.Normalized();
            var up = along.LengthSquared() < 1e-12f ? Vector3.Up : side.Cross(along).Normalized(); // (hanging straight down, it is as thick)
            for (int k = 0; k < 3; k++)
            {
                float a = Mathf.Pi / 2f + k * Mathf.Tau / 3f;
                var out_ = side * Mathf.Cos(a) + up * Mathf.Sin(a);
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
