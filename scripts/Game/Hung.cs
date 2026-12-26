using Godot;

namespace Taken.Game;

/// <summary>
/// A drawing on a wall, or leaning on one. Not taken yet, a corner of its paper has come loose and stirs now and then, as if
/// in a draught; when the cat comes before it a copy comes off, by itself, into the memory (<see cref="Memory"/>). The
/// drawing stays, and lies still from then on.
/// </summary>
public sealed partial class Hung : Node3D
{
    public required Drawing Of;

    /// <summary>What it stands on the floor as, if it does not hang: solid, but not in its own way.</summary>
    public CollisionObject3D? Stand;

    /// <summary>A copy of it has come off.</summary>
    public event System.Action? Taken;

    public CatController Cat = null!;

    /// <summary>How near before it the cat must come (metres), how far aside, and for how long (seconds).</summary>
    private const float From = 0.95f, Moment = 0.12f;
    public float Aside = 0.5f;

    private const float Loose = 0.115f; // how much of the corner has come loose, along the paper's edges (metres)
    private readonly Node3D _corner = new(), _fold = new(), _tip = new();
    private float _stirs, _next = 1.5f, _gust, _before;

    /// <summary>Whether it is still to be taken.</summary>
    public bool Waits => !Memory.Seen.Contains(Of);

    /// <summary>The cat has been before it a moment.</summary>
    public bool Before => Waits && _before > Moment;

    public void Take() => Taken?.Invoke();

    public override void _Ready()
    {
        // The paper's lower right corner: dark where it was, the paper turned up from a fold across it.
        const float Right = 0.225f, Low = -0.185f, Out = 0.036f;
        var middle = new Vector3(Right - Loose / 2f, Low + Loose / 2f, Out);
        _corner.Position = middle;
        _corner.Rotation = new Vector3(0f, 0f, Mathf.Pi / 4f); // x along the fold, -y out to the corner
        AddChild(_corner);
        float half = Loose / Mathf.Sqrt2, deep = half; // the fold's half length; how far the corner is from it
        _corner.AddChild(Sheet(new Color(0.2f, 0.13f, 0.12f), 0f, new(-half, 0f, 0f), new(0f, -deep, 0f), new(half, 0f, 0f)));
        _fold.Position = new Vector3(0f, 0f, 0.002f);
        _corner.AddChild(_fold);
        // (Turned from the light it would look dark: it must catch the eye.)
        const float Way = 0.45f; // the paper bends again so far along
        var paper = new Color(0.93f, 0.88f, 0.74f);
        Vector3 a = new(-half, 0f, 0f), b = new(half, 0f, 0f), c = new(-half * (1f - Way), -deep * Way, 0f), d = new(half * (1f - Way), -deep * Way, 0f);
        _fold.AddChild(Sheet(paper, 0.55f, a, c, b, b, c, d));
        _tip.Position = new Vector3(0f, -deep * Way, 0f);
        _fold.AddChild(_tip);
        _tip.AddChild(Sheet(paper, 0.55f, new(c.X, 0f, 0f), new(0f, -deep * (1f - Way), 0f), new(d.X, 0f, 0f)));
        _stirs = Of.Id.Length * 0.7f; // (not all at once)
        _corner.Visible = Waits;
    }

    private static MeshInstance3D Sheet(Color colour, float glows, params Vector3[] corners)
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var at in corners) { tool.SetNormal(Vector3.Back); tool.AddVertex(at); }
        return new MeshInstance3D
        {
            Mesh = tool.Commit(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D { AlbedoColor = colour, Roughness = 1f, MetallicSpecular = 0f, CullMode = BaseMaterial3D.CullModeEnum.Disabled, EmissionEnabled = glows > 0f, Emission = colour, EmissionEnergyMultiplier = glows },
        };
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _corner.Visible = Waits;
        if (!Waits) { SetPhysicsProcess(false); return; }
        _before = IsBefore() ? _before + dt : 0f;

        // It trembles hardly, and every few seconds a breath of air lifts it, flapping.
        _stirs += dt;
        if ((_next -= dt) < 0f) (_next, _gust) = (2.6f + 1.7f * Mathf.PosMod(_stirs * 0.618f, 1f), 1f);
        _gust = Mathf.MoveToward(_gust, 0f, dt / 1.5f);
        float blown = Mathf.Sin(Mathf.Pi * _gust) * (1f + 0.3f * Mathf.Sin(_stirs * 21f));
        float up = 0.62f + 0.05f * Mathf.Sin(_stirs * 2.3f) + 0.95f * blown;
        // (Turned about its fold: out from the wall, then over.)
        _fold.Rotation = new Vector3(-up, 0f, 0f);
        _tip.Rotation = new Vector3(-0.45f - 0.35f * Mathf.Sin(Mathf.Pi * _gust) * Mathf.Sin(_stirs * 21f - 0.9f), 0f, 0f);
    }

    private bool IsBefore()
    {
        if (Cat is null || Cat.Crawling is not null || Cat.OnBed) return false;
        var to = Cat.GlobalPosition - GlobalPosition;
        if (to.LengthSquared() > 4f) return false;
        Vector3 along = (GlobalBasis.X with { Y = 0f }).Normalized(), front = (GlobalBasis.Z with { Y = 0f }).Normalized();
        if (to.Y is > -0.05f or < -1.1f || to.Dot(front) is < 0.05f or > From || Mathf.Abs(to.Dot(along)) > Aside) return false;
        var look = PhysicsRayQueryParameters3D.Create(Cat.GlobalPosition + Vector3.Up * 0.12f, GlobalPosition + front * 0.06f, 1);
        look.Exclude = Stand is null ? [Cat.GetRid()] : [Cat.GetRid(), Stand.GetRid()];
        return GetWorld3D().DirectSpaceState.IntersectRay(look).Count == 0;
    }
}
