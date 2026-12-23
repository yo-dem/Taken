using Godot;
using Taken.Game;

namespace Taken.Pieces;

/// <summary>
/// A house of the lane's kind, to drag into a level (scenes/pieces/house.tscn): a solid block whose front
/// fills itself with a shop, a shutter or a door, windows, air conditioners, a drainpipe and bills.
/// </summary>
[Tool]
public partial class House : Piece
{
    public enum GroundFloor { ByChance, Shop, Shutter, Door, Bare }
    public enum Goods { ByChance, Bar, StoreRoom, Workshop, Laundry, Clothes, Florist }
    public enum Walls { ByChance, Plaster, Bricks }

    private static readonly Color Warm = new(1f, 0.62f, 0.3f), Teal = new(0.25f, 0.95f, 0.85f), Cold = new(0.6f, 0.7f, 1f);

    [ExportGroup("Size")]
    [Export(PropertyHint.Range, "1,12,1,suffix:m")] public int Wide { get; set { field = Mathf.Max(1, value); Redraw(); } } = 4;
    [Export(PropertyHint.Range, "3,16,1,suffix:m")] public int High { get; set { field = Mathf.Max(3, value); Redraw(); } } = 7;
    [Export(PropertyHint.Range, "1,10,1,suffix:m")] public int Deep { get; set { field = Mathf.Max(1, value); Redraw(); } } = 4;

    [ExportGroup("Wall")]
    [Export] public Walls Wall { get; set { field = value; Redraw(); } }
    [Export(PropertyHint.ColorNoAlpha)] public Color Colour { get; set { field = value; Redraw(); } } = new(0.36f, 0.36f, 0.4f);
    /// <summary>How old and neglected: dirt, damp, plaster fallen away.</summary>
    [Export(PropertyHint.Range, "0,1,0.05")] public float Age { get; set { field = value; Redraw(); } } = 0.8f;

    [ExportGroup("Ground floor")]
    /// <summary>What is below. A shop needs 3 m, a shutter 2: narrower, it is a door.</summary>
    [Export] public GroundFloor Below { get; set { field = value; Redraw(); } }
    [Export] public Goods ShopHolds { get; set { field = value; Redraw(); } }
    [Export] public bool Awning { get; set { field = value; Redraw(); } } = true;

    [ExportGroup("Details")]
    /// <summary>How many of the windows are lit.</summary>
    [Export(PropertyHint.Range, "0,1,0.05")] public float Lit { get; set { field = value; Redraw(); } } = 0.25f;
    [Export(PropertyHint.Range, "0,1,0.05")] public float Bills { get; set { field = value; Redraw(); } } = 0.6f;
    [Export(PropertyHint.Range, "0,1,0.05")] public float AirConditioners { get; set { field = value; Redraw(); } } = 0.25f;
    [Export] public bool Drainpipe { get; set { field = value; Redraw(); } } = true;

    protected override void Build()
    {
        Box(new Vector3(0f, 0f, -Deep), new Vector3(Wide, High, Deep), WallMaterial(), true);
        float taken = Ground();
        Windows();
        // The drainpipe down one end; bills at the ends that are free.
        int pipe = !Drainpipe ? -1 : Chance("pipe side") < 0.5f ? 0 : 1;
        if (pipe >= 0) Box(new Vector3(pipe == 0 ? 0.05f : Wide - 0.15f, 0f, 0f), new Vector3(0.1f, High - 0.02f, 0.1f), Plain(new Color(0.25f, 0.27f, 0.3f)));
        for (int end = 0; end < 2; end++)
        {
            float from = pipe == end ? 0.17f : 0.03f, to = (Wide - taken) / 2f - 0.03f;
            if (to - from > 0.35f && Chance("bills", end) < Bills) Pasted(end, from, to);
        }
    }

    private ShaderMaterial WallMaterial()
    {
        ShaderMaterial wall;
        if (Wall == Walls.Bricks || (Wall == Walls.ByChance && Chance("bricks") < 0.45f))
        {
            wall = Night.Rough(Colour * new Color(1.1f, 0.92f, 0.85f), 0.07f, 0.16f, 3f, 0.22f, 0.003f);
            wall.SetShaderParameter("brick", new Vector2(0.24f, 0.075f));
            wall.SetShaderParameter("brick_vary", 0.14f);
        }
        else wall = Night.Rough(Colour, 0.12f, 0.2f, 2.5f, 0.3f, 0.0025f);
        wall.SetShaderParameter("age", Age);
        return wall;
    }

