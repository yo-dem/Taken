using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// The kitten's health and its food, worked out as Minecraft does (twenty points each), and the two bars that show
/// them, at the top right: cut out of paper as the drawings are, a heart and a little fish at their ends, no words.
/// <para>What it does tires it (<see cref="Tire"/>): every four points of that cost one of saturation, a reserve that is
/// not shown, and that gone, one of food. Well fed, its health comes back by itself, slowly, for food; with little food it
/// cannot run; with none its health goes. That gone, it faints and wakes elsewhere (CatController.Rest.cs).</para>
/// </summary>
public partial class Life : CanvasLayer
{
    public const float Most = 20f;

    /// <summary>In points, 0 to 20; kept from one place to the next.</summary>
    public static float Health { get; private set; } = Begins;
    public static float Food { get; private set; } = Begins;

    /// <summary>The reserve that goes before the food does; never more than there is food.</summary>
    public static float Saturation { get; private set; } = BeginsSaturation;

    private static float _tired, _beat; // toward the next point; toward the next one healed or starved
    private static bool _on;            // only where the bars are: in the test room nothing wears it down

    // What tires it: twice what it does in Minecraft, for a small cat. A metre run, a jump, a leap at a run, a second of pushing.
    public const float RunMetre = 0.2f, Jumped = 0.1f, Leapt = 0.4f, Pushed = 0.2f;
    private const float Point = 4f, Every = 4f, HealCosts = 6f, HealFrom = 18f, RunFrom = 6f;

    // Down from higher than this (metres) it is hurt: a point for each so much more.
    private const float SafeFall = 0.6f, FallPoint = 0.1f;

    private const float Begins = 14f, BeginsSaturation = 5f;

    /// <summary>How dark it is, 0 to 1: it has fainted.</summary>
    public static float Dark;

    /// <summary>Come to again: as at the beginning.</summary>
    public static void Again() => (Health, Food, Saturation, _tired, _beat) = (Begins, Mathf.Max(Food, Begins), Mathf.Max(Saturation, BeginsSaturation), 0f, 0f);

    /// <summary>Too hungry to run.</summary>
    public static bool Weak => Food <= RunFrom;

    public static void Tire(float by) { if (_on) _tired += by; }

    /// <summary>Food, and the reserve that comes with it.</summary>
    public static void Feed(float food, float saturation)
    {
        Food = Mathf.Min(Most, Food + food);
        Saturation = Mathf.Min(Food, Saturation + saturation);
    }

    /// <summary>Health back, resting.</summary>
    public static void Heal(float by) => Health = Mathf.Min(Most, Health + by);

    public static void Hurt(float by)
    {
        if (!_on || by <= 0f) return;
        Health = Mathf.Max(0f, Health - by);
        _tired += 0.1f;
        _shake = 1f;
        if (Shot.Args.ContainsKey("jumplog")) GD.Print($"HURT by={by:0.0} health={Health:0.0}");
    }

    /// <summary>Come down from so high (metres).</summary>
    public static void Fell(float from) => Hurt(Mathf.Ceil((from - SafeFall) / FallPoint - 0.01f));

    private static float _shake;                            // just hurt: its bar trembles
    private float _time;
    private readonly float[] _seen = new float[2], _glow = new float[2]; // the bars as shown, going after the truth; brighter as they fill
    private readonly Bar _bars = new();
    private readonly ColorRect _dark = new() { Color = Colors.Transparent, MouseFilter = Control.MouseFilterEnum.Ignore };

