using Godot;
using Taken.Game;
using Taken.Tools;

namespace Taken.Pieces;

/// <summary>
/// The root of a level made in the editor: the night (sky, moon, haze) and the ground, seen there too, and
/// in the game the cat, set down at the child Marker3D "Start" looking the way its blue arrow (z) points.
/// </summary>
[Tool]
public partial class Stage : Node3D
{
    /// <summary>The ground, from its middle at the origin.</summary>
    [Export(PropertyHint.Range, "4,100,2,suffix:m")] public int GroundSize { get; set { field = value; if (IsNodeReady()) Ground(); } } = 40;

    /// <summary>In the editor only: more light, to see what one is doing. The game stays dark.</summary>
    [Export] public bool WorkLight { get; set { field = value; if (IsNodeReady()) Light(); } } = true;

    /// <summary>How strong the moon is, in the game: the lane, full of lamps, has 0.15; with few of them more is needed.</summary>
    [Export(PropertyHint.Range, "0,2,0.05")] public float Moonlight { get; set { field = value; if (IsNodeReady()) Light(); } } = 0.8f;

    private const string GroundName = "Ground", SkyName = "Night";

    public override void _Ready()
    {
        Light();
        Ground();
        if (!Engine.IsEditorHint()) Play();
    }

    private void Fresh(string name, Node3D node)
    {
        if (GetNodeOrNull(name) is { } old)
        {
            RemoveChild(old);
            old.QueueFree();
        }
        node.Name = name;
        AddChild(node, false, InternalMode.Front);
    }

    private void Light()
    {
        bool work = WorkLight && Engine.IsEditorHint();
        var environment = Night.Environment();
        environment.BackgroundMode = Godot.Environment.BGMode.Sky;
        environment.Sky = Night.Sky();
        environment.AdjustmentSaturation = Shot.Number("sat", 0.8f);
        if (work)
        {
            environment.AmbientLightColor = new Color(0.75f, 0.8f, 1f);
            environment.AmbientLightEnergy = 0.7f;
            environment.FogEnabled = environment.VolumetricFogEnabled = false;
        }
        var night = new Node3D();
        night.AddChild(new WorldEnvironment { Environment = environment });
        night.AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-65f, -20f, 0f),
            LightColor = work ? new Color(0.9f, 0.93f, 1f) : new Color(0.45f, 0.55f, 0.85f),
            LightEnergy = work ? 0.8f : Moonlight,
        });
        Fresh(SkyName, night);
    }

    private void Ground()
    {
        var size = new Vector3(GroundSize, 1f, GroundSize);
        var body = new StaticBody3D { Position = new Vector3(0f, -0.5f, 0f) };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        body.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = size },
            MaterialOverride = Night.Rough(new Color(0.21f, 0.21f, 0.23f), 1.1f, 0.7f, 4f, 0.3f, 0.003f, 0f, 0.92f),
        });
        Fresh(GroundName, body);
    }

    private void Play()
    {
        var start = GetNodeOrNull<Node3D>("Start");
        float way = start?.Rotation.Y ?? 0f;
        bool checking = Shot.Args.ContainsKey("shot") || Shot.Args.ContainsKey("drive");
        var player = new CatController { Name = "Player", Position = start?.Position ?? Vector3.Zero, Rotation = new Vector3(0f, way, 0f) };
        AddChild(player);
        var view = new FollowCamera { Name = "View", Target = player, Yaw = Mathf.Pi + way, Intro = !checking };
        AddChild(view);
        view.Ignore(player);
        player.View = view;
        AddChild(new NightWatch { Player = player });

        // For checking: camyaw= (from behind the cat) campitch= camdist= place the camera; drive=1 runs straight on; shot= saves a frame.
        if (Shot.Args.ContainsKey("camyaw")) view.Yaw += Mathf.DegToRad(Shot.Number("camyaw", 0f));
        if (Shot.Args.ContainsKey("campitch")) view.Pitch = Mathf.DegToRad(Shot.Number("campitch", -14f));
        if (Shot.Args.ContainsKey("camdist")) view.Distance = Shot.Number("camdist", 1f);
        if (Shot.Args.TryGetValue("eye", out var eye)) // eye=x,y,z,yaw,pitch: a camera there
        {
            var e = System.Array.ConvertAll(eye.Split(','), v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture));
            AddChild(new Camera3D { Fov = 55f, Current = true, Position = new Vector3(e[0], e[1], e[2]), RotationDegrees = new Vector3(e[4], e[3], 0f) });
        }
        if (Shot.Args.ContainsKey("drive")) player.Driver = t => t < 1f ? (Vector2.Zero, 0, false) : (new Vector2(0f, 1f), 3, false);
        if (Shot.Args.ContainsKey("pawlog")) AddChild(new PawLog(player));
        if (Shot.Args.ContainsKey("shot")) AddChild(new Shot { Name = "Shot" });
    }
}
