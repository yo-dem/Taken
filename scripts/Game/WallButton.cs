using Godot;

namespace Taken.Game;

/// <summary>
/// A push button on a wall at a cat's height: the paw key near it, and the cat goes up to it and puts a paw to it, once.
/// It blinks orange until then; what it sets going is told by whoever made it (Alley.Motor.cs). Its own z is out of the wall.
/// </summary>
public partial class WallButton : Node3D, IBatted
{
    /// <summary>The part that goes in, its glow, and the light it throws.</summary>
    public required MeshInstance3D Cap;
    public required OmniLight3D Light;
    public System.Action? Pressed;

    public static readonly Color Orange = new(1f, 0.42f, 0.06f), Green = new(0.35f, 0.9f, 0.45f);
    private const float Blink = 1.3f, Goes = 0.007f; // seconds from one blink to the next; how far in it goes (metres)

    private float _t, _in, _out;

    /// <summary>What it set going has got there: it glows green.</summary>
    public bool Done;

    private bool _pressed;

    /// <summary>As if pressed long ago.</summary>
    public void Already() => (_pressed, Done) = (true, true);

    public Vector3 Place => GlobalPosition + GlobalBasis.Z * 0.022f;
    public bool Stands => !_pressed;
    public float Reach(Vector3 way) => 0f;

    public void Hit(Vector3 way, float far)
    {
        if (_pressed) return;
        (_pressed, _in) = (true, 1f);
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print("BUTTON pressed");
        Pressed?.Invoke();
    }

    public override void _Ready() => _out = Cap.Position.Z;

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _t += dt;
        _in = Mathf.MoveToward(_in, 0f, dt * 2.5f);
        Cap.Position = Cap.Position with { Z = _out - Goes * _in };
        // On and off, each a little softly; while it works, quicker; then steady.
        float pace = _pressed ? 0.45f : Blink, at = _t % pace / pace;
        float lit = Done ? 0.6f : Mathf.SmoothStep(0f, 0.12f, at) * (1f - Mathf.SmoothStep(0.5f, 0.68f, at));
        var colour = Done ? Green : Orange;
        ((StandardMaterial3D)Cap.MaterialOverride).AlbedoColor = colour * Mathf.Lerp(0.2f, 1.45f, lit);
        (Light.LightColor, Light.LightEnergy) = (colour, (Done ? 0.4f : 0.75f) * lit);
    }
}
