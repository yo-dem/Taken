using Godot;

namespace Taken.Viewer;

/// <summary>A camera that circles a target: drag with the left button to turn, wheel to zoom.</summary>
public partial class OrbitCamera : Camera3D
{
    public Vector3 Target = new(0f, 0.085f, 0f);
    public float Yaw = Mathf.DegToRad(35f);   // around Y, 0 = in front of the cat (on +Z)
    public float Pitch = Mathf.DegToRad(12f); // above the horizon
    public float Distance = 0.75f;

    private bool _dragging;

    public override void _Ready()
    {
        Fov = 30f;
        Near = 0.01f;
        Far = 50f;
        Place();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } b:
                _dragging = b.Pressed;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp, Pressed: true }:
                Distance = Mathf.Max(0.15f, Distance * 0.9f);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelDown, Pressed: true }:
                Distance = Mathf.Min(3f, Distance / 0.9f);
                break;
            case InputEventMouseMotion m when _dragging:
                Yaw -= m.Relative.X * 0.008f;
                Pitch = Mathf.Clamp(Pitch + m.Relative.Y * 0.006f, Mathf.DegToRad(-30f), Mathf.DegToRad(80f));
                break;
            default:
                return;
        }
        Place();
    }

    public void Place()
    {
        var offset = new Vector3(
            Mathf.Sin(Yaw) * Mathf.Cos(Pitch),
            Mathf.Sin(Pitch),
            Mathf.Cos(Yaw) * Mathf.Cos(Pitch)) * Distance;
        Position = Target + offset;
        LookAt(Target, Vector3.Up);
    }
}
