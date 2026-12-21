using Godot;

namespace Taken.Meadow;

/// <summary>
/// The cosmic sky (scenes/meadow/cosmic_sky.gdshader) and what lights the meadow under it: the noise
/// it reads, the planet's two small moons going round it, and the slow turn of the stars. Night colours
/// are Alone's own night keyframe.
/// </summary>
public partial class CosmicSky : Node
{
    public ShaderMaterial Material { get; private set; } = null!;

    public static readonly Color Zenith = Rgb(8, 4, 30), Horizon = Rgb(42, 18, 84), SunHorizon = Rgb(70, 30, 110);
    public static readonly Color Ambient = Rgb(52, 34, 104);

    /// <summary>Where the giant planet hangs: low enough for a kitten's camera, looking up, to see it.</summary>
    public static Vector3 PlanetDirection => Direction(Mathf.DegToRad(-100f), 0.34f);
    public static Vector3 GalaxyDirection => Direction(Mathf.DegToRad(-40f), 0.55f);

    private static Color Rgb(int r, int g, int b) => new(r / 255f, g / 255f, b / 255f);

    private static Vector3 Direction(float azimuth, float elevation)
    {
        float flat = Mathf.Sqrt(1f - elevation * elevation);
        return new Vector3(Mathf.Cos(azimuth) * flat, elevation, Mathf.Sin(azimuth) * flat);
    }

    public Sky Build()
    {
        Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://scenes/meadow/cosmic_sky.gdshader") };
        Material.SetShaderParameter("noise", Noise());
        Material.SetShaderParameter("zenith", V(Zenith));
        Material.SetShaderParameter("horizon", V(Horizon));
        Material.SetShaderParameter("sun_horizon", V(SunHorizon));
        Material.SetShaderParameter("moon_dir", PlanetDirection);
        Material.SetShaderParameter("galaxy_dir", GalaxyDirection);
        return new Sky
        {
            SkyMaterial = Material,
            ProcessMode = Sky.ProcessModeEnum.Incremental, // the light it gives is redone over several frames: redone whole every frame it was too much for a small graphics card (the driver reset)
            RadianceSize = Sky.RadianceSizeEnum.Size128,
        };
    }

    private static Vector3 V(Color c) => new(c.R, c.G, c.B);

    private float _time;

    public override void _Process(double delta)
    {
        _time += (float)delta;
        Material.SetShaderParameter("satellite_a", Orbit(_time, 150f, 0.65f, 1.28f, 0.28f, -0.2f, 0.09f));
        Material.SetShaderParameter("satellite_b", Orbit(_time, 220f, 2.7f, 1.65f, 0.75f, 0.3f, 0.065f));
        Material.SetShaderParameter("sky_angle", _time / 900f * Mathf.Tau);
    }

    // An inclined circular orbit seen on the planet's disk: the depth changes its size, and which of the
    // two covers the other.
    private static Vector4 Orbit(float time, float period, float phase, float radius, float inclination, float tilt, float size)
    {
        float angle = time % period / period * Mathf.Tau + phase;
        float x = radius * Mathf.Cos(angle), y = radius * Mathf.Sin(angle) * inclination, depth = Mathf.Sin(angle);
        float c = Mathf.Cos(tilt), s = Mathf.Sin(tilt);
        return new Vector4(c * x - s * y, s * x + c * y, size * (1f + 0.12f * depth), depth);
    }

    /// <summary>A tileable 64³ texture of smooth noise (two octaves of value noise on wrapping lattices), as in Alone.</summary>
    private static ImageTexture3D Noise()
    {
        const int Size = 64;
        var random = new System.Random(4242);
        float[] Lattice(int cells)
        {
            var v = new float[cells * cells * cells];
            for (int i = 0; i < v.Length; i++) v[i] = random.NextSingle();
            return v;
        }
        var coarse = Lattice(8);
        var fine = Lattice(16);
        static float Smooth(float t) => t * t * (3 - 2 * t);
        float Sample(float[] lattice, int cells, int x, int y, int z)
        {
            float scale = cells / (float)Size;
            float fx = x * scale, fy = y * scale, fz = z * scale;
            int x0 = (int)fx, y0 = (int)fy, z0 = (int)fz;
            float tx = Smooth(fx - x0), ty = Smooth(fy - y0), tz = Smooth(fz - z0);
            float V(int i, int j, int k) => lattice[(k % cells * cells + j % cells) * cells + i % cells];
            float a = Mathf.Lerp(V(x0, y0, z0), V(x0 + 1, y0, z0), tx);
            float b = Mathf.Lerp(V(x0, y0 + 1, z0), V(x0 + 1, y0 + 1, z0), tx);
            float c = Mathf.Lerp(V(x0, y0, z0 + 1), V(x0 + 1, y0, z0 + 1), tx);
            float d = Mathf.Lerp(V(x0, y0 + 1, z0 + 1), V(x0 + 1, y0 + 1, z0 + 1), tx);
            return Mathf.Lerp(Mathf.Lerp(a, b, ty), Mathf.Lerp(c, d, ty), tz);
        }
        var level = new float[Size * Size * Size];
        for (int z = 0; z < Size; z++)
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    level[(z * Size + y) * Size + x] = 0.65f * Sample(coarse, 8, x, y, z) + 0.35f * Sample(fine, 16, x, y, z);
        // The slices of each mipmap level in turn, each level the last one averaged two by two by two
        // (the shader blurs the noise by reading coarser levels).
        var layers = new Godot.Collections.Array<Image>();
        for (int n = Size; n >= 1; n /= 2)
        {
            for (int z = 0; z < n; z++)
            {
                var data = new byte[n * n];
                for (int i = 0; i < n * n; i++) data[i] = (byte)Mathf.Clamp(level[z * n * n + i] * 255f, 0f, 255f);
                layers.Add(Image.CreateFromData(n, n, false, Image.Format.R8, data));
            }
            if (n == 1) break;
            int m = n / 2;
            var next = new float[m * m * m];
            for (int z = 0; z < m; z++)
                for (int y = 0; y < m; y++)
                    for (int x = 0; x < m; x++)
                    {
                        float sum = 0f;
                        for (int k = 0; k < 8; k++)
                            sum += level[((2 * z + (k >> 2)) * n + 2 * y + ((k >> 1) & 1)) * n + 2 * x + (k & 1)];
                        next[(z * m + y) * m + x] = sum / 8f;
                    }
            level = next;
        }
        var texture = new ImageTexture3D();
        var error = texture.Create(Image.Format.R8, Size, Size, Size, true, layers);
        if (error != Error.Ok) GD.PrintErr($"Sky noise: {error}");
        return texture;
    }
}
