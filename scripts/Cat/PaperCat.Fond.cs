using Godot;

namespace Taken.Cat;

/// <summary>
/// Fond of another cat close by it: leaning to it, its cheek rubbed along the other's, up and down, eyes shut, the tail's
/// tip curling over to it. Laid over standing, going or sitting alike; the legs are left where they are.
/// </summary>
public partial class PaperCat
{
    /// <summary>How much of it (0 to 1), and to which side the other is (1 its left, -1 its right, 0 neither: only the eyes).</summary>
    public float Fond, FondSide;

    /// <summary>How hard it rubs (0 only leans, 1 rubs).</summary>
    public float FondRub;

    /// <summary>How far it leans over (1 all it can; below 0 away): whoever brings the two together sees to it that their heads touch, neither in the other.</summary>
    public float FondLean = 0.3f;

    /// <summary>Where in its rubbing it begins (turns), so that two do not go as one.</summary>
    public float FondPhase;

    private float _fond, _fondSide, _fondRub, _fondTime;

    private void Fondle(Quaternion[] extra, float dt)
    {
        float Ease(float at, float to, float rate) => Mathf.MoveToward(Mathf.Lerp(at, to, 1f - Mathf.Exp(-dt * rate)), to, dt * 0.05f);
        _fond = Ease(_fond, Fond, 5f);
        _fondSide = Ease(_fondSide, FondSide, 3.5f);
        _fondRub = Ease(_fondRub, FondRub, 3f);
        if (_fond <= 0f) return;
        _fondTime += dt;
        float s = _fond * _fondSide, turn = (_fondTime * 0.62f + FondPhase) * Mathf.Tau;
        float l = s * FondLean;
        // Down, then up along the other's cheek, the head rolling over as it comes up.
        float up = Mathf.Sin(turn) * _fondRub * _fond, roll = Mathf.Sin(turn - 0.9f) * _fondRub;
        Add(extra, "spine", Euler(0f, 4f * l, -(8f + 1.5f * roll * s) * l));
        Add(extra, "neck", Euler(5f * Mathf.Abs(s) - 5f * up, 9f * l + 4f * roll * s, -11f * l));
        Add(extra, "head", Euler(3f * Mathf.Abs(s) - 11f * up, (5f + 8f * roll) * s, -(12f + 9f * roll) * s));
        for (int k = 1; k < 4; k++) Add(extra, "tail." + k, Euler(0f, 0f, -(_pose == CatPose.Standing ? 9f : 0f) * k * 0.6f * s));
        foreach (var (ear, side) in new[] { ("ear.L", 1f), ("ear.R", -1f) }) Add(extra, ear, Euler(-9f * _fond - 30f * Mathf.Max(0f, side * s), 7f * side * _fond, 0f)); // (the one between the two heads laid back)
    }

    private Vector3[]? _headPoints; // the head's corners, without the ears, against its bone

    /// <summary>How deep two cats' heads are in each other (cm; below 0 how far apart), along the line between them.</summary>
    public static float HeadsIn(PaperCat a, PaperCat b)
    {
        var (to, from) = (a.HeadPlace(), b.HeadPlace());
        var middle = (HeadCentre - HeadRest) * PaperMesh.Cm;
        var way = (from * middle - to * middle).Normalized();
        float far = float.MinValue, near = float.MaxValue;
        foreach (var p in a.HeadPoints()) far = Mathf.Max(far, (to * p).Dot(way));
        foreach (var p in b.HeadPoints()) near = Mathf.Min(near, (from * p).Dot(way));
        return (far - near) / PaperMesh.Cm;
    }

    private Transform3D HeadPlace() => _skeleton.GlobalTransform * _skeleton.GetBoneGlobalPose(B("head"));

    private Vector3[] HeadPoints()
    {
        if (_headPoints is not null) return _headPoints;
        int bone = B("head");
        var into = _skeleton.GetBoneGlobalRest(bone).AffineInverse();
        var found = new System.Collections.Generic.HashSet<Vector3>();
        for (int s = 0; s < _head!.Mesh.GetSurfaceCount(); s++)
        {
            var arrays = ((ArrayMesh)_head.Mesh).SurfaceGetArrays(s);
            var points = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var bones = arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
            for (int i = 0; i < points.Length; i++)
                if (bones[i * (bones.Length / points.Length)] == bone && points[i].DistanceTo(HeadCentre * PaperMesh.Cm) < 0.055f) found.Add((into * points[i]).Snapped(0.0005f));
        }
        return _headPoints = [.. found];
    }

    private float FondShut => Mathf.SmoothStep(0.15f, 0.8f, _fond) * 0.92f;
}
