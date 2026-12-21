using System.Collections.Generic;
using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// A lane in a city at night, low poly, lit as in <see cref="Night"/>: 3 m wide and some 20 m long
/// between buildings of plain boxes, a kerb along the left, a dead end behind the cat and, ahead, a
/// cross street with a bright facade beyond it drawing the eye. The lights are still on but nobody is
/// there: lit shop windows under awnings, a few lit windows up the walls, signs, bulbs strung across, a
/// paper lantern. A few crates and a bin to jump on. All on the 1 m grid where it can be; built in code,
/// the same layout every run.
/// </summary>
public partial class Alley : Node3D
{
    private const float Width = 3f, Length = 20f, Street = 4f; // the lane runs along +z from 0; the cross street after it

    private static readonly Color Warm = new(1f, 0.62f, 0.3f), Red = new(1f, 0.14f, 0.1f), Teal = new(0.25f, 0.95f, 0.85f), Cold = new(0.6f, 0.7f, 1f);

    private readonly RandomNumberGenerator _random = new() { Seed = 11 };
    private readonly RandomNumberGenerator _wear = new() { Seed = 23 }; // the walls' wear and what is stuck on them, apart, so the layout stays as it was
    private readonly Dictionary<Color, StandardMaterial3D> _plain = [];
    private CatController _player = null!;
    private FollowCamera _view = null!;

    public override void _Ready()
    {
        var environment = Night.Environment();
        environment.BackgroundMode = Godot.Environment.BGMode.Sky;
        environment.Sky = Night.Sky();
        AddChild(new WorldEnvironment { Environment = environment });
        AddChild(new DirectionalLight3D
        {
            Name = "Moon",
            RotationDegrees = new Vector3(-65f, -20f, 0f),
            LightColor = new Color(0.45f, 0.55f, 0.85f),
            LightEnergy = 0.15f,
        });

        Ground();
        Buildings();
        DeadEnd();
        FarSide();
        Strings();
        Signs();
        Props();

        // What the wet ground gives back: the lane seen once from its middle, kept.
        AddChild(new ReflectionProbe
        {
            Name = "Reflections",
            Position = new Vector3(Width / 2f, 2f, (Length + Street) / 2f),
            Size = new Vector3(Width + 2f, 8f, Length + Street + 4f),
            BoxProjection = true,
            UpdateMode = ReflectionProbe.UpdateModeEnum.Once,
            Intensity = 0.5f,
        });

        _player = new CatController { Name = "Player", Position = new Vector3(1.8f, 0f, 2.5f) };
        if (Shot.Args.ContainsKey("drive")) _player.IdleSeed = 7;
        AddChild(_player);
        _view = new FollowCamera { Name = "View", Target = _player, Yaw = Mathf.Pi, Intro = !Shot.Args.ContainsKey("drive") && !Shot.Args.ContainsKey("shot") };
        AddChild(_view);
        _view.Ignore(_player);
        _player.View = _view;
        // For checking: camyaw= campitch= camdist= place the camera (degrees, metres).
        if (Shot.Args.ContainsKey("camyaw")) _view.Yaw = Mathf.DegToRad(Shot.Number("camyaw", 180f));
        if (Shot.Args.ContainsKey("campitch")) _view.Pitch = Mathf.DegToRad(Shot.Number("campitch", -14f));
        if (Shot.Args.ContainsKey("camdist")) _view.Distance = Shot.Number("camdist", 1f);
        AddChild(new NightWatch { Player = _player });

        var hud = new CanvasLayer();
        var hint = new Label
        {
            Text = "WASD, tasto destro / levetta: corre    Shift: trotta    Spazio (A): salta su un mezzo blocco, o mentre corre    C (B): si siede\n"
                + "Clic: prendi il mouse per girare la visuale    Esc: lascia il mouse    Rotella: vicino / lontano",
            Position = new Vector2(16f, 12f),
            Modulate = new Color(0.75f, 0.75f, 0.75f),
            Visible = !Shot.Args.ContainsKey("drive"),
        };
        hint.AddThemeFontSizeOverride("font_size", 14);
        hud.AddChild(hint);
        AddChild(hud);

        // For checking: shot= saves a frame; drive=run runs up the lane to the street.
        if (Shot.Args.ContainsKey("shot")) AddChild(new Shot { Name = "Shot" });
        if (Shot.Args.TryGetValue("drive", out var drive) && drive == "run")
            _player.Driver = t => t < 1f ? (Vector2.Zero, 0, false) : t < 14f ? (new Vector2(0f, 1f), 3, false) : (Vector2.Zero, 0, false);
        if (drive == "kerb")
        {
            // Across the lane slantwise, up onto the pavement, along it, and down off it again.
            _player.Driver = t => t < 1f ? (Vector2.Zero, 0, false) : t < 4f ? (new Vector2(Shot.Number("side", 1f), 1f).Normalized(), 3, false) : t < 6f ? (new Vector2(0f, 1f), 3, false) : t < 8.5f ? (new Vector2(-Shot.Number("side", 1f), 1f).Normalized(), 3, false) : (Vector2.Zero, 0, false);
        }
        if (drive == "bin")
        {
            // Up onto the crate by the bin, onto the bin, along it and down off its end, in the run.
            _player.Position = new Vector3(2.65f, 0f, 3.6f);
            _player.Driver = t => t < 1f ? (Vector2.Zero, 0, false) : t < 9f ? (new Vector2(0f, 1f), 3, t % 1f < 0.05f) : (Vector2.Zero, 0, false);
        }
    }

