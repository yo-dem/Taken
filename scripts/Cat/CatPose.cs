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

    /// <summary>Sitting upright, with the pose settings at their defaults.</summary>
    public static readonly CatPose Sitting = Sit(new Face());

    /// <summary>
    /// Sitting upright, shaped by the pose settings: the body a pear on its rump, the front legs bent
    /// back at the elbow and forward again, the hind legs folded (knee forward, hock on the floor), the
    /// tail on the floor. The paws are fixed to the floor and the legs worked out from them, so no
    /// setting can lift or sink them.
    /// </summary>
    public static CatPose Sit(Face f)
    {
        // Side view, as (height, forward) in centimetres.
        static Vector2 At(string bone) => new(PaperCat.Rest(bone).Y, PaperCat.Rest(bone).Z);

        // The back: the pelvis steep on the floor, the chest leaning forward from it.
        float pelvis = -56f + f["sitLean"] - f["sitCurve"] * 0.5f;
        float bend = 6f + f["sitCurve"];
        float chest = pelvis + bend;
        float neck = 22f + f["sitNeck"];
        var hips = At("hips") + new Vector2(-3.3f + f["sitHeight"], 1f);
        var spine = hips + Turn(At("spine") - At("hips"), pelvis);

        // Shoulders, slid down the chest; elbows behind the line from shoulder to paw.
        var shoulderMove = new Vector2(-1.5f, -1.16f) + Turn(new(f["sitShoulderUp"], f["sitShoulderForward"]), -chest);
        var shoulder = spine + Turn(At("arm.L") - At("spine") + shoulderMove, chest);
        var paw = new Vector2(0.887f, 3.286f + f["sitPawForward"]);
        var down = (paw - shoulder).Normalized();
        var elbow = (shoulder + paw) * 0.5f + new Vector2(-down.Y, down.X) * f["sitElbow"];

        // Hind legs: the thigh from the hip joint, the knee and the hock where the settings put them.
        var thighMove = new Vector2(0.34f, 0.5f);
        var hip = hips + Turn(At("thigh.L") - At("hips") + thighMove, pelvis);
        var knee = new Vector2(3.47f + f["sitKneeUp"], 1.053f + f["sitKneeForward"]);
        var hock = new Vector2(1.052f, -0.13f + f["sitFootForward"]);

        // The tail's root at the back of the rump, at the floor.
        var tail = Turn(new Vector2(0.93f, -4.843f + f["sitTailForward"]) - hips, -pelvis) - (At("tail.0") - At("hips"));

        // The belly drawn in: hanging from the raised chest it would poke out between the front legs.
        var belly = Turn(new Vector2(0.15f, -1f) * f["sitBelly"], -chest);

        // The nape drawn in: the neck turns further forward, the head kept exactly where it was, so the
        // neck's bulk tucks under the head instead of making a hump behind it.
        float nape = f["sitNape"];
        var toHead = At("head") - At("neck") + new Vector2(-1.0f, -0.3f);
        var headMove = Turn(toHead, -nape) - (At("head") - At("neck"));

        var offsets = new Dictionary<string, Vector3>
        {
            ["belly"] = new(0f, belly.X, belly.Y),
            ["hips"] = new(0f, hips.X - At("hips").X, hips.Y - At("hips").Y),
            ["head"] = new(0f, headMove.X, headMove.Y),
            ["tail.0"] = new(0f, tail.X, tail.Y),
        };
        var level = new Dictionary<string, Vector3>();
        foreach (var (side, sign) in new[] { ("L", 1f), ("R", -1f) })
        {
            offsets["arm." + side] = new(0f, shoulderMove.X, shoulderMove.Y);
            offsets["thigh." + side] = new(0f, thighMove.X, thighMove.Y);
            Bone("arm." + side, "forearm." + side, elbow - shoulder, f["sitArmOut"] * sign);
            Bone("forearm." + side, "hand." + side, paw - elbow, 0f);
            Bone("thigh." + side, "shin." + side, knee - hip, f["sitKneeOut"] * sign);
            Bone("shin." + side, "foot." + side, hock - knee, f["sitFootOut"] * sign);
            level["hand." + side] = Vector3.Zero;
            level["foot." + side] = new(0f, f["sitToesOut"] * sign, 0f);
        }

        // Round the right side toward the front, the tip lifted if wished.
        float curl = f["sitTailCurl"];
        float[] yaw = [45f, 104f, 137f, 163f];
        for (int i = 0; i < 4; i++)
            level["tail." + i] = new(i == 3 ? -9f + f["sitTailTip"] : 0f, 45f + (yaw[i] - 45f) * curl, 0f);

        return new("Seduto",
            new()
            {
                ["hips"] = new(pelvis, 0f, 0f),
                ["spine"] = new(bend, 0f, 0f),
                ["neck"] = new(neck + nape, 0f, 0f),
                ["throat"] = new(-nape, 0f, 0f), // the throat stays where the neck alone would put it
                ["head"] = new(-chest - neck - nape - f["sitHead"], 0f, 0f), // looks ahead whatever the back does
            },
            offsets, level);

        // Turns a bone (and rolls it outward) so the next joint lands at `to` from its own, stretching it to fit.
        void Bone(string bone, string next, Vector2 to, float roll)
        {
            var rest = At(next) - At(bone);
            var rolled = new Vector2(rest.X * Mathf.Cos(Mathf.DegToRad(roll)), rest.Y);
            float stretch = to.Length() / rolled.Length() - 1f;
            offsets[next] = new(0f, rest.X * stretch, rest.Y * stretch);
            level[bone] = new(Mathf.RadToDeg(rolled.AngleTo(to)), 0f, roll);
        }
    }

    /// <summary>A side-view vector (height, forward) turned about the model's X axis.</summary>
    private static Vector2 Turn(Vector2 v, float degrees) => v.Rotated(Mathf.DegToRad(degrees));

    /// <summary>
    /// Curled up to sleep: lying on its belly, the body only a little bent, the hind legs folded under,
    /// the front paws stretched forward along the floor with the chin resting on them, the head turned
    /// a little to its left, the tail wrapped round the left side to the front paws.
    /// </summary>
    public static readonly CatPose Curled = Curl(new Face());

    /// <summary>Curled up, shaped by its settings.</summary>
    public static CatPose Curl(Face f)
    {
        float yaw = f["curlRump"], roll = f["curlRoll"]; // the rump swung, so the curve sits round the middle
        float sink = f["curlRumpDown"]; // the rump tipped down to the floor, the chest kept level
        var rotations = new Dictionary<string, Vector3>
        {
            ["hips"] = new(-sink, yaw, roll),
            ["spine"] = new(sink, f["curlBody"], roll * 0.8f),
            ["neck"] = new(f["curlNeckDown"], f["curlNeckTurn"], 0f),
        };
        foreach (var side in new[] { "L", "R" })
        {
            // Front legs: the elbow back under the chest, the forearm forward and a little inward along
            // the floor, the paw flat on it with the toes forward, under the chin.
            float inward = side == "L" ? -f["curlPawIn"] : f["curlPawIn"];
            rotations["arm." + side] = new(f["curlElbow"], 0f, 0f);
            rotations["forearm." + side] = new(-f["curlElbow"] - f["curlForearm"], inward, 0f);
            rotations["hand." + side] = new(f["curlForearm"] + f["curlPawTilt"], 0f, 0f);
            // Hind legs folded as in sitting: knee forward, the shin back along the floor, the foot forward.
            rotations["thigh." + side] = new(-50f, 0f, 0f);
            rotations["shin." + side] = new(106f, 0f, 0f);
        }
        // The head set in the model's own axes, whatever the neck does: turned to the side, the muzzle a
        // little down with the chin on the paws, tipped over a little.
        var level = new Dictionary<string, Vector3> { ["head"] = new(f["curlHeadLift"], f["curlHeadTurn"], f["curlHeadTilt"]) };
        // The hind paws flat on the floor, toes forward: folded under the body by the ankle alone they would point up and crumple.
        level["foot.L"] = level["foot.R"] = new(0f, yaw, 0f);
        float[] tailYaw = [-62f, -112f, -152f, -188f], tailDown = [-62f, -38f, -12f, -3f];
        for (int i = 0; i < 4; i++) level["tail." + i] = new(tailDown[i] * f["curlTailDown"], tailYaw[i] * f["curlTailWrap"] + yaw, 0f);
        var offsets = new Dictionary<string, Vector3> { ["hips"] = new(0f, -f["curlDown"], 0f) };
        offsets["arm.L"] = offsets["arm.R"] = new(0f, -f["curlShoulderDown"], 0f);
        offsets["belly"] = new(0f, -f["curlBelly"], 0f);
        offsets["rump"] = new(0f, -f["curlSeat"], -0.3f * f["curlSeat"]);
        return new("Acciambellato", rotations, offsets, level);
    }

    public static readonly CatPose[] All = [Standing, Sitting, Curled];
}
