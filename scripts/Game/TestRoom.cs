using System.Collections.Generic;
using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// A grey room to try the cat in: a floor of 1 m blocks, walls round it, and a few blocks, columns
/// and a low wall to go round. Built in code from boxes, each with its collision, on the 1 m grid.
/// </summary>
public partial class TestRoom : Node3D
{
    private const int Size = 12; // blocks a side

    // Blocks inside the room: (x, z) of the corner on the grid, how high in blocks.
    private static readonly (int X, int Z, int High)[] Blocks =
    [
        (3, 3, 1), (4, 3, 1), (3, 4, 2),          // a corner of fallen blocks
        (8, 2, 3), (8, 8, 3), (2, 8, 3),          // columns
        (6, 9, 1), (7, 9, 1), (8, 9, 1),          // a low wall
        (9, 5, 1),
    ];

    // Half blocks, the highest a kitten jumps onto: (x, z) and the level they lie on (in blocks). Steps
    // up onto the blocks: before the lone block, up the corner of fallen blocks to its top, before the
    // low wall.
    private static readonly (int X, int Z, int Level)[] HalfBlocks =
    [
        (9, 4, 0),
        (5, 3, 0), (3, 3, 1),
        (5, 9, 0),
    ];

    private Label _hint = null!;
    private CatController _player = null!;

