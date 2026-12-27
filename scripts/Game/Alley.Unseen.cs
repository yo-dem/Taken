using System.Collections.Generic;
using Godot;
using Taken.Tools;

namespace Taken.Game;

public partial class Alley
{
    /// <summary>
    /// For checking: drive=under (n=<which> gait=; out=1 begins inside, facing each way: STAYS, none): walked in under each thing one can go under, then back out: IN how near it came to where it was to go, OUT
    /// how far it got away again (HELD: it did not); then up onto the cellar's table from its front: ON or NOJUMP.
    /// </summary>
    private void GoUnder()
    {
        _player.View = null;
        const float F = CellarFloor + 0.005f, Each = 7f;
        (string What, Node3D Space, Vector3 From, Vector3 To)[] all =
        [
            ("table", _first, new(2.48f, F, -1.75f), new(2.48f, F, -1f)), ("table aslant", _first, new(1.95f, F, -1.75f), new(2.5f, F, -1.05f)), ("along the table", _first, new(2.75f, F, -1.6f), new(3.3f, F, -1.22f)),
            ("press", _first, new(2.05f, F, -1.9f), new(2.05f, F, -1.2f)), ("behind the press", _first, new(1.55f, F, -1.8f), new(2.05f, F, -0.9f)), ("ladder", _first, new(1.53f, F, -1.8f), new(1.53f, F, -0.95f)),
            ("rack", _first, new(0f, F, -2.35f), new(-0.55f, F, -2.35f)), ("rack aslant", _first, new(-0.2f, F, -1.6f), new(-0.55f, F, -2.5f)),
            ("by the hearth", _first, new(0.4f, F, -4.3f), new(-0.55f, F, -4.3f)), ("past the hearth", _first, new(0.4f, F, -5.1f), new(-0.55f, F, -5.4f)), ("casks", _first, new(1.55f, F, -5f), new(1.55f, F, -5.68f)), ("jug", _first, new(1.9f, F, -5f), new(1.9f, F, -5.68f)),
            ("bench", _end, new(2f, F, -1.9f), new(2f, F, -0.95f)), ("bench, far in", _end, new(1.75f, F, -1.8f), new(2.3f, F, -0.9f)), ("scooter", _end, new(2.45f, F, -2.47f), new(3.18f, F, -2.47f)), ("behind the scooter", _end, new(2.5f, F, -3.42f), new(3.2f, F, -3.3f)),
            ("telescope", _first, new(0.75f, RoofHigh + 0.005f, -5.45f), new(0.6f, RoofHigh + 0.005f, -5.98f)), ("lemon", _first, new(0.15f, RoofHigh + 0.005f, -5.75f), new(-0.35f, RoofHigh + 0.005f, -5.73f)), ("onto the table", _first, new(2.9f, F, -1.75f), new(2.9f, 0.545f, -1.1f)),
        ];
        int from = (int)Shot.Number("n", 0f), shown = -1, gait = (int)Shot.Number("gait", 2f);
        float near = 9f, high = 0f;
        if (Shot.Args.ContainsKey("out"))
        {
            // Set down inside, facing any of eight ways, and steered straight out: STAYS (none) if it is not away after each= seconds (4).
            _player.Driver = t =>
            {
                float secs = Shot.Number("each", 4f);
                int k = (int)(t / secs), n = from + k / 8;
                if (n >= all.Length - 1) return (Vector2.Zero, 0, false);
                Vector3 a = all[n].Space.ToGlobal(all[n].From), b = all[n].Space.ToGlobal(all[n].To), at = _player.GlobalPosition;
                if (k != shown)
                {
                    if (shown >= 0 && high < 0.4f) GD.Print($"STAYS {all[from + shown / 8].What} facing={shown % 8 * 45} away={high:0.00} at={all[from + shown / 8].Space.ToLocal(at):0.00}");
                    if (k % 8 == 0) GD.Print($"UNDER {all[n].What}");
                    (shown, high) = (k, 0f);
                    (_player.Position, _player.Velocity, _player.Rotation) = (b, Vector3.Zero, new Vector3(0f, k % 8 * Mathf.Pi / 4f, 0f));
                    return (Vector2.Zero, 0, false);
                }
                high = Mathf.Max(high, new Vector2(at.X - b.X, at.Z - b.Z).Length());
                var home = a - at;
                bool rests = t % secs < 0.3f || new Vector2(home.X, home.Z).Length() < 0.1f;
                return rests ? (Vector2.Zero, 0, false) : (new Vector2(-home.X, home.Z).Normalized(), gait, false);
            };
            return;
        }
        bool only = Shot.Args.ContainsKey("n");
        _player.Driver = t =>
        {
            int n = from + (only ? 0 : (int)(t / Each));
            if (n >= all.Length) return (Vector2.Zero, 0, false);
            var (what, space, start, to) = all[n];
            float into = only ? t : t % Each;
            Vector3 a = space.ToGlobal(start), b = space.ToGlobal(to), at = _player.GlobalPosition;
            if (n != shown)
            {
                (shown, near, high) = (n, 9f, 0f);
                (_player.Position, _player.Velocity, _player.Rotation) = (a, Vector3.Zero, new Vector3(0f, Mathf.Atan2(b.X - a.X, b.Z - a.Z), 0f));
                return (Vector2.Zero, 0, false);
            }
            bool jump = what.StartsWith("onto");
            float far = new Vector2(b.X - at.X, b.Z - at.Z).Length();
            near = Mathf.Min(near, far);
            high = Mathf.Max(high, at.Y);
            if (into > Each - 0.1f && into < Each - 0.08f) GD.Print(jump ? $"UNDER {what}: {(high > 0.5f ? "ON" : "NOJUMP")}" : $"UNDER {what}: IN {near:0.00} {(far > 0.45f ? "OUT" : "HELD")} at={space.ToLocal(at):0.00}");
            if (into < 0.4f || (into < 3.4f && far < 0.06f) || into > 6.6f) return (Vector2.Zero, 0, false);
            var goal = into < 3.4f || jump ? b : a;
            var way = (goal - at) with { Y = 0f };
            return (jump && high > 0.5f || way.Length() < 0.1f ? Vector2.Zero : new Vector2(-way.X, way.Z).Normalized(), gait, jump && into is > 1f and < 3f && into % 0.3f < 0.02f);
        };
    }

