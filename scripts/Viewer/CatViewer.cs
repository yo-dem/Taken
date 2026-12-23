using Godot;
using Taken.Cat;
using Taken.Tools;

namespace Taken.Viewer;

/// <summary>
/// The kitten alone on black: three lights, an orbiting camera, number keys to change pose.
/// Options for screenshots (after "--"): shot=, frames=, pose=, yaw=, pitch=, dist= (degrees, metres),
/// strip= (so many moments of one step cycle in one picture), phase= (holds the step cycle there).
/// </summary>
public partial class CatViewer : Node3D
{
    private PaperCat _cat = null!;
    private FacePanel? _panel;
    private Label _label = null!;
    // What the number keys show: a pose, the cat going on its legs, or a gesture.
    private static readonly (string Name, CatPose Pose, Gait? Gait, Gesture? Gesture)[] Actions =
    [
        ("In piedi", CatPose.Standing, null, null),
        ("Seduto", CatPose.Sitting, null, null),
        ("Cammina", CatPose.Standing, Gait.Walk, null),
        ("Trotta", CatPose.Standing, Gait.Trot, null),
        ("Corre", CatPose.Standing, Gait.Run, null),
        ("Si stiracchia", CatPose.Standing, null, Gesture.Stretch),
        ("Si lecca", CatPose.Sitting, null, Gesture.Lick),
        ("Si guarda intorno", CatPose.Standing, null, Gesture.LookAround),
        ("Si scrolla", CatPose.Standing, null, Gesture.Shake),
        ("Si lava", CatPose.Sitting, null, Gesture.Wash),
        ("Dorme", CatPose.Curled, null, null),
        ("Striscia", CatPose.Standing, Gait.Crawl, null),
    ];

    private int _pose;
    private bool _slow;
    private OrbitCamera _camera = null!;
    private bool _closeUp;
    private MeshInstance3D _floor = null!;
    private MeshInstance3D _block = null!;
    private ShaderMaterial _tiles = null!;

    private const string TilesCode = """
        shader_type spatial;
        uniform float travelled = 0.0; // metres
        varying vec3 at;
        void vertex() { at = VERTEX; }
        void fragment() {
            vec2 tile = floor(vec2(at.x, at.z + travelled) / 0.04);
            ALBEDO = vec3(0.028, 0.028, 0.036) * (mod(tile.x + tile.y, 2.0) < 0.5 ? 1.0 : 1.7);
            ROUGHNESS = 1.0;
        }
        """;