    public override void _Ready()
    {
        var environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.07f, 0.07f, 0.09f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.6f, 0.62f, 0.7f),
            AmbientLightEnergy = 0.45f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
            FogEnabled = true,
            FogLightColor = new Color(0.12f, 0.12f, 0.15f),
            FogDensity = 0.03f,
        };
        AddChild(new WorldEnvironment { Environment = environment });
        var sun = new DirectionalLight3D
        {
            Name = "Sun",
            RotationDegrees = new Vector3(-50f, 150f, 0f),
            LightColor = new Color(1f, 0.95f, 0.88f),
            LightEnergy = 1.0f,
            ShadowEnabled = true,
            // Shadows only near the camera, fine enough for a kitten 17 cm tall.
            DirectionalShadowMaxDistance = 5f,
            ShadowNormalBias = 1.5f,
            ShadowBlur = 1.5f,
        };
        AddChild(sun);

        // Floor, walls and blocks: each block a box of its own, two greys like a chessboard.
        var light = Grey(0.55f);
        var dark = Grey(0.47f);
        for (int x = 0; x < Size; x++)
            for (int z = 0; z < Size; z++)
                Block(x, -1, z, (x + z) % 2 == 0 ? light : dark);
        var wall = Grey(0.38f);
        for (int i = -1; i <= Size; i++)
            for (int y = 0; y < 2; y++)
            {
                Block(i, y, -1, wall);
                Block(i, y, Size, wall);
                if (i >= 0 && i < Size) { Block(-1, y, i, wall); Block(Size, y, i, wall); }
            }
        var stone = Grey(0.62f);
        foreach (var (x, z, high) in Blocks)
            for (int y = 0; y < high; y++) Block(x, y, z, stone);
        foreach (var (x, z, level) in HalfBlocks) HalfBlock(x, level, z, stone);

        _player = new CatController { Name = "Player", Position = new Vector3(Size / 2f, 0f, Size / 2f) };
        if (Shot.Args.ContainsKey("drive")) _player.IdleSeed = 7; // the same idle choices every run
        if (Shot.Args.TryGetValue("idleseed", out var idleSeed)) _player.IdleSeed = ulong.Parse(idleSeed);
        AddChild(_player);
        var view = new FollowCamera { Name = "View", Target = _player, Yaw = Mathf.Pi, Intro = !Shot.Args.ContainsKey("drive") };
        AddChild(view);
        _view = view;
        view.Ignore(_player);
        _player.View = view;

        var hud = new CanvasLayer();
        _hint = new Label
        {
            Text = "WASD, tasto destro / levetta: corre    Shift: trotta, e si ferma sui bordi    Spazio (A): salta su un mezzo blocco, o mentre corre    C (B): si siede    E (X): zampata\n"
                + "Clic: prendi il mouse per girare la visuale    Esc: lascia il mouse    Rotella: vicino / lontano",
            Position = new Vector2(16f, 12f),
            Modulate = new Color(0.75f, 0.75f, 0.75f),
        };
        _hint.AddThemeFontSizeOverride("font_size", 14);
        hud.AddChild(_hint);
        AddChild(hud);

        // For checking from the command line: shot= saves a frame, drive= moves the cat by a script.
        if (Shot.Args.ContainsKey("shot")) AddChild(new Shot { Name = "Shot" });
        if (Shot.Args.ContainsKey("drive")) _player.Driver = Drive;
        if (Shot.Args.TryGetValue("drive", out var drive) && drive == "jump")
        {
            // Square to the half block before the lone block, its face 0.7 m ahead; the controls read
            // without the camera.
            _player.Position = new Vector3(9.5f, 0f, 3.3f);
            _player.Driver = Shot.Args.ContainsKey("edgeback") ? EdgeBackDrive : JumpDrive;
            _player.View = null;
            view.Yaw = Mathf.DegToRad(Shot.Number("camyaw", 180f));
            view.Distance = Shot.Number("camdist", 1f);
        }
        if (Shot.Args.TryGetValue("drive", out var at) && at is "wall" or "walltrot")
        {
            // Running (or trotting) at the half block without Space: it stops short of it; then Space.
            _player.Position = new Vector3(9.5f, 0f, 1.5f);
            int gait = at == "wall" ? 3 : 2;
            _player.Driver = t => t < 1f ? (Vector2.Zero, 0, false) : (new Vector2(0f, 1f), gait, t > 6f && t < 6.05f);
            _player.View = null;
            view.Yaw = Mathf.DegToRad(Shot.Number("camyaw", 180f));
            view.Distance = Shot.Number("camdist", 1f);
        }
        if (Shot.Args.TryGetValue("drive", out var wake) && wake == "start")
        {
            // Left alone until startat= seconds (the idle under way), then off running: it gets going on
            // its legs, never sliding off before they move.
            float startAt = Shot.Number("startat", 12f);
            _player.Position = new Vector3(11f, 0f, 1.5f);
            _player.Driver = t => t < startAt ? (Vector2.Zero, 0, false) : (new Vector2(0f, 1f), 3, false);
            _player.View = null;
        }
        if (Shot.Args.TryGetValue("drive", out var halt) && halt is "stop" or "back")
        {
            // Running along the free strip by the east wall, then the controls let go (stop: it runs on
            // a little, slowing to a stop), or pulled back (back: it slows, turns round, and is off again).
            _player.Position = new Vector3(11f, 0f, 1.5f);
            bool back = halt == "back";
            _player.Driver = t => t switch
            {
                < 1f => (Vector2.Zero, 0, false),
                < 3f => (new Vector2(0f, 1f), 3, false),
                _ => back && t < 7f ? (new Vector2(0f, -1f), 3, false) : (Vector2.Zero, 0, false),
            };
            _player.View = null;
            view.Yaw = Mathf.DegToRad(Shot.Number("camyaw", 90f));
            view.Distance = Shot.Number("camdist", 1.2f);
        }
        if (Shot.Args.ContainsKey("pawlog")) AddChild(new PawLog(_player));
        if (Shot.Args.TryGetValue("drive", out var round) && round == "about")
        {
            // About-turns along the free strip by the east wall: running, back (it skids round); a stop;
            // trotting off the other way (round from standing); back again at a trot.
            _player.Position = new Vector3(11f, 0f, 1.5f);
            _player.Driver = t => t switch
            {
                < 1f => (Vector2.Zero, 0, false),
                < 3f => (new Vector2(0f, 1f), t > Shot.Number("slowat", 99f) ? 1 : (int)Shot.Number("gait", 3f), false),
                < 4.5f => (new Vector2(0f, -1f), 3, false),
                < 6f => (Vector2.Zero, 0, false),
                < 7f => (new Vector2(0f, 1f), 2, false),
                < 8.5f => (new Vector2(0f, -1f), 2, false),
                _ => (Vector2.Zero, 0, false),
            };
            _player.View = null;
            view.Yaw = Mathf.DegToRad(Shot.Number("camyaw", 90f));
            view.Distance = Shot.Number("camdist", 1.2f);
            view.Pitch = Mathf.DegToRad(Shot.Number("campitch", -14f));
        }
        if (Shot.Args.TryGetValue("drive", out var run) && run == "jumprun")
        {
            // Running at the half block and the lone block behind it, Space held: up both, on running, and down the far side in its stride.
            _player.Position = new Vector3(9.5f, 0f, 1.5f);
            float spaceTo = Shot.Number("spaceto", 8f), spaceAt = Shot.Number("spaceat", -1f); // Space held until; pressed again at
            _player.Driver = t => t < 1f ? (Vector2.Zero, 0, false) : (new Vector2(0f, 1f), (int)Shot.Number("gait", 3f), t < spaceTo || (t > spaceAt && t < spaceAt + 0.05f));
            _player.View = null;
            view.Yaw = Mathf.DegToRad(Shot.Number("camyaw", 180f));
            view.Distance = Shot.Number("camdist", 1f);
        }
        if (Shot.Args.TryGetValue("drive", out var sit) && sit == "sit")
        {
            // The sit key: up from sitting, a run, sit pressed while running with forward still held (it
            // slows, sits, and stays sat until forward is let go of), off again, stops, sits from standing.
            float[] presses = { 0.5f, 3f, 11f };
            int pressed = 0;
            _player.Driver = t =>
            {
                if (pressed < presses.Length && t >= presses[pressed]) { pressed++; _player.Sit(); }
                bool forward = t is > 1.5f and < 6f || t is > 7.5f and < 9f;
                return (forward ? new Vector2(0f, 1f) : Vector2.Zero, forward ? 3 : 0, false);
            };
        }
        if (Shot.Args.ContainsKey("drive")) _hint.Visible = false;
    }

    private FollowCamera _view = null!;

    // Walks off, runs, leaps, runs a curve, trots, goes round in circles, stops; then the camera
    // looks a little aside and far round: the head follows it, the body stays. Then it is left alone
    // for two and a half minutes (the idle: looks round, sits, washes, looks round, curls up and sleeps) and woken.
    private (Vector2, int, bool) Drive(float t)
    {
        if (t > 22f) _view.Yaw = Mathf.Pi + Mathf.DegToRad(t switch { < 24f => 0f, < 26f => (t - 24f) * 30f, < 29f => 60f + (t - 26f) * 30f, _ => 150f });
        return t switch
        {
            < 1f => (Vector2.Zero, 0, false),
            < 4f => (new Vector2(0f, 1f), 1, false),
            < 7f => (new Vector2(0f, 1f), 3, t is > 6f and < 6.05f),
            < 10f => (new Vector2(0.7f, 0.7f).Normalized(), 3, false),
            < 12f => (new Vector2(0.7f, 0.7f).Normalized(), 2, false),
            < 17f => (new Vector2(Mathf.Sin(t * 1.2f), Mathf.Cos(t * 1.2f)), 1, false), // round and round, walking
            < 22f => (new Vector2(Mathf.Sin(t * 1.5f), Mathf.Cos(t * 1.5f)), 3, false), // and running
            < 175f => (Vector2.Zero, 0, false), // left alone: the idle, down to sleep
            < 178f => (new Vector2(0f, 1f), 3, false), // woken up, off it runs
            _ => (Vector2.Zero, 0, false),
        };
    }

    // Up onto the half block from standing, 0.7 m off: it walks up close, then jumps; from it up onto
    // the lone block. On to its far edge, a stop, pushing on: down, a whole block. Back at a trot toward
    // the lone block, Space held: too high, it does not jump.
    private static (Vector2, int, bool) JumpDrive(float t) => t switch
    {
        < 1f => (Vector2.Zero, 0, false),
        < 1.05f => (Vector2.Zero, 0, true),             // up onto the half block, from standing
        < 6f => (Vector2.Zero, 0, false),
        < 6.05f => (Vector2.Zero, 0, true),             // up onto the lone block
        < 11f => (Vector2.Zero, 0, false),
        < 14.5f => (new Vector2(0f, 1f), 3, false),     // to the far edge: it stops there; pushing on, down
        < 16f => (Vector2.Zero, 0, false),
        < 17f => (new Vector2(0f, 1f), 3, false),       // away a little,
        < 18f => (new Vector2(0f, -1f), 2, false),      // then back at a trot,
        < 20f => (new Vector2(0f, -1f), 2, true),       // Space: too high, no jump
        _ => (Vector2.Zero, 0, false),
    };

    // As the jump drive up onto the lone block and to its far edge; there, after standing a while
    // (edgeback=<s>; 0: at once), back the way it came.
    private static (Vector2, int, bool) EdgeBackDrive(float t)
    {
        float wait = Shot.Number("edgeback", 0f), back = 12.5f + wait;
        return t < 12.5f ? JumpDrive(t) : t < back ? (Vector2.Zero, 0, false) : t < back + 2.5f ? (new Vector2(0f, -1f), 3, false) : (Vector2.Zero, 0, false);
    }

    private static StandardMaterial3D Grey(float v) => new()
    {
        AlbedoColor = new Color(v, v, v * 1.03f),
        Roughness = 1f,
    };

    private static readonly Dictionary<Material, BoxMesh> Meshes = [];
    private static readonly Dictionary<Material, BoxMesh> HalfMeshes = [];

    /// <summary>A block half as high, lying on a level (blocks up).</summary>
    private void HalfBlock(int x, int level, int z, StandardMaterial3D material)
    {
        var size = new Vector3(1f, 0.5f, 1f);
        if (!HalfMeshes.TryGetValue(material, out var mesh))
            HalfMeshes[material] = mesh = new BoxMesh { Size = size, Material = material };
        var body = new StaticBody3D { Position = new Vector3(x + 0.5f, level + 0.25f, z + 0.5f) };
        body.AddChild(new MeshInstance3D { Mesh = mesh });
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        AddChild(body);
    }

    private void Block(int x, int y, int z, StandardMaterial3D material)
    {
        if (!Meshes.TryGetValue(material, out var mesh))
            Meshes[material] = mesh = new BoxMesh { Size = Vector3.One, Material = material };
        var body = new StaticBody3D { Position = new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) };
        body.AddChild(new MeshInstance3D { Mesh = mesh });
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = Vector3.One } });
        AddChild(body);
    }
}
