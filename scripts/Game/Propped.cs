using Godot;

namespace Taken.Game;

/// <summary>
/// A large drawing stood on the floor, leaning on a wall. It rocks a little when brushed. Once taken into the memory it no
/// longer stands safely: it slips by jerks, and when the copy has flown off (it would hide it) it comes down flat on its
/// back, the drawing up, in nobody's way. Never onto the cat: that is startled away first, and until it is out of the way, and
/// kept out by something unseen while it falls, it only rocks.
/// Its own place is the wall's foot, its z out into the room.
/// </summary>
public partial class Propped : StaticBody3D
{
    public required Drawing Of;
    public required float Wide, High;
    public CatController Cat = null!;

    /// <summary>What to do as it begins to come down.</summary>
    public System.Action? Fallen;

    /// <summary>It is about to come down, or does: every frame of it.</summary>
    public System.Action? Falls;

    /// <summary>It has come down, and how long ago (seconds).</summary>
    public float Down { get; private set; } = -1f;

    /// <summary>Taken, and about to fall, or falling: nothing should hide it.</summary>
    public bool Unsafe => _taken > 0f && Down < 1.5f;

    /// <summary>What is drawn, by its middle.</summary>
    public readonly Node3D Board = new();

    private const float Leans = 0.21f, Slips = 0.27f; // how it stands; and once it is no longer safe (radians)
    private const float Warns = 0.7f;                 // so long before it could fall it frightens the cat off (seconds)
    private const float Thick = 0.022f;
    private readonly CollisionShape3D _shape = new();
    private float _lean = Leans, _leaning, _rock, _rocking, _taken;
    private bool _falls;

    public override void _Ready()
    {
        SetMeta(CatController.NoClimb, true);
        _shape.Shape = new BoxShape3D { Size = new Vector3(Wide, High, Thick) };
        AddChild(_shape);
        AddChild(Board);
        Lay();
        // Taken before this place was entered again: it lies there.
        if (Memory.Seen.Contains(Of)) CallDeferred(MethodName.Fall);
    }

    /// <summary>Where it comes down, and a little round it, is the cat there?</summary>
    private bool Under()
    {
        var cat = ToLocal(Cat.GlobalPosition);
        return cat.Y < 0.7f && Mathf.Abs(cat.X) < Wide / 2f + Round && cat.Z < High + Round && cat.Z > -0.1f;
    }

