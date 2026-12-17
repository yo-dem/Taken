using System.Collections.Generic;
using System.Globalization;
using System.Xml;
using Godot;

namespace Taken.Tools;

/// <summary>
/// For comparisons only: a mesh read at run time from a 3MF object file (the XML inside the archive),
/// flat-shaded, Z-up turned to Y-up, resting on the floor, centred, scaled to <c>height</c> metres.
/// Reference models stay outside the project: they are other people's work.
/// </summary>
public static class ReferenceModel
{
    public static MeshInstance3D Load(string path, float height, float turnDegrees)
    {
        var doc = new XmlDocument();
        doc.Load(path);
        var points = new List<Vector3>();
        var triangles = new List<(int, int, int)>();
        foreach (XmlNode node in doc.GetElementsByTagName("vertex"))
        {
            float F(string a) => float.Parse(node.Attributes![a]!.Value, CultureInfo.InvariantCulture);
            points.Add(new Vector3(F("x"), F("z"), -F("y")));
        }
        foreach (XmlNode node in doc.GetElementsByTagName("triangle"))
        {
            int I(string a) => int.Parse(node.Attributes![a]!.Value, CultureInfo.InvariantCulture);
            triangles.Add((I("v1"), I("v2"), I("v3")));
        }

        var min = points[0];
        var max = points[0];
        foreach (var p in points) { min = min.Min(p); max = max.Max(p); }
        float scale = height / (max.Y - min.Y);
        var turn = new Basis(Vector3.Up, Mathf.DegToRad(turnDegrees));
        var centre = new Vector3((min.X + max.X) / 2f, min.Y, (min.Z + max.Z) / 2f);

        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var (a, b, c) in triangles)
        {
            var pa = turn * ((points[a] - centre) * scale);
            var pb = turn * ((points[b] - centre) * scale);
            var pc = turn * ((points[c] - centre) * scale);
            // 3MF winds counter-clockwise seen from outside; Godot's front faces are clockwise.
            var normal = (pb - pa).Cross(pc - pa).Normalized();
            foreach (var p in new[] { pa, pc, pb })
            {
                st.SetNormal(normal);
                st.AddVertex(p);
            }
        }
        GD.Print($"Reference: {points.Count} vertices, {triangles.Count} triangles, size {(max - min) * scale}.");
        return new MeshInstance3D
        {
            Name = "Reference",
            Mesh = st.Commit(),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.93f, 0.92f, 0.9f), Roughness = 0.9f },
        };
    }
}
