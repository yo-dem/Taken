using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// What the night scenes share: the dark with its haze and glow, a wet floor, and the small lights of a
/// city lane (glowing panels, pools of coloured light, strings of bulbs, a paper lantern). Cheap on
/// purpose: this PC has an integrated graphics card.
/// </summary>
public static class Night
{
    /// <summary>The render layer only the cat is on, besides the first: the light that keeps it readable lights nothing else.</summary>
    public const uint CatLayer = 1u << 19;

    public static Godot.Environment Environment()
    {
        var environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.015f, 0.018f, 0.04f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.2f, 0.26f, 0.48f),
            AmbientLightEnergy = 0.22f,
            ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
            TonemapMode = Godot.Environment.ToneMapper.Aces,
            TonemapExposure = 1.1f,
            // Glow: the signs and bulbs bleed light into the dark around them.
            GlowEnabled = true,
            GlowIntensity = 0.9f,
            GlowBloom = 0.02f,
            GlowHdrThreshold = 1.0f,
            GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight,
            // Haze: distance fades into a dark blue; and volumetric, so the lights make glowing pools in
            // the air (vfog=0 leaves it out: it costs this card under half a millisecond).
            FogEnabled = true,
            FogLightColor = new Color(0.04f, 0.05f, 0.11f),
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
            environment.VolumetricFogAlbedo = new Color(0.7f, 0.8f, 1f);
            environment.VolumetricFogLength = 14f;
        }
        return environment;
    }

    /// <summary>
    /// A dark wet ground: puddles (in its roughness) shine, the rest is dull; with grain, asphalt or
    /// concrete: specks of lighter and darker stone at the cat's scale (some 8 mm), and the bumps they
    /// make catching the light. Laid on in world space, seamless from block to block, every 4 m.
    /// </summary>
    public static StandardMaterial3D Wet(Color color, float grain = 0f)
    {
        var noise = new FastNoiseLite { Seed = 5, Frequency = 0.012f, FractalOctaves = 3 };
        var ramp = new Gradient();
        ramp.SetColor(0, new Color(0.08f, 0.08f, 0.08f)); // puddles: nearly a mirror
        ramp.SetColor(1, new Color(0.7f, 0.7f, 0.7f));
        ramp.SetOffset(0, 0.42f);
        ramp.SetOffset(1, 0.6f);
        var material = new StandardMaterial3D
        {
            AlbedoColor = color,
            Roughness = 1f,
            RoughnessTexture = new NoiseTexture2D { Noise = noise, ColorRamp = ramp, Seamless = true, Width = 256, Height = 256 },
            Uv1Triplanar = true,
            Uv1WorldTriplanar = true,
            Uv1Scale = new Vector3(0.25f, 0.25f, 0.25f),
            MetallicSpecular = 0.6f,
        };
        if (grain > 0f) Grain(material, grain);
        return material;
    }

    private static void Grain(StandardMaterial3D material, float grain)
    {
        // Fine noise over coarser blotches: the stones in it, and worn and patched places.
        var specks = new FastNoiseLite { Seed = 9, NoiseType = FastNoiseLite.NoiseTypeEnum.Value, Frequency = 0.45f, FractalOctaves = 4, FractalGain = 0.6f };
        var shades = new Gradient();
        shades.SetColor(0, new Color(1f - grain, 1f - grain, 1f - grain));
        shades.SetColor(1, new Color(1f + grain * 0.6f, 1f + grain * 0.6f, 1f + grain * 0.6f));
        material.AlbedoTexture = new NoiseTexture2D { Noise = specks, ColorRamp = shades, Seamless = true, Width = 512, Height = 512 };
        material.NormalEnabled = true;
        // The bumps: only the finest specks, low, so the wet ground does not ripple like water.
        var bumps = new FastNoiseLite { Seed = 13, NoiseType = FastNoiseLite.NoiseTypeEnum.Value, Frequency = 0.9f, FractalType = FastNoiseLite.FractalTypeEnum.None };
        material.NormalScale = 0.25f;
        material.NormalTexture = new NoiseTexture2D { Noise = bumps, Seamless = true, Width = 512, Height = 512, AsNormalMap = true, BumpStrength = 4f };
    }

    private static NoiseTexture2D? _noise;

    /// <summary>The one seamless noise the rough surfaces and the sky read, at many sizes.</summary>
    public static NoiseTexture2D Noise => _noise ??= new NoiseTexture2D
    {
        Noise = new FastNoiseLite { Seed = 21, NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, Frequency = 0.05f, FractalOctaves = 2 },
        Seamless = true,
        Width = 256,
        Height = 256,
        GenerateMipmaps = true,
        Normalize = true,
    };

    private static NoiseTexture2D? _grain;

    /// <summary>A sharp, fine noise: the grain of rough surfaces.</summary>
    public static NoiseTexture2D GrainNoise => _grain ??= new NoiseTexture2D
    {
        Noise = new FastNoiseLite { Seed = 33, NoiseType = FastNoiseLite.NoiseTypeEnum.Value, Frequency = 0.3f, FractalOctaves = 2, FractalGain = 0.45f },
        Seamless = true,
        Width = 256,
        Height = 256,
        GenerateMipmaps = true,
        Normalize = true,
    };

    /// <summary>
    /// A rough surface (scenes/alley/rough.gdshader): its colour, the size of its grain (metres the
    /// noise spans) and how strong it is, its blotches, how deep its bumps are, and how wet it is.
    /// </summary>
    public static ShaderMaterial Rough(Color colour, float grainTile, float grain, float blotchTile, float blotch,
        float bump = 0.0015f, float wet = 0f, float rough = 0.88f)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://scenes/alley/rough.gdshader") };
        material.SetShaderParameter("noise", Noise);
        material.SetShaderParameter("colour", colour);
        material.SetShaderParameter("grain_noise", GrainNoise);
        material.SetShaderParameter("grain_tile", grainTile);
        material.SetShaderParameter("grain", grain);
        material.SetShaderParameter("blotch_tile", blotchTile);
        material.SetShaderParameter("blotch", blotch);
        material.SetShaderParameter("bump", bump);
        material.SetShaderParameter("wet", wet);
        material.SetShaderParameter("puddle_tile", 9f);
        material.SetShaderParameter("rough", rough);
        return material;
    }

    /// <summary>A shader of coloured paper (scenes/paper/paper.gdshader): its facets' size in metres and how much they lean.</summary>
    public static ShaderMaterial Paper(Color colour, float crease = 0.35f, float crumple = 0.04f)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://scenes/paper/paper.gdshader") };
        material.SetShaderParameter("noise", Noise);
        material.SetShaderParameter("grain_noise", GrainNoise);
        material.SetShaderParameter("colour", colour);
        material.SetShaderParameter("crease", crease);
        material.SetShaderParameter("crumple", crumple);
        return material;
    }

    /// <summary>The sky over the lane (scenes/alley/night_sky.gdshader): city glow, a few stars, a thin moon, clouds, a plane.</summary>
    public static Sky Sky()
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://scenes/alley/night_sky.gdshader") };
        material.SetShaderParameter("noise", Noise);
        // Its light is not used (the ambient light is a colour): the least work for it.
        return new Sky { SkyMaterial = material, ProcessMode = Godot.Sky.ProcessModeEnum.Incremental, RadianceSize = Godot.Sky.RadianceSizeEnum.Size32 };
    }

    /// <summary>A glowing box: a sign, a lit window, a doorway.</summary>
    public static MeshInstance3D Panel(Node3D parent, Vector3 at, Vector3 size, Color color, float glow)
    {
        var panel = new MeshInstance3D
        {
            Position = at,
            Mesh = new BoxMesh { Size = size },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                AlbedoColor = color * glow,
            },
        };
        parent.AddChild(panel);
        return panel;
    }

    /// <summary>A light with no shadow: a pool of colour.</summary>
    public static void Lamp(Node3D parent, Vector3 at, Color color, float energy, float range) => parent.AddChild(new OmniLight3D
    {
        Position = at,
        LightColor = color,
        LightEnergy = energy,
        OmniRange = range,
        OmniAttenuation = 1.4f,
    });

    /// <summary>Bulbs on a wire from a to b, sagging in the middle.</summary>
    public static void Bulbs(Node3D parent, Vector3 a, Vector3 b, int bulbs, float sag)
    {
        var bulb = new SphereMesh { Radius = 0.025f, Height = 0.05f, RadialSegments = 6, Rings = 3 };
        bulb.Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1f, 0.7f, 0.35f) * 5f };
        var multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = bulb, InstanceCount = bulbs };
        for (int i = 0; i < bulbs; i++)
        {
            float t = (i + 0.5f) / bulbs;
            var p = a.Lerp(b, t) + Vector3.Down * sag * 4f * t * (1f - t);
            multimesh.SetInstanceTransform(i, new Transform3D(Basis.Identity, p));
        }
        parent.AddChild(new MultiMeshInstance3D { Multimesh = multimesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    /// <summary>A paper lantern standing (or hanging) at a point, its warm light the one that casts shadows.</summary>
    public static void Lantern(Node3D parent, Vector3 at, float energy = 2.5f, float range = 5f)
    {
        parent.AddChild(new MeshInstance3D
        {
            Position = at,
            Mesh = new CylinderMesh { TopRadius = 0.07f, BottomRadius = 0.08f, Height = 0.24f, RadialSegments = 8, Rings = 1 },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1f, 0.55f, 0.2f) * 3f },
        });
        parent.AddChild(new OmniLight3D
        {
            Position = at + Vector3.Up * 0.05f,
            LightColor = new Color(1f, 0.58f, 0.28f),
            LightEnergy = energy,
            OmniRange = range,
            OmniAttenuation = 1.3f,
            ShadowEnabled = true,
            ShadowBlur = 2f,
            ShadowNormalBias = 1.5f,
        });
    }
}

