using Godot;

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

/// <summary>For checking (`bodylog=1`): each frame, in cm and degrees: the cat, its hips (height, ahead, pitch), its head, the camera (place, pitch); JUMP or not.</summary>
public partial class BodyLog(CatController player, FollowCamera view) : Node
{
    private int _n;
    public override void _Ready() => ProcessPriority = 1001;

    public override void _Process(double delta)
    {
        var on = player.GlobalBasis.Z;
        var (hips, head) = player.Cat.BodyNow();
        var eye = view.Camera.GlobalTransform;
        float Ahead(Vector3 p) => p.Dot(on) * 100f;
        GD.Print($"BODY {_n++} {player.GlobalPosition.Y * 100f:0.00} {Ahead(player.GlobalPosition):0.00} {hips.Origin.Y * 100f:0.00} {Ahead(hips.Origin):0.00} {Mathf.RadToDeg(Mathf.Asin(-hips.Basis.Z.Normalized().Y)):0.0} {head.Origin.Y * 100f:0.00} {Ahead(head.Origin):0.00} {eye.Origin.Y * 100f:0.00} {Ahead(eye.Origin):0.00} {Mathf.RadToDeg(eye.Basis.GetEuler().X):0.0} {(player.Cat.Jumping ? 1 : 0)} {player.Cat.Speed * 100f:0.0}".Replace(',', '.'));
    }
}
