using System.Linq;
using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// A light test: the grey test room by night, lit the way a lane in a city at night is, all of it cheap
/// enough for a small graphics card. Small coloured lights in the dark, each a pool with shade
/// between (a red sign, warm string lights, a paper lantern, a cold window), haze catching them, a wet
/// floor giving them back, a bright way out at the far end. The room itself (blocks, cat, camera, the
/// drives) is the test room's, untouched: only its sun and flat light are taken away.
/// </summary>
public partial class NightRoom : Node3D
{
    private const int Size = 12; // the test room's, in blocks

    private Label _gpu = null!;
    private float _logT;

    public override void _Ready()
    {
        var room = GD.Load<PackedScene>("res://scenes/test_room.tscn").Instantiate<Node3D>();
        AddChild(room);
        foreach (var node in room.GetChildren().Where(n => n is WorldEnvironment or DirectionalLight3D).ToList()) node.Free();
        WetFloor(room);
        // For checking: camyaw= campitch= camdist= place the camera (degrees, metres).
        var view = room.GetChildren().OfType<FollowCamera>().First();
        if (Shot.Args.ContainsKey("camyaw")) view.Yaw = Mathf.DegToRad(Shot.Number("camyaw", 180f));
        if (Shot.Args.ContainsKey("campitch")) view.Pitch = Mathf.DegToRad(Shot.Number("campitch", -14f));
        if (Shot.Args.ContainsKey("camdist")) view.Distance = Shot.Number("camdist", 1f);

        AddChild(new WorldEnvironment { Environment = Night() });

        // The moon: a faint cold light from above, for the shapes in the dark; no shadow.
        AddChild(new DirectionalLight3D
        {
            Name = "Moon",
            RotationDegrees = new Vector3(-60f, -30f, 0f),
            LightColor = new Color(0.45f, 0.55f, 0.85f),
            LightEnergy = 0.12f,
        });

        // A red sign on the far wall (z = 0 side), high: a glowing panel and the red it throws.
        Panel(new Vector3(4.6f, 1.45f, 0.02f), new Vector3(0.9f, 0.28f, 0.04f), new Color(1f, 0.12f, 0.08f), 6f);
        Lamp(new Vector3(4.6f, 1.35f, 0.4f), new Color(1f, 0.15f, 0.1f), 4.4f, 4.5f);

        // A cold window on the right wall (x = 12 side): teal, a big soft glow.
        Panel(new Vector3(Size - 0.02f, 1.2f, 6.5f), new Vector3(0.04f, 0.7f, 1.1f), new Color(0.3f, 0.95f, 0.9f), 2.5f);
        Lamp(new Vector3(Size - 0.5f, 1.2f, 6.5f), new Color(0.3f, 0.9f, 0.85f), 2.4f, 5f);

        // Warm string lights from column to column, sagging: small bulbs, and two lights along them.
        String(new Vector3(2.5f, 2.9f, 8.5f), new Vector3(8.5f, 2.9f, 8.5f), 24, 0.45f);
        String(new Vector3(8.5f, 2.9f, 2.5f), new Vector3(8.5f, 2.9f, 8.5f), 24, 0.45f);
        Lamp(new Vector3(5.5f, 2.2f, 8.5f), new Color(1f, 0.62f, 0.3f), 2f, 4.5f);
        Lamp(new Vector3(8.5f, 2.2f, 5.5f), new Color(1f, 0.62f, 0.3f), 2f, 4.5f);

        // A paper lantern on the lone block: the one light that casts a shadow, the cat's.
        Lantern(new Vector3(9.5f, 1.12f, 5.5f));

        // The way out: the near wall (z = 12 side) bright and cold beyond the haze, drawing the eye.
        Panel(new Vector3(6f, 1f, Size - 0.02f), new Vector3(1.6f, 2f, 0.04f), new Color(0.55f, 0.65f, 1f), 0.75f);
        Lamp(new Vector3(6f, 1f, Size - 0.8f), new Color(0.55f, 0.65f, 1f), 1.6f, 5f);

        // What the wet floor gives back: the room seen once from the middle, kept.
        AddChild(new ReflectionProbe
        {
            Name = "Reflections",
            Position = new Vector3(Size / 2f, 1.2f, Size / 2f),
            Size = new Vector3(Size + 2f, 4f, Size + 2f),
            BoxProjection = true,
            UpdateMode = ReflectionProbe.UpdateModeEnum.Once,
            Intensity = 0.8f,
        });

        // For checking: gpulog=1 prints how long a frame takes the graphics card.
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        var hud = new CanvasLayer();
        _gpu = new Label { Position = new Vector2(16f, 64f), Modulate = new Color(0.6f, 0.6f, 0.6f) };
        _gpu.AddThemeFontSizeOverride("font_size", 12);
        hud.AddChild(_gpu);
        AddChild(hud);
    }