    private float _logT;

    public override void _Process(double delta)
    {
        // For checking: poslog=1 prints where the cat is, how high, how fast.
        _logT += (float)delta;
        if (!Shot.Args.ContainsKey("poslog") || _logT < 0.25f) return;
        _logT = 0f;
        var at = _player.GlobalPosition;
        GD.Print($"POS {at.X:0.00} {at.Y:0.000} {at.Z:0.00} speed={_player.Cat.Speed:0.00}");
    }

    // ---- The pieces ----

    /// <summary>
    /// The wet ground: asphalt, dark, its grain fine and uneven, worn and patched here and there,
    /// puddles; along the left a pavement of pale concrete slabs, 6 cm up (walked up, never jumped),
    /// edged with a kerb of lighter stone, and a dark wet gutter below it.
    /// </summary>
    private void Ground()
    {
        var asphalt = Night.Rough(new Color(0.21f, 0.21f, 0.23f), 1.1f, 0.7f, 4f, 0.3f, 0.003f, 0.08f, 0.92f);
        asphalt.SetShaderParameter("puddle_tile", 8f);
        Box(new Vector3(-12f, -1f, -2f), new Vector3(Width + 24f, 1f, Length + Street + 4f), asphalt);
        const float Kerb = 0.06f;
        var slabs = Night.Rough(new Color(0.42f, 0.41f, 0.42f), 0.05f, 0.22f, 3f, 0.25f, 0.0008f, 0.15f);
        slabs.SetShaderParameter("slab", 0.6f);
        Box(new Vector3(0f, 0f, 1f), new Vector3(0.68f, Kerb, Length - 1f), slabs);
        var stone = Night.Rough(new Color(0.55f, 0.55f, 0.57f), 0.04f, 0.2f, 2f, 0.15f, 0.0006f, 0.05f, 0.7f);
        stone.SetShaderParameter("slab", 0.9f);
        Box(new Vector3(0.68f, 0f, 1f), new Vector3(0.12f, Kerb + 0.002f, Length - 1f), stone);
        Box(new Vector3(0.8f, 0f, 1f), new Vector3(0.14f, 0.002f, Length - 1f), Night.Rough(new Color(0.08f, 0.08f, 0.09f), 0.05f, 0.3f, 2f, 0.3f, 0.0006f, 1.4f), false);
    }

