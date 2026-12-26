using Godot;

namespace Taken.Game;

/// <summary>
/// A drawing the cat can take, by the paw key: it goes up to it, squarely, and puts a paw to it. A copy of it comes
/// off then, into the memory (<see cref="Memory"/>); itself it stays where it is.
/// </summary>
public sealed partial class Hung : Node3D, IBatted
{
    public required Drawing Of;

    /// <summary>What it stands on the floor as, if it does not hang: solid, but not in its own way.</summary>
    public Node? Stand;

    /// <summary>The cat's paw is on it.</summary>
    public event System.Action? Taken;

    public CatController Cat = null!;

    /// <summary>From how far before it the cat goes to it (metres), and from how far aside of what it can touch.</summary>
    private const float From = 1.1f, Aside = 0.38f;

    /// <summary>How far to either side of its middle the cat may touch it (metres).</summary>
    public float Wide = 0.12f;

    public bool Stands => !Memory.Seen.Contains(Of);

    /// <summary>The wall's foot under it, or its own, where the cat is nearest to it.</summary>
    public Vector3 Place
    {
        get
        {
            Vector3 along = (GlobalBasis.X with { Y = 0f }).Normalized(), front = (GlobalBasis.Z with { Y = 0f }).Normalized();
            float beside = (Cat.GlobalPosition - GlobalPosition).Dot(along), before = (Cat.GlobalPosition - GlobalPosition).Dot(front);
            // Stood on the floor, with the cat at its side: its edge, from there.
            if (Out > 0f && Mathf.Abs(beside) > Wide + 0.1f && before < Out + 0.1f)
                return (GlobalPosition + along * (Wide + 0.1f) * Mathf.Sign(beside) + front * Mathf.Clamp(before, 0f, Out)) with { Y = Cat.GlobalPosition.Y };
            float aside = Mathf.Clamp(beside, -Wide, Wide);
            return (GlobalPosition + along * aside + front * Out) with { Y = Cat.GlobalPosition.Y };
        }
    }

    /// <summary>How far out from its middle its foot stands (metres), leaning.</summary>
    public float Out;

    /// <summary>Whether the cat, where it is, can go up to it.</summary>
    public bool Near
    {
        get
        {
            var to = Cat.GlobalPosition - GlobalPosition;
            Vector3 along = (GlobalBasis.X with { Y = 0f }).Normalized(), front = (GlobalBasis.Z with { Y = 0f }).Normalized();
            return Stands && to.Y is < -0.05f and > -1.1f && to.Dot(front) > (Out > 0f ? -0.05f : 0.05f) && to.Dot(front) < From && Mathf.Abs(to.Dot(along)) < Wide + Aside;
        }
    }

    public float Reach(Vector3 way) => 0f;

    public void Hit(Vector3 way, float far) => Taken?.Invoke();
}