    public override void _Process(double delta)
    {
        var rid = GetViewport().GetViewportRid();
        double gpu = RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid);
        _gpu.Text = $"{Engine.GetFramesPerSecond()} FPS   scheda grafica {gpu:0.0} ms";
        _logT += (float)delta;
        if (Shot.Args.ContainsKey("gpulog") && _logT > 1f)
        {
            _logT = 0f;
            GD.Print($"GPU {gpu:0.00} ms  cpu {RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid):0.00} ms  fps {Engine.GetFramesPerSecond()}");
        }
    }

    private static Godot.Environment Night()
    {
        var environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.015f, 0.018f, 0.04f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.25f, 0.28f, 0.5f),
            AmbientLightEnergy = 0.3f,
            ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
            TonemapMode = Godot.Environment.ToneMapper.Aces,
            TonemapExposure = 1.1f,
            // Glow: the signs and bulbs bleed light into the dark around them.
            GlowEnabled = true,
            GlowIntensity = 0.9f,
            GlowBloom = 0.02f,
            GlowHdrThreshold = 1.0f,
            GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight,
            // Haze: distance fades into a dark blue; and volumetric, so the lights make glowing pools in the air (vfog=0 leaves it out: it costs this card under half a millisecond).
            FogEnabled = true,
            FogLightColor = new Color(0.06f, 0.06f, 0.12f),
            FogDensity = 0.06f,
            FogSkyAffect = 0f,
            AdjustmentEnabled = true,
            AdjustmentSaturation = 1.15f,
            AdjustmentContrast = 1.05f,
        };
        environment.SetGlowLevel(0, 0f);
        environment.SetGlowLevel(1, 1f);
        environment.SetGlowLevel(2, 1f);
        environment.SetGlowLevel(3, 0.6f);
        environment.SetGlowLevel(4, 0.3f);
        if (Shot.Number("vfog", 1f) > 0f)
        {
            environment.VolumetricFogEnabled = true;
            environment.VolumetricFogDensity = 0.05f;
            environment.VolumetricFogAlbedo = new Color(0.8f, 0.8f, 0.9f);
            environment.VolumetricFogLength = 14f;
        }
        return environment;
    }

    /// <summary>The floor blocks (the top layer at y below 0) made dark and wet: puddles shine, the rest is dull.</summary>
    private static void WetFloor(Node room)
    {
        var noise = new FastNoiseLite { Seed = 5, Frequency = 0.012f, FractalOctaves = 3 };
        var ramp = new Gradient();
        ramp.SetColor(0, new Color(0.08f, 0.08f, 0.08f)); // puddles: nearly a mirror
        ramp.SetColor(1, new Color(0.7f, 0.7f, 0.7f));
        ramp.SetOffset(0, 0.42f);
        ramp.SetOffset(1, 0.6f);
        var wet = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.24f, 0.24f, 0.26f),
            Roughness = 1f,
            RoughnessTexture = new NoiseTexture2D { Noise = noise, ColorRamp = ramp, Seamless = true, Width = 256, Height = 256 },
            Uv1Triplanar = true,
            Uv1WorldTriplanar = true,
            Uv1Scale = new Vector3(0.25f, 0.25f, 0.25f),
            MetallicSpecular = 0.6f,
        };
        foreach (var body in room.GetChildren().OfType<StaticBody3D>().Where(b => b.Position.Y < 0f))
            foreach (var mesh in body.GetChildren().OfType<MeshInstance3D>())
                mesh.MaterialOverride = wet;
    }

    /// <summary>A thin glowing panel: a sign, a window, a doorway.</summary>
    private void Panel(Vector3 at, Vector3 size, Color color, float glow)
    {
        AddChild(new MeshInstance3D
        {
            Position = at,
            Mesh = new BoxMesh { Size = size },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                AlbedoColor = color * glow,
            },
        });
    }

    /// <summary>A light with no shadow: a pool of colour.</summary>
    private void Lamp(Vector3 at, Color color, float energy, float range) => AddChild(new OmniLight3D
    {
        Position = at,
        LightColor = color,
        LightEnergy = energy,
        OmniRange = range,
        OmniAttenuation = 1.4f,
    });

    /// <summary>Bulbs on a wire from a to b, sagging in the middle.</summary>
    private void String(Vector3 a, Vector3 b, int bulbs, float sag)
    {
        var bulb = new SphereMesh { Radius = 0.025f, Height = 0.05f, RadialSegments = 6, Rings = 3 };
        var glow = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1f, 0.7f, 0.35f) * 5f };
        bulb.Material = glow;
        var multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = bulb, InstanceCount = bulbs };
        for (int i = 0; i < bulbs; i++)
        {
            float t = (i + 0.5f) / bulbs;
            var p = a.Lerp(b, t) + Vector3.Down * sag * 4f * t * (1f - t);
            multimesh.SetInstanceTransform(i, new Transform3D(Basis.Identity, p));
        }
        AddChild(new MultiMeshInstance3D { Multimesh = multimesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    /// <summary>A paper lantern standing on a block, its warm light casting the only shadows.</summary>
    private void Lantern(Vector3 at)
    {
        AddChild(new MeshInstance3D
        {
            Position = at,
            Mesh = new CylinderMesh { TopRadius = 0.07f, BottomRadius = 0.08f, Height = 0.24f, RadialSegments = 8, Rings = 1 },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1f, 0.55f, 0.2f) * 3f },
        });
        AddChild(new OmniLight3D
        {
            Position = at + Vector3.Up * 0.05f,
            LightColor = new Color(1f, 0.58f, 0.28f),
            LightEnergy = 2.5f,
            OmniRange = 5f,
            OmniAttenuation = 1.3f,
            ShadowEnabled = true,
            ShadowBlur = 2f,
            ShadowNormalBias = 1.5f,
        });
    }
}
