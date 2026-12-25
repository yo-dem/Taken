using System.Collections.Generic;
using Godot;
using Taken.Cat;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// The other cats of the lane, built like the kitten, their coats their own: a frightened one by the cardboard box, and one
/// that comes along with the kitten up the first lane, going round it, as far as the corner, where it sits down to wash.
/// </summary>
public partial class Alley
{
    private readonly List<PaperCat> _others = [];
    private Node3D _boxCat = null!;
    private CatController _friend = null!;

    private void OtherCats()
    {
        // Smoke grey and white, its eyes wide.
        var shy = Coated(new Color(0.5f, 0.54f, 0.62f), new Color(0.93f, 0.93f, 0.95f), 0.36f, 12.4f, 1.2f);
        _boxCat = new ShyCat { Name = "ShyCat", Watched = _player, Cat = shy, Outside = BoxAt + new Vector3(0.7f, 0f, 0.15f), Inside = BoxAt + new Vector3(0.23f, 0.0125f, 0.36f) };
        AddChild(_boxCat);

        // White, with big charcoal patches.
        var friend = Coated(new Color(0.95f, 0.93f, 0.9f), new Color(0.16f, 0.15f, 0.18f), 0.5f, 31.7f, 1f);
        _friend = new CatController { Name = "Friend", Other = friend, Position = _first.ToGlobal(new Vector3(1.15f, 0.01f, 4.3f)), Rotation = new Vector3(0f, Mathf.Pi / 2f, 0f) };
        AddChild(_friend);
        friend.LooksSitting = true;
        _friend.Regards = () => _friendDoes == 4 && (_friend.GlobalPosition - _player.GlobalPosition).Length() > 1.4f ? null
            : (_friend.GlobalPosition - _player.GlobalPosition).Length() < 3.5f ? _player.GlobalPosition + Vector3.Up * 0.1f : null;
        _friend.Driver = ComeAlong;
        foreach (var body in new CollisionObject3D[] { (CollisionObject3D)_boxCat, _friend }) _view.Ignore(body);

        PaperCat Coated(Color coat, Color patches, float cover, float seed, float eyes)
        {
            var cat = new PaperCat { Name = "Cat", Like = _player.Cat };
            var f = cat.Face;
            (f["furColorR"], f["furColorG"], f["furColorB"]) = (coat.R, coat.G, coat.B);
            (f["patchColorR"], f["patchColorG"], f["patchColorB"]) = (patches.R, patches.G, patches.B);
            (f["patchCover"], f["patchSeed"]) = (cover, seed);
            (f["noseColorR"], f["noseColorG"], f["noseColorB"]) = (0.62f, 0.36f, 0.36f);
            (f["eyeWidth"], f["eyeTall"]) = (f["eyeWidth"] * eyes, f["eyeTall"] * eyes);
            f["furShells"] = 10f; // (seldom close to the view)
            cat.AddChild(new OmniLight3D // a soft light on cats only, as the kitten has
            {
                Position = new Vector3(0f, 0.35f, 0.25f), LightColor = new Color(0.95f, 0.9f, 1f), LightEnergy = 0.55f, OmniRange = 0.8f, OmniAttenuation = 0.8f,
                LightCullMask = Night.CatLayer, LightSpecular = 0.2f,
            });
            _others.Add(cat);
            return cat;
        }
    }

    /// <summary>Far from the view the others neither move nor are drawn.</summary>
    private void RestFarCats()
    {
        if (_others.Count == 0) return;
        foreach (var cat in new[] { _boxCat, _friend })
        {
            bool near = cat.GlobalPosition.DistanceTo(_player.GlobalPosition) < 11f;
            if (cat.Visible == near) continue;
            cat.Visible = near;
            cat.ProcessMode = near ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled;
        }
    }

    // Where it washes: the outer corner, under the lit shop; first into it, then a few steps out, so that it faces the lane.
    private static readonly Vector3 WashIn = new(0.3f, 0f, Corner + 0.35f), WashAt = new(0.52f, 0f, Corner + 0.62f);
    private int _friendDoes;          // 0 sits and looks, 1 comes along, 2 goes round the kitten at the corner, 3 goes to its place, 4 turns round there, and washes
    private float _friendSince;
    private bool _friendGoes;
    private float _round;             // how far round the kitten it has been (radians)
    private float _roundAngle;
    private float _roundWay = 1f, _roundTurned; // which way round, and when it last changed its mind
    private const float RoundFar = 0.42f, RoundFirst = Mathf.Tau, RoundAll = 2f * Mathf.Tau;

