using Godot;

namespace Taken.Game;

/// <summary>
/// A drawing on a wall, or leaning on one. When the cat comes near, the view goes close to it, and the player takes a copy
/// of it into the memory (<see cref="Memory"/>); the drawing stays.
/// </summary>
public sealed partial class Hung : Node3D
{
    public required Drawing Of;

    /// <summary>
    /// Whether what hangs so high up is on the cat's own floor: not one on the floor below or above, that is near only as seen on a map
    /// (from the roof the cellar's drawing, right under it, took the view).
    /// </summary>
    public static bool SameFloor(float cat, float hangs) => Mathf.Abs(hangs - cat) < 1.2f;

    /// <summary>How far aside of it the cat may be (metres).</summary>
    public float Aside = 0.75f;

    /// <summary>From how far before it the cat sees it (metres).</summary>
    public float From = Memory.SeenFrom;
}
