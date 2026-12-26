using Godot;

namespace Taken.Game;

/// <summary>
/// Where the ground is under water: the puddles are only drawn (scenes/alley/rough.gdshader), so here they
/// are worked out again, from the same noise and the same numbers. Keep the two alike.
/// </summary>
public partial class Alley
{
    private ShaderMaterial _slabs = null!, _stone = null!;
    private Image? _noiseImage, _grainImage;

    // How near a paw must be to the ground itself: what lies on it (the room's boards, a box, a suitcase) is dry.
    private const float Skin = 0.005f; // metres

    /// <summary>How wet the ground is at a point on it: 0 dry, 1 in a puddle.</summary>
    private float Wetness(Vector3 at)
    {
        ShaderMaterial? ground = Mathf.Abs(at.Y) < Skin ? _road : Mathf.Abs(at.Y - Pavement) < Skin && Mathf.Min(at.X, at.Z - Corner) is var into && into < 0.8f ? into < 0.68f ? _slabs : _stone : null;
        if (ground is null) return 0f;
        _noiseImage ??= Night.Noise.GetImage(); // (made in the background: not there at first)
        _grainImage ??= Night.GrainNoise.GetImage();
        if (_noiseImage is null || _grainImage is null) return 0f;
        float P(string name) => (float)ground.GetShaderParameter(name).AsDouble();
        var uv = new Vector2(at.X, at.Z);
        float blotch = P("blotch_tile"), wet = P("wet");
        float g2 = Read(_grainImage, uv / (P("grain_tile") * 2.7f) + new Vector2(0.37f, 0.71f));
        float b = Read(_noiseImage, uv / blotch) * 0.65f + Read(_noiseImage, uv / (blotch * 0.27f) + new Vector2(0.5f, 0.5f)) * 0.35f;
        float p = Read(_noiseImage, uv / P("puddle_tile") + new Vector2(0.2f, 0.6f)) * 0.75f + b * 0.25f + (g2 - 0.5f) * 0.025f;
        return Mathf.SmoothStep(0.7f - wet * 0.35f, 0.73f - wet * 0.35f, p);
    }

    // The rings in the water, the oldest giving way to the new: where (x, z), when, how strong.
    private readonly Vector4[] _ripples = new Vector4[16];
    private int _rippled;
    private WetPaws _wetPaws = null!;

    private void Ripple(Vector3 at, float now)
    {
        // Harder the faster it goes.
        _ripples[_rippled++ % _ripples.Length] = new Vector4(at.X, at.Z, now, Mathf.Lerp(0.6f, 1f, Mathf.Clamp(_player.Cat.Speed / 0.9f, 0f, 1f)));
        foreach (var ground in new[] { _road, _slabs, _stone }) ground.SetShaderParameter("ripples", _ripples);
    }

    private void Ripples()
    {
        if (_rippled == 0) return;
        foreach (var ground in new[] { _road, _slabs, _stone }) ground.SetShaderParameter("ripple_now", _wetPaws.Now);
    }

    /// <summary>A seamless picture read as a shader does: over and over, smooth between its pixels.</summary>
    private static float Read(Image image, Vector2 uv)
    {
        int w = image.GetWidth(), h = image.GetHeight();
        float x = Mathf.PosMod(uv.X, 1f) * w - 0.5f, y = Mathf.PosMod(uv.Y, 1f) * h - 0.5f;
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float At(int i, int j) => image.GetPixel(Mathf.PosMod(i, w), Mathf.PosMod(j, h)).R;
        return Mathf.Lerp(Mathf.Lerp(At(x0, y0), At(x0 + 1, y0), x - x0), Mathf.Lerp(At(x0, y0 + 1), At(x0 + 1, y0 + 1), x - x0), y - y0);
    }
}
