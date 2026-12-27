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

    /// <summary>For the paw at the mouth: moved from the mouth, in the head's own axes (cm), to wipe the face and head.</summary>
    public Vector3 Rub;

    /// <summary>How shut the eyes are (0 to 1); a quick waggle of the hips; the head's licking strokes.</summary>
    public float Shut, Wiggle, Lick;

    /// <summary>Each paw (left hind, left front, right hind, right front): moved, turned, brought to the mouth (0 to 1).</summary>
    public Vector3[] Paw = new Vector3[4], Turn = new Vector3[4];
    public float[] Mouth = new float[4];

    // The moment as a row of numbers, to be eased from one moment to the next.
    internal const int Count = 8 * 3 + 3 + 4 * 7;

    internal float[] Numbers()
    {
        var n = new float[Count];
        int i = 0;
        void V(Vector3 v) { n[i++] = v.X; n[i++] = v.Y; n[i++] = v.Z; }
        foreach (var v in new[] { Lift, Pelvis, Chest, Neck, Head, Tail, Ears, Rub }) V(v);
        n[i++] = Shut; n[i++] = Wiggle; n[i++] = Lick;
        for (int p = 0; p < 4; p++) { V(Paw[p]); V(Turn[p]); n[i++] = Mouth[p]; }
        return n;
    }

    internal static GestureKey From(float[] n)
    {
        var k = new GestureKey(0f);
        int i = 0;
        Vector3 V() => new(n[i++], n[i++], n[i++]);
        (k.Lift, k.Pelvis, k.Chest, k.Neck, k.Head, k.Tail, k.Ears, k.Rub) = (V(), V(), V(), V(), V(), V(), V(), V());
        (k.Shut, k.Wiggle, k.Lick) = (n[i++], n[i++], n[i++]);
        for (int p = 0; p < 4; p++) { k.Paw[p] = V(); k.Turn[p] = V(); k.Mouth[p] = n[i++]; }
        return k;
    }
}

