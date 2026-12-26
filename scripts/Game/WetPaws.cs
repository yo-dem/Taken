using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// The prints the cat leaves on dry ground with wet paws: a paw set down in a puddle is wet, and the next two or three steps
/// leave a print, each much fainter than the one before; they dry from their edges in, the faint
/// ones first, all gone in a few minutes. Drawn all at once (scenes/alley/print.gdshader).
/// </summary>
public partial class WetPaws : Node3D
{
    public CatController Player = null!;

    /// <summary>How wet the ground is at a point: 0 dry, 1 in a puddle.</summary>
    public System.Func<Vector3, float> Wet = _ => 0f;

    /// <summary>Told when a paw comes down in water: where, and the time by this clock (see <see cref="Now"/>).</summary>
    public System.Action<Vector3, float>? Splash;

    /// <summary>Seconds since the start, as the water counts them.</summary>
    public float Now { get; private set; }

    private const int Most = 600;             // the oldest give way to the new
    private const float Size = 0.034f;        // metres, the square a print is drawn in
    private const float Keeps = 0.5f;         // of its water, a paw, at each print
    private const float Least = 0.2f;         // with less it leaves none: three prints, then it is dry
    private const float Shortest = 30f, Longest = 180f; // seconds to dry, the faintest and the wettest

    private readonly MultiMesh _prints = new()
    {
        TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
        UseCustomData = true,
        Mesh = new PlaneMesh { Size = new Vector2(Size, Size) },
        InstanceCount = Most,
        VisibleInstanceCount = 0,
    };
    private readonly ShaderMaterial _look = new() { Shader = GD.Load<Shader>("res://scenes/alley/print.gdshader") };
    private readonly float[] _water = new float[4];
    private readonly bool[] _down = new bool[4];
    private readonly Vector3[] _was = new Vector3[4], _last = new Vector3[4];
    private int _made;
    private float _now;

    public override void _Ready()
    {
        ProcessPriority = 1000; // after the cat has posed
        AddChild(new MultiMeshInstance3D
        {
            Multimesh = _prints,
            MaterialOverride = _look,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb = new Aabb(new Vector3(-20f, -1f, -5f), new Vector3(45f, 6f, 35f)),
        });
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        if (dt <= 0f) return;
        Now += dt;
        _now += dt * Shot.Number("dry", 1f); // for checking: dry=<times faster>
        _look.SetShaderParameter("now", _now);
        var ahead = Player.GlobalBasis.Z.Normalized();
        var paws = Player.Cat.PawsNow();
        for (int i = 0; i < 4; i++)
        {
            bool front = i is 1 or 3;
            var at = paws[i].At + ahead * (front ? 0.003f : 0.002f); // the middle of its sole
            float speed = (at - _was[i]).Length() / dt;
            _was[i] = at;
            // Set down: it lies still over the ground, close to it.
            if (speed > 0.15f) { _down[i] = false; continue; }
            if (_down[i]) continue;
            var query = PhysicsRayQueryParameters3D.Create(at + Vector3.Up * 0.03f, at + Vector3.Down * 0.03f, uint.MaxValue ^ CatController.SlopeLayer ^ CatController.StairLayer);
            query.Exclude = [Player.GetRid()];
            var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
            if (hit.Count == 0) continue;
            var floor = (Vector3)hit["position"];
            if (at.Y - floor.Y > 0.016f || ((Vector3)hit["normal"]).Y < 0.95f) continue;
            _down[i] = true;
            if (Wet(floor) > 0.4f)
            {
                _water[i] = 1f;
                Splash?.Invoke(floor, Now);
                continue;
            }
            if (_water[i] < Least || floor.DistanceTo(_last[i]) < 0.012f) continue; // (shifting where it stands: one print)
            if (Whole(floor, ahead)) Print(floor, front, _water[i]); // (over an edge, none: it would hang in the air)
            _last[i] = floor;
            _water[i] *= Keeps;
        }
    }

    /// <summary>Whether the floor goes on level all round a print.</summary>
    private bool Whole(Vector3 at, Vector3 ahead)
    {
        var side = ahead.Cross(Vector3.Up);
        foreach (var off in new[] { ahead, -ahead, side, -side })
        {
            var p = at + off * Size * 0.4f;
            var query = PhysicsRayQueryParameters3D.Create(p + Vector3.Up * 0.01f, p + Vector3.Down * 0.004f, uint.MaxValue ^ CatController.SlopeLayer ^ CatController.StairLayer);
            query.Exclude = [Player.GetRid()];
            if (GetWorld3D().DirectSpaceState.IntersectRay(query).Count == 0) return false;
        }
        return true;
    }

    private void Print(Vector3 at, bool front, float water)
    {
        int k = _made++ % Most;
        // Each a hair higher than the last, so that two never lie in one plane.
        _prints.SetInstanceTransform(k, new Transform3D(Basis.FromEuler(new Vector3(0f, Player.GlobalRotation.Y, 0f)), at + Vector3.Up * (0.0015f + 0.00002f * (k % 40))));
        _prints.SetInstanceCustomData(k, new Color(_now, Mathf.Lerp(Shortest, Longest, water), water, front ? 1f : 0f));
        _prints.VisibleInstanceCount = Mathf.Min(_made, Most);
        if (Shot.Args.ContainsKey("printlog")) GD.Print($"PRINT {_made} paw={(front ? "front" : "hind")} at={at.X:0.000};{at.Y:0.000};{at.Z:0.000} water={water:0.00}");
    }
}
