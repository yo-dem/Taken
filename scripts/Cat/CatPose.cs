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

    /// <summary>Sitting upright: the body a pear on its rump, front legs straight, tail on the floor.</summary>
    public static readonly CatPose Sitting = new("Seduto",
        new()
        {
            ["hips"] = new(-40f, 0f, 0f),
            ["spine"] = new(-6f, 0f, 0f),
            ["neck"] = new(20f, 0f, 0f),
            ["head"] = new(26f, 0f, 0f),
            ["arm.L"] = new(46f, 0f, 0f),
            ["arm.R"] = new(46f, 0f, 0f),
            ["thigh.L"] = new(-6f, 0f, -6f),
            ["thigh.R"] = new(-6f, 0f, 6f),
            ["shin.L"] = new(100f, 0f, 0f),
            ["shin.R"] = new(100f, 0f, 0f),
            ["foot.L"] = new(-28f, 0f, 0f),
            ["foot.R"] = new(-28f, 0f, 0f),
        },
        new()
        {
            ["hips"] = new(0f, -3.3f, 1.0f),
            ["head"] = new(0f, -1.0f, -0.3f),
            ["forearm.L"] = new(0f, -0.6f, 0f), // the front legs stretched straight
            ["forearm.R"] = new(0f, -0.6f, 0f),
            ["hand.L"] = new(0f, -0.5f, 0f),
            ["hand.R"] = new(0f, -0.5f, 0f),
            ["tail.0"] = new(0f, -1.83f, -1.54f), // the root slides down to the back of the rump
        },
        new()
        {
            // On the floor, out behind the rump and round its right side toward the front.
            ["tail.0"] = new(-4f, 45f, 0f),
            ["tail.1"] = new(0f, 104f, 0f),
            ["tail.2"] = new(0f, 137f, 0f),
            ["tail.3"] = new(-9f, 163f, 0f),
        });

    public static readonly CatPose[] All = [Standing, Sitting];
}
