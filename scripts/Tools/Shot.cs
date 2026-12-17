using System.Collections.Generic;
using Godot;

namespace Taken.Tools;

/// <summary>
/// Command-line options after "--", as key=value (e.g. <c>-- shot=out.png yaw=30</c>).
/// With <c>shot=</c> the game saves the frame drawn after <c>frames=</c> frames (default 20) and quits.
/// With <c>strip=</c> it takes that many, at even moments of a cycle, all in one picture.
/// </summary>
public partial class Shot : Node
{
    public static readonly Dictionary<string, string> Args = Parse();

    private int _frame;
    private string? _path;
    private int _at;
    private Image? _strip;
    private int _taken;

    /// <summary>Told which moment (0 to 1) of the cycle to show next, for a strip.</summary>
    public System.Action<float>? Moment;

    public static float Number(string key, float fallback) =>
        Args.TryGetValue(key, out var v) && float.TryParse(v, System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var f) ? f : fallback;

    public override void _Ready()
    {
        Args.TryGetValue("shot", out _path);
        _at = (int)Number("frames", 20f);
        if (Args.ContainsKey("strip")) Moment?.Invoke(0f);
    }

    public override void _Process(double delta)
    {
        if (_path is null || ++_frame < _at) return;
        var image = GetViewport().GetTexture().GetImage();
        int strip = (int)Number("strip", 0f);
        if (strip > 0)
        {
            // Four to a row; a few frames between one moment and the next.
            var size = image.GetSize();
            image.Convert(Image.Format.Rgb8);
            _strip ??= Image.CreateEmpty(size.X * Mathf.Min(strip, 4), size.Y * ((strip + 3) / 4), false, Image.Format.Rgb8);
            _strip.BlitRect(image, new Rect2I(Vector2I.Zero, size), new Vector2I(_taken % 4 * size.X, _taken / 4 * size.Y));
            if (++_taken < strip)
            {
                Moment?.Invoke((float)_taken / strip);
                _at = _frame + 4;
                return;
            }
            image = _strip;
        }
        var error = image.SavePng(_path);
        GD.Print(error == Error.Ok ? $"Shot: {_path}" : $"Shot failed: {error}");
        GetTree().Quit();
        _path = null;
    }

    private static Dictionary<string, string> Parse()
    {
        var result = new Dictionary<string, string>();
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            var i = arg.IndexOf('=');
            if (i > 0) result[arg[..i].TrimStart('-')] = arg[(i + 1)..];
            else result[arg.TrimStart('-')] = "";
        }
        return result;
    }
}
