using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>For checking (`pawlog=1`): each frame, where the cat is, how it faces, and its paws once posed; last, how fast its legs go (cm a second).</summary>
public partial class PawLog(CatController player) : Node
{
    public override void _Ready() => ProcessPriority = 1000; // after the cat has posed

    public override void _Process(double delta)
    {
        var at = player.GlobalPosition * 100f;
        string line = $"PAWS {at.X:0.000} {at.Z:0.000} {Mathf.RadToDeg(player.Rotation.Y):0.00} {(player.Cat.Turning ? 1 : 0)}";
        foreach (var (paw, reach) in player.Cat.PawsNow())
            line += $" {paw.X * 100f:0.000} {paw.Y * 100f:0.000} {paw.Z * 100f:0.000} {reach:0.000}";
        line += $" {player.Cat.Speed * 100f:0.0}";
        GD.Print(line.Replace(',', '.'));
    }
}