    /// <summary>Both sides of the lane: buildings of a few metres each, their heights, colours and fronts varied.</summary>
    private void Buildings()
    {
        Color[] walls =
        [
            new(0.36f, 0.36f, 0.4f), new(0.3f, 0.32f, 0.38f), new(0.42f, 0.35f, 0.33f),
            new(0.3f, 0.34f, 0.36f), new(0.38f, 0.37f, 0.41f),
        ];
        foreach (int side in new[] { -1, 1 })
        {
            float z = -0.5f;
            int n = side < 0 ? 0 : 2;
            while (z < Length)
            {
                float long_ = Mathf.Min(_random.RandiRange(3, 5), Length - z);
                float high = _random.RandiRange(6, 10);
                float inset = _random.Randf() < 0.4f ? 0.2f : 0f; // fronts not all in line
                var color = walls[n++ % walls.Length];
                // The front at x = 0 (left) or x = Width (right), the building behind it.
                float front = side < 0 ? -inset : Width + inset;
                float back = side < 0 ? front - 5f : front + 5f;
                Box(new Vector3(Mathf.Min(front, back), 0f, z), new Vector3(5f, high, long_), Wall(color));
                Front(side, front, z, long_, high, color);
                Bills(side, front, z, long_);
                z += long_;
            }
        }
    }

