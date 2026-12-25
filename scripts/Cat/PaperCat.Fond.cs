using Godot;

namespace Taken.Cat;

/// <summary>
/// Fond of another cat close by it: leaning to it, its head bowed to it, rubbed up along it or low against its flank, eyes shut, the
/// tail's tip curling over to it. Whoever brings the two together says what each does and when. Laid over standing, going or sitting alike; the legs are left where they are.
/// </summary>
public partial class PaperCat
{
    /// <summary>How much of it (0 to 1), and to which side the other is (1 its left, -1 its right, 0 neither: only the eyes).</summary>
    public float Fond, FondSide;

    /// <summary>The head bowed (0 to 1); rubbed down (-1) or up (1) along the other; turned to it (0 to 1); brought low, to the other's shoulder (0 to 1).</summary>
    public float FondBow, FondUp, FondTurn, FondLow;

    /// <summary>Its head tipped over to the other and its ears let down to the sides, to be stroked (0 to 1).</summary>
    public float FondOffer;

    /// <summary>How shut its eyes are.</summary>
    public float FondEyes = 1f;

    /// <summary>How far it leans over (1 all it can; below 0 away): whoever brings the two together sees to it that their heads touch, neither in the other.</summary>
    public float FondLean = 0.3f;

    private float _fond, _fondSide, _fondBow, _fondUp, _fondTurn, _fondEyes, _fondOffer, _fondLow;

    private void Fondle(Quaternion[] extra, float dt)
    {
        float Ease(float at, float to, float rate) => Mathf.MoveToward(Mathf.Lerp(at, to, 1f - Mathf.Exp(-dt * rate)), to, dt * 0.05f);
        _fond = Ease(_fond, Fond, 5f);
        _fondSide = Ease(_fondSide, FondSide, 3.5f);
        (_fondBow, _fondUp, _fondTurn, _fondEyes) = (Ease(_fondBow, FondBow, 8f), Ease(_fondUp, FondUp, 5f), Ease(_fondTurn, FondTurn, 4f), Ease(_fondEyes, FondEyes, 4f));
        (_fondOffer, _fondLow) = (Ease(_fondOffer, FondOffer, 4f), Ease(_fondLow, FondLow, 4f));
        if (_fond <= 0f) return;
        float s = _fond * _fondSide, l = s * FondLean, bow = _fond * _fondBow, up = _fond * _fondUp, turn = s * _fondTurn, low = _fond * _fondLow;
        Add(extra, "spine", Euler(4f * bow + 23f * low, 4f * l + 9f * turn, -8f * l));
        Add(extra, "neck", Euler(4f * Mathf.Abs(s) + 13f * bow * (1f - 1.6f * _fondTurn) - 5f * up + 30f * low, 9f * l + 24f * turn, -11f * l));
        Add(extra, "head", Euler(3f * Mathf.Abs(s) + 17f * bow - 11f * up - 36f * low, (5f + 7f * _fondUp) * s + 50f * turn, -(11f + 8f * _fondUp + 17f * _fondOffer) * s * (1f - 0.8f * _fondTurn)));
        for (int k = 1; k < 4; k++) Add(extra, "tail." + k, Euler(0f, 0f, -(_pose == CatPose.Standing ? 9f : 0f) * k * 0.6f * s));
        // The ears back, the one between the two heads more; being stroked, both let down, the outer to its side, as in creeping, the inner back, out of the other's face.
        float down = _fond * _fondOffer;
        foreach (var (ear, side) in new[] { ("ear.L", 1f), ("ear.R", -1f) })
            Add(extra, ear, Euler((-9f * _fond - 14f * Mathf.Max(0f, side * s)) - 36f * down * Mathf.Max(0f, side * s), 7f * side * _fond, -side * down * (side * s > 0f ? 14f : 38f)));
    }

    private const float Flank = 3.1f; // how far out its flank is, sitting (cm)

    /// <summary>How deep one cat's head, low beside another that sits, is in its flank (cm; below 0 how far off).</summary>
    public static float HeadInFlank(PaperCat a, PaperCat b)
    {
        var to = b.GlobalTransform.AffineInverse() * a.HeadPlace();
        float side = Mathf.Sign((to * ((HeadCentre - HeadRest) * PaperMesh.Cm)).X), near = float.MaxValue;
        foreach (var p in a.HeadPoints())
            if (to * p is { } at && at.Y < 0.085f) near = Mathf.Min(near, at.X * side);
        return Flank - near / PaperMesh.Cm;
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

    /// <summary>The top of its head, in the world.</summary>
    public Vector3 Crown => HeadPlace() * ((HeadCentre - HeadRest + new Vector3(0f, 3.4f, 0f)) * PaperMesh.Cm);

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

    /// <summary>How far the ears sink into the crown as they come down (cm), or their inner corners would lift off it.</summary>
    private float FondEars => _fond * Mathf.Lerp(0.5f, 1.1f, _fondOffer);

    private float FondShut => Mathf.SmoothStep(0.15f, 0.8f, _fond) * 0.92f * _fondEyes;
}