/// <summary>
/// Goes with a night scene: a soft light that lights only the cat (it would be lost in the dark), and,
/// on screen, how long a frame takes the graphics card (gpulog=1 prints it too).
/// </summary>
public partial class NightWatch : Node
{
    public CatController Player = null!;

    private Label _gpu = null!;
    private float _logT, _layersT;

    public override void _Ready()
    {
        // Above and a little before the cat, neutral and soft, reaching just past it.
        Player.AddChild(new OmniLight3D
        {
            Name = "CatLight",
            Position = new Vector3(0f, 0.4f, 0.25f),
            LightColor = new Color(0.95f, 0.9f, 1f),
            LightEnergy = Shot.Number("catlight", 0.9f),
            OmniRange = 1.2f,
            OmniAttenuation = 0.8f,
            LightCullMask = Night.CatLayer,
            LightSpecular = 0.2f,
        });

        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        var hud = new CanvasLayer();
        _gpu = new Label { Position = new Vector2(16f, 64f), Modulate = new Color(0.6f, 0.6f, 0.6f) };
        _gpu.AddThemeFontSizeOverride("font_size", 12);
        hud.AddChild(_gpu);
        AddChild(hud);
    }

    public override void _Process(double delta)
    {
        // The cat's meshes are on the cat's layer; looked at again now and then, as they are remade
        // when the fur changes.
        _layersT -= (float)delta;
        if (_layersT <= 0f)
        {
            _layersT = 0.5f;
            OnCatLayer(Player.Cat);
        }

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

    private static void OnCatLayer(Node node)
    {
        if (node is VisualInstance3D visual) visual.Layers |= Night.CatLayer;
        foreach (var child in node.GetChildren()) OnCatLayer(child);
    }
}
