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

    private static NoiseTexture3D? _billows;

    /// <summary>Billows in space, great and small: what the clouds are made of.</summary>
    private static NoiseTexture3D Billows => _billows ??= new NoiseTexture3D
    {
        Noise = new FastNoiseLite { Seed = 8, NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, Frequency = 0.045f, FractalOctaves = 5, FractalGain = 0.52f },
        Width = 64, Height = 64, Depth = 64, Seamless = true,
    };

    /// <summary>The sky over the lane (scenes/alley/night_sky.gdshader): the moon, clouds, a lone mountain, stars, falling stars.</summary>
    public static Sky Sky()
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://scenes/alley/night_sky.gdshader") };
        material.SetShaderParameter("noise", Noise);
        material.SetShaderParameter("billows", Billows);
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

    /// <summary>Bulbs on a wire from a to b, sagging in the middle. A few of them, here and there, have burnt out: dark glass (the user's wish).</summary>
    public static void Bulbs(Node3D parent, Vector3 a, Vector3 b, int bulbs, float sag)
    {
        var bulb = new SphereMesh { Radius = 0.025f, Height = 0.05f, RadialSegments = 6, Rings = 3 };
        bulb.Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1f, 0.7f, 0.35f) * 5f, VertexColorUseAsAlbedo = true };
        var multimesh = new MultiMesh { UseColors = true, TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = bulb, InstanceCount = bulbs };
        for (int i = 0; i < bulbs; i++)
        {
            float t = (i + 0.5f) / bulbs;
            var p = a.Lerp(b, t) + Vector3.Down * sag * 4f * t * (1f - t);
            multimesh.SetInstanceTransform(i, new Transform3D(Basis.Identity, p));
            float luck = Mathf.PosMod(Mathf.Sin(p.Dot(new Vector3(12.99f, 78.23f, 37.72f))) * 43758.5f, 1f); // (from where it is: the same ones each time)
            multimesh.SetInstanceColor(i, luck < 0.09f ? new Color(0.0009f, 0.0021f, 0.013f) : Colors.White); // (so little, for the lamp's own colour is some forty times white)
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
/// on screen once F3 is pressed, how long a frame takes the graphics card (gpulog=1 shows and prints it).
/// </summary>
public partial class NightWatch : Node
{
    public CatController Player = null!;

    /// <summary>The other cats about.</summary>
    public System.Collections.Generic.List<Taken.Cat.PaperCat> Others = [];

    /// <summary>
    /// The most pixels the scene is drawn with, in millions. A very dense screen (a MacBook's: 5.4) took the graphics card
    /// longer than a sixtieth of a second; up to 1920 x 1080 (2.1) nothing changes. pixels= tries another, 0 for no limit.
    /// </summary>
    private const float MostPixels = 3.2f;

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

        GetViewport().SizeChanged += LimitPixels;
        LimitPixels();

        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        var hud = new CanvasLayer();
        _gpu = new Label { Position = new Vector2(16f, 64f), Modulate = new Color(0.6f, 0.6f, 0.6f) };
        _gpu.AddThemeFontSizeOverride("font_size", 12);
        hud.AddChild(_gpu);
        AddChild(hud);
        _gpu.Visible = Shot.Args.ContainsKey("gpulog");
    }

    public override void _ExitTree() => GetViewport().SizeChanged -= LimitPixels;

    /// <summary>On a screen with more pixels than that the scene alone is drawn smaller and enlarged; the bars and the drawings stay sharp.</summary>
    private void LimitPixels()
    {
        var view = GetViewport();
        var size = view.GetVisibleRect().Size;
        float most = Shot.Number("pixels", MostPixels) * 1e6f;
        // (Enlarged plainly: sharpened, by FSR, the fur and the bricks turned grainy, and it took a millisecond more.)
        view.Scaling3DScale = most > 0f ? Mathf.Min(1f, Mathf.Sqrt(most / Mathf.Max(size.X * size.Y, 1f))) : 1f;
    }

    /// <summary>F3 shows or hides it: for whoever makes the game, not whoever plays it.</summary>
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.F3 }) _gpu.Visible = !_gpu.Visible;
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
            foreach (var other in Others) OnCatLayer(other);
        }

        var rid = GetViewport().GetViewportRid();
        double gpu = RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid);
        _gpu.Text = $"{Engine.GetFramesPerSecond()} FPS   scheda grafica {gpu:0.0} ms";
        _logT += (float)delta;
        if (Shot.Args.ContainsKey("gpulog") && _logT > 1f)
        {
            _logT = 0f;
            GD.Print($"GPU {gpu:0.00} ms  scale {GetViewport().Scaling3DScale:0.00}  cpu {RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid):0.00} ms  fps {Engine.GetFramesPerSecond()}");
        }
    }

    private static void OnCatLayer(Node node)
    {
        if (node is VisualInstance3D visual) visual.Layers |= Night.CatLayer;
        foreach (var child in node.GetChildren()) OnCatLayer(child);
    }
}