    /// <summary>The ground floor; gives how much of the wall it takes, in its middle.</summary>
    private float Ground()
    {
        float mid = Wide / 2f;
        var below = Below;
        if (below == GroundFloor.ByChance)
        {
            float pick = Chance("below");
            below = pick < 0.5f ? GroundFloor.Shop : pick < 0.75f ? GroundFloor.Shutter : GroundFloor.Door;
        }
        if ((below == GroundFloor.Shop && Wide < 3) || (below == GroundFloor.Shutter && Wide < 2)) below = GroundFloor.Door;

        switch (below)
        {
            case GroundFloor.Shop:
            {
                float wide = Wide - 1.4f;
                var glow = Pick([Warm, Teal, Cold], "glow");
                int holds = ShopHolds == Goods.ByChance ? (int)(Chance("goods") * 6f) : (int)ShopHolds - 1;
                Pane(new Vector2(mid, 1.2f), new Vector2(wide, 1.3f), 0, glow, 0.5f, new Vector2(Mathf.Max(2f, Mathf.Round(wide / 0.9f)), 1f), Chance("shop"), holds);
                Box(new Vector3(mid - wide / 2f - 0.05f, 0.5f, 0f), new Vector3(wide + 0.1f, 0.05f, 0.08f), Plain(new Color(0.12f, 0.12f, 0.13f)));
                if (Awning) Cloth(mid, Wide - 0.8f, Pick([new Color(0.55f, 0.12f, 0.1f), new Color(0.1f, 0.35f, 0.33f), new Color(0.5f, 0.36f, 0.12f)], "cloth"));
                // Low, so it lights the ground and not the underside of the awning.
                Night.Lamp(Built, new Vector3(mid, 0.5f, 0.3f), glow, 1f, 1.8f);
                return wide + 0.1f;
            }
            case GroundFloor.Shutter:
            {
                float wide = Mathf.Min(2.4f, Wide - 0.6f);
                Box(new Vector3(mid - wide / 2f, 0f, 0f), new Vector3(wide, 2.2f, 0.05f), Plain(new Color(0.3f, 0.31f, 0.33f)));
                for (float y = 0.15f; y < 2.15f; y += 0.18f)
                    Box(new Vector3(mid - wide / 2f + 0.01f, y, 0.05f), new Vector3(wide - 0.02f, 0.03f, 0.02f), Plain(new Color(0.24f, 0.25f, 0.27f)));
                return wide;
            }
            case GroundFloor.Door:
            {
                float wide = Mathf.Min(1f, Wide - 0.4f);
                Box(new Vector3(mid - wide / 2f, 0f, 0f), new Vector3(wide, 2.1f, 0.04f), Plain(Colour * 0.45f));
                Night.Panel(Built, new Vector3(mid, 2.35f, 0.08f), new Vector3(0.2f, 0.1f, 0.12f), Warm, 3f);
                Night.Lamp(Built, new Vector3(mid, 1.6f, 0.4f), Warm, 0.5f, 1.8f);
                return wide;
            }
            default: return 0f;
        }
    }

    /// <summary>Windows up the wall, a floor every 3 m, evenly across it; machines hung under some of them.</summary>
    private void Windows()
    {
        int across = Mathf.Max(1, (int)((Wide - 0.2f) / 1.5f));
        float each = (float)Wide / across;
        var size = new Vector2(Mathf.Min(0.7f, Wide - 0.4f), 1f);
        for (int floor = 0; 3.2f + floor * 3f + 1.4f < High; floor++)
            for (int i = 0; i < across; i++)
            {
                var at = new Vector2((i + 0.5f) * each, 3.85f + floor * 3f);
                bool lit = Chance("lit", floor, i) < Lit;
                var glow = Pick([Warm, Warm, Cold, Teal], "window glow", floor, i);
                Pane(at, size, lit ? 1 : 2, glow, lit ? 0.4f + 0.35f * Chance("bright", floor, i) : 0f, new Vector2(2f, 2f), Chance("window", floor, i));
                Box(new Vector3(at.X - size.X / 2f - 0.05f, at.Y - size.Y / 2f - 0.05f, 0f), new Vector3(size.X + 0.1f, 0.05f, 0.07f), Plain(new Color(0.45f, 0.44f, 0.43f)));
                if (floor > 0 && Chance("machine", floor, i) < AirConditioners)
                    Box(new Vector3(at.X - 0.35f, at.Y - 1.35f, 0f), new Vector3(0.7f, 0.5f, 0.35f), Plain(new Color(0.55f, 0.56f, 0.58f)));
            }
    }

