using Godot;

namespace Taken.Cat;

/// <summary>
/// A way of going on four legs, as numbers that can be mixed: changing from one gait to another (or
/// to standing still) slides every number, so the legs never jump. Lengths in centimetres, angles in
/// degrees, times as shares of one full step cycle.
/// </summary>
public readonly record struct Gait
{
    /// <summary>Cycles a second.</summary>
    public float Rate { get; init; }

    /// <summary>The share of the cycle each paw spends on the floor.</summary>
    public float Duty { get; init; }

    /// <summary>When in the cycle each paw lands: left hind, left front, right hind, right front.</summary>
    public Vector4 Lands { get; init; }

    /// <summary>How far a paw travels back under the body while on the floor.</summary>
    public float Sweep { get; init; }

    /// <summary>How far ahead of its standing place the middle of that travel lies, front and hind paws.</summary>
    public Vector2 Reach { get; init; }

    /// <summary>How high the paws are lifted, front and hind.</summary>
    public Vector2 Lift { get; init; }

    /// <summary>How far the paws are set outward (negative: toward the middle), front and hind.</summary>
    public Vector2 Out { get; init; }

    /// <summary>How far the heel has risen as the paw pushes off, and how far the paw hangs in the air.</summary>
    public Vector2 Roll { get; init; }

    /// <summary>How much lower than standing the body is carried.</summary>
    public float Crouch { get; init; }

    /// <summary>The body's rise and fall: twice a cycle (walk, trot), and once a cycle (run).</summary>
    public Vector2 Bob { get; init; }

    /// <summary>The body leaning over the paws that carry it.</summary>
    public float Sway { get; init; }

    /// <summary>The hips and the shoulders turning with their legs.</summary>
    public float Twist { get; init; }

    /// <summary>The hip on the side of the lifted leg dropping.</summary>
    public float Tip { get; init; }

    /// <summary>The whole body rocking nose up, nose down.</summary>
    public float Rock { get; init; }

    /// <summary>The back arching as the legs gather and stretching out as they reach.</summary>
    public float Flex { get; init; }

    /// <summary>The neck carried lower.</summary>
    public float NeckDown { get; init; }

    /// <summary>The head drawn down between the shoulders, and ahead (cm).</summary>
    public Vector2 HeadLow { get; init; }

    /// <summary>The throat drawn in under the lowered head (cm up, cm back), and how much slimmer (0 to 1), or it hangs there like a bag.</summary>
    public Vector3 ThroatIn { get; init; }

    /// <summary>The leading front paw (the right, the second to land) reaching further and lifting higher than the other.</summary>
    public Vector2 Lead { get; init; }

    /// <summary>The same for the leading hind paw (the right, the second of the two to land).</summary>
    public Vector2 HindLead { get; init; }

    /// <summary>The ears laid back.</summary>
    public float EarsBack { get; init; }

    /// <summary>The ears let down to the sides, their hollows still facing ahead (degrees), and sunk that much into the crown, or their inner corners would lift off it (cm).</summary>
    public Vector2 EarsOut { get; init; }

    /// <summary>How far the tail has come down to stream behind: 0 raised, 1 streaming.</summary>
    public float TailBack { get; init; }

    /// <summary>The tail swinging with the steps.</summary>
    public float TailSwing { get; init; }

    /// <summary>How far a shoulder blade rises over the back while its leg carries the weight.</summary>
    public float Scapula { get; init; }

    /// <summary>How far a hip rises while its leg carries the weight.</summary>
    public float Hike { get; init; }

    /// <summary>The head's small nod with each step, a moment after the body's dip.</summary>
    public float Nod { get; init; }

    /// <summary>The tail's bounce with each step, later still.</summary>
    public float Bounce { get; init; }

    /// <summary>Its step on the ladder of gaits: 0 still, 1 walk, 2 trot, 3 run.</summary>
    public int Rung { get; init; }

    /// <summary>Between two gaits: numbers of its own, not those of the gait it is nearest to.</summary>
    public bool Between { get; init; }

    /// <summary>0 standing still, 1 going: quiets the idle life.</summary>
    public float Going { get; init; }

    /// <summary>How fast the floor goes by under the planted paws (cm a second).</summary>
    public float Speed => Duty > 0f ? Sweep * Rate / Duty : 0f;

    // The walk's order and timing, so that a cat standing still steps off into a walk.
    private static readonly Vector4 WalkOrder = new(0f, 0.25f, 0.5f, 0.75f);

    public static readonly Gait Still = new() { Duty = 0.64f, Lands = WalkOrder };

    /// <summary>One paw after another, left hind, left front, right hind, right front; always two or three down.</summary>
    public static readonly Gait Walk = new()
    {
        Rung = 1, Rate = 1.55f, Duty = 0.64f, Lands = WalkOrder, Sweep = 3.2f, Reach = new(0.1f, 0.2f),
        Lift = new(1.1f, 0.8f), Out = new(-0.35f, -0.25f), Roll = new(26f, 36f),
        Crouch = 0.45f, Bob = new(0.12f, 0f), Sway = 0.22f, Twist = 4f, Tip = 2.5f,
        Scapula = 0.4f, Hike = 0.2f, Nod = 2f, Bounce = 3f, TailSwing = 6f, Going = 1f,
    };

    /// <summary>Opposite legs together, with a little spring between one pair and the other.</summary>
    public static readonly Gait Trot = new()
    {
        Rung = 2, Rate = 2.34f, Duty = 0.35f, Lands = new(0f, 0.54f, 0.5f, 1.04f), Sweep = 3.8f, Reach = new(0.2f, 0.2f),
        Lift = new(1.4f, 1.092f), Out = new(-0.2f, 0.1f), Roll = new(11.76f, 15.68f),
        Crouch = 0.45f, Bob = new(0.22f, 0f), Sway = 0.1f, Twist = 12f, Tip = 3f,
        Scapula = 0.35f, Hike = 0.21f, Nod = 3.5f, Bounce = 0f,
        NeckDown = 10.55f, TailBack = 0.15f, TailSwing = 0f, Going = 1f,
    };

    /// <summary>A bounding gallop: the hind legs push almost together, the front ones catch, the back works like a spring.</summary>
    public static readonly Gait Run = new()
    {
        Rung = 3, Rate = 2.9f, Duty = 0.3f, Lands = new(0f, 0.45f, 0.1f, 0.55f), Sweep = 5f, Reach = new(0.5f, 0.5f),
        Lift = new(1.9f, 1.3f), Out = new(-0.1f, 0.35f), Roll = new(34f, 42f),
        Crouch = 0.5f, Bob = new(0f, 0.6f), Rock = 6f, Flex = 11f,
        NeckDown = 8f, EarsBack = 16f, TailBack = 1f, TailSwing = 9f, Going = 1f,
    };

    /// <summary>
    /// Flat to the floor, under something low: the belly all but on it, the head down between the shoulders and
    /// reaching ahead, ears let down to the sides, elbows and shoulder blades working high, the tail trailing. It goes back the
    /// way it came by the same steps, backwards (<see cref="CrawlBack"/>); stopped, it stays down (<see cref="Lie"/>).
    /// </summary>
    public static readonly Gait Crawl = new()
    {
        Rung = 1, Rate = 2.3f, Duty = 0.62f, Lands = WalkOrder, Sweep = 6f, Reach = new(0.7f, 0.5f),
        Lift = new(1f, 0.7f), Out = new(0.55f, 0.5f), Roll = new(18f, 24f),
        Crouch = 2.7f, Bob = new(0.1f, 0f), Sway = 0.35f, Twist = 9f, Tip = 4f,
        NeckDown = 26f, HeadLow = new(2.6f, 1.4f), ThroatIn = new(2f, 1.3f, 0.35f), EarsOut = new(28f, 0.95f), TailBack = 1.5f, TailSwing = 5f,
        Scapula = 0.55f, Hike = 0.35f, Nod = 1.5f, Bounce = 1.5f, Going = 1f,
    };

    public static readonly Gait CrawlBack = Crawl with { Rate = -1.9f };

    /// <summary>The paws come down where they are, none of them sliding.</summary>
    public static readonly Gait Lie = Crawl with { Rate = 0f, Lift = Vector2.Zero, Roll = Vector2.Zero, Bob = Vector2.Zero, Nod = 0f, Bounce = 0f };

    /// <summary>The same, looking about: the head free to turn, the breath showing.</summary>
    public static readonly Gait Cower = Lie with { Going = 0.16f };

    /// <summary>The gait a share <paramref name="t"/> of the way from one to another.</summary>
    public static Gait Mix(in Gait a, in Gait b, float t) => new()
    {
        Rate = Mathf.Lerp(a.Rate, b.Rate, t),
        Duty = Mathf.Lerp(a.Duty, b.Duty, t),
        Lands = a.Lands.Lerp(b.Lands, t),
        Sweep = Mathf.Lerp(a.Sweep, b.Sweep, t),
        Reach = a.Reach.Lerp(b.Reach, t),
        Lift = a.Lift.Lerp(b.Lift, t),
        Out = a.Out.Lerp(b.Out, t),
        Roll = a.Roll.Lerp(b.Roll, t),
        Crouch = Mathf.Lerp(a.Crouch, b.Crouch, t),
        Bob = a.Bob.Lerp(b.Bob, t),
        Sway = Mathf.Lerp(a.Sway, b.Sway, t),
        Twist = Mathf.Lerp(a.Twist, b.Twist, t),
        Tip = Mathf.Lerp(a.Tip, b.Tip, t),
        Rock = Mathf.Lerp(a.Rock, b.Rock, t),
        Flex = Mathf.Lerp(a.Flex, b.Flex, t),
        NeckDown = Mathf.Lerp(a.NeckDown, b.NeckDown, t),
        EarsBack = Mathf.Lerp(a.EarsBack, b.EarsBack, t),
        EarsOut = a.EarsOut.Lerp(b.EarsOut, t),
        TailBack = Mathf.Lerp(a.TailBack, b.TailBack, t),
        TailSwing = Mathf.Lerp(a.TailSwing, b.TailSwing, t),
        Scapula = Mathf.Lerp(a.Scapula, b.Scapula, t),
        Hike = Mathf.Lerp(a.Hike, b.Hike, t),
        Nod = Mathf.Lerp(a.Nod, b.Nod, t),
        Bounce = Mathf.Lerp(a.Bounce, b.Bounce, t),
        HeadLow = a.HeadLow.Lerp(b.HeadLow, t), ThroatIn = a.ThroatIn.Lerp(b.ThroatIn, t),
        Lead = a.Lead.Lerp(b.Lead, t),
        HindLead = a.HindLead.Lerp(b.HindLead, t),
        Going = Mathf.Lerp(a.Going, b.Going, t),
        Rung = t < 0.5f ? a.Rung : b.Rung,
        Between = t <= 0f ? a.Between : t >= 1f ? b.Between : true,
    };
}
