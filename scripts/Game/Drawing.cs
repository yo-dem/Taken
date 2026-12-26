using System.Collections.Generic;
using Godot;

namespace Taken.Game;

/// <summary>A piece of paper stuck on a drawing: its middle and size (metres, from the drawing's middle), which layer it lies on, how it is turned (degrees).</summary>
public readonly record struct Cut(float X, float Y, float Wide, float High, int Layer, Color Colour, float Turn = 0f);

/// <summary>
/// A child's drawing, cut out of paper and framed: they tell the story, hung where the kitten passes. The same
/// pieces make it on a wall (<see cref="Alley"/>) and on the page of the memory (<see cref="Memory"/>).
/// </summary>
public sealed record Drawing(string Id, float Tilt, Cut[] Cuts)
{
    /// <summary>The frame's size (metres).</summary>
    public static readonly Vector2 Size = new(0.5f, 0.42f);

    private static readonly Color Ink = new(0.2f, 0.22f, 0.34f), Orange = new(0.86f, 0.5f, 0.24f), White = new(0.96f, 0.95f, 0.92f),
        Paper = new(0.8f, 0.76f, 0.6f), Frame = new(0.34f, 0.24f, 0.18f), Skin = new(0.9f, 0.72f, 0.58f), Hair = new(0.35f, 0.22f, 0.16f), Shoe = new(0.3f, 0.2f, 0.15f);

    /// <summary>Someone tall, and beside them a small cat with orange patches.</summary>
    public static readonly Drawing Together = new("together", -2.5f,
    [
        new(0f, 0f, 0.5f, 0.42f, 0, Frame),
        new(0f, 0f, 0.45f, 0.37f, 1, Paper),
        new(0f, -0.14f, 0.45f, 0.09f, 2, new Color(0.5f, 0.62f, 0.42f)),       // grass
        new(0.15f, 0.11f, 0.065f, 0.065f, 2, new Color(0.95f, 0.75f, 0.3f), 45f), // the sun
        // The one: a coat, a head, an arm down toward the cat.
        new(-0.09f, -0.03f, 0.1f, 0.17f, 3, Ink),
        new(-0.09f, 0.085f, 0.06f, 0.06f, 3, Skin),
        new(-0.09f, 0.115f, 0.07f, 0.022f, 4, Hair),
        new(-0.02f, -0.02f, 0.09f, 0.02f, 4, Ink, -35f),
        new(-0.112f, -0.13f, 0.025f, 0.04f, 3, Shoe),
        new(-0.068f, -0.13f, 0.025f, 0.04f, 3, Shoe),
        // The other: white, patched, its tail up.
        new(0.075f, -0.11f, 0.085f, 0.05f, 5, White),
        new(0.09f, -0.1f, 0.035f, 0.03f, 6, Orange),
        new(0.03f, -0.072f, 0.048f, 0.044f, 6, White),
        new(0.016f, -0.046f, 0.017f, 0.017f, 5, Orange, 45f),
        new(0.044f, -0.046f, 0.017f, 0.017f, 5, White, 45f),
        new(0.122f, -0.075f, 0.012f, 0.07f, 5, Orange, -14f),
    ]);

