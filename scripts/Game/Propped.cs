using Godot;

namespace Taken.Game;

/// <summary>
/// A large drawing stood on the floor, leaning on a wall. Until it has been taken into the memory it only rocks a little
/// when brushed; after that it no longer stands safely: the cat's paw, or its brushing past, or by itself after a while, and
/// its foot slides away from the wall and it comes down flat on its back, the drawing up, in nobody's way.
/// Its own place is the wall's foot, its z out into the room.
/// </summary>
public partial class Propped : StaticBody3D, IBatted
{
    public required Drawing Of;
    public required float Wide, High;
    public CatController Cat = null!;

    /// <summary>What to do as it begins to come down.</summary>
    public System.Action? Fallen;

    /// <summary>It has come down, and how long ago (seconds).</summary>
    public float Down { get; private set; } = -1f;

    /// <summary>What is drawn, by its middle.</summary>
    public readonly Node3D Board = new();

    private const float Leans = 0.21f, Slips = 0.27f; // how it stands; and once it is no longer safe (radians)
    private const float ByItself = 7f, Safe = 0.9f;   // seconds after it is taken
    private const float Thick = 0.022f;
    private readonly CollisionShape3D _shape = new();
    private float _lean = Leans, _leaning, _rock, _rocking, _taken;
    private bool _falls;

    public bool Stands => !_falls && _taken > 0f;

    /// <summary>The point of its foot nearest the cat.</summary>
    public Vector3 Place
    {
        get
        {
            var cat = ToLocal(Cat.GlobalPosition);
            return ToGlobal(new Vector3(Mathf.Clamp(cat.X, -0.3f * Wide, 0.3f * Wide), 0f, High * Mathf.Sin(_lean) + 0.01f));
        }
    }

    public float Reach(Vector3 way) => 0f;

    public void Hit(Vector3 way, float far) => Fall("paw");

    public override void _Ready()
    {
        SetMeta(CatController.NoClimb, true);
        _shape.Shape = new BoxShape3D { Size = new Vector3(Wide, High, Thick) };
        AddChild(_shape);
        AddChild(Board);
        Lay();
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (_falls) { Come(dt); return; }
        var cat = ToLocal(Cat.GlobalPosition);
        if (Mathf.Abs(cat.X) > 3f || cat.Z > 3f) return;
        bool brushed = Mathf.Abs(cat.X) < Wide / 2f + 0.12f && cat.Z < High * Mathf.Sin(_lean) + 0.29f && Cat.Cat.Speed > 0.05f && !Cat.Batting;
        if (Memory.Seen.Contains(Of))
        {
            if (_taken == 0f) _rocking += 0.25f;
            _taken += dt;
            // It slips a little, by jerks, and rocks from corner to corner.
            _lean = Leans + (Slips - Leans) * Mathf.Min(1f, Mathf.Floor(_taken * 1.4f) / 5f);
            if (_taken % 1.4f < dt) _rocking += 0.12f;
            if (_taken > Safe && brushed) { Fall("brushed"); return; }
            if (_taken > ByItself) { Fall("itself"); return; }
        }
        else if (brushed) _rocking += 0.9f * dt;
        _rocking += (-160f * _rock - 3.5f * _rocking) * dt;
        _rock += _rocking * dt;
        Lay();
    }

    private void Fall(string why)
    {
        if (_falls) return;
        (_falls, _leaning) = (true, 0.25f);
        _shape.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"PICTURE falls: {why} cat={Cat.GlobalPosition:0.00}");
        Cat.Startle(GlobalPosition, High + 0.24f);
        Fallen?.Invoke();
    }

    private void Come(float dt)
    {
        if (Down >= 0f) { Down += dt; if (Down > 0.6f) SetPhysicsProcess(false); }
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