    /// <summary>What a building shows the lane: a shop or a shutter or a door below, windows up the wall, machines and pipes.</summary>
    private void Front(int side, float front, float z0, float long_, float high, Color wall)
    {
        float Out(float depth) => front - side * depth; // depth out from the wall into the lane
        float mid = z0 + long_ / 2f;

        // The ground floor.
        float pick = _random.Randf();
        if (pick < 0.45f && long_ >= 3f)
        {
            // A shop: a lit window, an awning over it, the light it throws on the lane.
            var glow = _random.Randf() < 0.35f ? Warm : _random.Randf() < 0.5f ? Teal : Cold;
            Night.Panel(this, new Vector3(Out(0.02f), 1.2f, mid), new Vector3(0.04f, 1.3f, long_ - 1.4f), glow, 0.3f);
            var cloth = _random.Randf() < 0.5f ? new Color(0.55f, 0.12f, 0.1f) : new Color(0.1f, 0.35f, 0.33f);
            var awning = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.8f, 0.04f, long_ - 0.8f) },
                MaterialOverride = Plain(cloth),
                Position = new Vector3(Out(0.4f), 2.35f, mid),
                RotationDegrees = new Vector3(0f, 0f, side * 18f),
            };
            AddChild(awning);
            // Low, so it lights the lane and not the underside of the awning above it.
            Night.Lamp(this, new Vector3(Out(0.3f), 0.5f, mid), glow, 1f, 1.8f);
        }
        else if (pick < 0.75f)
        {
            // A shutter pulled down: a grey panel with ribs.
            float wide = Mathf.Min(2.4f, long_ - 0.6f);
            Box(new Vector3(side < 0 ? front : front - 0.05f, 0f, mid - wide / 2f), new Vector3(0.05f, 2.2f, wide), Plain(new Color(0.3f, 0.31f, 0.33f)), false);
            for (float y = 0.15f; y < 2.2f; y += 0.18f)
                Box(new Vector3(side < 0 ? front + 0.05f : front - 0.07f, y, mid - wide / 2f), new Vector3(0.02f, 0.03f, wide), Plain(new Color(0.24f, 0.25f, 0.27f)), false);
        }
        else
        {
            // A door, dark, and a small lamp over it.
            Box(new Vector3(side < 0 ? front : front - 0.04f, 0f, mid - 0.5f), new Vector3(0.04f, 2.1f, 1f), Plain(wall * 0.45f), false);
            Night.Panel(this, new Vector3(Out(0.08f), 2.35f, mid), new Vector3(0.12f, 0.1f, 0.2f), Warm, 3f);
            Night.Lamp(this, new Vector3(Out(0.4f), 1.6f, mid), Warm, 0.5f, 1.8f);
        }

        // Windows up the wall: a few lit, most dark glass.
        for (float y = 3.2f; y + 1.5f < high; y += 3f)
            for (float z = z0 + 0.9f; z + 0.9f < z0 + long_; z += 1.6f)
            {
                float lit = _random.Randf();
                var at = new Vector3(Out(0.02f), y + 0.65f, z + 0.45f);
                var size = new Vector3(0.04f, 1f, 0.7f);
                if (lit < 0.1f) Night.Panel(this, at, size, Warm, _random.RandfRange(0.25f, 0.5f));
                else if (lit < 0.22f) Night.Panel(this, at, size, _random.Randf() < 0.5f ? Cold : Teal, 0.35f);
                else AddChild(new MeshInstance3D { Position = at, Mesh = new BoxMesh { Size = size }, MaterialOverride = Glass });
            }

        // Air conditioners on the wall, and a drainpipe down it.
        int machines = _random.RandiRange(0, 2);
        for (int i = 0; i < machines; i++)
        {
            float y = _random.RandfRange(2.6f, Mathf.Min(high - 1f, 6f));
            float z = _random.RandfRange(z0 + 0.5f, z0 + long_ - 1.2f);
            Box(new Vector3(side < 0 ? front : front - 0.35f, y, z), new Vector3(0.35f, 0.5f, 0.7f), Plain(new Color(0.55f, 0.56f, 0.58f)), false);
        }
        if (_random.Randf() < 0.6f)
        {
            float z = z0 + (_random.Randf() < 0.5f ? 0.15f : long_ - 0.25f);
            Box(new Vector3(side < 0 ? front : front - 0.1f, 0f, z), new Vector3(0.1f, high, 0.1f), Plain(new Color(0.25f, 0.27f, 0.3f)), false);
        }
    }

    /// <summary>Behind the cat the lane ends at a wall, with a door and a lamp.</summary>
    private void DeadEnd()
    {
        Box(new Vector3(-0.5f, 0f, -1.5f), new Vector3(Width + 1f, 8f, 1f), Wall(new Color(0.36f, 0.34f, 0.38f)));
        Box(new Vector3(0.9f, 0f, -0.53f), new Vector3(1f, 2.1f, 0.04f), Plain(new Color(0.15f, 0.14f, 0.16f)), false);
        Night.Panel(this, new Vector3(1.4f, 2.4f, -0.48f), new Vector3(0.25f, 0.12f, 0.08f), Cold, 2f);
        Night.Lamp(this, new Vector3(1.4f, 2.2f, 0f), Cold, 1.2f, 3f);
    }

    /// <summary>Across the street ahead: a tall facade full of lit windows, bright and cold through the haze.</summary>
    private void FarSide()
    {
        float z = Length + Street;
        Box(new Vector3(-12f, 0f, z), new Vector3(Width + 24f, 14f, 3f), Wall(new Color(0.3f, 0.3f, 0.36f)));
        for (float y = 1f; y < 13f; y += 2.2f)
            for (float x = -10.5f; x < Width + 10f; x += 1.4f)
            {
                float lit = _random.Randf();
                if (lit > 0.55f) continue;
                Night.Panel(this, new Vector3(x, y + 0.6f, z - 0.02f), new Vector3(0.8f, 1.1f, 0.04f), lit < 0.4f ? Cold : Warm, _random.RandfRange(0.5f, 1.1f));
            }
        // A street lamp on the far side, and the cold light of the street spilling into the lane's end.
        Box(new Vector3(Width / 2f - 0.06f, 0f, z - 1f), new Vector3(0.12f, 4f, 0.12f), Plain(new Color(0.2f, 0.21f, 0.24f)), false);
        Night.Panel(this, new Vector3(Width / 2f, 4.05f, z - 1.3f), new Vector3(0.3f, 0.1f, 0.7f), Cold, 4f);
        Night.Lamp(this, new Vector3(Width / 2f, 3.6f, z - 1.6f), Cold, 5f, 9f);
    }

    /// <summary>Bulbs strung zigzag across the lane from wall to wall, warm, with a few lights along them.</summary>
    private void Strings()
    {
        for (int i = 0; i < 5; i++)
        {
            float z = 3f + i * 3.4f;
            float y = 3.6f + (i % 2) * 0.4f;
            var a = new Vector3(0f, y, z);
            var b = new Vector3(Width, y - 0.2f, z + (i % 2 == 0 ? 1.6f : -1.2f));
            Night.Bulbs(this, a, b, 14, 0.35f);
            if (i == 2) Night.Lamp(this, (a + b) / 2f + Vector3.Down * 0.5f, Warm, 0.6f, 3f); // one pool of their light, the rest dark
        }
    }

    /// <summary>A tall red sign standing out from the right wall, a teal one over a door on the left, a paper lantern.</summary>
    private void Signs()
    {
        Night.Panel(this, new Vector3(Width - 0.35f, 3.4f, 8f), new Vector3(0.5f, 1.6f, 0.08f), Red, 5f);
        Box(new Vector3(Width - 0.12f, 3.35f, 7.97f), new Vector3(0.12f, 0.06f, 0.06f), Plain(new Color(0.2f, 0.2f, 0.22f)), false);
        Night.Lamp(this, new Vector3(Width - 0.6f, 3f, 8.4f), Red, 1f, 3f);

        Night.Panel(this, new Vector3(0.06f, 2.9f, 13.5f), new Vector3(0.08f, 0.35f, 1.2f), Teal, 4f);
        Night.Lamp(this, new Vector3(0.6f, 2.6f, 13.5f), Teal, 2f, 4f);

        // The lantern: hung from a bracket on the right wall, low; the one light that casts shadows.
        Box(new Vector3(Width - 0.5f, 2.05f, 11f - 0.02f), new Vector3(0.5f, 0.04f, 0.04f), Plain(new Color(0.2f, 0.2f, 0.22f)), false);
        Night.Lantern(this, new Vector3(Width - 0.45f, 1.85f, 11f), 2f, 4f);
    }

    /// <summary>Something to jump on: a crate by a bin on the right, crates and bags on the kerb.</summary>
    private void Props()
    {
        var wood = Plain(new Color(0.5f, 0.36f, 0.22f));
        Box(new Vector3(2.3f, 0f, 4.6f), new Vector3(0.7f, 0.5f, 1f), wood);                         // up onto the bin from here
        Box(new Vector3(2.1f, 0f, 5.6f), new Vector3(0.9f, 1f, 1.5f), Plain(new Color(0.18f, 0.3f, 0.26f))); // the bin
        Box(new Vector3(0.1f, 0.14f, 9.5f), new Vector3(0.5f, 0.5f, 0.5f), wood);
        Box(new Vector3(0.1f, 0.64f, 9.6f), new Vector3(0.45f, 0.4f, 0.45f), wood);
        Box(new Vector3(0.2f, 0.14f, 16f), new Vector3(0.4f, 0.28f, 0.5f), Plain(new Color(0.08f, 0.08f, 0.1f))); // bags
    }

    // ---- Building blocks ----

    private static readonly StandardMaterial3D Glass = new()
    {
        AlbedoColor = new Color(0.05f, 0.06f, 0.09f),
        Roughness = 0.15f,
        MetallicSpecular = 0.8f,
    };

    /// <summary>A wall: rough plaster, stained and patched, or bricks; one or the other by chance.</summary>
    private ShaderMaterial Wall(Color color)
    {
        ShaderMaterial wall;
        if (_random.Randf() < 0.45f)
        {
            wall = Night.Rough(color * new Color(1.1f, 0.92f, 0.85f), 0.07f, 0.16f, 3f, 0.22f, 0.003f);
            wall.SetShaderParameter("brick", new Vector2(0.24f, 0.075f));
            wall.SetShaderParameter("brick_vary", 0.14f);
        }
        else wall = Night.Rough(color, 0.12f, 0.2f, 2.5f, 0.3f, 0.0025f);
        wall.SetShaderParameter("age", 0.6f + 0.4f * _wear.Randf());
        return wall;
    }

    /// <summary>
    /// What a lane's walls gather: bills pasted over each other, torn and peeling, old newspaper,
    /// a sprayed tag on a shutter's height, a cable run down to a meter box. At the ends of a stretch
    /// of wall, where the shop window and the door are not.
    /// </summary>
    private void Bills(int side, float front, float z0, float long_)
    {
        float Out(float depth) => front - side * depth;
        foreach (float end in new[] { z0 + 0.42f, z0 + long_ - 0.42f })
        {
            float roll = _wear.Randf();
            if (roll < 0.55f)
            {
                // A few bills, one over the other, a little askew.
                int count = 1 + (int)(_wear.Randf() * 4f);
                for (int i = 0; i < count; i++)
                {
                    bool paper = _wear.Randf() < 0.3f;
                    var size = paper ? new Vector2(0.28f, 0.38f) : new Vector2(0.3f + _wear.Randf() * 0.18f, 0.42f + _wear.Randf() * 0.25f);
                    var at = new Vector3(Out(0.004f + i * 0.002f), 0.75f + _wear.Randf() * 0.9f, end + (_wear.Randf() - 0.5f) * 0.22f);
                    Sheet(side, at, size, paper ? 1 : 0, (_wear.Randf() - 0.5f) * 8f);
                }
            }
            else if (roll < 0.75f)
            {
                // A tag, sprayed at arm's height.
                Sheet(side, new Vector3(Out(0.004f), 0.6f + _wear.Randf() * 0.7f, end), new Vector2(0.75f, 0.45f), 2, (_wear.Randf() - 0.5f) * 10f);
            }
            else if (roll < 0.87f)
            {
                // A cable down the wall to a meter box.
                float top = 3.2f + _wear.Randf() * 2f;
                Box(new Vector3(Out(0.03f) - 0.01f, 1.25f, end - 0.01f), new Vector3(0.02f, top - 1.25f, 0.02f), Plain(new Color(0.08f, 0.08f, 0.09f)), false);
                Box(new Vector3(side < 0 ? front : front - 0.1f, 0.95f, end - 0.15f), new Vector3(0.1f, 0.32f, 0.3f), Plain(new Color(0.42f, 0.43f, 0.4f)), false);
            }
        }
    }

    private static Shader? _billShader;

    /// <summary>A sheet on the wall: a bill (0), a newspaper (1) or a sprayed tag (2), drawn by scenes/alley/bill.gdshader.</summary>
    private void Sheet(int side, Vector3 at, Vector2 size, int kind, float tilt)
    {
        _billShader ??= GD.Load<Shader>("res://scenes/alley/bill.gdshader");
        var material = new ShaderMaterial { Shader = _billShader };
        material.SetShaderParameter("noise", Night.Noise);
        material.SetShaderParameter("kind", kind);
        material.SetShaderParameter("seed", _wear.Randf() * 100f);
        Color[] inks = { new(0.75f, 0.15f, 0.12f), new(0.12f, 0.2f, 0.55f), new(0.1f, 0.1f, 0.1f), new(0.85f, 0.6f, 0.1f), new(0.15f, 0.5f, 0.35f) };
        Color[] papers = { new(0.85f, 0.82f, 0.72f), new(0.9f, 0.88f, 0.8f), new(0.95f, 0.75f, 0.35f), new(0.6f, 0.78f, 0.85f) };
        Color[] sprays = { new(0.9f, 0.9f, 0.92f), new(0.95f, 0.3f, 0.6f), new(0.2f, 0.75f, 0.85f), new(0.95f, 0.8f, 0.2f) };
        material.SetShaderParameter("ink", kind == 2 ? sprays[_wear.RandiRange(0, sprays.Length - 1)] : inks[_wear.RandiRange(0, inks.Length - 1)]);
        material.SetShaderParameter("paper", kind == 1 ? new Color(0.78f, 0.76f, 0.7f) : papers[_wear.RandiRange(0, papers.Length - 1)]);
        material.SetShaderParameter("torn", 0.2f + _wear.Randf() * 0.6f);
        AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = size },
            MaterialOverride = material,
            Position = at,
            RotationDegrees = new Vector3(0f, -side * 90f, tilt),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    private StandardMaterial3D Plain(Color color)
    {
        if (!_plain.TryGetValue(color, out var material))
            _plain[color] = material = new StandardMaterial3D { AlbedoColor = color, Roughness = 0.92f };
        return material;
    }

    /// <summary>A box from its lowest corner, with its collision unless it is only a detail on a wall.</summary>
    private void Box(Vector3 min, Vector3 size, Material material, bool collide = true)
    {
        var at = min + size / 2f;
        var mesh = new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = material };
        if (!collide)
        {
            mesh.Position = at;
            AddChild(mesh);
            return;
        }
        var body = new StaticBody3D { Position = at };
        body.AddChild(mesh);
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        AddChild(body);
    }
}