    /// <summary>The same one, a case in hand, going up the plank to a ship; on the quay the cat looks on, its tail down.</summary>
    public static readonly Drawing Leaving = new("leaving", 2f,
    [
        new(0f, 0f, 0.5f, 0.42f, 0, Frame),
        new(0f, 0f, 0.45f, 0.37f, 1, Paper),
        new(0f, -0.145f, 0.45f, 0.08f, 2, new Color(0.36f, 0.52f, 0.64f)),        // the sea, a paler wave on it
        new(0.075f, -0.118f, 0.3f, 0.012f, 6, new Color(0.56f, 0.7f, 0.76f)),
        new(-0.165f, 0.125f, 0.05f, 0.05f, 2, new Color(0.88f, 0.5f, 0.34f), 45f), // the sun, going down
        // The ship: hull, bow, a cabin with its windows, a funnel, smoke.
        new(0.125f, -0.065f, 0.19f, 0.1f, 4, new Color(0.62f, 0.26f, 0.22f)),
        new(0.03f, -0.035f, 0.058f, 0.058f, 3, new Color(0.62f, 0.26f, 0.22f), 45f),
        new(0.115f, -0.02f, 0.21f, 0.014f, 5, White),
        new(0.145f, 0.022f, 0.115f, 0.07f, 3, White),
        new(0.115f, 0.026f, 0.02f, 0.02f, 4, Ink),
        new(0.148f, 0.026f, 0.02f, 0.02f, 4, Ink),
        new(0.181f, 0.026f, 0.02f, 0.02f, 4, Ink),
        new(0.16f, 0.083f, 0.036f, 0.06f, 2, Ink),
        new(0.16f, 0.098f, 0.036f, 0.014f, 3, Orange),
        new(0.138f, 0.128f, 0.03f, 0.022f, 2, new Color(0.62f, 0.6f, 0.56f), 12f),
        new(0.1f, 0.143f, 0.042f, 0.026f, 3, new Color(0.68f, 0.66f, 0.6f), -8f),
        // The quay, and the plank from it up to the deck.
        new(-0.15f, -0.135f, 0.15f, 0.1f, 5, new Color(0.5f, 0.47f, 0.43f)),
        new(-0.148f, -0.088f, 0.154f, 0.012f, 6, new Color(0.62f, 0.58f, 0.52f)),
        new(-0.017f, -0.052f, 0.145f, 0.012f, 6, new Color(0.55f, 0.38f, 0.24f), 27f),
        // The one: bent a little, the same coat, a grey beard now, a case behind.
        new(-0.03f, 0.022f, 0.056f, 0.104f, 7, Ink, -8f),
        new(-0.017f, 0.09f, 0.038f, 0.038f, 7, Skin),
        new(-0.018f, 0.111f, 0.046f, 0.015f, 8, Hair),
        new(-0.008f, 0.075f, 0.026f, 0.024f, 8, new Color(0.74f, 0.74f, 0.74f)),
        new(-0.052f, 0.012f, 0.055f, 0.013f, 8, Ink, 52f),
        new(-0.076f, -0.024f, 0.046f, 0.034f, 8, new Color(0.6f, 0.42f, 0.24f)),
        new(-0.076f, -0.004f, 0.018f, 0.007f, 7, Shoe),
        new(-0.042f, -0.045f, 0.017f, 0.03f, 6, Shoe),
        new(-0.017f, -0.035f, 0.017f, 0.03f, 6, Shoe),
        // The other, left behind.
        new(-0.172f, -0.062f, 0.05f, 0.034f, 7, White),
        new(-0.182f, -0.056f, 0.022f, 0.02f, 8, Orange),
        new(-0.145f, -0.036f, 0.032f, 0.03f, 8, White),
        new(-0.154f, -0.019f, 0.012f, 0.012f, 7, Orange, 45f),
        new(-0.136f, -0.019f, 0.012f, 0.012f, 7, White, 45f),
        new(-0.203f, -0.07f, 0.01f, 0.036f, 7, Orange, -38f),
    ]);

