using Godot;

namespace Taken.Cat;

/// <summary>
/// Romping with another cat: a pose given afresh every frame by whoever moves the two (as one moment of a gesture), laid
/// over standing, lying low or a jump alike, the legs worked out after it; and rolled over onto its side.
/// </summary>
public partial class PaperCat
{
    /// <summary>How it is bent, and where its paws are, away from the pose it is in; null for none of it.</summary>
    public GestureKey? Romp;

    private static readonly Gesture Romping = new("Zuffa", null, [new(0f), new(1f)], Steady: true);

    private float _rolled, _hop;

    /// <summary>
    /// Rolled over so far (degrees; 0 on its feet, 90 lying on its right side, below 0 on its left), and off the floor so high (metres).
    /// </summary>
    public void Roll(float over, float hop = 0f)
    {
        (_rolled, _hop) = (over, hop);
        // About the middle of its body, that comes down as low as its flank lets it.
        const float Middle = 0.06f, Lying = 0.043f;
        float a = Mathf.DegToRad(-over), down = Mathf.Sin(Mathf.Min(Mathf.Abs(a), Mathf.Pi / 2f));
        Rotation = new Vector3(0f, 0f, a);
        Position = new Vector3(0f, Mathf.Lerp(Middle, Lying, down) + hop, 0f) - Basis.FromEuler(Rotation) * new Vector3(0f, Middle, 0f);
    }

    /// <summary>Its paws are not on the floor: no fitting them to it.</summary>
    private bool OffItsFeet => _rolled != 0f || _hop != 0f;
}
