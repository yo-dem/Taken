using System.Collections.Generic;
using Godot;

namespace Taken.Tools;

/// <summary>
/// Command-line options after "--", as key=value (e.g. <c>-- shot=out.png yaw=30</c>).
/// With <c>shot=</c> the game saves the frame drawn after <c>frames=</c> frames (default 20) and quits.
/// </summary>
public partial class Shot : Node
{
    public static readonly Dictionary<string, string> Args = Parse();

    private int _frame;
    private string? _path;
    private int _at;

    public static float Number(string key, float fallback) =>
        Args.TryGetValue(key, out var v) && float.TryParse(v, System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var f) ? f : fallback;

    public override void _Ready()
    {
        Args.TryGetValue("shot", out _path);
        _at = (int)Number("frames", 20f);
    }

    public override void _Process(double delta)
    {
        if (_path is null || ++_frame < _at) return;
        var image = GetViewport().GetTexture().GetImage();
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