    public override void _Ready()
    {
        Layer = 5; // under the memory's pages
        // For checking: health= food= saturation= begin with so many points.
        Health = Shot.Number("health", Health);
        Food = Shot.Number("food", Food);
        Saturation = Mathf.Min(Food, Shot.Number("saturation", Saturation));
        (_on, _shake) = (true, 0f);
        (_seen[0], _seen[1]) = (Health / Most, Food / Most);
        _bars.Draws = Draw;
        _bars.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _bars.MouseFilter = Control.MouseFilterEnum.Ignore;
        AddChild(_bars);
        Dark = 0f;
        _dark.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_dark);
    }

    public override void _ExitTree() => _on = false;

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        for (; _tired >= Point; _tired -= Point)
            if (Saturation > 0f) Saturation = Mathf.Max(0f, Saturation - 1f);
            else Food = Mathf.Max(0f, Food - 1f);
        bool heals = Food >= HealFrom && Health < Most, starves = Food <= 0f && Health > 0f;
        _beat = heals || starves ? _beat + dt : 0f;
        if (_beat >= Every)
        {
            _beat = 0f;
            if (heals) { Heal(1f); _tired += HealCosts; }
            else Hurt(1f);
        }

        _shake = Mathf.MoveToward(_shake, 0f, dt / 0.5f);
        for (int i = 0; i < 2; i++)
        {
            float now = (i == 0 ? Health : Food) / Most;
            bool filling = now > _seen[i] + 0.0005f;
            _seen[i] += (now - _seen[i]) * (1f - Mathf.Exp(-dt * 5f));
            _glow[i] = Mathf.MoveToward(_glow[i], filling ? 1f : 0f, dt / (filling ? 0.2f : 0.8f));
        }
        _bars.QueueRedraw();
        _dark.Visible = Dark > 0f;
        _dark.Color = new Color(0.02f, 0.015f, 0.03f, Dark);
    }

    private void Draw(Bar on)
    {
        float unit = on.Size.Y / 648f;
        // The heart's in its nose's pink, the fish's orange as its patches.
        One(on, unit, 0, new Vector2(_shake * 3f * Mathf.Sin(_time * 60f), 20f), -0.8f, new Color(0.84f, 0.38f, 0.42f));
        One(on, unit, 1, new Vector2(0f, 47f), 0.6f, new Color(0.86f, 0.5f, 0.24f));
    }

    private void One(Bar on, float unit, int which, Vector2 place, float tilt, Color colour)
    {
        float wide = 150f * unit, high = 13f * unit, rim = 3.5f * unit, seen = _seen[which];
        var at = new Vector2(on.Size.X - wide - 26f * unit, 0f) + place * unit;
        void Piece(Rect2 r, Color c)
        {
            on.DrawRect(r, c);
            on.DrawPolyline([r.Position, new(r.End.X, r.Position.Y), r.End, new(r.Position.X, r.End.Y), r.Position], c.Lerp(Colors.White, 0.28f), unit, true);
        }
        on.DrawSetTransform(at + new Vector2(wide, high) / 2f, Mathf.DegToRad(tilt)); // not quite straight, as cut by hand
        var corner = -new Vector2(wide, high) / 2f;
        on.DrawRect(new Rect2(corner - Vector2.One * rim + new Vector2(2f, 3f) * unit, new Vector2(wide, high) + Vector2.One * 2f * rim), new Color(0f, 0f, 0f, 0.3f));
        Piece(new Rect2(corner - Vector2.One * rim, new Vector2(wide, high) + Vector2.One * 2f * rim), new Color(0.34f, 0.24f, 0.18f));
        on.DrawRect(new Rect2(corner, new Vector2(wide, high)), new Color(0.13f, 0.11f, 0.13f));
        // Little left: darker, and it beats slowly.
        float low = Mathf.SmoothStep(0.36f, 0.2f, seen);
        var fill = colour.Lerp(new Color(0.72f, 0.18f, 0.18f), low * 0.7f).Lerp(new Color(1f, 0.93f, 0.8f), Mathf.Max(0.45f * _glow[which], which == 0 ? 0.7f * _shake : 0f));
        fill = fill.Darkened(low * 0.3f * (0.5f + 0.5f * Mathf.Sin(_time * 4f)));
        if (seen > 0.004f) Piece(new Rect2(corner, new Vector2(wide * seen, high)), fill);

        // The heart or the fish, at the left end, over the frame.
        var pale = new Color(0.93f, 0.9f, 0.82f);
        var middle = corner + new Vector2(-6f * unit, high / 2f);
        Vector2[] heart = [new(0f, 10f), new(-9.5f, 0f), new(-9f, -6f), new(-4.5f, -8.5f), new(0f, -4.5f), new(4.5f, -8.5f), new(9f, -6f), new(9.5f, 0f)];
        Vector2[] body = [new(-15f, 0f), new(-7f, -7.5f), new(3f, -6f), new(9f, 0f), new(3f, 6f), new(-7f, 7.5f)], tail = [new(7f, 0f), new(17f, -7f), new(14.5f, 0f), new(17f, 7f)];
        foreach (var shape in which == 0 ? new[] { heart } : [tail, body])
        {
            on.DrawColoredPolygon(System.Array.ConvertAll(shape, p => middle + (p + new Vector2(1.2f, 2f)) * unit), new Color(0f, 0f, 0f, 0.35f));
            var ring = System.Array.ConvertAll(shape, p => middle + p * unit);
            on.DrawColoredPolygon(ring, shape == tail ? pale.Darkened(0.15f) : pale);
            on.DrawPolyline([.. ring, ring[0]], Colors.White, unit, true);
        }
        if (which == 1) on.DrawCircle(middle + new Vector2(-9f, -1.5f) * unit, 1.5f * unit, new Color(0.2f, 0.22f, 0.34f), true, -1f, true);
        on.DrawSetTransform(Vector2.Zero);
    }

    private sealed partial class Bar : Control
    {
        public System.Action<Bar> Draws = _ => { };
        public override void _Draw() => Draws(this);
    }
}
