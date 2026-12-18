using Godot;

namespace Taken.Cat;

/// <summary>
/// One moment of a gesture: how far everything has moved away from the pose the gesture starts in.
/// Angles in degrees about the model's own axes (positive X lowers the front, positive Y turns the
/// nose to the cat's left), lengths in centimetres.
/// </summary>
public sealed class GestureKey(float at)
{
    public const int LeftHind = 0, LeftFront = 1, RightHind = 2, RightFront = 3;

    public float At = at;
    public Vector3 Lift, Pelvis, Chest, Neck, Head, Tail;

    /// <summary>X: tipped back (negative) or forward; Y: turned outward, each ear its own way; Z: both turned to the cat's left.</summary>
    public Vector3 Ears;

    /// <summary>How shut the eyes are (0 to 1); a quick waggle of the hips; the head's licking strokes.</summary>
    public float Shut, Wiggle, Lick;

    /// <summary>Each paw (left hind, left front, right hind, right front): moved, turned, brought to the mouth (0 to 1).</summary>
    public Vector3[] Paw = new Vector3[4], Turn = new Vector3[4];
    public float[] Mouth = new float[4];

    // The moment as a row of numbers, to be eased from one moment to the next.
    internal const int Count = 6 * 3 + 3 + 3 + 4 * 7;

    internal float[] Numbers()
    {
        var n = new float[Count];
        int i = 0;
        void V(Vector3 v) { n[i++] = v.X; n[i++] = v.Y; n[i++] = v.Z; }
        foreach (var v in new[] { Lift, Pelvis, Chest, Neck, Head, Tail, Ears }) V(v);
        n[i++] = Shut; n[i++] = Wiggle; n[i++] = Lick;
        for (int p = 0; p < 4; p++) { V(Paw[p]); V(Turn[p]); n[i++] = Mouth[p]; }
        return n;
    }

    internal static GestureKey From(float[] n)
    {
        var k = new GestureKey(0f);
        int i = 0;
        Vector3 V() => new(n[i++], n[i++], n[i++]);
        (k.Lift, k.Pelvis, k.Chest, k.Neck, k.Head, k.Tail, k.Ears) = (V(), V(), V(), V(), V(), V(), V());
        (k.Shut, k.Wiggle, k.Lick) = (n[i++], n[i++], n[i++]);
        for (int p = 0; p < 4; p++) { k.Paw[p] = V(); k.Turn[p] = V(); k.Mouth[p] = n[i++]; }
        return k;
    }
}

