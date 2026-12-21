using Godot;
using Taken.Game;
using Taken.Tools;

namespace Taken.Meadow;

/// <summary>
/// A first try at the game's atmosphere, after the user's game Alone: a meadow of grass on terraces
/// 14 cm high (Alone's half-metre steps at the kitten's scale) under a cosmic night sky (a spiral galaxy,
/// a giant crescent planet with its moons, auroras, shooting stars), fireflies and sparks in the air,
/// glowing butterflies, a pond mirroring the sky. The cat and its camera are the test room's.
/// </summary>
public partial class Meadow : Node3D
{
    private CatController _player = null!;
    private Grass _grass = null!;
    private ShaderMaterial _motes = null!;
    private Terraces _land = null!;
    private float _logT;

    public override void _Ready()
    {
        var sky = new CosmicSky { Name = "Sky" };
        AddChild(sky);
        var environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = sky.Build(),
            AmbientLightSource = Godot.Environment.AmbientSource.Sky,
            AmbientLightColor = CosmicSky.Ambient,
            AmbientLightSkyContribution = 0.55f,
            AmbientLightEnergy = 0.7f,
            ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Linear,
            TonemapExposure = 1f,
            GlowEnabled = true,
            GlowIntensity = 0.6f,
            GlowBloom = 0f,
            GlowHdrThreshold = 0.85f,
            GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Screen,
            FogEnabled = true,
            FogLightColor = CosmicSky.Horizon,
            FogDensity = 0.025f,
            FogSkyAffect = 0f,
            AdjustmentEnabled = true,
            AdjustmentSaturation = 1.2f,
        };
        AddChild(new WorldEnvironment { Environment = environment });

        // The giant planet's light: lilac, from low over the horizon.
        var light = new DirectionalLight3D
        {
            Name = "Planetlight",
            LightColor = new Color(0.66f, 0.52f, 1f),
            LightEnergy = 0.8f,
            ShadowEnabled = true,
            DirectionalShadowMaxDistance = 5f,
            ShadowNormalBias = 1.5f,
            ShadowBlur = 1.5f,
        };
        AddChild(light);
        light.LookAt(-CosmicSky.PlanetDirection, Vector3.Up);

        _land = new Terraces();
        AddChild(_land.Build());
        var water = new MeshInstance3D
        {
            Name = "Pond",
            Mesh = new PlaneMesh { Size = new Vector2(Terraces.Half * 2f, Terraces.Half * 2f) },
            Position = new Vector3(0f, Terraces.WaterY, 0f),
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color(0.12f, 0.08f, 0.2f),
                Metallic = 1f,
                Roughness = 0.06f,
            },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(water);

        _grass = new Grass { Name = "Grass" };
        AddChild(_grass);
        _grass.Build(_land);

