using System.Collections.Generic;
using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// People are at home: now and then a light goes on behind one of the lane's ordinary windows, or off behind another, at random and seldom
/// (the user's wish). The town's windows do the same by themselves, in skyline.gdshader. For checking: windows=<times quicker>.
/// </summary>
public partial class Alley
{
    private readonly List<(ShaderMaterial Pane, Color Glow, float Energy)> _windows = [];
    private readonly HashSet<ShaderMaterial> _lit = [];
    private readonly RandomNumberGenerator _athome = new(); // (its own: not the same evening twice)
    private static readonly float WindowHaste = Shot.Args.TryGetValue("windows", out var times) ? times.ToFloat() : 1f;
    private int _usuallyLit;
    private float _nextWindow = 15f;

    /// <summary>One more window behind which a light may go on or off.</summary>
    private void Lives(ShaderMaterial pane, bool lit, Color glow, float energy)
    {
        // (A dark one's lamp, once lit: warm, seldom a cold one.)
        float luck = _windows.Count * 0.618f % 1f;
        _windows.Add(lit ? (pane, glow, energy) : (pane, luck < 0.8f ? Warm : Cold, 0.45f + 0.25f * luck));
        if (lit) { _lit.Add(pane); _usuallyLit++; }
    }

    private void StepWindows(float dt)
    {
        _nextWindow -= dt * WindowHaste;
        if (_nextWindow > 0f || _windows.Count == 0) return;
        _nextWindow = _athome.RandfRange(12f, 35f);
        // About as many lit as ever: the more there are, the likelier one goes off.
        bool off = _athome.Randf() * 2f * _usuallyLit < _lit.Count;
        var some = _windows.FindAll(w => _lit.Contains(w.Pane) == off);
        if (some.Count == 0) return;
        var (pane, glow, energy) = some[_athome.RandiRange(0, some.Count - 1)];
        if (off) _lit.Remove(pane); else _lit.Add(pane);
        pane.SetShaderParameter("kind", off ? 2 : 1);
        pane.SetShaderParameter("glow", glow);
        pane.SetShaderParameter("energy", off ? 0f : energy);
        if (Shot.Args.ContainsKey("jumplog")) GD.Print($"WINDOW {(off ? "off" : "on")} lit={_lit.Count}/{_windows.Count}");
    }
}