/// <summary>
/// Something the kitten does and then stops doing: moments in time, eased smoothly through, starting
/// and ending at nothing, so it begins and finishes exactly in its pose (<see cref="Pose"/>, or the
/// one it is in). A jump also says when the paws leave the floor, when they are back, and how high.
/// </summary>
public sealed record Gesture(string Name, CatPose? Pose, GestureKey[] Keys, float Takeoff = 0f, float Landing = 0f, float Height = 0f,
    float LoopFrom = 0f, float LoopTo = 0f, Vector3 MouthHold = default, float LickRate = 3.2f,
    float Stroke = 0f, float PawRub = 0f, float PawShift = 0f)
{
    // LoopFrom, LoopTo: the stretch of time it can go round in while being tuned. MouthHold: where a paw
    // brought to the mouth is held, from the mouth (cm, head's axes). LickRate: licks a second.
    // Stroke: the head's licking stroke (degrees); PawRub, PawShift: the paw's own stroke up and down
    // (cm) and how far it runs behind the head's (degrees), so the tongue rubs the paw.

    public float Length => Keys[^1].At;

    /// <summary>The gesture at a moment: between two keys a smooth curve that never overshoots them.</summary>
    public GestureKey At(float t)
    {
        int last = Keys.Length - 1;
        t = Mathf.Clamp(t, 0f, Keys[last].At);
        int s = 0;
        while (s < last - 1 && t > Keys[s + 1].At) s++;
        var (a, b) = (Keys[s].Numbers(), Keys[s + 1].Numbers());
        var (before, after) = (s > 0 ? Keys[s - 1].Numbers() : null, s + 1 < last ? Keys[s + 2].Numbers() : null);
        float t0 = Keys[s].At, t1 = Keys[s + 1].At, h = t1 - t0;
        float u = h > 0f ? (t - t0) / h : 1f;
        float u2 = u * u, u3 = u2 * u;
        var result = new float[GestureKey.Count];
        for (int i = 0; i < result.Length; i++)
        {
            float m0 = Slope(before?[i], s > 0 ? Keys[s - 1].At : 0f, a[i], t0, b[i], t1);
            float m1 = Slope(a[i], t0, b[i], t1, after?[i], s + 2 <= last ? Keys[s + 2].At : 0f);
            result[i] = (2f * u3 - 3f * u2 + 1f) * a[i] + (u3 - 2f * u2 + u) * h * m0
                + (3f * u2 - 2f * u3) * b[i] + (u3 - u2) * h * m1;
        }
        return GestureKey.From(result);
    }

    // How fast a number is changing as it passes a key: nothing at a turn or at either end.
    private static float Slope(float? p0, float t0, float p1, float t1, float? p2, float t2)
    {
        if (p0 is not { } a || p2 is not { } c) return 0f;
        float d0 = (p1 - a) / Mathf.Max(t1 - t0, 1e-4f), d1 = (c - p1) / Mathf.Max(t2 - t1, 1e-4f);
        return d0 * d1 <= 0f ? 0f : 2f * d0 * d1 / (d0 + d1);
    }

    /// <summary>How high the jump has carried the cat at a moment (cm).</summary>
    public float Air(float t)
    {
        if (Height <= 0f || t <= Takeoff || t >= Landing) return 0f;
        float s = (t - Takeoff) / (Landing - Takeoff);
        return 4f * Height * s * (1f - s);
    }

    private const int LH = GestureKey.LeftHind, LF = GestureKey.LeftFront, RH = GestureKey.RightHind, RF = GestureKey.RightFront;

    /// <summary>
    /// A long stretch: the front paws slide forward and the chest sinks toward the floor, the rump
    /// stays up, eyes half shut; then the body comes forward over the front paws and a hind leg reaches
    /// out behind; then the front paws step back home.
    /// </summary>
    public static readonly Gesture Stretch = new("Si stiracchia", CatPose.Standing,
    [
        new(0f),
        new(0.9f)
        {
            Lift = new(0f, 0.4f, 0f), Pelvis = new(17f, 0f, 0f), Chest = new(7f, 0f, 0f),
            Neck = new(-8f, 0f, 0f), Head = new(-26f, 0f, 0f), Tail = new(24f, 0f, 0f), Ears = new(-12f, 0f, 0f),
            Shut = 0.7f, Paw = { [LF] = new(0.3f, 0f, 2.5f), [RF] = new(-0.3f, 0f, 2.5f) },
        },
        new(2.0f)
        {
            Lift = new(0f, 0.5f, 0f), Pelvis = new(19f, 0f, 0f), Chest = new(8f, 0f, 0f),
            Neck = new(-9f, 0f, 0f), Head = new(-30f, 0f, 0f), Tail = new(30f, 0f, 0f), Ears = new(-14f, 0f, 0f),
            Shut = 0.85f, Paw = { [LF] = new(0.3f, 0f, 2.7f), [RF] = new(-0.3f, 0f, 2.7f) },
        },
        new(2.8f)
        {
            Lift = new(0f, -0.2f, 1.5f), Pelvis = new(1f, 0f, 0f), Head = new(-1f, 0f, 0f), Tail = new(8f, 0f, 0f),
            Shut = 0.3f, Paw = { [LF] = new(0.3f, 0f, 2.7f), [RF] = new(-0.3f, 0f, 2.7f) },
        },
        new(3.4f)
        {
            Lift = new(0.3f, -0.1f, 1.6f), Pelvis = new(0f, 0f, 3f), Head = new(-2f, 0f, 0f), Tail = new(14f, 0f, 0f),
            Shut = 0.6f, Paw = { [LF] = new(0.3f, 0f, 2.7f), [RF] = new(-0.3f, 0f, 2.7f), [RH] = new(-0.2f, 1.6f, -3f) },
            Turn = { [RH] = new(60f, 0f, 0f) },
        },
        new(4.0f)
        {
            Lift = new(0.3f, -0.1f, 1.6f), Pelvis = new(0f, 0f, 3f), Head = new(-3f, 0f, 0f), Tail = new(16f, 0f, 0f),
            Shut = 0.7f, Paw = { [LF] = new(0.3f, 0f, 2.7f), [RF] = new(-0.3f, 0f, 2.7f), [RH] = new(-0.2f, 1.8f, -3.3f) },
            Turn = { [RH] = new(70f, 0f, 0f) },
        },
        new(4.5f)
        {
            Lift = new(0f, 0f, 1.0f), Tail = new(8f, 0f, 0f),
            Paw = { [LF] = new(0.3f, 0f, 2.7f), [RF] = new(-0.3f, 0f, 2.7f) },
        },
        new(4.85f) { Lift = new(0f, 0f, 0.6f), Paw = { [LF] = new(0.3f, 0f, 2.7f), [RF] = new(-0.15f, 1.1f, 1.3f) } },
        new(5.2f) { Lift = new(0f, 0f, 0.3f), Paw = { [LF] = new(0.15f, 1.1f, 1.3f) } },
        new(5.6f),
    ]);

    /// <summary>
    /// Sitting, it lifts the right front paw to its mouth, licks it with the eyes shut, and puts it
    /// down. Shaped by the lick's sliders; this one, with their defaults, names the gesture.
    /// </summary>
    public static readonly Gesture Lick = LickOf(new Face());

    /// <summary>The lick as the settings have it.</summary>
    public static Gesture LickOf(Face f)
    {
        float down = f["lickHeadDown"], turn = f["lickHeadTurn"], tilt = f["lickHeadTilt"], neck = f["lickNeck"];
        float bend = f["lickPawBend"], twist = f["lickPawTurn"], lean = f["lickLean"], eyes = f["lickEyes"];
        float raise = f["lickRaise"], licking = f["lickLength"], stroke = f["lickStroke"];
        var arcPaw = new Vector3(0f, 0.6f, 1.2f); // on the way up and down, the paw passes ahead of the chest
        var arcTurn = new Vector3(bend * 0.42f, 0f, 0f);
        var atMouth = new Vector3(bend, twist, 0f);
        Vector3 Head(float share) => new(down * share, -turn * share, tilt * share);
        Vector3 Neck(float share) => new(neck * share, -turn * 0.43f * share, 0f);
        var chest = new Vector3(0f, 0f, lean);

        float up = raise, start = up + 0.25f, end = start + licking, after = end + 0.3f;
        float back = after + 0.5f, down2 = back + 0.4f, done = down2 + 0.4f;
        return new("Si lecca", CatPose.Sitting,
        [
            new(0f),
            new(up * 0.47f)
            {
                Head = Head(0.375f), Neck = Neck(0.33f), Shut = eyes * 0.22f,
                Paw = { [RF] = arcPaw }, Turn = { [RF] = arcTurn }, Mouth = { [RF] = 0.45f },
            },
            new(up) { Head = Head(1f), Neck = Neck(1f), Chest = chest, Shut = eyes * 0.76f, Turn = { [RF] = atMouth }, Mouth = { [RF] = 1f } },
            new(start)
            {
                Head = Head(1f), Neck = Neck(1f), Chest = chest, Shut = eyes, Lick = stroke,
                Turn = { [RF] = atMouth }, Mouth = { [RF] = 1f },
            },
            new(end)
            {
                Head = Head(1f), Neck = Neck(1f), Chest = chest, Shut = eyes, Lick = stroke,
                Turn = { [RF] = atMouth }, Mouth = { [RF] = 1f },
            },
            new(after)
            {
                Head = Head(0.75f), Neck = Neck(0.83f), Chest = chest, Shut = eyes * 0.54f,
                Turn = { [RF] = atMouth }, Mouth = { [RF] = 1f },
            },
            new(back)
            {
                Head = Head(0.25f), Neck = Neck(0.33f),
                Paw = { [RF] = arcPaw }, Turn = { [RF] = arcTurn }, Mouth = { [RF] = 0.45f },
            },
            new(down2) { Head = new(down / 16f, 0f, 0f) },
            new(done),
        ], LoopFrom: start, LoopTo: end, MouthHold: new(f["lickPawSide"], f["lickPawUp"], f["lickPawAhead"]),
        LickRate: f["lickRate"], Stroke: stroke, PawRub: f["lickPawRub"], PawShift: f["lickPawShift"]);
    }

    /// <summary>
    /// A jump straight up: it crouches with the rump waggling, springs off the hind legs with the front
    /// paws tucked, lands front paws first and sinks to soften it.
    /// </summary>
    public static readonly Gesture Jump = new("Salta", CatPose.Standing,
    [
        new(0f),
        new(0.35f)
        {
            Lift = new(0f, -1.4f, -0.4f), Pelvis = new(-3f, 0f, 0f), Neck = new(4f, 0f, 0f), Head = new(-4f, 0f, 0f),
            Tail = new(-15f, 0f, 0f), Ears = new(6f, 0f, 0f), Wiggle = 1f,
        },
        new(0.6f)
        {
            Lift = new(0f, -1.7f, -0.6f), Pelvis = new(-3f, 0f, 0f), Neck = new(5f, 0f, 0f), Head = new(-5f, 0f, 0f),
            Tail = new(-15f, 0f, 0f), Ears = new(6f, 0f, 0f), Wiggle = 0.6f,
        },
        new(0.66f)
        {
            Lift = new(0f, -1.7f, -0.6f), Pelvis = new(-3f, 0f, 0f), Neck = new(5f, 0f, 0f), Head = new(-5f, 0f, 0f),
            Tail = new(-15f, 0f, 0f), Ears = new(6f, 0f, 0f),
        },
        new(0.74f)
        {
            Lift = new(0f, 0.6f, 0.3f), Pelvis = new(-14f, 0f, 0f), Chest = new(-4f, 0f, 0f), Head = new(14f, 0f, 0f),
            Tail = new(10f, 0f, 0f), Ears = new(-10f, 0f, 0f),
            Paw = { [LF] = new(0f, 1.6f, 0.6f), [RF] = new(0f, 1.6f, 0.6f), [LH] = new(0f, 1.2f, 0.4f), [RH] = new(0f, 1.2f, 0.4f) },
            Turn = { [LF] = new(45f, 0f, 0f), [RF] = new(45f, 0f, 0f), [LH] = new(55f, 0f, 0f), [RH] = new(55f, 0f, 0f) },
        },
        new(0.93f)
        {
            Lift = new(0f, 0.6f, 0f), Pelvis = new(-4f, 0f, 0f), Chest = new(2f, 0f, 0f), Head = new(6f, 0f, 0f),
            Tail = new(20f, 0f, 0f), Ears = new(-15f, 0f, 0f),
            Paw = { [LF] = new(0f, 1.5f, 0.9f), [RF] = new(0f, 1.5f, 0.9f), [LH] = new(0f, 1.4f, -1.2f), [RH] = new(0f, 1.4f, -1.2f) },
            Turn = { [LF] = new(55f, 0f, 0f), [RF] = new(55f, 0f, 0f), [LH] = new(60f, 0f, 0f), [RH] = new(60f, 0f, 0f) },
        },
        new(1.08f)
        {
            Lift = new(0f, 0.2f, 0f), Pelvis = new(6f, 0f, 0f), Head = new(-4f, 0f, 0f), Tail = new(16f, 0f, 0f), Ears = new(-8f, 0f, 0f),
            Paw = { [LF] = new(0f, 0.4f, 0.5f), [RF] = new(0f, 0.4f, 0.5f), [LH] = new(0f, 1.0f, -0.4f), [RH] = new(0f, 1.0f, -0.4f) },
            Turn = { [LF] = new(-10f, 0f, 0f), [RF] = new(-10f, 0f, 0f), [LH] = new(30f, 0f, 0f), [RH] = new(30f, 0f, 0f) },
        },
        new(1.12f)
        {
            Pelvis = new(5f, 0f, 0f), Head = new(-3f, 0f, 0f), Tail = new(12f, 0f, 0f),
            Paw = { [LH] = new(0f, 0.5f, -0.2f), [RH] = new(0f, 0.5f, -0.2f) },
            Turn = { [LH] = new(15f, 0f, 0f), [RH] = new(15f, 0f, 0f) },
        },
        new(1.18f) { Lift = new(0f, -1.2f, 0f), Pelvis = new(3f, 0f, 0f), Neck = new(4f, 0f, 0f), Head = new(2f, 0f, 0f), Tail = new(6f, 0f, 0f) },
        new(1.4f) { Lift = new(0f, -0.6f, 0f), Neck = new(2f, 0f, 0f) },
        new(2.0f),
    ], Takeoff: 0.74f, Landing: 1.12f, Height: 14f);

    /// <summary>It looks far to its left, then far to its right, then up for a moment, the ears turning first.</summary>
    public static readonly Gesture LookAround = new("Si guarda intorno", null,
    [
        new(0f),
        new(0.45f) { Chest = new(0f, 8f, 0f), Neck = new(0f, 22f, 0f), Head = new(0f, 34f, -4f), Ears = new(0f, 0f, 20f) },
        new(1.3f) { Chest = new(0f, 8f, 0f), Neck = new(-3f, 24f, 0f), Head = new(-4f, 36f, -4f), Ears = new(0f, 0f, 18f) },
        new(1.75f) { Ears = new(0f, 0f, -6f) },
        new(2.25f) { Chest = new(0f, -9f, 0f), Neck = new(0f, -24f, 0f), Head = new(2f, -38f, 5f), Ears = new(0f, 0f, -20f) },
        new(3.0f) { Chest = new(0f, -9f, 0f), Neck = new(-4f, -24f, 0f), Head = new(-10f, -34f, 5f), Ears = new(-4f, 0f, -18f) },
        new(3.4f) { Neck = new(-6f, -8f, 0f), Head = new(-12f, -10f, 0f), Ears = new(-6f, 0f, 0f) },
        new(4.0f),
    ]);

    public static readonly Gesture[] All = [Stretch, Lick, Jump, LookAround];
}
