using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// The cat in the puddles: a second, smaller picture of the cat alone, seen from under the ground (the view's
/// place mirrored in the water), that the road's paper shows where it is wet. Everything else in the puddles
/// comes from the reflection probe, made once.
/// </summary>
public partial class Alley
{
    private SubViewport? _mirror;
    private Camera3D _under = null!;
    private ShaderMaterial _road = null!;

    private void Mirror()
    {
        if (Shot.Number("mirror", 1f) <= 0f) return;
        _mirror = new SubViewport
        {
            Name = "Mirror",
            TransparentBg = true,
            UseHdr2D = true, // plain light values, as the road's shader wants them
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
            PositionalShadowAtlasSize = 0,
        };
        _under = new Camera3D
        {
            CullMask = Night.CatLayer,
            Near = 0.02f,
            Far = 8f,
            // None of the lane's haze, glow and sky; and more soft light, less blue: from below one sees the
            // cat's shaded side, and its colours must still tell in the dark water.
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.ClearColor,
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.9f, 0.82f, 0.86f),
                AmbientLightEnergy = Shot.Number("mirror", 0.6f),
                ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
                TonemapMode = Godot.Environment.ToneMapper.Linear,
            },
        };
        _mirror.AddChild(_under);
        AddChild(_mirror);
        _under.MakeCurrent();
        _road.SetShaderParameter("cat_mirror", _mirror.GetTexture());
    }

    public override void _EnterTree() => RenderingServer.FramePreDraw += FollowView;
    public override void _ExitTree() => RenderingServer.FramePreDraw -= FollowView;

    /// <summary>Just before each frame is drawn: under the ground, where the view would be mirrored in it.</summary>
    private void FollowView()
    {
        if (_mirror is null || GetViewport().GetCamera3D() is not { } view) return;
        var size = (Vector2I)(GetViewport().GetVisibleRect().Size * 0.5f);
        if (_mirror.Size != size) _mirror.Size = size;
        var at = view.GlobalTransform;
        static Vector3 M(Vector3 v) => new(v.X, -v.Y, v.Z);
        // Mirrored, and turned upside down to stay a camera: the road reads the picture the other way up.
        _under.GlobalTransform = new Transform3D(new Basis(M(at.Basis.X), -M(at.Basis.Y), M(at.Basis.Z)), M(at.Origin));
        _under.Fov = view.Fov;
    }
}