    /// <summary>The way to the harbour, for one who cannot read: from the house with a small door, paw prints all along, to the lighthouse and the sea.</summary>
    public static readonly Drawing Way = new("way", -1.5f,
    [
        new(0f, 0f, 0.5f, 0.42f, 0, Frame),
        new(0f, 0f, 0.45f, 0.37f, 1, new Color(0.3f, 0.34f, 0.5f)),               // night
        new(-0.05f, -0.105f, 0.35f, 0.16f, 2, new Color(0.42f, 0.5f, 0.42f)),     // the hill
        new(0.175f, -0.14f, 0.1f, 0.09f, 3, new Color(0.24f, 0.42f, 0.56f)),      // the sea
        new(0.18f, -0.112f, 0.08f, 0.009f, 4, new Color(0.56f, 0.7f, 0.76f)),
        new(0.0f, 0.13f, 0.045f, 0.045f, 2, new Color(0.93f, 0.9f, 0.78f), 45f),  // the moon, a few stars
        new(-0.07f, 0.155f, 0.009f, 0.009f, 2, White, 45f),
        new(-0.19f, 0.15f, 0.009f, 0.009f, 2, White, 45f),
        new(0.055f, 0.075f, 0.008f, 0.008f, 2, White, 45f),
        new(0.2f, 0.155f, 0.009f, 0.009f, 2, White, 45f),
        // The house, its roof, a lit window, and low down the small door.
        new(-0.145f, 0.055f, 0.088f, 0.088f, 3, new Color(0.62f, 0.3f, 0.24f), 45f),
        new(-0.145f, 0.008f, 0.115f, 0.1f, 4, new Color(0.8f, 0.68f, 0.52f)),
        new(-0.165f, 0.022f, 0.028f, 0.03f, 5, new Color(0.98f, 0.8f, 0.36f)),
        new(-0.122f, -0.026f, 0.03f, 0.032f, 5, Ink),
        // The lighthouse, and its beam over the water.
        new(0.105f, 0.0f, 0.046f, 0.17f, 5, White),
        new(0.105f, -0.03f, 0.047f, 0.028f, 6, new Color(0.78f, 0.3f, 0.24f)),
        new(0.105f, 0.03f, 0.047f, 0.028f, 6, new Color(0.78f, 0.3f, 0.24f)),
        new(0.105f, 0.097f, 0.034f, 0.026f, 5, new Color(1f, 0.86f, 0.42f)),
        new(0.105f, 0.119f, 0.05f, 0.014f, 6, Ink),
        new(0.171f, 0.088f, 0.1f, 0.02f, 3, new Color(0.96f, 0.85f, 0.5f), -7f),
        // The ship, far off.
        new(0.19f, -0.088f, 0.05f, 0.018f, 5, new Color(0.62f, 0.26f, 0.22f)),
        new(0.186f, -0.073f, 0.02f, 0.014f, 4, White),
        // The way: paw prints, one after another.
        new(-0.108f, -0.062f, 0.013f, 0.013f, 5, White, 20f),
        new(-0.088f, -0.09f, 0.013f, 0.013f, 5, White, 50f),
        new(-0.058f, -0.104f, 0.013f, 0.013f, 5, White, 75f),
        new(-0.026f, -0.1f, 0.013f, 0.013f, 5, White, 10f),
        new(0.004f, -0.112f, 0.013f, 0.013f, 5, White, 35f),
        new(0.036f, -0.122f, 0.013f, 0.013f, 5, White, 60f),
        new(0.068f, -0.112f, 0.013f, 0.013f, 5, White, 15f),
        // The small one, on its way.
        new(-0.158f, -0.12f, 0.058f, 0.036f, 6, White),
        new(-0.168f, -0.113f, 0.025f, 0.022f, 7, Orange),
        new(-0.127f, -0.094f, 0.035f, 0.032f, 7, White),
        new(-0.137f, -0.075f, 0.013f, 0.013f, 6, Orange, 45f),
        new(-0.117f, -0.075f, 0.013f, 0.013f, 6, White, 45f),
        new(-0.192f, -0.09f, 0.01f, 0.05f, 6, Orange, 16f),
    ]);

    /// <summary>How many the whole story will have: the memory keeps a place for each, empty until it is found.</summary>
    public const int Whole = 12;

    /// <summary>All there are, in the story's order.</summary>
    public static readonly IReadOnlyList<Drawing> All = [Together, Leaving, Way];
}