        _motes = new ShaderMaterial { Shader = GD.Load<Shader>("res://scenes/meadow/motes.gdshader") };
        var quad = new QuadMesh { Size = Vector2.One, Material = _motes };
        var motes = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = quad, InstanceCount = 700 };
        AddChild(new MultiMeshInstance3D
        {
            Name = "Motes",
            Multimesh = motes,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb = new Aabb(new Vector3(-100f, -20f, -100f), new Vector3(200f, 40f, 200f)),
        });

        float y = _land.HeightAt(0f, 0f);
        _player = new CatController { Name = "Player", Position = new Vector3(Shot.Number("startx", 0f), y, 0f) };
        AddChild(_player);
        var view = new FollowCamera { Name = "View", Target = _player, Yaw = Mathf.DegToRad(Shot.Number("camyaw", 0f)), Intro = !Shot.Args.ContainsKey("shot") };
        if (Shot.Args.ContainsKey("campitch")) view.Pitch = Mathf.DegToRad(Shot.Number("campitch", -14f));
        if (Shot.Args.ContainsKey("camdist")) view.Distance = Shot.Number("camdist", 1f);
        AddChild(view);
        view.Ignore(_player);
        _grass.Viewer = view.Camera;
        _player.View = view;

        var butterflies = new Butterflies { Name = "Butterflies", Around = _player };
        AddChild(butterflies);
        butterflies.Build(_land);

        var hud = new CanvasLayer();
        var hint = new Label
        {
            Text = "WASD, tasto destro / levetta: corre    Shift: trotta    Spazio (A): salta    C (B): si siede\n"
                + "Clic: prendi il mouse per girare la visuale    Esc: lascia il mouse    Rotella: vicino / lontano",
            Position = new Vector2(16f, 12f),
            Modulate = new Color(0.75f, 0.75f, 0.75f, 0.8f),
        };
        hint.AddThemeFontSizeOverride("font_size", 14);
        hud.AddChild(hint);
        AddChild(hud);

        // For checking from the command line: shot= saves a frame; drive=run runs straight on
        // (runyaw= degrees from +Z), over the steps in its way.
        if (Shot.Args.ContainsKey("shot")) { AddChild(new Shot { Name = "Shot" }); hint.Visible = false; }
        if (Shot.Args.TryGetValue("drive", out var drive) && drive == "run")
        {
            float yaw = Mathf.DegToRad(Shot.Number("runyaw", 180f));
            _player.Rotation = new Vector3(0f, yaw, 0f);
            _player.View = null;
            _player.Driver = t => t < 1f ? (Vector2.Zero, 0, false) : (new Vector2(0f, 1f), 3, false);
        }
    }

    private bool _checked;

    /// <summary>For checking (holecheck=1): rays down over the whole ground, every 5 cm; where none hits the ground, a hole.</summary>
    private void CheckHoles()
    {
        var space = GetViewport().World3D.DirectSpaceState;
        int holes = 0, wrong = 0;
        for (float x = -Terraces.Half + 0.5f; x < Terraces.Half - 0.5f; x += 0.05f)
            for (float z = -Terraces.Half + 0.5f; z < Terraces.Half - 0.5f; z += 0.05f)
            {
                var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(new Vector3(x, 5f, z), new Vector3(x, -10f, z)));
                float want = _land.HeightAt(x, z);
                if (hit.Count == 0) { if (holes++ < 12) GD.Print($"HOLE {x:0.00} {z:0.00} want={want:0.00}"); }
                else if (Mathf.Abs(((Vector3)hit["position"]).Y - want) > 0.01f && ((Vector3)hit["position"]).Y < want) { if (wrong++ < 12) GD.Print($"LOW {x:0.00} {z:0.00} got={((Vector3)hit["position"]).Y:0.00} want={want:0.00}"); }
            }
        GD.Print($"HOLES {holes} LOW {wrong}");
    }

    public override void _Process(double delta)
    {
        if (!_checked && Shot.Args.ContainsKey("holecheck") && Engine.GetProcessFrames() > 5) { _checked = true; CheckHoles(); }
        var at = _player.GlobalPosition;
        // A safety net: should the cat ever get under the ground (inside a terrace), it is set back on top.
        float ground = _land.HeightAt(at.X, at.Z);
        if (!_player.Cat.Jumping && at.Y < ground - 0.1f && Mathf.Abs(at.X) < Terraces.Half && Mathf.Abs(at.Z) < Terraces.Half)
        {
            GD.Print($"UNDER at={at} ground={ground:0.00}: set back on top");
            _player.GlobalPosition = at with { Y = ground + 0.01f };
            _player.Velocity = Vector3.Zero;
            at = _player.GlobalPosition;
        }
        _grass.Material.SetShaderParameter("cat_position", at);
        _motes.SetShaderParameter("ground", at.Y);
        _logT += (float)delta;
        if (Shot.Args.ContainsKey("poslog") && _logT > 0.5f) { _logT = 0f; GD.Print($"POS {at.X:0.00} {at.Y:0.00} {at.Z:0.00} speed={_player.Cat.Speed:0.00} ground={_land.HeightAt(at.X, at.Z):0.00} fps={Engine.GetFramesPerSecond()}"); }
    }
}
