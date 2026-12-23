using System.Collections.Generic;
using Godot;
using Taken.Game;

namespace Taken.Pieces;

/// <summary>
/// A piece of a level, dragged into a scene in the editor: it draws itself from its few properties, there
/// as in the game, and again whenever one changes. What it draws is never saved in the scene, only the
/// properties are. Its own space: the front looks along +z, its lower left corner (seen from the front's
/// back, x = 0) is the origin, so on whole metres, and turned by quarters, its edges stay on the grid.
/// </summary>
[Tool]
public abstract partial class Piece : Node3D
{
    private const string BuiltName = "Built";

    /// <summary>Another number, another piece alike: other windows lit, other bills, other wear.</summary>
    [Export(PropertyHint.Range, "0,99,1,or_greater")] public int Variant { get; set { field = value; Redraw(); } }

    /// <summary>In the editor it keeps to the grid, by half metres, as it is dragged.</summary>
    [Export] public bool OnGrid { get; set { field = value; Settle(); } } = true;

    private readonly Dictionary<Color, ShaderMaterial> _plain = [];
    private Node3D _built = null!;
    private bool _asked, _settling;

    /// <summary>Draws the piece, by Box, Pane and the like.</summary>
    protected abstract void Build();

    public override void _Ready()
    {
        if (Engine.IsEditorHint()) SetNotifyTransform(true);
        Rebuild();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationTransformChanged) Settle();
    }

    private void Settle()
    {
        if (!OnGrid || _settling || !Engine.IsEditorHint() || !IsNodeReady()) return;
        var at = new Vector3(Mathf.Snapped(Position.X, 0.5f), Position.Y, Mathf.Snapped(Position.Z, 0.5f));
        if (at.IsEqualApprox(Position)) return;
        _settling = true;
        Position = at;
        _settling = false;
    }

    /// <summary>To be drawn again, once, when all that changes now has changed.</summary>
    protected void Redraw()
    {
        if (_asked || !IsNodeReady()) return;
        _asked = true;
        CallDeferred(MethodName.Rebuild);
    }

    private void Rebuild()
    {
        _asked = false;
        // By name: the editor forgets the fields when the code is compiled again, the nodes stay.
        if (GetNodeOrNull(BuiltName) is { } old)
        {
            RemoveChild(old);
            old.QueueFree();
        }
        _plain.Clear();
        AddChild(_built = new Node3D { Name = BuiltName }, false, InternalMode.Front); // internal: not copied when the piece is duplicated
        Build();
        // In the editor a click on any part must pick the whole piece: it does if the part belongs to it. (Not
        // when the piece itself is the scene being edited: its parts would be saved.)
        if (Engine.IsEditorHint() && GetTree().EditedSceneRoot != this)
            foreach (var part in _built.FindChildren("*", "", true, false)) part.Owner = this;
    }

    /// <summary>
    /// A chance of its own (0 to 1) for each thing, by a name and up to two numbers: so making a house
    /// wider or adding bills leaves the windows it had as they were.
    /// </summary>
    protected float Chance(string what, int i = 0, int j = 0)
    {
        uint h = 2166136261;
        foreach (char c in what) h = (h ^ c) * 16777619;
        foreach (int n in new[] { Variant, i, j }) h = (h ^ (uint)n) * 16777619 + 0x9E3779B9;
        h = (h ^ (h >> 16)) * 0x85EBCA6B;
        h = (h ^ (h >> 13)) * 0xC2B2AE35;
        return (h ^ (h >> 16)) / 4294967296f;
    }

    protected T Pick<T>(T[] from, string what, int i = 0, int j = 0) => from[(int)(Chance(what, i, j) * from.Length)];

    // ---- What pieces are drawn with ----

    /// <summary>Creased card, one material for each colour.</summary>
    protected ShaderMaterial Plain(Color colour)
    {
        if (!_plain.TryGetValue(colour, out var material)) _plain[colour] = material = Night.Paper(colour);
        return material;
    }

    /// <summary>Where lights and what Night draws go.</summary>
    protected Node3D Built => _built;

    /// <summary>A box from its lowest corner, solid only if told to be.</summary>
    protected void Box(Vector3 min, Vector3 size, Material material, bool solid = false)
    {
        var mesh = new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = material, Position = min + size / 2f };
        if (material is ShaderMaterial) mesh.SetInstanceShaderParameter("extent", size / 2f); // its cut edges
        _built.AddChild(mesh);
        if (!solid) return;
        var body = new StaticBody3D { Position = min + size / 2f };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        _built.AddChild(body);
    }

    /// <summary>A flat sheet looking forward, its middle at a point: a window, a bill.</summary>
    protected void Sheet(Vector3 at, Vector2 size, Material material, float tilt = 0f) => _built.AddChild(new MeshInstance3D
    {
        Mesh = new QuadMesh { Size = size },
        MaterialOverride = material,
        Position = at,
        RotationDegrees = new Vector3(0f, 0f, tilt),
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    });
}
