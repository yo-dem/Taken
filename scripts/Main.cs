using Godot;

namespace Taken;

/// <summary>Root of the starting scene. For now it only says the C# side is alive.</summary>
public partial class Main : Node3D
{
    public override void _Ready()
    {
        GD.Print("Taken: C# pronto.");
    }
}