    public override void _Ready()
    {
        var environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = Colors.Black,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.62f, 0.63f, 0.68f),
            AmbientLightEnergy = 0.4f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
        };
        AddChild(new WorldEnvironment { Environment = environment });

        // Key: soft and warm, from above, front left. It alone casts shadows (the cat on itself).
        AddChild(Light("Key", new Vector3(-38f, -30f, 0f), new Color(1f, 0.96f, 0.9f), 0.95f, shadows: true));
        // Fill: faint and cool, from the right.
        AddChild(Light("Fill", new Vector3(-10f, 70f, 0f), new Color(0.75f, 0.82f, 1f), 0.3f, shadows: false));
        // Rim: from behind, draws the outline of the facets against the black.
        AddChild(Light("Rim", new Vector3(-20f, 165f, 0f), new Color(0.85f, 0.9f, 1f), 0.9f, shadows: false));

        _cat = new PaperCat { Name = "Cat" };
        foreach (var setting in Face.Settings) // <setting>=<number>: tries a value without saving it
            if (Shot.Args.ContainsKey(setting.Key)) _cat.Face[setting.Key] = Shot.Number(setting.Key, setting.Default);
        AddChild(_cat);
        _cat.Idle = !Shot.Args.ContainsKey("still"); // still=1: the bare pose

        // ref=<3MF object file>: a reference model, beside the cat or (refonly=1) instead of it.
        if (Shot.Args.TryGetValue("ref", out var reference))
        {
            var model = ReferenceModel.Load(reference, Shot.Number("refh", 0.17f), Shot.Number("refturn", 0f));
            AddChild(model);
            if (Shot.Args.ContainsKey("refonly")) _cat.Visible = false;
            else model.Position = new Vector3(-0.2f, 0f, 0f);
        }

        // A grey plane at the paws, to see what touches the ground: P shows or hides it (floor=1: shown).
        // Its tiles go by at the paws' own speed, so a planted paw stays on its tile.
        _tiles = new ShaderMaterial { Shader = new Shader { Code = TilesCode } };
        _floor = new MeshInstance3D
        {
            Name = "Floor",
            Mesh = new PlaneMesh { Size = new Vector2(0.6f, 0.6f) },
            MaterialOverride = _tiles,
            Visible = Shot.Args.ContainsKey("floor"),
        };
        AddChild(_floor);

        // The block jumped onto, shown while the cat jumps (the cat stays put: the block and the floor move).
        _block = new MeshInstance3D
        {
            Name = "Block",
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color(0.55f, 0.55f, 0.58f, 0.55f),
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                Roughness = 1f,
            },
            Visible = false,
        };
        AddChild(_block);

        var camera = new OrbitCamera
        {
            Yaw = Mathf.DegToRad(Shot.Number("yaw", 35f)),
            Pitch = Mathf.DegToRad(Shot.Number("pitch", 12f)),
            Distance = Shot.Number("dist", 0.6f),
        };
        AddChild(camera);
        camera.MakeCurrent();
        _camera = camera;

        var hud = new CanvasLayer();
        _label = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            AnchorLeft = 0f, AnchorRight = 1f, AnchorTop = 1f, AnchorBottom = 1f,
            OffsetTop = -40f, OffsetBottom = -16f,
            Modulate = new Color(0.45f, 0.45f, 0.45f),
        };
        _label.AddThemeFontSizeOverride("font_size", 14);
        hud.AddChild(_label);
        if (!Shot.Args.ContainsKey("shot") || Shot.Args.ContainsKey("panel")) hud.AddChild(_panel = new FacePanel(_cat) { Name = "FacePanel", PoseEdited = EditSitting, CurlEdited = EditCurled, TrotEdited = EditTrot, RunEdited = EditRun, LickEdited = EditLick, LeapEdited = EditLeap, JumpEdited = EditJump, AboutEdited = EditAbout, StartOnly = FacePanel.Muzzle });
        AddChild(hud);
        AddChild(new Shot { Name = "Shot", Moment = at => (_cat.HoldPhase, _cat.HoldGesture) = (at, at) });
        if (Shot.Args.ContainsKey("phase")) _cat.HoldPhase = Shot.Number("phase", 0f);

        _pose = Mathf.Clamp((int)Shot.Number("pose", 1f) - 1, 0, Actions.Length - 1);
        if (Shot.Args.ContainsKey("jumpat")) CallDeferred(MethodName.HoldJumpAt);
        CallDeferred(MethodName.ShowPose);
    }

    /// <summary>For checking: the jump held at a moment (seconds from its start).</summary>
    private void HoldJumpAt()
    {
        float up = Shot.Number("jumpup", 0.5f);
        float face = _cat.Face["jumpTakeoff"] * PaperMesh.Cm;
        _cat.Jump(up, up > 0f ? face + 0.1f : 0.3f, 0f, up > 0f ? face : 0.04f);
        _cat.HoldJump = Shot.Number("jumpat", 0f);
    }

    private static DirectionalLight3D Light(string name, Vector3 degrees, Color color, float energy, bool shadows)
    {
        var light = new DirectionalLight3D
        {
            Name = name,
            RotationDegrees = degrees,
            LightColor = color,
            LightEnergy = energy,
            ShadowEnabled = shadows,
        };
        if (shadows)
        {
            light.DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal;
            light.DirectionalShadowMaxDistance = 2f;
            light.ShadowBias = 0.005f;
            light.ShadowNormalBias = 0.4f;
            light.ShadowBlur = 1.5f;
        }
        return light;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            if (key.Keycode == Key.H)
            {
                // H: close on the head, or back to the whole cat.
                _closeUp = !_closeUp;
                _camera.Target = _closeUp ? new Vector3(0f, 0.12f, 0.05f) : new Vector3(0f, 0.085f, 0f);
                _camera.Distance = _closeUp ? 0.32f : 0.6f;
                _camera.Place();
                return;
            }
            if (key.Keycode == Key.M)
            {
                // M: only the nose's and the mouth's sliders (as at the start).
                _panel?.Only(FacePanel.Muzzle);
                if (_panel is not null) _panel.Visible = true;
                return;
            }
            if (key.Keycode == Key.P)
            {
                _floor.Visible = !_floor.Visible;
                return;
            }
            if (key.Keycode == Key.L)
            {
                // L: everything four times slower, to look closely at a step.
                _slow = !_slow;
                Engine.TimeScale = _slow ? 0.25 : 1.0;
                ShowKeys();
                return;
            }
            if (key.Keycode is Key.B or Key.N)
            {
                // B: a jump up onto a block, in place; N: down off one.
                _down = key.Keycode == Key.N;
                JumpInPlace();
                _panel?.Only(FacePanel.Jumping);
                if (_panel is not null) _panel.Visible = true;
                return;
            }
            if (key.Keycode == Key.G)
            {
                // G: an about-turn on the spot; running or trotting, it skids first.
                TurnAbout();
                _panel?.Only(FacePanel.Turning);
                if (_panel is not null) _panel.Visible = true;
                return;
            }
            if (key.Keycode == Key.F)
            {
                // F: only the fur's sliders.
                _panel?.Only(FacePanel.Fur);
                if (_panel is not null) _panel.Visible = true;
                return;
            }
            if (key.Keycode == Key.J)
            {
                // J: a leap, while running.
                _cat.Leap();
                return;
            }
            int n = key.Keycode switch { Key.Key0 => 9, Key.Z => 10, Key.X => 11, _ => (int)key.Keycode - (int)Key.Key1 }; // 1 to 9, 0, Z, X
            if (n >= 0 && n < Actions.Length)
            {
                // Z shows only the curled-up pose's sliders, 2 only the sitting pose's; any other, all of them again.
                string? only = Actions[n].Gesture is not null ? null
                    : Actions[n].Pose == CatPose.Curled ? FacePanel.Curled
                    : Actions[n].Pose == CatPose.Sitting ? FacePanel.Sitting : null;
                _panel?.Only(only);
                if (only is not null && _panel is not null) _panel.Visible = true;
            }
            if (n >= 0 && n < Actions.Length && !(Actions[n].Gesture is not null && _cat.Gesturing))
            {
                _pose = n;
                ShowPose();
            }
        }
    }

    /// <summary>A slider of the trot moved: trot, if not trotting already (the cat follows the sliders by itself).</summary>
    private void EditTrot()
    {
        int trot = System.Array.FindIndex(Actions, a => a.Gait == Gait.Trot);
        if (_pose == trot) return;
        _pose = trot;
        ShowPose();
    }

    /// <summary>A slider of the run moved: the cat runs (it reads the sliders every frame).</summary>
    private void EditRun()
    {
        int run = System.Array.FindIndex(Actions, a => a.Gait == Gait.Run);
        if (_pose == run) return;
        _pose = run;
        ShowPose();
    }

    /// <summary>A slider of the leap moved: the cat runs, and leaps again and again while the sliders move.</summary>
    /// <summary>While the cat jumps up onto a block: the block, and the floor, where the jump has them.</summary>
    private void ShowBlock()
    {
        var (up, face) = _cat.JumpGoal;
        var carry = _cat.JumpCarry;
        // Jumping down, the floor is the one below and the block the one it came down from.
        bool down = up < 0f;
        _floor.Position = new Vector3(0f, _cat.Jumping ? (down ? up : 0f) - carry.Y : 0f, 0f);
        _block.Visible = _cat.Jumping && up != 0f && face >= 0f;
        if (!_block.Visible) return;
        _block.Mesh = new BoxMesh { Size = new Vector3(0.3f, Mathf.Abs(up), 0.6f) };
        _block.Position = new Vector3(0f, up * 0.5f - carry.Y, (down ? face - 0.3f : face + 0.3f) - carry.Z);
    }

    /// <summary>A jump up onto a block half a block high, in place: the cat stays where it is, only its body and legs move.</summary>
    private void JumpInPlace()
    {
        _pose = 0;
        float face = _cat.Face["jumpTakeoff"] * PaperMesh.Cm; // where it would take off from standing
        if (_down) _cat.Jump(-0.5f, 0.3f, 0f, 0.04f); // the edge just ahead of it
        else _cat.Jump(0.5f, face + 0.1f, 0f, face);
        ShowKeys();
    }

    // ----- The about-turn -----

    private float _aboutTuning, _aboutYaw, _aboutSign = 1f;
    private Vector3 _aboutFrom;
    private bool _aboutSlowing; // slowing to a trot, to turn round once slow enough

    /// <summary>Turns the cat round on the spot, the other way each time; going, it slows almost to a stop first.</summary>
    private void TurnAbout()
    {
        if (_cat.Turning) return;
        if (_cat.Speed > 0.24f)
        {
            if (!_aboutSlowing) _cat.SlowTo(Gait.Walk, _cat.Face["aboutBrake"]);
            _aboutSlowing = true;
            return;
        }
        _aboutSlowing = false;
        float coming = _cat.Speed;
        _aboutFrom = _cat.Position;
        _aboutYaw = _cat.Rotation.Y;
        _cat.AboutTurn(Mathf.Pi * _aboutSign, coming);
        _aboutSign = -_aboutSign; // back the way it came, next time
        _pose = 0;
        ShowKeys();
    }

    /// <summary>A slider of the about-turn moved: it turns, and keeps turning while the sliders move.</summary>
    private void EditAbout()
    {
        _aboutTuning = 2.5f;
        if (!_cat.Turning) TurnAbout();
    }

    /// <summary>Carries the cat round its about-turn, where the turn has it.</summary>
    private void CarryAbout(float dt)
    {
        _aboutTuning = Mathf.Max(0f, _aboutTuning - dt);
        if ((_aboutTuning > 0f || _aboutSlowing) && !_cat.Turning) TurnAbout();
        if (!_cat.Turning) return;
        var (yaw, at) = _cat.AboutCarry;
        _cat.Rotation = _cat.Rotation with { Y = _aboutYaw + yaw };
        _cat.Position = _aboutFrom + Basis.FromEuler(new Vector3(0f, _aboutYaw, 0f)) * at;
    }

    private float _jumpTuning;
    private bool _down; // the jump in place is down off a block (N), not up onto one (B)

    /// <summary>A slider of the jump moved: it jumps, and keeps jumping while the sliders move.</summary>
    private void EditJump()
    {
        _jumpTuning = 2.5f;
        if (!_cat.Jumping) JumpInPlace();
    }

    private void EditLeap()
    {
        _pose = System.Array.FindIndex(Actions, a => a.Gait == Gait.Run);
        _cat.TuneLeap();
        ShowKeys();
    }

    /// <summary>A slider of the lick moved: the cat licks, and keeps licking while the sliders move.</summary>
    private void EditLick()
    {
        _pose = System.Array.FindIndex(Actions, a => a.Gesture == Gesture.Lick);
        _playing = true;
        _cat.TuneLick();
        ShowKeys();
    }

    /// <summary>A slider of the sitting pose moved: sit down if not sitting, else follow it at once.</summary>
    private void EditCurled()
    {
        int curled = System.Array.FindIndex(Actions, a => a.Pose == CatPose.Curled);
        if (_pose == curled)
        {
            _cat.RefreshPose();
            return;
        }
        _pose = curled;
        ShowPose();
    }

    private void EditSitting()
    {
        int sitting = System.Array.FindIndex(Actions, a => a.Pose == CatPose.Sitting);
        if (_pose == sitting)
        {
            _cat.RefreshPose();
            return;
        }
        _pose = sitting;
        ShowPose();
    }

    private void ShowPose()
    {
        if (Actions[_pose].Gesture is { } gesture)
        {
            _cat.Play(gesture);
            _playing = true;
        }
        else _cat.Transition(Actions[_pose].Pose, Actions[_pose].Gait);
        if (Shot.Args.ContainsKey("measure")) GD.Print(_cat.Measure());
        if (Shot.Args.ContainsKey("gaits")) GD.Print(_cat.CheckGaits());
        if (Shot.Args.ContainsKey("gestures")) GD.Print(_cat.CheckGestures());
        ShowKeys();
    }

    public override void _Process(double delta)
    {
        CarryAbout((float)delta);
        _jumpTuning = Mathf.Max(0f, _jumpTuning - (float)delta);
        if (_jumpTuning > 0f && !_cat.Jumping) JumpInPlace();
        ShowBlock();
        _tiles.SetShaderParameter("travelled", _cat.Travelled * 0.01f % 0.08f);
        if (_playing && !_cat.Gesturing)
        {
            // The gesture is over: the key of the pose it ended in lights up again.
            _playing = false;
            _pose = System.Array.FindIndex(Actions, a => a.Pose == _cat.CurrentPose && a.Gait is null && a.Gesture is null);
            ShowKeys();
        }
    }

    private bool _playing;

    private void ShowKeys()
    {
        var keys = new System.Text.StringBuilder();
        for (int i = 0; i < Actions.Length; i++)
        {
            if (i > 0) keys.Append("     ");
            string label = i switch { < 9 => $"{i + 1}", 9 => "0", 10 => "Z", _ => "X" };
            keys.Append(i == _pose ? $"[{label}  {Actions[i].Name}]" : $"{label}  {Actions[i].Name}");
        }
        if (Actions[_pose].Gait == Gait.Run) keys.Append("     J  Salta");
        keys.Append("     B  Salta su un blocco     N  Scende     G  Giravolta");
        keys.Append(_slow ? "     [L  Lento]" : "     L  Lento").Append("     P  Pavimento");
        _label.Text = keys.ToString();
    }
}
