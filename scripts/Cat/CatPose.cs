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
    public static readonly CatPose Standing = new("In piedi", [], []);

    public static readonly CatPose Sitting = new("Seduto",
        new()
        {
            ["hips"] = new(-52f, 0f, 0f),
            ["spine"] = new(-12f, 0f, 0f),
            ["neck"] = new(34f, 0f, 0f),
            ["head"] = new(26f, 0f, 0f),
            ["arm.L"] = new(64f, 0f, 0f),
            ["arm.R"] = new(64f, 0f, 0f),
            ["thigh.L"] = new(-12f, 0f, -8f),
            ["thigh.R"] = new(-12f, 0f, 8f),
            ["shin.L"] = new(95f, 0f, 0f),
            ["shin.R"] = new(95f, 0f, 0f),
            ["foot.L"] = new(-30f, 0f, 0f),
            ["foot.R"] = new(-30f, 0f, 0f),
            ["tail.1"] = new(0f, -45f, 0f),
            ["tail.2"] = new(0f, -45f, 0f),
            ["tail.3"] = new(0f, -40f, 0f),
            ["tail.4"] = new(0f, -30f, 0f),
        },
        new()
        {
            ["hips"] = new(0f, -4.8f, 2f),
        },
        new()
        {
            ["tail.0"] = new(8f, -45f, 0f), // on the floor, turning toward the right paws
        });

    public static readonly CatPose[] All = [Standing, Sitting];
}