/// <summary>
/// Something the kitten does and then stops doing: moments in time, eased smoothly through, starting
/// and ending at nothing, so it begins and finishes exactly in its pose (<see cref="Pose"/>, or the
/// one it is in).
/// </summary>
public sealed record Gesture(string Name, CatPose? Pose, GestureKey[] Keys,
    float LoopFrom = 0f, float LoopTo = 0f, Vector3 MouthHold = default, float LickRate = 3.2f,
    float Stroke = 0f, float PawRub = 0f, float PawShift = 0f, bool Steady = false)
{
    // LoopFrom, LoopTo: the stretch of time it can go round in while being tuned. MouthHold: where a paw
    // brought to the mouth is held, from the mouth (cm, head's axes). LickRate: licks a second.
    // Stroke: the head's licking stroke (degrees); PawRub, PawShift: the paw's own stroke up and down
    // (cm) and how far it runs behind the head's (degrees), so the tongue rubs the paw.
    // Steady: the legs bend the cat's way (elbows back, knees forward) and take up their full length
    // gently, so no joint snaps over as a paw reaches far.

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

    private const int LF = GestureKey.LeftFront, RH = GestureKey.RightHind, RF = GestureKey.RightFront;

    /// <summary>
    /// A long stretch: one front paw and then the other step forward and the chest sinks toward the floor, the rump
    /// stays up, eyes half shut; then the body comes forward over the front paws and a hind leg reaches
    /// out behind; then the front paws step back home.
    /// </summary>
    public static readonly Gesture Stretch = new("Si stiracchia", CatPose.Standing,
    [
        new(0f),
        // One front paw and then the other is lifted and set down further forward, the chest sinking.
        new(0.35f)
        {
            Lift = new(0f, 0.05f, 0f), Pelvis = new(2f, 0f, 0f), Chest = new(1f, 0f, 0f), Head = new(-3f, 0f, 0f),
            Tail = new(3f, 0f, 0f), Paw = { [LF] = new(0.3f, 1.2f, 1.3f) },
        },
        new(0.65f)
        {
            Lift = new(0f, 0.12f, 0f), Pelvis = new(5f, 0f, 0f), Chest = new(2f, 0f, 0f),
            Neck = new(-2f, 0f, 0f), Head = new(-7f, 0f, 0f), Tail = new(7f, 0f, 0f), Ears = new(-3f, 0f, 0f),
            Shut = 0.2f, Paw = { [LF] = new(0.3f, 0f, 2.2f) },
        },
        new(1.0f)
        {
            Lift = new(0f, 0.2f, 0f), Pelvis = new(8f, 0f, 0f), Chest = new(3.5f, 0f, 0f),
            Neck = new(-4f, 0f, 0f), Head = new(-13f, 0f, 0f), Tail = new(12f, 0f, 0f), Ears = new(-6f, 0f, 0f),
            Shut = 0.35f, Paw = { [LF] = new(0.3f, 0f, 2.2f), [RF] = new(-0.3f, 1.2f, 1.3f) },
        },
        new(1.3f)
        {
            Lift = new(0f, 0.4f, 0f), Pelvis = new(17f, 0f, 0f), Chest = new(7f, 0f, 0f),
            Neck = new(-8f, 0f, 0f), Head = new(-26f, 0f, 0f), Tail = new(24f, 0f, 0f), Ears = new(-12f, 0f, 0f),
            Shut = 0.7f, Paw = { [LF] = new(0.3f, 0f, 2.2f), [RF] = new(-0.3f, 0f, 2.2f) },
        },
        new(2.4f)
        {
            Lift = new(0f, 0.5f, 0f), Pelvis = new(19f, 0f, 0f), Chest = new(8f, 0f, 0f),
            Neck = new(-9f, 0f, 0f), Head = new(-30f, 0f, 0f), Tail = new(30f, 0f, 0f), Ears = new(-14f, 0f, 0f),
            Shut = 0.85f, Paw = { [LF] = new(0.3f, 0f, 2.2f), [RF] = new(-0.3f, 0f, 2.2f) },
        },
        new(3.2f)
        {
            Lift = new(0f, -0.2f, 1.5f), Pelvis = new(1f, 0f, 0f), Head = new(-1f, 0f, 0f), Tail = new(8f, 0f, 0f),
            Shut = 0.3f, Paw = { [LF] = new(0.3f, 0f, 2.2f), [RF] = new(-0.3f, 0f, 2.2f) },
        },
        new(3.8f)
        {
            Lift = new(0.3f, -0.1f, 1.6f), Pelvis = new(0f, 0f, 3f), Head = new(-2f, 0f, 0f), Tail = new(14f, 0f, 0f),
            Shut = 0.6f, Paw = { [LF] = new(0.3f, 0f, 2.2f), [RF] = new(-0.3f, 0f, 2.2f), [RH] = new(-0.2f, 1.6f, -3f) },
            Turn = { [RH] = new(60f, 0f, 0f) },
        },
        new(4.4f)
        {
            Lift = new(0.3f, -0.1f, 1.6f), Pelvis = new(0f, 0f, 3f), Head = new(-3f, 0f, 0f), Tail = new(16f, 0f, 0f),
            Shut = 0.7f, Paw = { [LF] = new(0.3f, 0f, 2.2f), [RF] = new(-0.3f, 0f, 2.2f), [RH] = new(-0.2f, 1.8f, -3.3f) },
            Turn = { [RH] = new(70f, 0f, 0f) },
        },
        new(4.9f)
        {
            Lift = new(0f, 0f, 1.0f), Tail = new(8f, 0f, 0f),
            Paw = { [LF] = new(0.3f, 0f, 2.2f), [RF] = new(-0.3f, 0f, 2.2f) },
        },
        new(5.25f) { Lift = new(0f, 0f, 0.9f), Paw = { [LF] = new(0.3f, 0f, 2.2f), [RF] = new(-0.15f, 1.1f, 1.3f) } },
        new(5.6f) { Lift = new(0f, 0f, 0.5f), Paw = { [LF] = new(0.15f, 1.1f, 1.3f) } },
        new(6f),
    ], Steady: true);

    /// <summary>
    /// Sitting, it lifts the right front paw to its mouth, licks it with the eyes shut, and puts it
    /// down. Shaped by the lick's sliders; this one, with their defaults, names the gesture.
    /// </summary>
    public static readonly Gesture Lick = LickOf(new Face());

    /// <summary>The same with the left front paw: the lick mirrored.</summary>
    public static readonly Gesture LickLeft = LickOf(new Face(), left: true);

    /// <summary>The lick as the settings have it; <paramref name="left"/> mirrors it onto the left paw.</summary>
    public static Gesture LickOf(Face f, bool left = false)
    {
        float m = left ? -1f : 1f;
        int RF = left ? LF : Gesture.RF; // the paw that licks
        float down = f["lickHeadDown"], turn = f["lickHeadTurn"] * m, tilt = f["lickHeadTilt"] * m, neck = f["lickNeck"];
        float bend = f["lickPawBend"], twist = f["lickPawTurn"] * m, lean = f["lickLean"] * m, eyes = f["lickEyes"];
        float raise = f["lickRaise"], licking = f["lickLength"], stroke = f["lickStroke"];
        var arcPaw = new Vector3(0f, 0.6f, 1.2f); // on the way up and down, the paw passes ahead of the chest
        var arcTurn = new Vector3(bend * 0.42f, 0f, 0f);
        var atMouth = new Vector3(bend, twist, 0f);
        Vector3 Head(float share) => new(down * share, -turn * share, tilt * share);
        Vector3 Neck(float share) => new(neck * share, -turn * 0.43f * share, 0f);
        var chest = new Vector3(0f, 0f, lean);

        float up = raise, start = up + 0.25f, end = start + licking, after = end + 0.3f;
        float back = after + 0.5f, down2 = back + 0.4f, done = down2 + 0.4f;
        return new(left ? "Si lecca (sinistra)" : "Si lecca", CatPose.Sitting,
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
        ], LoopFrom: start, LoopTo: end, MouthHold: new(f["lickPawSide"] * m, f["lickPawUp"], f["lickPawAhead"]),
        LickRate: f["lickRate"], Stroke: stroke, PawRub: f["lickPawRub"], PawShift: f["lickPawShift"]);
    }

    /// <summary>
    /// Washing: sitting, it licks a front paw, then wipes the wet paw over its head, from behind the ear
    /// forward over the eye and down the cheek, the head bowed and turned into the paw; licks the paw
    /// again between wipes, three times, and puts it down.
    /// </summary>
    public static readonly Gesture Wash = WashOf(new Face());

    /// <summary>The same with the left paw, over the left side of the head.</summary>
    public static readonly Gesture WashLeft = WashOf(new Face(), left: true);

    /// <summary>Washing, from the lick's settings; <paramref name="left"/> mirrors it.</summary>
    public static Gesture WashOf(Face f, bool left = false)
    {
        float m = left ? -1f : 1f;
        int paw = left ? LF : RF;
        float down = f["lickHeadDown"], turn = f["lickHeadTurn"] * m, tilt = f["lickHeadTilt"] * m, neck = f["lickNeck"];
        float bend = f["lickPawBend"], twist = f["lickPawTurn"] * m, lean = f["lickLean"] * m, eyes = f["lickEyes"];
        float raise = f["lickRaise"], stroke = f["lickStroke"];
        var arcPaw = new Vector3(0f, 0.6f, 1.2f);
        var arcTurn = new Vector3(bend * 0.42f, 0f, 0f);
        var atMouth = new Vector3(bend, twist, 0f);
        var chest = new Vector3(0f, 0f, lean);
        Vector3 Head(float share, float extraDown = 0f, float extraTurn = 0f, float extraTilt = 0f) =>
            new(down * share + extraDown, -turn * share - extraTurn * m, tilt * share + extraTilt * m);
        Vector3 Neck(float share, float extraDown = 0f) => new(neck * share + extraDown, -turn * 0.43f * share, 0f);

        var keys = new System.Collections.Generic.List<GestureKey>
        {
            new(0f),
            new(raise * 0.47f) { Head = Head(0.375f), Neck = Neck(0.33f), Shut = eyes * 0.22f, Paw = { [paw] = arcPaw }, Turn = { [paw] = arcTurn }, Mouth = { [paw] = 0.45f } },
        };
        float t = raise;
        GestureKey Licking(float at, float lick) => new(at)
        {
            Head = Head(1f), Neck = Neck(1f), Chest = chest, Shut = eyes, Lick = lick,
            Turn = { [paw] = atMouth }, Mouth = { [paw] = 1f },
        };
        // The wipe, in the head's axes from the mouth: behind the ear, over the eye, down the cheek.
        var (ear, brow, cheek) = (new Vector3(-1.2f * m, 4.5f, -1.4f), new Vector3(-2.0f * m, 2.7f, -1.4f), new Vector3(-1.8f * m, 0.7f, -1.2f));
        var pad = atMouth + new Vector3(10f, 25f * m, 0f); // the pad turned toward the face
        GestureKey Wiping(float at, Vector3 rub, float bow) => new(at)
        {
            Head = Head(1f, 16f * bow, 32f * bow, 15f * bow), Neck = Neck(1f, 6f * bow), Chest = chest + new Vector3(6f * bow, 0f, 0f),
            Ears = new(-8f * bow, 0f, 0f), Shut = 1f,
            Rub = rub, Turn = { [paw] = pad }, Mouth = { [paw] = 1f },
        };
        keys.Add(Licking(t, 0f));
        keys.Add(Licking(t += 0.25f, stroke));
        keys.Add(Licking(t += 1.1f, stroke));
        for (int w = 0; w < 3; w++)
        {
            keys.Add(Licking(t += 0.15f, 0f));
            keys.Add(Wiping(t += 0.3f, ear, 1f));
            keys.Add(Wiping(t += 0.3f, brow, 1f));
            keys.Add(Wiping(t += 0.25f, cheek, 0.8f));
            keys.Add(Licking(t += 0.3f, 0f));
            keys.Add(Licking(t += 0.15f, stroke));
            keys.Add(Licking(t += 0.5f, stroke));
        }
        keys.Add(new(t += 0.3f) { Head = Head(0.75f), Neck = Neck(0.83f), Chest = chest, Shut = eyes * 0.54f, Turn = { [paw] = atMouth }, Mouth = { [paw] = 1f } });
        keys.Add(new(t += 0.5f) { Head = Head(0.25f), Neck = Neck(0.33f), Paw = { [paw] = arcPaw }, Turn = { [paw] = arcTurn }, Mouth = { [paw] = 0.45f } });
        keys.Add(new(t += 0.4f) { Head = new(down / 16f, 0f, 0f) });
        keys.Add(new(t + 0.4f));
        return new(left ? "Si lava (sinistra)" : "Si lava", CatPose.Sitting, [.. keys],
            MouthHold: new(f["lickPawSide"] * m, f["lickPawUp"], f["lickPawAhead"]),
            LickRate: f["lickRate"], Stroke: stroke, PawRub: f["lickPawRub"], PawShift: f["lickPawShift"]);
    }

    /// <summary>When a paw of a <see cref="BatOf"/> strikes (seconds), and how far each stroke is meant to send the thing (cm).</summary>
    public static readonly (float At, float Sends)[] BatHits = [(0.36f, 0.5f), (0.62f, 0.5f), (1.0f, 5f)];

    /// <summary>
    /// Batting at something with one front paw, as kittens do: two quick taps, a wait with the paw up, a
    /// harder one; the thing's face <paramref name="face"/> cm ahead of the cat's middle.
    /// </summary>
    public static Gesture BatOf(float face, bool left = false)
    {
        float m = left ? 1f : -1f; // the side of the paw that strikes (the cat's left is +X)
        int paw = left ? LF : RF;
        GestureKey Up(float at, float lean, float high, float tilt) => new(at) // the paw up before the chest
        {
            Lift = new(-m * 0.5f, -0.45f, lean), Chest = new(0f, m * 3f, 0f), Neck = new(-3f, 0f, 0f), Head = new(10f, 0f, m * tilt),
            Paw = { [paw] = new(-m * 0.4f, high, 2.3f) }, Turn = { [paw] = new(25f, 0f, 0f) },
        };
        GestureKey Strike(float at, float to, float low = 0f) => new(at) // its toes at the face
        {
            Lift = new(-m * 0.6f, -0.6f, Mathf.Clamp(to - 9.7f, 0.8f, 2.3f)), Chest = new(1f, -m * 11f, 0f), Neck = new(-5f, m * 5f, 0f), Head = new(13f, m * 4f, m * 9f),
            Paw = { [paw] = new(-m * 0.9f, 4.7f - low, to - 1.7f - 3.3f) }, Turn = { [paw] = new(-25f, 0f, 0f) },
        };
        float far = Mathf.Min(face, 12f);
        return new("Zampata", CatPose.Standing,
        [
            new(0f),
            Up(0.24f, 0.7f, 5.2f, 5f),
            Strike(BatHits[0].At, far),
            Up(0.5f, 1f, 5f, 7f),
            Strike(BatHits[1].At, far + 0.5f),
            Up(0.78f, 0.9f, 5.6f, 11f),
            Up(0.88f, 0.8f, 5.8f, 12f),
            Strike(BatHits[2].At, far + 1f),
            Strike(1.1f, far + 1.3f, 0.5f),
            new(1.34f) { Lift = new(0f, -0.2f, 0.7f), Head = new(8f, 0f, m * 4f), Paw = { [paw] = new(0f, 1.2f, 1.1f) } },
            new(1.6f),
        ], Steady: true);
    }

    /// <summary>How long it takes to get its mouth down to a bowl (seconds).</summary>
    public const float DrinkDown = 0.7f;

    /// <summary>
    /// Drinking from a bowl before it, for so many seconds: its front lowered, elbows out behind, the chin over the
    /// rim, and quick small laps; then up again, content.
    /// </summary>
    public static Gesture DrinkOf(float seconds)
    {
        static GestureKey Down(float at, float lick, float shut = 0.35f) => new(at)
        {
            Lift = new(0f, -1.1f, 0.7f), Pelvis = new(15f, 0f, 0f), Chest = new(9f, 0f, 0f), Neck = new(24f, 0f, 0f), Head = new(7f, 0f, 0f),
            Ears = new(-5f, 0f, 0f), Tail = new(-10f, 0f, 0f), Shut = shut, Lick = lick,
        };
        var keys = new System.Collections.Generic.List<GestureKey> { new(0f), Down(DrinkDown, 0f, 0.1f), Down(DrinkDown + 0.15f, 3.2f) };
        float end = DrinkDown + Mathf.Max(0.4f, seconds);
        keys.Add(Down(end - 0.1f, 3.2f, 0.5f));
        keys.Add(Down(end, 0f));
        // Up again, a lick of its lips.
        keys.Add(new(end + 0.5f) { Lift = new(0f, -0.2f, 0f), Pelvis = new(2f, 0f, 0f), Neck = new(-3f, 0f, 0f), Head = new(-5f, 0f, 0f), Shut = 0.7f });
        keys.Add(new(end + 1f));
        return new("Beve", CatPose.Standing, [.. keys], LickRate: 3.6f, Steady: true);
    }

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

    /// <summary>
    /// A shake of the head, standing or sitting: it dips a little, then rolls quickly from side to
    /// side, fading, with the ears flapping and the eyes screwed shut.
    /// </summary>
    public static readonly Gesture Shake = new("Si scrolla", null,
    [
        new(0f),
        new(0.2f) { Neck = new(6f, 0f, 0f), Head = new(8f, 0f, 0f), Ears = new(-10f, 0f, 0f), Shut = 0.3f },
        new(0.32f) { Chest = new(0f, 0f, -3f), Neck = new(6f, 4f, 8f), Head = new(8f, 6f, 26f), Ears = new(-18f, 10f, 0f), Shut = 0.8f },
        new(0.44f) { Chest = new(0f, 0f, 3f), Neck = new(6f, -4f, -8f), Head = new(8f, -6f, -28f), Ears = new(-22f, -6f, 0f), Shut = 0.9f },
        new(0.56f) { Chest = new(0f, 0f, -2.5f), Neck = new(6f, 4f, 7f), Head = new(8f, 5f, 24f), Ears = new(-20f, 10f, 0f), Shut = 0.9f },
        new(0.68f) { Chest = new(0f, 0f, 2f), Neck = new(5f, -3f, -6f), Head = new(7f, -4f, -18f), Ears = new(-16f, -4f, 0f), Shut = 0.8f },
        new(0.80f) { Neck = new(4f, 2f, 3f), Head = new(5f, 2f, 9f), Ears = new(-10f, 6f, 0f), Shut = 0.5f },
        new(0.92f) { Neck = new(2f, 0f, 0f), Head = new(3f, 0f, -3f), Ears = new(-4f, 0f, 0f), Shut = 0.2f },
        new(1.2f),
    ]);

    /// <summary>A quick stretch, just up from sleep: the front paws a step forward, one and then the other, the chest down, the rump high; and back.</summary>
    public static readonly Gesture QuickStretch = new("Si stiracchia in fretta", CatPose.Standing,
    [
        new(0f),
        new(0.22f) { Lift = new(0f, 0.08f, 0f), Pelvis = new(3f, 0f, 0f), Chest = new(1f, 0f, 0f), Head = new(-4f, 0f, 0f), Tail = new(4f, 0f, 0f), Shut = 0.2f, Paw = { [LF] = new(0.3f, 1.2f, 1.3f) } },
        new(0.42f) { Lift = new(0f, 0.16f, 0f), Pelvis = new(7f, 0f, 0f), Chest = new(3f, 0f, 0f), Neck = new(-3f, 0f, 0f), Head = new(-10f, 0f, 0f), Tail = new(9f, 0f, 0f), Ears = new(-4f, 0f, 0f), Shut = 0.35f, Paw = { [LF] = new(0.3f, 0f, 2.2f) } },
        new(0.62f) { Lift = new(0f, 0.27f, 0f), Pelvis = new(11f, 0f, 0f), Chest = new(5f, 0f, 0f), Neck = new(-5f, 0f, 0f), Head = new(-17f, 0f, 0f), Tail = new(16f, 0f, 0f), Ears = new(-8f, 0f, 0f), Shut = 0.55f, Paw = { [LF] = new(0.3f, 0f, 2.2f), [RF] = new(-0.3f, 1.2f, 1.3f) } },
        new(0.84f) { Lift = new(0f, 0.42f, 0f), Pelvis = new(17f, 0f, 0f), Chest = new(7f, 0f, 0f), Neck = new(-8f, 0f, 0f), Head = new(-26f, 0f, 0f), Tail = new(25f, 0f, 0f), Ears = new(-12f, 0f, 0f), Shut = 0.8f, Paw = { [LF] = new(0.3f, 0f, 2.2f), [RF] = new(-0.3f, 0f, 2.2f) } },
        new(1.22f) { Lift = new(0f, 0.5f, 0f), Pelvis = new(19f, 0f, 0f), Chest = new(8f, 0f, 0f), Neck = new(-9f, 0f, 0f), Head = new(-30f, 0f, 0f), Tail = new(30f, 0f, 0f), Ears = new(-14f, 0f, 0f), Shut = 0.9f, Paw = { [LF] = new(0.3f, 0f, 2.2f), [RF] = new(-0.3f, 0f, 2.2f) } },
        new(1.44f) { Lift = new(0f, 0.3f, 0f), Pelvis = new(12f, 0f, 0f), Chest = new(5f, 0f, 0f), Neck = new(-5f, 0f, 0f), Head = new(-17f, 0f, 0f), Tail = new(17f, 0f, 0f), Ears = new(-8f, 0f, 0f), Shut = 0.5f, Paw = { [LF] = new(0.2f, 1f, 1.1f), [RF] = new(-0.3f, 0f, 2.2f) } },
        new(1.62f) { Lift = new(0f, 0.15f, 0f), Pelvis = new(6f, 0f, 0f), Chest = new(2.5f, 0f, 0f), Neck = new(-2f, 0f, 0f), Head = new(-8f, 0f, 0f), Tail = new(8f, 0f, 0f), Ears = new(-3f, 0f, 0f), Shut = 0.25f, Paw = { [RF] = new(-0.3f, 0f, 2.2f) } },
        new(1.8f) { Lift = new(0f, 0.05f, 0f), Pelvis = new(2f, 0f, 0f), Chest = new(1f, 0f, 0f), Head = new(-2f, 0f, 0f), Tail = new(3f, 0f, 0f), Shut = 0.1f, Paw = { [RF] = new(-0.2f, 1f, 1.1f) } },
        new(2.0f),
    ]);

    /// <summary>
    /// The small shake that throws off sleep: a slow dip first, then the head from side to side, the shoulders a
    /// little after it, the ears flapping, ever less; the eyes open wide at the end. Never two swings alike.
    /// </summary>
    public static readonly Gesture WakeShake = new("Si scrolla il sonno", null,
    [
        new(0f),
        new(0.26f) { Neck = new(7f, 0f, -1f), Head = new(9f, 0f, -4f), Ears = new(-8f, 0f, 0f), Shut = 0.6f },
        new(0.38f) { Chest = new(0f, 0f, -1f), Neck = new(7f, 3f, 6f), Head = new(8f, 5f, 21f), Ears = new(-16f, 9f, 0f), Shut = 0.9f, Tail = new(0f, 3f, 0f) },
        new(0.50f) { Chest = new(0f, 0f, -3f), Neck = new(6f, -4f, -7f), Head = new(8f, -5f, -25f), Ears = new(-20f, -5f, 0f), Shut = 1f, Tail = new(0f, -4f, 0f) },
        new(0.62f) { Chest = new(0f, 0f, 3f), Neck = new(6f, 3f, 5f), Head = new(7f, 4f, 19f), Ears = new(-18f, 9f, 0f), Shut = 0.9f, Tail = new(0f, 4f, 0f) },
        new(0.75f) { Chest = new(0f, 0f, -2f), Neck = new(4f, -2f, -4f), Head = new(6f, -3f, -12f), Ears = new(-12f, -3f, 0f), Shut = 0.7f, Tail = new(0f, -2f, 0f) },
        new(0.89f) { Chest = new(0f, 0f, 1f), Neck = new(2f, 1f, 1f), Head = new(3f, 1f, 5f), Ears = new(-6f, 4f, 0f), Shut = 0.35f },
        new(1.15f),
    ]);

    public static readonly Gesture[] All = [Stretch, Lick, LookAround, Shake, LickLeft, Wash, WashLeft];
}