    private const float Round = 0.17f;
    private float _warned;
    private StaticBody3D? _guard;

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (_falls)
        {
            if (_taken > 0f && Down < 0.6f) Falls?.Invoke();
            Come(dt);
            return;
        }
        var cat = ToLocal(Cat.GlobalPosition);
        if (Mathf.Abs(cat.X) > 3f || cat.Z > 3f) return;
        bool brushed = Mathf.Abs(cat.X) < Wide / 2f + 0.12f && cat.Z < High * Mathf.Sin(_lean) + 0.29f && Cat.Cat.Speed > 0.05f;
        if (Memory.Seen.Contains(Of))
        {
            if (_taken == 0f) _rocking += 0.25f;
            _taken += dt;
            // It slips a little, by jerks, and rocks from corner to corner.
            _lean = Leans + (Slips - Leans) * Mathf.Min(1f, Mathf.Floor(_taken * 1.4f) / 5f);
            if (_taken % 1.4f < dt) _rocking += 0.12f;
            float falls = Memory.Shows;
            if (_taken > falls - Warns) Falls?.Invoke();
            if (_taken > falls - Warns && Under() && (_warned -= dt) <= 0f)
            {
                _rocking += 0.5f;
                _warned = 0.5f;
                Frighten();
            }
            if (_taken > falls && !Under()) { Fall(); return; }
        }
        else if (brushed) _rocking += 0.9f * dt;
        _rocking += (-160f * _rock - 3.5f * _rocking) * dt;
        _rock += _rocking * dt;
        Lay();
    }

    /// <summary>Off, whichever way it is nearest out of it, and has room.</summary>
    private void Frighten()
    {
        var cat = ToLocal(Cat.GlobalPosition);
        float side = Mathf.Abs(cat.X) < 0.05f ? -1f : Mathf.Sign(cat.X), aside = Wide / 2f + Round - Mathf.Abs(cat.X), out_ = High + Round - cat.Z;
        var way = aside < out_ * 0.6f ? GlobalBasis.X * side : GlobalBasis.Z;
        Cat.Bolt(way.Normalized(), ToGlobal(new Vector3(cat.X, 0f, 0f)), High + Round + 0.05f);
    }

    private void Fall()
    {
        if (_falls) return;
        (_falls, _leaning) = (true, 0.25f);
        _shape.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"PICTURE falls cat={Cat.GlobalPosition:0.00}");
        _guard = new StaticBody3D { Position = new Vector3(0f, 0.25f, (High + 0.05f) / 2f) };
        _guard.SetMeta(CatController.NoClimb, true);
        _guard.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(Wide + 0.06f, 0.5f, High + 0.05f) } });
        AddChild(_guard);
        Fallen?.Invoke();
    }

    private void Come(float dt)
    {
        if (Down >= 0f) { Down += dt; if (Down > 1.6f) SetPhysicsProcess(false); }
        if (Down < 0f && Under() && ToLocal(Cat.GlobalPosition).Z < High * Mathf.Sin(_lean) + 0.06f && Mathf.Abs(ToLocal(Cat.GlobalPosition).X) < Wide / 2f + 0.05f && Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"ONIT lean={_lean:0.00} cat={ToLocal(Cat.GlobalPosition):0.00}");
        _leaning += 8f * Mathf.Sin(_lean) * dt;
        _lean += _leaning * dt;
        _rock = Mathf.MoveToward(_rock, 0f, dt * 0.2f);
        if (_lean >= Mathf.Pi / 2f)
        {
            _lean = Mathf.Pi / 2f;
            if (Down < 0f) Land();
            _leaning = _leaning > 1f ? -0.14f * _leaning : 0f;
        }
        Lay();
    }

    /// <summary>Flat: only the paws feel it from now on; dust flies up all round.</summary>
    private void Land()
    {
        Down = 0f;
        _guard?.QueueFree();
        // Close by, still and looking, it starts at the noise.
        var far = (Cat.GlobalPosition - ToGlobal(new Vector3(0f, 0f, High / 2f))).Length();
        if (far < 1.3f && Cat.Cat.Speed < 0.05f) Cat.Startle(ToGlobal(new Vector3(0f, 0f, High / 2f)), far + 0.1f);
        var top = new StaticBody3D { CollisionLayer = CatController.PawLayer, CollisionMask = 0, Position = new Vector3(0f, Thick / 2f, High / 2f) };
        top.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(Wide, Thick, High) } });
        AddChild(top);
        var soft = new GradientTexture2D
        {
            Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f), Width = 64, Height = 64,
            Gradient = new Gradient { Colors = [new Color(1f, 1f, 1f, 0.5f), new Color(1f, 1f, 1f, 0f)], Offsets = [0f, 1f] },
        };
        var fade = new Gradient { Colors = [new Color(0.72f, 0.64f, 0.56f, 0f), new Color(0.72f, 0.64f, 0.56f, 0.42f), new Color(0.72f, 0.64f, 0.56f, 0f)], Offsets = [0f, 0.15f, 1f] };
        var dust = new CpuParticles3D
        {
            Position = new Vector3(0f, 0.02f, High / 2f), Amount = 34, Lifetime = 1.7f, OneShot = true, Explosiveness = 0.95f, Emitting = true,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(Wide / 2f, 0.01f, High / 2f),
            Direction = Vector3.Up, Spread = 80f, InitialVelocityMin = 0.1f, InitialVelocityMax = 0.4f, Gravity = new Vector3(0f, -0.04f, 0f), DampingMin = 0.25f, DampingMax = 0.4f,
            ScaleAmountMin = 0.5f, ScaleAmountMax = 1.3f, ColorRamp = fade,
            Mesh = new QuadMesh { Size = new Vector2(0.17f, 0.17f) },
            MaterialOverride = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true, AlbedoTexture = soft, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, BillboardKeepScale = true, Roughness = 1f, MetallicSpecular = 0f },
        };
        AddChild(dust);
        GetTree().CreateTimer(3f).Timeout += dust.QueueFree;
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"PICTURE down cat={Cat.GlobalPosition:0.00}");
    }

    /// <summary>Its foot on the floor, its top on the wall; as it comes down it turns a little askew.</summary>
    private void Lay()
    {
        float down = Mathf.Clamp((_lean - Slips) / (Mathf.Pi / 2f - Slips), 0f, 1f);
        var turn = Basis.FromEuler(new Vector3(0f, 0.09f * down, 0f)) * new Basis(Vector3.Right, -_lean) * new Basis(Vector3.Back, 0.018f + _rock);
        var middle = new Vector3(-0.04f * down, High / 2f * Mathf.Cos(_lean) + 0.012f * Mathf.Cos(_lean) + 0.001f, High / 2f * Mathf.Sin(_lean) + 0.03f * down);
        _shape.Transform = new Transform3D(turn, middle + turn.Z * Thick / 2f);
        Board.Transform = new Transform3D(turn, middle);
    }
}
