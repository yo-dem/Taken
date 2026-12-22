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

    private static readonly Color Warm = new(1f, 0.62f, 0.3f), Peach = new(1f, 0.5f, 0.34f), Cream = new(1f, 0.78f, 0.5f), Cold = new(0.6f, 0.7f, 1f);

    private readonly RandomNumberGenerator _random = new() { Seed = 11 };
    private readonly RandomNumberGenerator _wear = new() { Seed = 23 }; // the walls' wear and what is stuck on them, apart, so the layout stays as it was
    private readonly Dictionary<Color, ShaderMaterial> _plain = [];
    private CatController _player = null!;
    private FollowCamera _view = null!;

    public override void _Ready()
    {
        var environment = Night.Environment();
        environment.BackgroundMode = Godot.Environment.BGMode.Sky;
        environment.Sky = Night.Sky();
        // A clear dusk: the sun is down, the sky still pale, peach low where the lane opens and lilac overhead.
        var sky = (ShaderMaterial)environment.Sky.SkyMaterial;
        sky.SetShaderParameter("zenith", new Color(0.62f, 0.6f, 0.76f));
        sky.SetShaderParameter("city", new Color(0.98f, 0.79f, 0.68f));
        sky.SetShaderParameter("cloud_lit", new Color(1f, 0.82f, 0.74f));
        sky.SetShaderParameter("stars", 0.3f);
        // The light is the sky's, soft and from everywhere: paper is pale.
        environment.AmbientLightColor = new Color(0.84f, 0.79f, 0.84f);
        environment.AmbientLightEnergy = Shot.Number("ambient", 0.95f);
        environment.TonemapExposure = Shot.Number("exposure", 1.2f);
        environment.AdjustmentSaturation = Shot.Number("sat", 0.8f); // a little muted, as gouache on card; the comma and full stop keys try others
        _environment = environment;
        environment.AdjustmentContrast = 1f;
        environment.FogDensity = 0.022f;
        environment.FogLightColor = new Color(0.72f, 0.64f, 0.72f);
        environment.VolumetricFogDensity = 0.01f;
        AddChild(new WorldEnvironment { Environment = environment });
        AddChild(new DirectionalLight3D
        {
            Name = "Afterglow", // from the bright side of the sky, over the lane's mouth
            RotationDegrees = new Vector3(-36f, 14f, 0f),
            LightColor = new Color(1f, 0.8f, 0.68f),
            LightEnergy = Shot.Number("sun", 0.9f),
            ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            DirectionalShadowMaxDistance = 26f,
            ShadowBlur = 0.6f,
        });

        Ground();
        Buildings();
        DeadEnd();
        FarSide();
        Strings();
        Signs();
        Props();
        Traces();
        Above();
        Mist();
        Drains();
        // Just lit, while it is still light: the lamps are paler than by night.
        foreach (var child in GetChildren()) if (child is OmniLight3D lamp) lamp.LightEnergy *= 0.5f;

        // What the wet ground gives back: the lane seen once from its middle, kept.
        AddChild(new ReflectionProbe
        {
            Name = "Reflections",
            Position = new Vector3(Width / 2f, 2f, (Length + Street) / 2f),
            Size = new Vector3(Width + 2f, 8f, Length + Street + 4f),
            BoxProjection = true,
            UpdateMode = ReflectionProbe.UpdateModeEnum.Once,
            Intensity = 1f,
            CullMask = 0xFFFFF & ~(1u << 18), // but not the steam
        });

        _player = new CatController { Name = "Player", Position = new Vector3(1.8f, 0f, 2.5f) };
        if (Shot.Args.TryGetValue("at", out var place) && place.Split(',') is [var px, var pz]) // at=x,z puts the cat there
            _player.Position = new Vector3(float.Parse(px, System.Globalization.CultureInfo.InvariantCulture), 0.1f, float.Parse(pz, System.Globalization.CultureInfo.InvariantCulture));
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
        if (Shot.Args.TryGetValue("eye", out var eye)) // for checking: eye=x,y,z,yaw,pitch puts a camera there (degrees; yaw 180 up the lane), to look closely
        {
            var e = System.Array.ConvertAll(eye.Split(','), v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture));
            AddChild(new Camera3D { Fov = 55f, Current = true, Position = new Vector3(e[0], e[1], e[2]), RotationDegrees = new Vector3(e[4], e[3], 0f) });
        }
        AddChild(new NightWatch { Player = _player });
        if (Shot.Args.ContainsKey("top")) // for checking: top=<z> looks straight down on the lane there, from under the awnings (a map: up the lane to the right)
            AddChild(new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = 3.4f, Current = true, Position = new Vector3(Width / 2f, 1.95f, Shot.Number("top", 3f)), Basis = new Basis(Vector3.Back, Vector3.Right, Vector3.Up) });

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
        hint.AddThemeColorOverride("font_outline_color", new Color(0.2f, 0.18f, 0.25f)); // read against a pale sky too
        hint.AddThemeConstantOverride("outline_size", 4);
        hud.AddChild(hint);
        AddChild(hud);

        if (Shot.Args.ContainsKey("coplanar")) CallDeferred(MethodName.PrintCoplanar);
        // For checking: shot= saves a frame; drive=run runs up the lane to the street.
        if (Shot.Args.ContainsKey("shot")) AddChild(new Shot { Name = "Shot" });
        if (Shot.Args.TryGetValue("drive", out var drive) && drive == "run")
            _player.Driver = t => t < 1f ? (Vector2.Zero, 0, false) : t < 14f ? (new Vector2(0f, 1f), 3, false) : (Vector2.Zero, 0, false);
        if (drive == "along")
        {
            // Running up the lane close by the kerb, weaving a little toward it and away, never onto it; then onto it.
            _player.Position = new Vector3(1.05f, 0f, 2f);
            _player.Driver = t => t < 1f ? (Vector2.Zero, 0, false) : t < 7f ? (new Vector2(0.2f * Mathf.Sin(t * 2f) + 0.06f, 1f).Normalized(), 3, false) : t < 9f ? (new Vector2(1f, 0.6f).Normalized(), 3, false) : (Vector2.Zero, 0, false);
        }
        if (drive == "kerb")
        {
            // Across the lane slantwise, up onto the pavement, along it, and down off it again.
            _player.Driver = t => t < 1f ? (Vector2.Zero, 0, false) : t < 4f ? (new Vector2(Shot.Number("side", 1f), 1f).Normalized(), 3, false) : t < 6f ? (new Vector2(0f, 1f), 3, false) : t < 8.5f ? (new Vector2(-Shot.Number("side", 1f), 1f).Normalized(), 3, false) : (Vector2.Zero, 0, false);
        }
        if (drive == "step")
        {
            // Square at the kerb: gait= 2 trots, 3 runs; stops at stop= seconds (paws half way up), then goes on; down= starts on the pavement.
            float dir = Shot.Args.ContainsKey("down") ? -1f : 1f, stop = Shot.Number("stop", 99f), slant = Shot.Number("slant", 0f);
            int gait = (int)Shot.Number("gait", 2f);
            if (Shot.Args.ContainsKey("sit")) GetTree().CreateTimer(stop + 0.05f).Timeout += _player.Sit; // sit=1: sits down there
            _player.Position = new Vector3(dir > 0f ? 1.5f : 0.3f, dir > 0f ? 0f : 0.06f, 3f);
            _player.Rotation = new Vector3(0f, -dir * Mathf.Pi / 2f, 0f);
            _player.Driver = t => t < 1f || (t > stop && t < stop + 3f) || t > (dir > 0f ? 8f : 9f) ? (Vector2.Zero, 0, false) : (Way(new Vector3(-dir, 0f, slant)), gait, false);
            // Whichever way the camera looks.
            Vector2 Way(Vector3 to)
            {
                var forward = new Vector3(-_view.GlobalBasis.Z.X, 0f, -_view.GlobalBasis.Z.Z).Normalized();
                return new Vector2(to.Dot(forward.Cross(Vector3.Up)), to.Dot(forward)).Normalized();
            }
        }
        if (drive == "ram")
        {
            // Run after run at whatever stands along the lane, from its middle, each a little further round; letgo=1
            // lets go of the controls near it, then=<degrees> pushes that much aside after a while. pawlog=1 tells how fast it goes and how fast its legs do.
            const float Each = 3.5f;
            int from = (int)Shot.Number("ramfrom", 0f), shown = -1;
            _player.Driver = t =>
            {
                int n = from + (int)(t / Each);
                var way = Vector3.Back.Rotated(Vector3.Up, Mathf.DegToRad(n * 47f));
                if (n != shown)
                {
                    shown = n;
                    _player.Position = new Vector3(1.4f, 0.002f, 1.5f + n * 1.37f % 16f);
                    _player.Rotation = new Vector3(0f, n * Mathf.DegToRad(47f), 0f);
                    _player.Velocity = Vector3.Zero;
                    GD.Print($"RAM {n} z={_player.Position.Z:0.00} way={n * 47 % 360}");
                }
                float into = t % Each;
                if (into > 2.4f) way = way.Rotated(Vector3.Up, Mathf.DegToRad(Shot.Number("then", 0f)));
                return into < 0.4f || (Shot.Args.ContainsKey("letgo") && into > 1.3f) ? (Vector2.Zero, 0, false) : (new Vector2(-way.X, way.Z), 3, false);
            };
            _player.View = null;
        }
        if (Shot.Args.ContainsKey("pawlog")) AddChild(new PawLog(_player));
        if (drive == "bags")
        {
            // At the rubbish bags with Space, from the lane; then pushed every way in turn: it must never be left stuck.
            // walkin=1: no Space (into the suitcase z=17.1, the box z=9.22, over the bowl z=5.05). at=0.09,16.25 starts it close to the wall.
            if (!Shot.Args.ContainsKey("at")) _player.Position = new Vector3(1.5f, 0f, Shot.Number("z", 16.25f)); // (z=9.7: at the crate and the carton instead)
            _player.Rotation = new Vector3(0f, -Mathf.Pi / 2f, 0f);
            _player.Driver = t => t < 1f ? (Vector2.Zero, 0, false) : t < 5f ? (new Vector2(1f, 0f), (int)Shot.Number("gait", 3f), !Shot.Args.ContainsKey("walkin") && t % 0.5f < 0.05f)
                : (Vector2.Down.Rotated((int)((t - 5f) / 2f) * Mathf.Pi / 2f), 3, Shot.Args.ContainsKey("hop") && t % 1f < 0.05f); // hop=1: with Space all the way
            _player.View = null;
        }
        if (drive == "table")
        {
            // Onto the chair on the right with Space, on to the table, then pushed every way in turn, Space now and then: never left stuck.
            if (!Shot.Args.ContainsKey("at")) _player.Position = new Vector3(1.7f, 0f, 9.59f);
            _player.Rotation = new Vector3(0f, Mathf.Pi / 2f, 0f);
            _player.Driver = t => t < 0.5f ? (Vector2.Zero, 0, false) : t < 3f ? (Vector2.Left, 2, t % 0.4f < 0.05f) : t < 5.5f ? (Vector2.Down, 1, t > 4.4f && t % 0.4f < 0.05f)
                : (Vector2.Down.Rotated((int)((t - 5.5f) / 2f) * Mathf.Pi / 2f), 3, t % 1f < 0.05f);
            _player.View = null;
        }
        if (drive == "bin")
        {
            // Up onto the crate by the bin, onto the bin, along it and down off its end, in the run.
            _player.Position = new Vector3(2.65f, 0f, 3.6f);
            _player.Driver = t => t < 1f ? (Vector2.Zero, 0, false) : t < 9f ? (new Vector2(0f, 1f), 3, t % 1f < 0.05f) : (Vector2.Zero, 0, false);
        }
    }

    /// <summary>For checking (`coplanar=1`): faces of two different things in the same plane, one over the other, which would flicker.</summary>
    private void PrintCoplanar()
    {
        var all = new System.Collections.Generic.List<(Aabb Box, MeshInstance3D Mesh)>();
        foreach (var node in FindChildren("*", "MeshInstance3D", true, false))
            if (node is MeshInstance3D { Mesh: BoxMesh or QuadMesh or PlaneMesh, Visible: true } m && !_player.IsAncestorOf(m))
                all.Add((m.GlobalTransform * m.GetAabb(), m));
        int found = 0;
        for (int i = 0; i < all.Count; i++)
            for (int j = i + 1; j < all.Count; j++)
            {
                var (a, b) = (all[i].Box, all[j].Box);
                if (all[i].Mesh.MaterialOverride == all[j].Mesh.MaterialOverride && all[i].Mesh.MaterialOverride is not null) continue;
                for (int axis = 0; axis < 3; axis++)
                    foreach (bool end in new[] { false, true })
                    {
                        float p = end ? a.End[axis] : a.Position[axis], q = end ? b.End[axis] : b.Position[axis];
                        if (Mathf.Abs(p - q) > 0.0009f) continue;
                        int u = (axis + 1) % 3, v = (axis + 2) % 3;
                        float across = Mathf.Min(a.End[u], b.End[u]) - Mathf.Max(a.Position[u], b.Position[u]), along = Mathf.Min(a.End[v], b.End[v]) - Mathf.Max(a.Position[v], b.Position[v]);
                        if (across < 0.004f || along < 0.004f || (axis == 1 && !end)) continue;
                        found++;
                        GD.Print($"COPLANAR {"xyz"[axis]}{(end ? "+" : "-")} at {p:0.0000}/{q:0.0000}, {across:0.00}x{along:0.00} : {a.Position:0.00} {a.Size:0.000} | {b.Position:0.00} {b.Size:0.000}");
                    }
            }
        GD.Print($"COPLANAR total {found} of {all.Count} boxes");
    }

    private float _logT;

    private Godot.Environment _environment = null!;
    private Label? _saturation;
    private float _saturationShown;

    /// <summary>To try how strong the colours are while playing: comma less, full stop more; the number shows a moment.</summary>
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, PhysicalKeycode: Godot.Key.Comma or Godot.Key.Period } key) return;
        float now = _environment.AdjustmentSaturation + (key.PhysicalKeycode == Godot.Key.Comma ? -0.05f : 0.05f);
        _environment.AdjustmentSaturation = Mathf.Clamp(Mathf.Snapped(now, 0.05f), 0f, 1.5f);
        if (_saturation is null)
        {
            var layer = new CanvasLayer();
            _saturation = new Label { Position = new Vector2(16f, 90f) };
            layer.AddChild(_saturation);
            AddChild(layer);
        }
        _saturation.Text = $"Saturazione {_environment.AdjustmentSaturation * 100f:0}%";
        _saturationShown = 2.5f;
    }

    public override void _Process(double delta)
    {
        // For checking: poslog=1 prints where the cat is, how high, how fast.
        if (_saturation is not null) _saturation.Visible = (_saturationShown -= (float)delta) > 0f;
        Sway();
        OpenUp((float)delta);
        _logT += (float)delta;
        if (Shot.Args.ContainsKey("footlog") && _player.Cat.FootingNow is var (paws, pitch, roll, stretch))
        {
            // For checking: footlog=1 prints, a frame a line, each paw's floor over the body's (cm: hind left, front left, hind right, front right).
            float y = _player.GlobalPosition.Y;
            // How deep the body and the legs are in the kerb (cm): its top at 6 cm, its face at x = 0.8.
            float body = 0f, legs = 0f;
            foreach (var (p, bone) in _player.Cat.PosedPoints())
            {
                float deep = Mathf.Min(0.06f - p.Y, 0.8f - p.X) * 100f;
                if (bone.StartsWith("arm") || bone.StartsWith("fore") || bone.StartsWith("hand") || bone.StartsWith("thigh") || bone.StartsWith("shin") || bone.StartsWith("foot")) legs = Mathf.Max(legs, deep);
                else body = Mathf.Max(body, deep);
            }
            GD.Print($"FOOT {_player.GlobalPosition.X:0.000} y={y * 100f:0.0} paws={(paws[0] + y) * 100f:0.0} {(paws[1] + y) * 100f:0.0} {(paws[2] + y) * 100f:0.0} {(paws[3] + y) * 100f:0.0} pitch={pitch:0.0} roll={roll:0.0} in={body:0.0}/{legs:0.0} long={stretch:0.00}");
        }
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
        var road = Paper(new Color(0.5f, 0.48f, 0.52f), crease: 0.9f, crumple: 0.035f);
        road.SetShaderParameter("sheets", 1.7f);
        road.SetShaderParameter("puddles", 1f);
        road.SetShaderParameter("puddle_colour", new Color(0.66f, 0.62f, 0.72f)); // the pale sky in them
        // Strips of yellow paper along the lane, 40 cm off the kerb.
        road.SetShaderParameter("stripe", new Vector4(1.25f, 0.04f, 0.6f, Length));
        Box(new Vector3(-12f, -1f, -2f), new Vector3(Width + 24f, 1f, Length + Street + 4f), road);
        const float Kerb = 0.06f;
        var slabs = Paper(new Color(0.6f, 0.57f, 0.6f), crease: 0f);
        slabs.SetShaderParameter("sheets", 0.6f);
        Box(new Vector3(-0.3f, 0f, 1f), new Vector3(0.98f, Kerb, Length - 1f), slabs); // under the walls too, set back or not: no gap at their foot
        var stone = Paper(new Color(0.68f, 0.64f, 0.64f), crease: 0f);
        stone.SetShaderParameter("sheets", 0.9f);
        Box(new Vector3(0.68f, 0f, 1f), new Vector3(0.12f, Kerb + 0.002f, Length - 1f), stone);
        // Unseen slopes against the kerb, so the cat runs up onto it and off it as on level ground,
        // never knocked aside by its edge.
        Ramp(new Vector3(0.8f, 0f, 1f), new Vector3(0.16f, 0f, 0f), new Vector3(0f, 0f, Length - 1f), Kerb);
        Ramp(new Vector3(0.8f, 0f, 1f), new Vector3(0f, 0f, -0.16f), new Vector3(-1.1f, 0f, 0f), Kerb);
        Ramp(new Vector3(-0.3f, 0f, Length), new Vector3(0f, 0f, 0.16f), new Vector3(1.1f, 0f, 0f), Kerb);
    }

    /// <summary>Both sides of the lane: buildings of a few metres each, their heights, colours and fronts varied.</summary>
    private void Buildings()
    {
        Color[] walls =
        [
            new(0.34f, 0.38f, 0.58f), new(0.5f, 0.42f, 0.56f), new(0.62f, 0.5f, 0.46f),
            new(0.3f, 0.42f, 0.5f), new(0.56f, 0.52f, 0.6f),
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
                Gable(side, front, z, long_, high, color);
                _houses.Add((side, front, z, long_, high, color));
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
            var glow = _random.Randf() < 0.35f ? Warm : _random.Randf() < 0.5f ? Peach : Cream;
            float wide = long_ - 1.4f;
            Pane(side, new Vector3(Out(0.012f), 1.2f, mid), new Vector2(wide, 1.3f), 0, glow, 0.5f, new Vector2(Mathf.Max(2f, Mathf.Round(wide / 0.9f)), 1f));
            _lastPane!.SetShaderParameter("scene", _shopScenes[_shops++ % _shopScenes.Length]);
            Box(new Vector3(side < 0 ? front : front - 0.08f, 0.5f, mid - wide / 2f - 0.05f), new Vector3(0.08f, 0.05f, wide + 0.1f), Plain(new Color(0.12f, 0.12f, 0.13f)), false);
            var cloth = _random.Randf() < 0.5f ? new Color(0.55f, 0.12f, 0.1f) : new Color(0.1f, 0.35f, 0.33f);
            Awning(side, front, mid, long_ - 0.8f, cloth);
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
            Box(new Vector3(side < 0 ? front : front - 0.04f, 0f, mid - 0.5f), new Vector3(0.04f, 2.1f, 1f), Plain(new Color(wall.R * 0.9f, wall.G * 0.6f, wall.B * 0.6f)), false);
            PaperLantern(new Vector3(Out(0.16f), 2.35f, mid), 0.1f, Warm, 0.1f);
            Box(new Vector3(side < 0 ? front : front - 0.18f, 2.53f, mid - 0.01f), new Vector3(0.18f, 0.02f, 0.02f), Plain(new Color(0.36f, 0.26f, 0.26f)), false);
            Night.Lamp(this, new Vector3(Out(0.4f), 1.6f, mid), Warm, 0.5f, 1.8f);
        }

        // Windows up the wall: a few lit, most dark glass.
        for (float y = 3.2f; y + 1.5f < high; y += 3f)
            for (float z = z0 + 0.9f; z + 0.9f < z0 + long_; z += 1.6f)
            {
                float lit = _random.Randf();
                var at = new Vector3(Out(0.02f), y + 0.65f, z + 0.45f);
                var size = new Vector3(0.04f, 1f, 0.7f);
                at.X = Out(0.012f);
                var opening = new Vector2(size.Z, size.Y);
                if (lit < 0.1f) Pane(side, at, opening, 1, Warm, _random.RandfRange(0.25f, 0.5f) * 1.6f, new Vector2(2f, 2f));
                else if (lit < 0.22f) Pane(side, at, opening, 1, _random.Randf() < 0.5f ? Cream : Peach, 0.4f, new Vector2(2f, 2f));
                else Pane(side, at, opening, 2, Warm, 0f, new Vector2(2f, 2f));
                _windows.Add((side, front, at));
                // A sill under it.
                Box(new Vector3(side < 0 ? front : front - 0.07f, at.Y - size.Y / 2f - 0.05f, at.Z - size.Z / 2f - 0.05f), new Vector3(0.07f, 0.05f, size.Z + 0.1f), Plain(new Color(0.45f, 0.44f, 0.43f)), false);
            }

        // Air conditioners on the wall, and a drainpipe down it.
        int machines = _random.RandiRange(0, 2);
        for (int i = 0; i < machines; i++)
        {
            float y = _random.RandfRange(2.6f, Mathf.Min(high - 1f, 6f));
            float z = _random.RandfRange(z0 + 0.5f, z0 + long_ - 1.2f);
            _busy.Add((side, y + 0.08f, z + 0.35f));
            // A flower box, where a city would have its machines.
            Box(new Vector3(side < 0 ? front : front - 0.2f, y, z), new Vector3(0.2f, 0.16f, 0.7f), Plain(new Color(0.62f, 0.36f, 0.28f)), false);
            for (int k = 0; k < 5; k++) Leaf(new Vector3(Out(0.1f), y + 0.16f, z + 0.1f + k * 0.125f), k);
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
        Box(new Vector3(0.9f, 0f, -0.53f), new Vector3(1f, 2.1f, 0.04f), Plain(new Color(0.42f, 0.26f, 0.28f)), false);
        PaperLantern(new Vector3(1.4f, 2.4f, -0.36f), 0.12f, Cream, 0.8f);
        Night.Lamp(this, new Vector3(1.4f, 2.2f, 0f), Cream, 1f, 3f);
    }

    /// <summary>Across the street ahead: houses cut from card, row behind row, each paler, a few windows lit.</summary>
    private void FarSide()
    {
        float z = Length + Street;
        Box(new Vector3(-12f, 0f, z), new Vector3(Width + 24f, 14f, 1f), null); // the way ends here
        Color[] rows = [new(0.3f, 0.32f, 0.5f), new(0.36f, 0.4f, 0.62f), new(0.44f, 0.48f, 0.72f)];
        for (int r = 0; r < rows.Length; r++)
        {
            var sheet = Paper(rows[r], crease: 1.2f, crumple: 0.03f);
            float x = -11f - r * 1.3f;
            float at = z + r * 2.2f;
            while (x < Width + 11f)
            {
                float wide = _wear.RandfRange(1.6f, 2.8f), high = 2.4f + r * 1.7f + _wear.RandfRange(0f, 1.3f);
                float deep = 0.05f + 0.02f * _wear.Randf();
                Box(new Vector3(x, 0f, at), new Vector3(wide, high, deep), sheet, false);
                AddChild(new MeshInstance3D
                {
                    Mesh = new PrismMesh { Size = new Vector3(wide + 0.16f, _wear.RandfRange(0.7f, 1.3f), deep) },
                    MaterialOverride = Plain(new Color(rows[r].R * 0.8f + 0.12f, rows[r].G * 0.7f, rows[r].B * 0.75f)),
                    Position = new Vector3(x + wide / 2f, high + 0.4f, at + deep / 2f + 0.011f),
                });
                for (float y = 0.9f; y + 0.6f < high; y += 1.15f)
                    for (float w = x + 0.3f; w + 0.5f < x + wide; w += 0.75f)
                        if (_wear.Randf() < 0.3f)
                            Night.Panel(this, new Vector3(w + 0.2f, y + 0.3f, at - 0.006f), new Vector3(0.36f, 0.5f, 0.012f), _wear.Randf() < 0.7f ? Warm : Cream, 0.85f - r * 0.12f);
                x += wide + 0.03f;
            }
        }
        // A lantern on a post on the far side, its light spilling into the lane's end.
        Box(new Vector3(Width / 2f - 0.05f, 0f, z - 1f), new Vector3(0.1f, 2.6f, 0.1f), Plain(new Color(0.3f, 0.26f, 0.3f)), false);
        PaperLantern(new Vector3(Width / 2f, 2.35f, z - 1.3f), 0.2f, Warm);
        Night.Lamp(this, new Vector3(Width / 2f, 2.2f, z - 1.6f), Warm, 3f, 7f);
    }

    /// <summary>A thread hanging from out of sight down to a point.</summary>
    private void Thread(Vector3 from, float long_, float thick) => AddChild(new MeshInstance3D
    {
        Mesh = new BoxMesh { Size = new Vector3(thick, long_, thick) },
        MaterialOverride = _thread ??= new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(0.3f, 0.32f, 0.46f) },
        Position = from + Vector3.Up * long_ / 2f,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    });

    private StandardMaterial3D? _thread;

    /// <summary>Paper with a light behind it: its own glow, shaded a little by the light round it.</summary>
    private static StandardMaterial3D Lit(Color color, float glow) => new()
    {
        AlbedoColor = color * 0.5f,
        Roughness = 0.9f,
        EmissionEnabled = true,
        Emission = color,
        EmissionEnergyMultiplier = glow * 0.75f,
    };

    /// <summary>A round paper lantern, ribbed, on a thread, dark card at its ends; it only glows (light it with a lamp).</summary>
    private void PaperLantern(Vector3 at, float r, Color color, float thread = 0.25f)
    {
        AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = r, Height = r * 1.7f, RadialSegments = 10, Rings = 5 },
            MaterialOverride = Lit(color, 2f),
            Position = at,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        foreach (float y in new[] { -0.86f, 0.86f })
            AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = r * 0.45f, BottomRadius = r * 0.45f, Height = r * 0.16f, RadialSegments = 10, Rings = 1 },
                MaterialOverride = Plain(new Color(0.24f, 0.16f, 0.2f)),
                Position = at + Vector3.Up * r * y,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        Thread(at + Vector3.Up * r * 0.9f, thread, 0.006f);
    }

    /// <summary>The roof a house shows the lane: a gable cut from card over its front, by turns pointed or stepped.</summary>
    private void Gable(int side, float front, float z, float long_, float high, Color color)
    {
        var roof = Plain(new Color(color.R * 0.75f + 0.16f, color.G * 0.6f, color.B * 0.62f));
        float mid = z + long_ / 2f, x = front + side * 0.03f;
        if (_wear.Randf() < 0.6f)
            AddChild(new MeshInstance3D
            {
                Mesh = new PrismMesh { Size = new Vector3(long_ + 0.2f, _wear.RandfRange(1f, 1.7f), 0.16f) },
                MaterialOverride = roof,
                Position = new Vector3(x, high + 0.5f, mid),
                RotationDegrees = new Vector3(0f, 90f, 0f),
            });
        else
            for (int k = 0; k < 3; k++)
                Box(new Vector3(x - 0.08f, high + k * 0.35f, z + (k + 0.5f) * long_ / 7f), new Vector3(0.16f, 0.35f, long_ * (1f - (2f * k + 1f) / 7f)), roof, false);
        // The tab it is glued down by, along its foot.
        for (float t = z + 0.12f; t + 0.4f < z + long_; t += 0.55f)
            Box(new Vector3(side < 0 ? front : front - 0.07f, side < 0 ? 0.06f : 0f, t), new Vector3(0.07f, 0.004f, 0.42f), Plain(new Color(color.R * 1.1f, color.G * 1.1f, color.B * 1.1f)), false);
    }

    private void Leaf(Vector3 at, int k) => AddChild(new MeshInstance3D
    {
        Mesh = new PrismMesh { Size = new Vector3(0.09f, 0.16f + 0.05f * (k % 3), 0.02f) },
        MaterialOverride = Plain(k % 2 == 0 ? new Color(0.3f, 0.5f, 0.42f) : new Color(0.42f, 0.6f, 0.42f)),
        Position = at + Vector3.Up * 0.07f,
        RotationDegrees = new Vector3((k * 37) % 30 - 15f, 40f + k * 50f, 0f),
    });

    /// <summary>A shader of coloured paper (scenes/paper/paper.gdshader): its facets' size in metres and how much they lean.</summary>
    private static ShaderMaterial Paper(Color colour, float crease = 0.35f, float crumple = 0.04f)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://scenes/paper/paper.gdshader") };
        material.SetShaderParameter("noise", Night.Noise);
        material.SetShaderParameter("grain_noise", Night.GrainNoise);
        material.SetShaderParameter("colour", colour);
        material.SetShaderParameter("crease", crease);
        material.SetShaderParameter("crumple", crumple);
        return material;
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
            // Small paper lanterns and pennants by turns on a thread.
            Color[] flags = [new(0.75f, 0.42f, 0.36f), new(0.85f, 0.72f, 0.45f), new(0.42f, 0.5f, 0.72f), new(0.8f, 0.76f, 0.7f)];
            const int Hung = 15;
            var last = a;
            for (int k = 1; k <= Hung + 1; k++)
            {
                float t = k / (Hung + 1f);
                var p = a.Lerp(b, t) + Vector3.Down * 0.35f * 4f * t * (1f - t);
                var along = p - last;
                AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(0.005f, 0.005f, along.Length()) },
                    MaterialOverride = Plain(new Color(0.3f, 0.3f, 0.38f)),
                    Transform = new Transform3D(Basis.LookingAt(along), (last + p) / 2f),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                });
                last = p;
                if (k > Hung) break;
                if (k % 4 == 2) { PaperLantern(p + Vector3.Down * 0.1f, 0.075f, k % 8 == 2 ? Warm : Peach, 0.05f); continue; }
                AddChild(new MeshInstance3D
                {
                    Mesh = new PrismMesh { Size = new Vector3(0.13f, 0.16f, 0.004f) },
                    MaterialOverride = Plain(flags[(k + i) % flags.Length]),
                    Position = p + Vector3.Down * 0.08f,
                    RotationDegrees = new Vector3(0f, i % 2 == 0 ? -28f : 22f, 180f),
                });
            }
            if (i == 2) Night.Lamp(this, (a + b) / 2f + Vector3.Down * 0.5f, Warm, 0.6f, 3f); // one pool of their light, the rest dark
        }
    }

    /// <summary>A tall red sign standing out from the right wall, a teal one over a door on the left, a paper lantern.</summary>
    private void Signs()
    {
        // Clusters of paper lanterns on brackets, where a city would have its neon.
        void Cluster(float x, float z, float y, Color color)
        {
            Box(new Vector3(x < 1.5f ? 0f : x - 0.1f, y + 0.55f, z - 0.02f), new Vector3(x < 1.5f ? x + 0.1f : Width - x + 0.1f, 0.04f, 0.04f), Plain(new Color(0.36f, 0.26f, 0.26f)), false);
            PaperLantern(new Vector3(x, y, z), 0.17f, color, 0.4f);
            PaperLantern(new Vector3(x, y - 0.36f, z), 0.12f, color, 0.1f);
        }
        Cluster(Width - 0.45f, 8f, 3f, Peach);
        Night.Lamp(this, new Vector3(Width - 0.6f, 2.7f, 8.2f), Peach, 1.2f, 3.2f);
        Cluster(0.45f, 13.5f, 2.9f, Warm);
        Night.Lamp(this, new Vector3(0.6f, 2.5f, 13.5f), Warm, 1.6f, 3.8f);

        // The lantern: hung from a bracket on the right wall, low; the one light that casts shadows.
        Box(new Vector3(Width - 0.5f, 2.05f, 11f - 0.02f), new Vector3(0.5f, 0.04f, 0.04f), Plain(new Color(0.2f, 0.2f, 0.22f)), false);
        PaperLantern(new Vector3(Width - 0.45f, 1.85f, 11f), 0.13f, Warm, 0.1f);
        AddChild(new OmniLight3D
        {
            Position = new Vector3(Width - 0.45f, 1.9f, 11f),
            LightColor = new Color(1f, 0.58f, 0.28f),
            LightEnergy = 2f,
            OmniRange = 4f,
            OmniAttenuation = 1.3f,
            ShadowEnabled = true,
            ShadowBlur = 2f,
            ShadowNormalBias = 1.5f,
        });
    }

    /// <summary>Something to jump on: a crate by a bin on the right, crates and bags on the kerb.</summary>
    private void Props()
    {
        Crate(new Vector3(2.3f, 0f, 4.6f), new Vector3(0.7f, 0.5f, 1f)); // up onto the bin from here
        Dumpster(new Vector3(2.1f, 0f, 5.6f), new Vector3(0.9f, 1f, 1.5f));
        Crate(new Vector3(0.1f, 0.06f, 9.5f), new Vector3(0.5f, 0.5f, 0.5f));
        Bags(new Vector3(0.2f, 0.06f, 16f), new Vector3(0.4f, 0.28f, 0.5f));
    }

    /// <summary>Mist lying low along the walls, thin where one walks (scenes/alley/mist.gdshader; mist= how much).</summary>
    private void Mist()
    {
        float amount = Shot.Number("mist", 0.25f);
        if (amount <= 0f) return;
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://scenes/alley/mist.gdshader") };
        material.SetShaderParameter("noise", Night.Noise);
        material.SetShaderParameter("amount", amount);
        material.SetShaderParameter("lane", new Vector4(0f, Width, -0.5f, Length + Street));
        material.SetShaderParameter("mouth", Length);
        const float High = 1.4f;
        AddChild(new FogVolume
        {
            Name = "Mist",
            Shape = RenderingServer.FogVolumeShape.Box,
            Size = new Vector3(Width + 5f, High, Length + Street + 0.5f),
            Position = new Vector3(Width / 2f, High / 2f - 0.05f, (Length + Street - 0.5f) / 2f),
            Material = material,
        });
    }

    /// <summary>The lane's drains: gratings at the foot of the kerb, a round cover in the middle, steam rising from them.</summary>
    private void Drains()
    {
        Grating(4.1f, 0.22f);
        Grating(10.2f, 0.26f);
        Grating(16.4f, 0.2f);
        Manhole(new Vector3(1.95f, 0f, 8.7f), 0.29f, 0.32f);
    }

    /// <summary>A grating by the kerb: a dark pit under iron bars in a frame, and the mouth in the kerb over it.</summary>
    private void Grating(float z, float steam)
    {
        var iron = new StandardMaterial3D { AlbedoColor = new Color(0.17f, 0.165f, 0.165f), Roughness = 0.5f, MetallicSpecular = 0.7f };
        var pit = Plain(new Color(0.008f, 0.008f, 0.01f));
        const float X = 0.802f, Wide = 0.28f, Long = 0.46f, Rim = 0.025f, High = 0.007f;
        Box(new Vector3(X, 0f, z - Long / 2f), new Vector3(Wide, 0.002f, Long), pit, false);
        foreach (float x in new[] { X, X + Wide - Rim })
            Box(new Vector3(x, 0f, z - Long / 2f), new Vector3(Rim, High, Long), iron, false);
        foreach (float end in new[] { z - Long / 2f, z + Long / 2f - Rim })
            Box(new Vector3(X, 0f, end), new Vector3(Wide, High, Rim), iron, false);
        const int Bars = 8;
        float step = (Long - 2f * Rim) / Bars;
        for (int i = 1; i < Bars; i++)
            Box(new Vector3(X + Rim, 0f, z - Long / 2f + Rim + i * step - 0.009f), new Vector3(Wide - 2f * Rim, High - 0.001f, 0.018f), iron, false);
        Box(new Vector3(0.7f, 0.012f, z - 0.18f), new Vector3(0.103f, 0.034f, 0.36f), pit, false); // the mouth in the kerb
        Steam(new Vector3(X + Wide / 2f, 0.005f, z), 0.13f, steam);
    }

    /// <summary>A round iron cover: a rim, a plate with raised bars across it, small holes the steam comes out of.</summary>
    private void Manhole(Vector3 at, float r, float steam)
    {
        var iron = new StandardMaterial3D { AlbedoColor = new Color(0.17f, 0.165f, 0.165f), Roughness = 0.5f, MetallicSpecular = 0.7f };
        var worn = new StandardMaterial3D { AlbedoColor = new Color(0.25f, 0.24f, 0.235f), Roughness = 0.4f, MetallicSpecular = 0.7f };
        var pit = Plain(new Color(0.008f, 0.008f, 0.01f));
        void Disk(float radius, float high, Material material, Vector3 off, int sides) => AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = high, RadialSegments = sides, Rings = 1 },
            MaterialOverride = material,
            Position = at + off + Vector3.Up * high / 2f,
        });
        Disk(r, 0.003f, worn, Vector3.Zero, 20);
        Disk(r - 0.022f, 0.0045f, pit, Vector3.Zero, 20);
        Disk(r - 0.032f, 0.006f, iron, Vector3.Zero, 20);
        // Short raised bars, row by row, turned one way and the other: the tread.
        for (int i = -3; i <= 3; i++)
            for (int k = -3; k <= 3; k++)
            {
                var off = new Vector3(i * 0.064f, 0f, k * 0.064f);
                if (off.Length() > r - 0.065f) continue;
                if ((Mathf.Abs(i) == 2 && k == 0) || (Mathf.Abs(k) == 2 && i == 0)) { Disk(0.015f, 0.0065f, pit, off, 8); continue; }
                bool across = (i + k) % 2 == 0;
                Box(at + off + new Vector3(across ? -0.022f : -0.006f, 0.005f, across ? -0.006f : -0.022f), new Vector3(across ? 0.044f : 0.012f, 0.004f, across ? 0.012f : 0.044f), worn, false);
            }
        Steam(at + Vector3.Up * 0.005f, r * 0.75f, steam);
    }

    /// <summary>Steam rising from a point (scenes/alley/steam.gdshader); steam= how much.</summary>
    private void Steam(Vector3 at, float mouth, float amount)
    {
        amount *= Shot.Number("steam", 0f); // none in a world of paper
        if (amount <= 0f) return;
        var size = new Vector2(1.1f, 0.7f + 0.9f * amount);
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://scenes/alley/steam.gdshader") };
        material.SetShaderParameter("noise", Night.Noise);
        material.SetShaderParameter("size", size);
        material.SetShaderParameter("mouth", mouth);
        material.SetShaderParameter("amount", amount);
        material.SetShaderParameter("seed", at.Z * 0.37f);
        AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = size, CenterOffset = new Vector3(0f, size.Y / 2f, 0f) },
            MaterialOverride = material,
            Position = at,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb = new Aabb(new Vector3(-size.X / 2f, 0f, -size.X / 2f), new Vector3(size.X, size.Y, size.X)),
            // Not in what the wet ground gives back: that is seen once and kept.
            Layers = 1u << 18,
        });
    }

    /// <summary>A wooden crate: corner posts, slats round it with gaps, dark inside; boards across its top.</summary>
    private void Crate(Vector3 min, Vector3 size)
    {
        Box(min, size, null);
        var wood = Plain(new Color(0.52f, 0.38f, 0.24f));
        var worn = Plain(new Color(0.42f, 0.3f, 0.19f));
        const float T = 0.02f, Post = 0.045f;
        Box(min + new Vector3(T, T, T), size - new Vector3(2f * T, 2f * T, 2f * T), Plain(new Color(0.06f, 0.05f, 0.04f)), false);
        for (int i = 0; i < 4; i++)
        {
            float x = i % 2 == 0 ? 0f : size.X - Post, z = i < 2 ? 0f : size.Z - Post;
            Box(min + new Vector3(x, 0f, z), new Vector3(Post, size.Y - T - 0.003f, Post), worn, false); // up to the boards on top
        }
        const int Slats = 3;
        float slat = size.Y / Slats * 0.7f;
        for (int k = 0; k < Slats; k++)
        {
            float y = (k + 0.15f) * size.Y / Slats;
            var m = k % 2 == 0 ? wood : worn;
            Box(min + new Vector3(-0.005f, y, Post), new Vector3(T, slat, size.Z - 2f * Post), m, false);
            Box(min + new Vector3(size.X - T + 0.005f, y, Post), new Vector3(T, slat, size.Z - 2f * Post), m, false);
            Box(min + new Vector3(Post, y, -0.005f), new Vector3(size.X - 2f * Post, slat, T), m, false);
            Box(min + new Vector3(Post, y, size.Z - T + 0.005f), new Vector3(size.X - 2f * Post, slat, T), m, false);
        }
        int boards = Mathf.Max(3, (int)(size.Z / 0.16f));
        for (int k = 0; k < boards; k++)
        {
            float z = (k + 0.08f) * size.Z / boards;
            Box(min + new Vector3(0f, size.Y - T, z), new Vector3(size.X, T, size.Z / boards * 0.84f), k % 2 == 0 ? wood : worn, false);
        }
    }

    /// <summary>A dumpster: a body on four small wheels, a lid that overhangs, ribs and a bar on its side.</summary>
    private void Dumpster(Vector3 min, Vector3 size)
    {
        Box(min, size, null);
        var green = Plain(new Color(0.32f, 0.5f, 0.44f));
        var dark = Plain(new Color(0.24f, 0.4f, 0.36f));
        var metal = Plain(new Color(0.1f, 0.1f, 0.11f));
        const float Lift = 0.1f, Lid = 0.06f;
        // (No two faces in one plane: they would flicker.)
        Box(min + new Vector3(0.03f, Lift, 0.035f), new Vector3(size.X - 0.06f, size.Y - Lift - Lid - 0.01f, size.Z - 0.07f), green, false);
        // The lid, with a wet sheen.
        Box(min + new Vector3(0f, size.Y - Lid, 0f), new Vector3(size.X, Lid, size.Z), Plain(new Color(0.4f, 0.6f, 0.52f)), false);
        Box(min + new Vector3(0.01f, size.Y - Lid - 0.02f, 0.01f), new Vector3(size.X - 0.02f, 0.02f, size.Z - 0.02f), dark, false); // the lid's lip
        foreach (float y in new[] { 0.32f, 0.6f })
        {
            Box(min + new Vector3(0.01f, y, 0.03f), new Vector3(0.03f, 0.05f, size.Z - 0.06f), dark, false);
            Box(min + new Vector3(size.X - 0.04f, y, 0.03f), new Vector3(0.03f, 0.05f, size.Z - 0.06f), dark, false);
        }
        foreach (float z in new[] { 0.03f, size.Z - 0.09f })
            Box(min + new Vector3(0.01f, Lift, z), new Vector3(size.X - 0.02f, size.Y - Lift - Lid, 0.06f), dark, false);
        Box(min + new Vector3(-0.04f, size.Y - 0.25f, 0.2f), new Vector3(0.025f, 0.025f, size.Z - 0.4f), metal, false); // the bar to push it by
        foreach (float x in new[] { 0.12f, size.X - 0.12f })
            foreach (float z in new[] { 0.12f, size.Z - 0.12f })
                AddChild(new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.05f, Height = 0.04f, RadialSegments = 10 },
                    MaterialOverride = metal,
                    Position = min + new Vector3(x, 0.05f, z),
                    RotationDegrees = new Vector3(0f, 0f, 90f),
                });
    }

    /// <summary>
    /// An unseen slope against a step: from <paramref name="foot"/> (the step's foot, at its edge) it
    /// rises to <paramref name="high"/> over <paramref name="out_"/> going back to the step, all along
    /// <paramref name="along"/>.
    /// </summary>
    private void Ramp(Vector3 foot, Vector3 out_, Vector3 along, float high)
    {
        var up = new Vector3(0f, high, 0f);
        var shape = new ConvexPolygonShape3D
        {
            Points = new[] { foot, foot + up, foot + out_, foot + along, foot + along + up, foot + along + out_ },
        };
        var body = new StaticBody3D { CollisionLayer = CatController.SlopeLayer }; // it carries the body; the paws stand on the step
        body.AddChild(new CollisionShape3D { Shape = shape });
        AddChild(body);
    }

    /// <summary>Rubbish bags: black plastic, lumpy and faceted like the cat, tied at the top, slumped together.</summary>
    private void Bags(Vector3 min, Vector3 size)
    {
        // Solid back to the wall, so that nothing gets in behind; and nothing to climb: they would give way.
        var heap = new StaticBody3D { Position = new Vector3((min.X + size.X) / 2f, min.Y + 0.25f, min.Z + size.Z / 2f) };
        heap.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(min.X + size.X, 0.5f, size.Z) } });
        heap.SetMeta(CatController.NoClimb, true);
        AddChild(heap);
        var plastic = new StandardMaterial3D { AlbedoColor = new Color(0.06f, 0.06f, 0.07f), Roughness = 0.45f, MetallicSpecular = 0.4f };
        (Vector3 at, float r, float turn)[] bags =
        {
            (new Vector3(0.2f, 0f, 0.14f), 0.17f, 10f),
            (new Vector3(0.24f, 0f, 0.38f), 0.15f, 70f),
            (new Vector3(0.12f, 0.12f, 0.27f), 0.12f, 140f),
        };
        int n = 0;
        foreach (var (at, r, turn) in bags)
            AddChild(new MeshInstance3D
            {
                Mesh = Bag(r, n++),
                MaterialOverride = plastic,
                Position = min + at,
                RotationDegrees = new Vector3(n == 3 ? 25f : 0f, turn, 0f),
            });
    }

    /// <summary>One bag: a lumpy body, flat where it sits, gathered into a neck and a knot; flat facets.</summary>
    private static ArrayMesh Bag(float r, int seed)
    {
        const int Rings = 6, Around = 9;
        var random = new RandomNumberGenerator { Seed = (ulong)(41 + seed) };
        var rim = new Vector3[Rings + 1, Around];
        for (int i = 0; i <= Rings; i++)
        {
            float t = (float)i / Rings;                 // 0 bottom, 1 the neck
            float wide = i == 0 ? 0.75f : i == Rings ? 0.12f : Mathf.Sin(Mathf.Pi * (0.35f + 0.65f * t)) * (i == Rings - 1 ? 0.6f : 1f);
            float y = i == 0 ? 0f : r * (0.2f + 1.25f * t);
            for (int k = 0; k < Around; k++)
            {
                float a = Mathf.Tau * k / Around;
                float lump = i == 0 || i == Rings ? 1f : 0.85f + 0.3f * random.Randf();
                rim[i, k] = new Vector3(Mathf.Cos(a) * r * wide * lump, y + (i > 0 && i < Rings ? (random.Randf() - 0.5f) * r * 0.12f : 0f), Mathf.Sin(a) * r * wide * lump);
            }
        }
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        st.SetSmoothGroup(uint.MaxValue); // faceted
        void Tri(Vector3 a, Vector3 b, Vector3 c) { st.AddVertex(a); st.AddVertex(c); st.AddVertex(b); } // clockwise from outside
        var bottom = Vector3.Zero;
        var top = new Vector3(0f, r * 1.6f, 0f);
        for (int k = 0; k < Around; k++)
        {
            int k2 = (k + 1) % Around;
            Tri(bottom, rim[0, k], rim[0, k2]);
            for (int i = 0; i < Rings; i++)
            {
                Tri(rim[i, k], rim[i + 1, k], rim[i + 1, k2]);
                Tri(rim[i, k], rim[i + 1, k2], rim[i, k2]);
            }
            Tri(rim[Rings, k], top, rim[Rings, k2]); // the knot's tuft
        }
        st.GenerateNormals();
        return st.Commit();
    }

    /// <summary>A window on the wall, facing the lane, drawn by scenes/alley/window.gdshader.</summary>
    private void Pane(int side, Vector3 at, Vector2 size, int kind, Color glow, float energy, Vector2 panes)
    {
        _windowShader ??= GD.Load<Shader>("res://scenes/alley/window.gdshader");
        var material = new ShaderMaterial { Shader = _windowShader };
        _lastPane = material;
        material.SetShaderParameter("kind", kind);
        material.SetShaderParameter("glow", glow);
        material.SetShaderParameter("energy", energy);
        material.SetShaderParameter("size", size);
        material.SetShaderParameter("panes", panes);
        material.SetShaderParameter("noise", Night.Noise);
        material.SetShaderParameter("seed", _wear.Randf() * 50f);
        AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = size },
            MaterialOverride = material,
            Position = at,
            RotationDegrees = new Vector3(0f, -side * 90f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    private static Shader? _windowShader;
    private ShaderMaterial? _lastPane;
    // Each shop holds something else: a bar, a store room, a workshop, a laundry, clothes, flowers, in an order of their own.
    private readonly int[] _shopScenes = { 3, 0, 5, 2, 4, 1 };
    private int _shops;

    /// <summary>A striped awning: cloth sloping out and down from the wall, a hanging edge, two arms under it.</summary>
    private void Awning(int side, float front, float mid, float wide, Color cloth)
    {
        float Out(float depth) => front - side * depth;
        var cream = Plain(new Color(0.78f, 0.74f, 0.64f));
        var colour = Plain(cloth);
        const float Deep = 0.75f, Top = 2.62f, Drop = 0.3f;
        float slope = Mathf.Sqrt(Deep * Deep + Drop * Drop);
        float tilt = Mathf.RadToDeg(Mathf.Atan2(Drop, Deep));
        int stripes = Mathf.Max(4, (int)(wide / 0.22f));
        float each = wide / stripes;
        for (int i = 0; i < stripes; i++)
        {
            float z = mid - wide / 2f + (i + 0.5f) * each;
            var m = i % 2 == 0 ? colour : cream;
            AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(slope, 0.015f, each) },
                MaterialOverride = m,
                Position = new Vector3(Out(Deep / 2f), Top - Drop / 2f, z),
                RotationDegrees = new Vector3(0f, 0f, side * tilt),
            });
            AddChild(new MeshInstance3D
            {
                Mesh = new PrismMesh { Size = new Vector3(each, 0.15f, 0.008f) }, // cut in points
                MaterialOverride = m,
                Position = new Vector3(Out(Deep + 0.006f), Top - Drop - 0.07f, z), // clear of the ends of the arms
                RotationDegrees = new Vector3(0f, 90f, 180f),
            });
        }
        var metal = Plain(new Color(0.12f, 0.12f, 0.13f));
        float armTilt = Mathf.RadToDeg(Mathf.Atan2(0.35f, Deep));
        foreach (float z in new[] { mid - wide / 2f + 0.05f, mid + wide / 2f - 0.05f })
            AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(Mathf.Sqrt(Deep * Deep + 0.35f * 0.35f), 0.02f, 0.02f) },
                MaterialOverride = metal,
                Position = new Vector3(Out(Deep / 2f), Top - Drop + 0.175f - 0.35f, z),
                RotationDegrees = new Vector3(0f, 0f, -side * armTilt),
            });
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
        var wall = Paper(color, crease: 0.8f, crumple: 0.045f);
        wall.SetShaderParameter("bricks", _random.Randf() < 0.45f ? 0.9f : 0.35f);
        wall.SetShaderParameter("torn", 0.15f + 0.6f * _wear.Randf());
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
            else if (roll > 0.75f && roll < 0.87f)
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

    private ShaderMaterial Plain(Color color)
    {
        if (!_plain.TryGetValue(color, out var material))
            _plain[color] = material = Paper(color);
        return material;
    }

    /// <summary>A box from its lowest corner, with its collision unless it is only a detail on a wall.</summary>
    /// <summary>A box from its lowest corner: drawn (unless there is no material), and solid unless told not to be.</summary>
    private void Box(Vector3 min, Vector3 size, Material? material, bool collide = true)
    {
        var at = min + size / 2f;
        var body = new StaticBody3D { Position = at };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        if (material is null)
        {
            AddChild(body);
            return;
        }
        var mesh = new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = material };
        if (material is ShaderMaterial) mesh.SetInstanceShaderParameter("extent", size / 2f); // its cut edges
        if (!collide)
        {
            mesh.Position = at;
            AddChild(mesh);
            return;
        }
        body.AddChild(mesh);
        AddChild(body);
    }
}
