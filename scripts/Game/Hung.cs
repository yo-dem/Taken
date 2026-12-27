using Godot;

namespace Taken.Game;

/// <summary>
/// A drawing on a wall, or leaning on one. When the cat comes near, the view goes close to it, and the player takes a copy
/// of it into the memory (<see cref="Memory"/>); the drawing stays.
/// </summary>
public sealed partial class Hung : Node3D
{
    public required Drawing Of;

    /// <summary>How far aside of it the cat may be (metres).</summary>
    public float Aside = 0.5f;

    /// <summary>From how far before it the cat sees it (metres).</summary>
    public float From = Memory.SeenFrom;

    /// <summary>Going by is enough: neither the cat nor the view need be turned toward it.</summary>
    public bool Passing;
}