    /// <summary>A window drawn with depth (scenes/alley/window.gdshader): a shop (0), a lit room (1) or dark glass (2).</summary>
    private void Pane(Vector2 at, Vector2 size, int kind, Color glow, float energy, Vector2 panes, float seed, int holds = -1)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://scenes/alley/window.gdshader") };
        material.SetShaderParameter("kind", kind);
        material.SetShaderParameter("glow", glow);
        material.SetShaderParameter("energy", energy);
        material.SetShaderParameter("size", size);
        material.SetShaderParameter("panes", panes);
        material.SetShaderParameter("seed", seed * 50f);
        material.SetShaderParameter("scene", holds);
        Sheet(new Vector3(at.X, at.Y, 0.012f), size, material);
    }

    /// <summary>A striped awning: cloth sloping out and down, a hanging edge, two arms under it.</summary>
    private void Cloth(float mid, float wide, Color colour)
    {
        const float Out = 0.75f, Top = 2.62f, Drop = 0.3f, Rise = 0.35f;
        var cream = new Color(0.78f, 0.74f, 0.64f);
        int stripes = Mathf.Max(4, (int)(wide / 0.22f));
        float each = wide / stripes;
        for (int i = 0; i < stripes; i++)
        {
            float x = mid - wide / 2f + (i + 0.5f) * each;
            var material = Plain(i % 2 == 0 ? colour : cream);
            Leaning(new Vector3(x, Top - Drop / 2f, Out / 2f), new Vector3(each, 0.015f, Mathf.Sqrt(Out * Out + Drop * Drop)), Mathf.Atan2(Drop, Out), material);
            Leaning(new Vector3(x, Top - Drop - 0.07f, Out + 0.006f), new Vector3(each, 0.14f, 0.01f), 0f, material); // clear of the ends of the arms
        }
        foreach (int side in new[] { -1, 1 })
            Leaning(new Vector3(mid + side * (wide / 2f - 0.05f), Top - Drop - Rise / 2f, Out / 2f), new Vector3(0.02f, 0.02f, Mathf.Sqrt(Out * Out + Rise * Rise)), -Mathf.Atan2(Rise, Out), Plain(new Color(0.12f, 0.12f, 0.13f)));
    }

    private void Leaning(Vector3 at, Vector3 size, float lean, Material material) => Built.AddChild(new MeshInstance3D
    {
        Mesh = new BoxMesh { Size = size },
        MaterialOverride = material,
        Position = at,
        Rotation = new Vector3(lean, 0f, 0f),
    });

    /// <summary>Bills and newspapers one over the other, or a sprayed tag, on a free end of the wall (from and to: metres from that end).</summary>
    private void Pasted(int end, float from, float to)
    {
        float room = Mathf.Min(to - from, 1.6f), centre = from + room / 2f;
        float X(float along) => end == 0 ? along : Wide - along;
        if (room > 0.8f && Chance("tag", end) < 0.35f)
        {
            Poster(new Vector3(X(centre), 0.6f + 0.7f * Chance("tag high", end), 0.004f), new Vector2(0.75f, 0.45f), 2, end, 9, 5f);
            return;
        }
        int count = 1 + (int)(Chance("how many", end) * 4f);
        for (int i = 0; i < count; i++)
        {
            bool news = Chance("news", end, i) < 0.3f;
            var size = news ? new Vector2(0.28f, 0.38f) : new Vector2(0.3f + 0.18f * Chance("size", end, i), 0.42f + 0.25f * Chance("long", end, i));
            size *= Mathf.Min(1f, room / (size.X * 1.1f)); // leaning, it must still keep off what is beside it
            float spare = Mathf.Max(0f, room - size.X * 1.1f);
            var at = new Vector3(X(centre + (Chance("along", end, i) - 0.5f) * spare), 0.75f + 0.9f * Chance("high", end, i), 0.004f + i * 0.002f);
            Poster(at, size, news ? 1 : 0, end, i, 4f);
        }
    }

    /// <summary>A bill (0), a newspaper (1) or a sprayed tag (2), drawn by scenes/alley/bill.gdshader.</summary>
    private void Poster(Vector3 at, Vector2 size, int kind, int end, int i, float lean)
    {
        Color[] inks = [new(0.75f, 0.15f, 0.12f), new(0.12f, 0.2f, 0.55f), new(0.1f, 0.1f, 0.1f), new(0.85f, 0.6f, 0.1f), new(0.15f, 0.5f, 0.35f)];
        Color[] papers = [new(0.85f, 0.82f, 0.72f), new(0.9f, 0.88f, 0.8f), new(0.95f, 0.75f, 0.35f), new(0.6f, 0.78f, 0.85f)];
        Color[] sprays = [new(0.9f, 0.9f, 0.92f), new(0.95f, 0.3f, 0.6f), new(0.2f, 0.75f, 0.85f), new(0.95f, 0.8f, 0.2f)];
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://scenes/alley/bill.gdshader") };
        material.SetShaderParameter("noise", Night.Noise);
        material.SetShaderParameter("kind", kind);
        material.SetShaderParameter("seed", Chance("bill", end, i) * 100f);
        material.SetShaderParameter("ink", Pick(kind == 2 ? sprays : inks, "ink", end, i));
        material.SetShaderParameter("paper", kind == 1 ? new Color(0.78f, 0.76f, 0.7f) : Pick(papers, "paper", end, i));
        material.SetShaderParameter("torn", 0.2f + 0.6f * Chance("torn", end, i));
        Sheet(at, size, material, (Chance("lean", end, i) - 0.5f) * 2f * lean);
    }
}
