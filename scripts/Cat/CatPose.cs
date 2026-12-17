using System.Collections.Generic;
using Godot;

namespace Taken.Cat;

/// <summary>
/// A pose of the kitten. <see cref="Rotations"/>: degrees per bone about the bone's own X, Y, Z
/// (at rest these are the model's axes: negative X lifts the front). <see cref="Level"/>: degrees per
/// bone about the model's own axes, whatever its parents do (a tail laid on the floor).
/// <see cref="Offsets"/>: joint offsets in centimetres.
/// </summary>
public sealed record CatPose(
    string Name,
    Dictionary<string, Vector3> Rotations,
    Dictionary<string, Vector3> Offsets,
    Dictionary<string, Vector3>? Level = null)
{
    /// <summary>On all fours, the head a little turned, the tail up with a bend near the tip.</summary>
    public static readonly CatPose Standing = new("In piedi",
        new()
        {
            ["head"] = new(-4f, 0f, 0f),
            ["tail.0"] = new(52f, 0f, 0f),
            ["tail.1"] = new(16f, 0f, 0f),
            ["tail.2"] = new(-4f, 0f, 0f),
            ["tail.3"] = new(-30f, 0f, 0f),
        },
        []);

    /// <summary>
    /// Sitting upright: the body a pear on its rump, the front legs long and straight, the hind legs
    /// folded under the haunches (knee forward, hock on the floor, paw pointing ahead), the tail on
    /// the floor.
    /// </summary>
    public static readonly CatPose Sitting = new("Seduto",
        new()
        {
            // The back a curve: the pelvis steep on the floor, the chest leaning forward from it.
            ["hips"] = new(-56f, 0f, 0f),
            ["spine"] = new(6f, 0f, 0f),
            ["neck"] = new(22f, 0f, 0f),
            ["head"] = new(28f, 0f, 0f),
        },
        new()
        {
            ["hips"] = new(0f, -3.3f, 1.0f),
            ["head"] = new(0f, -1.0f, -0.3f),
            // The shoulders slide down the chest, so the legs reach the floor at their own length.
            ["arm.L"] = new(0f, -1.5f, -1.16f),
            ["arm.R"] = new(0f, -1.5f, -1.16f),
            ["hand.L"] = new(0f, -0.12f, 0f),
            ["hand.R"] = new(0f, -0.12f, 0f),
            ["thigh.L"] = new(0f, 0.34f, 0.5f), // up, so the hind paws rest on the floor, not under it
            ["thigh.R"] = new(0f, 0.34f, 0.5f),
            ["tail.0"] = new(0f, -1.08f, -1.32f), // the root slides down to the back of the rump
        },
        new()
        {
            // Front legs bent as a real cat's: the elbow back against the belly, the forearm slanting
            // forward again, the paw flat under the chin.
            ["arm.L"] = new(14f, 0f, 0f),
            ["arm.R"] = new(14f, 0f, 0f),
            ["forearm.L"] = new(-21f, 0f, 0f),
            ["forearm.R"] = new(-21f, 0f, 0f),
            ["hand.L"] = new(0f, 0f, 0f),
            ["hand.R"] = new(0f, 0f, 0f),
            // Hind legs folded: the thigh forward, the shin back down to the floor, the paw flat.
            ["thigh.L"] = new(-70f, 0f, -6f),
            ["thigh.R"] = new(-70f, 0f, 6f),
            ["shin.L"] = new(11f, 0f, 0f),
            ["shin.R"] = new(11f, 0f, 0f),
            ["foot.L"] = new(0f, 0f, 0f),
            ["foot.R"] = new(0f, 0f, 0f),
            // On the floor, out behind the rump and round its right side toward the front.
            ["tail.0"] = new(0f, 45f, 0f),
            ["tail.1"] = new(0f, 104f, 0f),
            ["tail.2"] = new(0f, 137f, 0f),
            ["tail.3"] = new(-9f, 163f, 0f),
        });

    public static readonly CatPose[] All = [Standing, Sitting];
}
