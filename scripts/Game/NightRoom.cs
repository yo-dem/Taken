using System.Linq;
using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// A light test: the grey test room by night, lit the way a lane in a city at night is (see
/// <see cref="Night"/>). Small coloured lights in the dark, each a pool with shade between (a red sign,
/// warm string lights, a paper lantern, a cold window), haze catching them, a wet floor giving them back,
/// a bright way out at the far end. The room itself (blocks, cat, camera, the drives) is the test room's,
/// untouched: only its sun and flat light are taken away.
/// </summary>
public partial class NightRoom : Node3D
{
    private const int Size = 12; // the test room's, in blocks

    public override void _Ready()
    {
        var room = GD.Load<PackedScene>("res://scenes/test_room.tscn").Instantiate<Node3D>();
        AddChild(room);
        foreach (var node in room.GetChildren().Where(n => n is WorldEnvironment or DirectionalLight3D).ToList()) node.Free();
        var wet = Night.Wet(new Color(0.24f, 0.24f, 0.26f));
        foreach (var body in room.GetChildren().OfType<StaticBody3D>().Where(b => b.Position.Y < 0f))
            foreach (var mesh in body.GetChildren().OfType<MeshInstance3D>())
                mesh.MaterialOverride = wet;
        // For checking: camyaw= campitch= camdist= place the camera (degrees, metres).
        var view = room.GetChildren().OfType<FollowCamera>().First();
        if (Shot.Args.ContainsKey("camyaw")) view.Yaw = Mathf.DegToRad(Shot.Number("camyaw", 180f));
        if (Shot.Args.ContainsKey("campitch")) view.Pitch = Mathf.DegToRad(Shot.Number("campitch", -14f));
        if (Shot.Args.ContainsKey("camdist")) view.Distance = Shot.Number("camdist", 1f);

        AddChild(new WorldEnvironment { Environment = Night.Environment() });
        AddChild(new NightWatch { Player = room.GetChildren().OfType<CatController>().First() });

        // The moon: a faint cold light from above, for the shapes in the dark; no shadow.
        AddChild(new DirectionalLight3D
        {
            Name = "Moon",
            RotationDegrees = new Vector3(-60f, -30f, 0f),
            LightColor = new Color(0.45f, 0.55f, 0.85f),
            LightEnergy = 0.12f,
        });

        // A red sign on the far wall (z = 0 side), high: a glowing panel and the red it throws.
        Night.Panel(this, new Vector3(4.6f, 1.45f, 0.02f), new Vector3(0.9f, 0.28f, 0.04f), new Color(1f, 0.12f, 0.08f), 6f);
        Night.Lamp(this, new Vector3(4.6f, 1.35f, 0.4f), new Color(1f, 0.15f, 0.1f), 4.4f, 4.5f);

        // A cold window on the right wall (x = 12 side): teal, a big soft glow.
        Night.Panel(this, new Vector3(Size - 0.02f, 1.2f, 6.5f), new Vector3(0.04f, 0.7f, 1.1f), new Color(0.3f, 0.95f, 0.9f), 2.5f);
        Night.Lamp(this, new Vector3(Size - 0.5f, 1.2f, 6.5f), new Color(0.3f, 0.9f, 0.85f), 2.4f, 5f);

        // Warm string lights from column to column, sagging: small bulbs, and two lights along them.
        Night.Bulbs(this, new Vector3(2.5f, 2.9f, 8.5f), new Vector3(8.5f, 2.9f, 8.5f), 24, 0.45f);
        Night.Bulbs(this, new Vector3(8.5f, 2.9f, 2.5f), new Vector3(8.5f, 2.9f, 8.5f), 24, 0.45f);
        Night.Lamp(this, new Vector3(5.5f, 2.2f, 8.5f), new Color(1f, 0.62f, 0.3f), 2f, 4.5f);
        Night.Lamp(this, new Vector3(8.5f, 2.2f, 5.5f), new Color(1f, 0.62f, 0.3f), 2f, 4.5f);

        // A paper lantern on the lone block: the one light that casts a shadow, the cat's.
        Night.Lantern(this, new Vector3(9.5f, 1.12f, 5.5f));

        // The way out: the near wall (z = 12 side) bright and cold beyond the haze, drawing the eye.
        Night.Panel(this, new Vector3(6f, 1f, Size - 0.02f), new Vector3(1.6f, 2f, 0.04f), new Color(0.55f, 0.65f, 1f), 0.75f);
        Night.Lamp(this, new Vector3(6f, 1f, Size - 0.8f), new Color(0.55f, 0.65f, 1f), 1.6f, 5f);

        // What the wet floor gives back: the room seen once from the middle, kept.
        AddChild(new ReflectionProbe
        {
            Name = "Reflections",
            Position = new Vector3(Size / 2f, 1.2f, Size / 2f),
            Size = new Vector3(Size + 2f, 4f, Size + 2f),
            BoxProjection = true,
            UpdateMode = ReflectionProbe.UpdateModeEnum.Once,
            Intensity = 0.8f,
        });
    }
}