    /// <summary>
    /// For checking (`unseen=cellar|roof|garage|lane`): a map of the floor, a ball of wool set down every 4 cm. '.' free, '#' barred by something
    /// seen, 'o' barred with nothing to be seen within 3 cm (or deep inside a thing: only its rim matters), '~' in something seen that does not bar it.
    /// </summary>
    private void PrintUnseen(string where)
    {
        const float Cell = 0.04f, R = Wool.Radius, Near = R + 0.03f;
        var (space, min, max, floor) = where switch
        {
            "roof" => (_first, new Vector2(CellarLeft, CellarBack), new Vector2(CellarRight, CellarFront), RoofHigh),
            "garage" => (_end, new Vector2(RoomLeft, RoomBack), new Vector2(RoomRight, -0.6f), 0.012f),
            "lane" => (_first, new Vector2(0f, -0.5f), new Vector2(3f, 14f), 0f),
            _ => (_first, new Vector2(CellarLeft, CellarBack), new Vector2(CellarRight, CellarFront), CellarFloor),
        };
        int wide = (int)((max.X - min.X) / Cell), deep = (int)((max.Y - min.Y) / Cell);
        var into = space.GlobalTransform.AffineInverse();
        // The triangles as high up as the ball, each in all the cells it is near.
        var near = new List<Vector3[]>[wide, deep];
        foreach (var node in FindChildren("*", "MeshInstance3D", true, false))
        {
            if (node is not MeshInstance3D { Mesh: not null } mesh || _player.IsAncestorOf(mesh) || _wools.Exists(w => w.IsAncestorOf(mesh))) continue;
            var to = into * mesh.GlobalTransform;
            var box = to * mesh.GetAabb();
            if (box.End.Y < floor + 0.012f || box.Position.Y > floor + 2f * R || box.End.X < min.X || box.Position.X > max.X || box.End.Z < min.Y || box.Position.Z > max.Y) continue;
            var faces = mesh.Mesh.GetFaces();
            for (int i = 0; i + 2 < faces.Length; i += 3)
            {
                Vector3 a = to * faces[i], b = to * faces[i + 1], c = to * faces[i + 2];
                if (Mathf.Max(a.Y, Mathf.Max(b.Y, c.Y)) < floor + 0.012f || Mathf.Min(a.Y, Mathf.Min(b.Y, c.Y)) > floor + 2f * R) continue;
                int x0 = Mathf.Max(0, (int)((Mathf.Min(a.X, Mathf.Min(b.X, c.X)) - Near - min.X) / Cell)), x1 = Mathf.Min(wide - 1, (int)((Mathf.Max(a.X, Mathf.Max(b.X, c.X)) + Near - min.X) / Cell));
                int z0 = Mathf.Max(0, (int)((Mathf.Min(a.Z, Mathf.Min(b.Z, c.Z)) - Near - min.Y) / Cell)), z1 = Mathf.Min(deep - 1, (int)((Mathf.Max(a.Z, Mathf.Max(b.Z, c.Z)) + Near - min.Y) / Cell));
                for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) (near[x, z] ??= []).Add([a, b, c]);
            }
        }
        var query = new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = R - 0.002f }, CollisionMask = _wools[0].CollisionMask };
        GD.Print($"UNSEEN {where}: x {min.X:0.00} to {max.X:0.00} across, z {min.Y:0.00} down to {max.Y:0.00}");
        for (int z = 0; z < deep; z++)
        {
            var row = new System.Text.StringBuilder();
            for (int x = 0; x < wide; x++)
            {
                var at = new Vector3(min.X + (x + 0.5f) * Cell, floor + R + 0.003f, min.Y + (z + 0.5f) * Cell);
                query.Transform = space.GlobalTransform * new Transform3D(Basis.Identity, at);
                bool barred = GetWorld3D().DirectSpaceState.IntersectShape(query, 1).Count > 0;
                float gap = float.MaxValue;
                foreach (var t in near[x, z] ?? []) gap = Mathf.Min(gap, Apart(at, t));
                row.Append(barred ? gap < Near ? '#' : 'o' : gap < R - 0.008f ? '~' : '.');
            }
            GD.Print($"{min.Y + (z + 0.5f) * Cell,6:0.00} {row}");
        }

        static float Apart(Vector3 p, Vector3[] t)
        {
            // The nearest of a triangle: straight onto it if that is within, else on one of its sides.
            var n = (t[1] - t[0]).Cross(t[2] - t[0]);
            if (n.LengthSquared() > 1e-14f)
            {
                n = n.Normalized();
                var on = p - n * n.Dot(p - t[0]);
                bool within = true;
                for (int i = 0; i < 3; i++) within &= (t[(i + 1) % 3] - t[i]).Cross(on - t[i]).Dot(n) >= 0f;
                if (within) return p.DistanceTo(on);
            }
            float best = float.MaxValue;
            for (int i = 0; i < 3; i++) best = Mathf.Min(best, p.DistanceTo(Geometry3D.GetClosestPointToSegment(p, t[i], t[(i + 1) % 3])));
            return best;
        }
    }
}
