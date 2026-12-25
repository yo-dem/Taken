using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// The kitten's strength, and the bar that shows it, at the top right: cut out of paper as the drawings are, a
/// little fish at its end, no words. Hunger wears it down slowly; milk gives it back. (Nothing happens yet when it
/// has run out: it stays at its last sliver.)
/// </summary>
public partial class Life : CanvasLayer
{
    /// <summary>From 0 to 1; kept from one place to the next.</summary>
    public static float Energy { get; private set; } = 0.6f;

    private const float Hunger = 1f / 900f; // how much goes in a second: all of it in a quarter of an hour
    private const float Least = 0.04f;

    /// <summary>Gives some back.</summary>
    public static void Feed(float by) => Energy = Mathf.Clamp(Energy + by, Least, 1f);

    private float _seen, _glow, _time; // the bar as shown, going after the truth; brighter as it fills
    private readonly Bar _bar = new();

    public override void _Ready()
    {
        Layer = 5; // under the memory's pages
        if (Shot.Args.ContainsKey("energy")) Energy = Shot.Number("energy", 0.6f); // for checking
        _seen = Energy;
        _bar.Draws = Draw;
        _bar.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _bar.MouseFilter = Control.MouseFilterEnum.Ignore;
        AddChild(_bar);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        Energy = Mathf.Max(Least, Energy - Hunger * dt);
        bool filling = Energy > _seen + 0.0005f;
        _seen += (Energy - _seen) * (1f - Mathf.Exp(-dt * 5f));
        _glow = Mathf.MoveToward(_glow, filling ? 1f : 0f, dt / (filling ? 0.2f : 0.8f));
        _bar.QueueRedraw();
    }

    private void Draw(Bar on)
    {
        float unit = on.Size.Y / 648f, wide = 150f * unit, high = 15f * unit, rim = 3.5f * unit;
        var at = new Vector2(on.Size.X - wide - 26f * unit, 26f * unit);
        void Piece(Rect2 r, Color c)
        {
            on.DrawRect(r, c);
            on.DrawPolyline([r.Position, new(r.End.X, r.Position.Y), r.End, new(r.Position.X, r.End.Y), r.Position], c.Lerp(Colors.White, 0.28f), unit, true);
        }
        on.DrawSetTransform(at + new Vector2(wide, high) / 2f, Mathf.DegToRad(-0.8f)); // not quite straight, as cut by hand
        var corner = -new Vector2(wide, high) / 2f;
        on.DrawRect(new Rect2(corner - Vector2.One * rim + new Vector2(2f, 3f) * unit, new Vector2(wide, high) + Vector2.One * 2f * rim), new Color(0f, 0f, 0f, 0.3f));
        Piece(new Rect2(corner - Vector2.One * rim, new Vector2(wide, high) + Vector2.One * 2f * rim), new Color(0.34f, 0.24f, 0.18f));
        on.DrawRect(new Rect2(corner, new Vector2(wide, high)), new Color(0.13f, 0.11f, 0.13f));
        // Orange as its patches; little left, red, and it beats slowly.
        float low = Mathf.SmoothStep(0.3f, 0.12f, _seen);
        var fill = new Color(0.86f, 0.5f, 0.24f).Lerp(new Color(0.78f, 0.22f, 0.2f), low).Lerp(new Color(1f, 0.93f, 0.8f), 0.45f * _glow);
        fill = fill.Darkened(low * 0.25f * (0.5f + 0.5f * Mathf.Sin(_time * 4f)));
        Piece(new Rect2(corner, new Vector2(wide * _seen, high)), fill);

        // The fish, at the left end, over the frame.
        var pale = new Color(0.93f, 0.9f, 0.82f);
        var fish = corner + new Vector2(-6f * unit, high / 2f);
        Vector2[] body = [new(-15f, 0f), new(-7f, -7.5f), new(3f, -6f), new(9f, 0f), new(3f, 6f), new(-7f, 7.5f)], tail = [new(7f, 0f), new(17f, -7f), new(14.5f, 0f), new(17f, 7f)];
        foreach (var shape in new[] { tail, body })
        {
            on.DrawColoredPolygon(System.Array.ConvertAll(shape, p => fish + (p + new Vector2(1.2f, 2f)) * unit), new Color(0f, 0f, 0f, 0.35f));
            var ring = System.Array.ConvertAll(shape, p => fish + p * unit);
            on.DrawColoredPolygon(ring, shape == body ? pale : pale.Darkened(0.15f));
            on.DrawPolyline([.. ring, ring[0]], Colors.White, unit, true);
        }
        on.DrawCircle(fish + new Vector2(-9f, -1.5f) * unit, 1.5f * unit, new Color(0.2f, 0.22f, 0.34f), true, -1f, true);
        on.DrawSetTransform(Vector2.Zero);
    }

    private sealed partial class Bar : Control
    {
        public System.Action<Bar> Draws = _ => { };
        public override void _Draw() => Draws(this);
    }
}
