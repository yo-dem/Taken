using Godot;

namespace Taken.Game;

/// <summary>A bowl of milk: the cat drinks from it (the paw key, near it), and its food goes up. Drunk up, it stays empty.</summary>
public partial class Bowl : Node3D
{
    public const float Radius = 0.065f, High = 0.035f;

    /// <summary>How much food a full one gives (points), and how much of the reserve; how long it takes to drink it up (seconds).</summary>
    public const float Food = 10f, Saturation = 6f, Lasts = 7f;

    /// <summary>How much milk is left, from 1 to 0.</summary>
    public float Milk { get; private set; } = 1f;

    /// <summary>The bowl and the milk in it, for whoever draws them.</summary>
    public required Material Clay, Dark, White;

    private MeshInstance3D _milk = null!;

    public override void _Ready()
    {
        MeshInstance3D Round(float low, float top, float high, float y, Material of)
        {
            var part = new MeshInstance3D { Mesh = new CylinderMesh { BottomRadius = low, TopRadius = top, Height = high, RadialSegments = 10, Rings = 1 }, MaterialOverride = of, Position = new Vector3(0f, y, 0f) };
            AddChild(part);
            return part;
        }
        // Its side, open at the top; inside, dark down to the bottom.
        var side = Round(0.05f, Radius, High, High / 2f, Clay);
        ((CylinderMesh)side.Mesh).CapTop = false;
        var inner = Round(0.044f, 0.058f, High - 0.005f, High / 2f + 0.0025f, Dark);
        var mesh = (CylinderMesh)inner.Mesh;
        (mesh.CapTop, mesh.FlipFaces) = (false, true);
        // The rim between the two.
        AddChild(new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 0.057f, OuterRadius = Radius + 0.001f, Rings = 10, RingSegments = 4 }, MaterialOverride = Clay, Position = new Vector3(0f, High, 0f), Scale = new Vector3(1f, 0.6f, 1f) });
        _milk = Round(1f, 1f, 0.001f, 0f, White);
        // The cat's body passes over it; its paws would stand on it, not in it.
        var body = new StaticBody3D { CollisionLayer = CatController.PawLayer };
        body.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = Radius, Height = High }, Position = new Vector3(0f, High / 2f, 0f) });
        AddChild(body);
        Level();
    }

    /// <summary>So long of drinking; gives how much of a full bowl that was.</summary>
    public float Drink(float dt)
    {
        float had = Milk;
        Milk = Mathf.Max(0f, Milk - dt / Lasts);
        Level();
        return had - Milk;
    }

    private void Level()
    {
        float y = Mathf.Lerp(0.006f, High - 0.007f, Milk), wide = Mathf.Lerp(0.045f, 0.0555f, Milk);
        _milk.Position = new Vector3(0f, y, 0f);
        _milk.Scale = new Vector3(wide, 1f, wide);
        _milk.Visible = Milk > 0f;
    }
}