    private (Vector2 Way, int Rung, bool Leap) ComeAlong(float t)
    {
        Vector3 at = _friend.GlobalPosition, kitten = _player.GlobalPosition;
        Vector3 to = (kitten - at) with { Y = 0f };
        float far = to.Length();
        void Now(int does)
        {
            (_friendDoes, _friendSince) = (does, t);
            if (Shot.Args.ContainsKey("jumplog")) GD.Print($"FRIEND {t:0.0}s does={does} at={at:0.00} kitten={kitten:0.00}");
        }
        switch (_friendDoes)
        {
            case 0:
                // The kitten close, or gone past: a moment, and after it.
                if (far > 1.8f && kitten.X > at.X - 0.3f) _friendSince = t;
                else if (t > _friendSince + 0.4f) Now(1);
                return (Vector2.Zero, 0, false);
            case 1:
                // Behind it; and the first time it goes slowly, once round it.
                if (kitten.X < 3.2f) { Now(2); break; }
                if (_round < RoundFirst && far < 1f && _player.Cat.Speed < 0.5f) return Round();
                _friendGoes = far > (_friendGoes ? 0.55f : 0.85f);
                return _friendGoes ? Go(to, far > 1.3f ? 3 : 2) : (Vector2.Zero, 0, false);
            case 2:
                // At the corner round it again, whatever it does, before leaving it to go on.
                if (_round >= RoundAll || kitten.Z > 1.2f || kitten.X > 5f || t > _friendSince + 25f) { Now(3); break; }
                if (far > 1f) return Go(to, 3);
                return Round();
            case 3:
                to = (WashIn - at) with { Y = 0f };
                if (to.Length() < 0.14f || t > _friendSince + 14f) { Now(4); break; }
                return Go(to, to.Length() > 1.2f ? 3 : 2);
            default:
                to = (WashAt - at) with { Y = 0f };
                if (!_friend.Idle.Washes && to.Length() > 0.1f && t < _friendSince + 5f) return Go(to, 2);
                _friend.Idle.Washes = true;
                break;
        }
        return (Vector2.Zero, 0, false);

        // Round the kitten, near it; by a wall it turns back and goes round the other way.
        (Vector2, int, bool) Round()
        {
            var from = -to.Normalized();
            float angle = Mathf.Atan2(from.X, from.Z);
            _round += Mathf.Min(0.1f, Mathf.Abs(Mathf.AngleDifference(_roundAngle, angle)));
            if (Shot.Args.ContainsKey("roundlog") && Engine.GetPhysicsFrames() % 30 == 0) GD.Print($"ROUND {t:0.0}s been={Mathf.RadToDeg(_round):0} angle={Mathf.RadToDeg(angle):0} far={far:0.00} speed={_friend.Cat.Speed:0.00} way={_roundWay}");
            _roundAngle = angle;
            var next = kitten + from.Rotated(Vector3.Up, 0.6f * _roundWay) * RoundFar;
            bool lane = next.Z is > Corner + 0.2f and < -0.7f && next.X > 0.2f || next.X is > 0.2f and < Width - 0.2f && next.Z > Corner + 0.2f;
            if (!lane && t > _roundTurned + 1.5f) (_roundWay, _roundTurned) = (-_roundWay, t);
            return Go(next - at, _player.Cat.Speed > 0.5f ? 3 : 2);
        }

        // (With no view of its own, forward is +z and right -x.)
        static (Vector2, int, bool) Go(Vector3 way, int gait) => (new Vector2(-way.X, way.Z).Normalized(), gait, false);
    }

    /// <summary>
    /// drive=shy: the kitten comes up to the frightened cat, leaves, comes back and stays by it until it is used to it, then runs by.
    /// drive=friend: up the first lane with the other, standing a while half way and at the corner (rest=<s>), then on.
    /// </summary>
    private void MeetCats(bool shy)
    {
        _player.View = null;
        float rest = Shot.Number("rest", 10f);
        _player.Position = shy ? new Vector3(2.5f, 0f, 7f) : _first.ToGlobal(new Vector3(1.6f, 0f, 1.5f));
        (Vector3 To, float Until)[] way = shy
            ? [(new(1.45f, 0f, 9.1f), 9f), (new(2.5f, 0f, 7f), 19f), (new(1.4f, 0f, 9.1f), 42f), (new(2.5f, 0f, 7f), 46f), (new(1.3f, 0f, 9.4f), 60f)]
            : [(new(8.5f, 0f, -1.9f), 5f + rest), (new(1.5f, 0f, -1.6f), 13f + 2f * rest), (new(1.9f, 0f, 1.9f), 99f)];
        _player.Driver = t =>
        {
            int leg = 0;
            while (leg < way.Length - 1 && t > way[leg].Until) leg++;
            var to = (way[leg].To - _player.GlobalPosition) with { Y = 0f };
            return t < 0.5f || to.Length() < 0.12f ? (Vector2.Zero, 0, false) : (new Vector2(-to.X, to.Z).Normalized(), to.Length() < 0.6f ? 2 : 3, false);
        };
    }
}
