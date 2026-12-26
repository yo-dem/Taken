using Godot;

namespace Taken.Game;

/// <summary>
/// A large drawing stood on the floor, leaning on a wall. When the cat puts its paw to it, to take what is on it into the
/// memory, it no longer stands safely: once the copy has flown off (it would hide it) it slides away along the wall, scraping, and
/// comes to stand a little crooked further on: never toward the cat, and not while the cat is in its way.
/// Its own place is the wall's foot, its z out into the room.
/// </summary>
public partial class Propped : StaticBody3D
{
    public required Drawing Of;
    public required float Wide, High;

    /// <summary>How far it slides, along its own x (metres).</summary>
    public required float Slides;
    public CatController Cat = null!;

    /// <summary>What to do as it begins to slide.</summary>
    public System.Action? Moved;

    /// <summary>It stands where it slid to, and leaves the way free.</summary>
    public bool Away { get; private set; }

    /// <summary>What is drawn, by its middle.</summary>
    public readonly Node3D Board = new();

    /// <summary>How far from upright it stands (radians).</summary>
    public const float Leans = 0.21f;
    private const float Thick = 0.022f, Lasts = 0.95f, Crooked = 0.06f; // how long it slides (seconds); how it ends up (radians)
    private readonly CollisionShape3D _shape = new();
    private float _rock, _rocking, _slid = -1f; // since it began to slide (seconds)

    public override void _Ready()
    {
        SetMeta(CatController.NoClimb, true);
        _shape.Shape = new BoxShape3D { Size = new Vector3(Wide, High, Thick) };
        AddChild(_shape);
        AddChild(Board);
        Lay();
        if (Memory.Seen.Contains(Of)) CallDeferred(MethodName.Shove); // taken before this place was entered again
    }

    private float _due = -1f; // in so long it goes (seconds)

    /// <summary>The cat's paw on it: it rocks, and before long it goes.</summary>
    public void Shove()
    {
        if (_due >= 0f || _slid >= 0f) return;
        (_due, _rocking) = (Memory.Shows, 0.35f);
    }

    /// <summary>Whether the cat is where it would slide to.</summary>
    private bool InItsWay()
    {
        var cat = ToLocal(Cat.GlobalPosition);
        return cat.Z < High * Mathf.Sin(Leans) + 0.1f && cat.X < 0.1f - Wide / 2f && cat.X > Slides - Wide / 2f - 0.2f;
    }

    private void Go()
    {
        _slid = 0f;
        _rocking = 0.5f;
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"PICTURE slides cat={Cat.GlobalPosition:0.00}");
        Dust();
        Moved?.Invoke();
        GetTree().CreateTimer(0.12f).Timeout += () =>
        {
            var cat = ToLocal(Cat.GlobalPosition);
            Cat.Startle(ToGlobal(new Vector3(Mathf.Clamp(cat.X, -Wide / 2f, Wide / 2f), 0f, 0f)), 0.5f);
        };
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (_due >= 0f && (_due -= dt) <= 0f)
        {
            if (InItsWay()) _due = 0.2f;
            else { _due = -1f; Go(); }
        }
        if (_slid >= 0f && !Away)
        {
            _slid += dt;
            if (_slid % 0.13f < dt) _rocking += 0.35f; // it catches on the floor, and goes on
            if (_slid >= Lasts)
            {
                Away = true;
                _rocking += 0.7f;
                if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"PICTURE away cat={Cat.GlobalPosition:0.00}");
            }
        }
        if (Mathf.Abs(_rock) < 1e-4f && Mathf.Abs(_rocking) < 1e-3f && (_slid < 0f || Away)) return;
        _rocking += (-190f * _rock - 6f * _rocking) * dt;
        _rock += _rocking * dt;
        Lay();
    }

    private void Dust()
    {
        var soft = new GradientTexture2D
        {
            Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f), Width = 64, Height = 64,
            Gradient = new Gradient { Colors = [new Color(1f, 1f, 1f, 0.5f), new Color(1f, 1f, 1f, 0f)], Offsets = [0f, 1f] },
        };
        var fade = new Gradient { Colors = [new Color(0.72f, 0.64f, 0.56f, 0f), new Color(0.72f, 0.64f, 0.56f, 0.36f), new Color(0.72f, 0.64f, 0.56f, 0f)], Offsets = [0f, 0.15f, 1f] };
        var dust = new CpuParticles3D
        {
            Position = new Vector3(0f, 0.02f, 0.1f), Amount = 22, Lifetime = 1.6f, OneShot = true, Explosiveness = 0.6f, Emitting = true,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(Wide / 2f, 0.01f, 0.06f),
            Direction = Vector3.Up, Spread = 80f, InitialVelocityMin = 0.06f, InitialVelocityMax = 0.28f, Gravity = new Vector3(0f, -0.04f, 0f), DampingMin = 0.25f, DampingMax = 0.4f,
            ScaleAmountMin = 0.5f, ScaleAmountMax = 1.2f, ColorRamp = fade,
            Mesh = new QuadMesh { Size = new Vector2(0.15f, 0.15f) },
            MaterialOverride = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true, AlbedoTexture = soft, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, BillboardKeepScale = true, Roughness = 1f, MetallicSpecular = 0f },
        };
        AddChild(dust);
        GetTree().CreateTimer(3f).Timeout += dust.QueueFree;
    }

    /// <summary>Its foot on the floor, its top on the wall, as far along it as it has got.</summary>
    private void Lay()
    {
        // Off at once, slower and slower.
        float left = 1f - Mathf.Clamp(_slid / Lasts, 0f, 1f), gone = _slid < 0f ? 0f : 1f - left * left;
        float roll = 0.018f + _rock * 0.6f + Crooked * gone;
        var turn = new Basis(Vector3.Right, -Leans) * new Basis(Vector3.Back, roll);
        // (Askew it stands on a corner.)
        float up = High / 2f * Mathf.Cos(roll) + Wide / 2f * Mathf.Abs(Mathf.Sin(roll));
        var middle = new Vector3(Slides * gone, up * Mathf.Cos(Leans) + 0.002f, High / 2f * Mathf.Sin(Leans));
        _shape.Transform = new Transform3D(turn, middle + turn.Z * Thick / 2f);
        Board.Transform = new Transform3D(turn, middle);
    }
}
