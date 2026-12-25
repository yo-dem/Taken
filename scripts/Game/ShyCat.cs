using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// A frightened cat in a refuge: flat on its belly, its ears down, it follows the kitten with its eyes as it goes by.
/// Come close, and it draws back into the corner and shivers; left alone it creeps out again to look.
/// </summary>
public partial class ShyCat : StaticBody3D
{
    public required CatController Watched;
    public required PaperCat Cat;
    public float Back = 0.09f; // how far back it can draw (metres)

    private const float Sees = 3.2f, Fears = 0.85f, Calm = 1.25f;
    private Vector3 _home;
    private float _drawn; // how far back it is now
    private int _going;   // -1 back, 1 out again, 0 lying there
    private bool _afraid;
    private float _time, _shiver;

    public override void _Ready()
    {
        _home = Position;
        SetMeta(CatController.NoClimb, true);
        AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.045f, Height = 0.17f }, Position = new Vector3(0f, 0.046f, 0.01f), RotationDegrees = new Vector3(90f, 0f, 0f) });
        AddChild(Cat);
        Cat.Transition(CatPose.Standing, Gait.Cower);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        var eyes = GlobalPosition + Vector3.Up * 0.07f;
        var to = Watched.GlobalPosition + Vector3.Up * 0.08f - eyes;
        float far = to.Length();
        bool was = _afraid;
        _afraid = far < (_afraid ? Calm : Fears);
        if (was != _afraid && Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"SHY afraid={_afraid} far={far:0.00}");
        if (far < Sees) (Cat.LookYaw, Cat.LookPitch) = (Mathf.Atan2(to.X, to.Z), Mathf.RadToDeg(Mathf.Atan2(to.Y, new Vector2(to.X, to.Z).Length())));
        else (Cat.LookYaw, Cat.LookPitch) = (GlobalRotation.Y, 0f);

        // Back by the crawl's own steps, and out again: the body goes as fast as its paws carry it.
        int going = _afraid && _drawn < Back - 0.012f ? -1 : !_afraid && _drawn > 0.012f ? 1 : 0;
        if (going != _going)
        {
            Cat.SlowTo(going < 0 ? Gait.CrawlBack : going > 0 ? Gait.Crawl : Gait.Cower, 0.25f);
            _going = going;
        }
        _drawn = Mathf.Clamp(_drawn - Cat.Speed * dt, 0f, Back);
        // Shivering, hardly to be seen, while it is near.
        _shiver = Mathf.MoveToward(_shiver, _afraid ? 1f : 0f, dt * 2f);
        Position = _home - Basis.Z * _drawn;
        Cat.Position = new Vector3(0.0005f * _shiver * Mathf.Sin(_time * 71f), 0f, 0f);
    }
}
