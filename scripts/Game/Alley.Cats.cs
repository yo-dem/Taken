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
    /// <summary>Whether the lane has its other cats. Left out for now (the user's wish): true brings them back, with all one does with them.</summary>
    private static readonly bool WithCats = false;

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

        // Fond of the kitten, both of them (the frightened one once it is used to it).
        var timid = (ShyCat)_boxCat;
        _player.Companions.Add(new Companion { Body = timid, Cat = shy, Willing = () => timid.Tame, Reassured = timid.Reassure, Held = held => timid.Held = held });
        _player.Companions.Add(new Companion
        {
            Body = _friend, Cat = friend, Held = held =>
            {
                _friend.Held = held;
                if (held) _friend.CollisionLayer = 0;
                else if (_friendDoes == 4) (_friendDoes, _friendSince, _friend.Idle.Washes) = (3, _friend.Clock, false); // back to its place
            },
        });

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
    private float _round;             // how far round the kitten it has been, one way less the other (radians)
    private float _roundAngle;
    private bool _roundRuns;
    private float _hurry = 0.35f;      // how fast it is to go (metres a second)
    private float _roundWay = 1f, _roundTurned; // which way round, and when it last changed its mind
    private const float RoundFar = 0.45f, RoundFull = Mathf.Tau;
    private bool _roundOnce;          // once round it already, on the way

    private (Vector2 Way, int Rung, bool Leap) ComeAlong(float t)
    {
        Vector3 at = _friend.GlobalPosition, kitten = _player.GlobalPosition;
        Vector3 to = (kitten - at) with { Y = 0f };
        float far = to.Length();
        // While it goes about the kitten it is in nobody's way: the kitten neither slows for it nor steers round it.
        if (_friendDoes is 1 or 2) _friend.CollisionLayer = 0;
        else if (far > 0.3f) _friend.CollisionLayer = 1;
        void Now(int does)
        {
            (_friendDoes, _friendSince) = (does, t);
            if (Shot.Args.ContainsKey("jumplog")) GD.Print($"FRIEND {t:0.0}s does={does} at={at:0.00} kitten={kitten:0.00}");
        }
        switch (_friendDoes)
        {
            case 0:
                // The kitten close, or gone past: a moment, and after it.
                if (far > 2.6f && kitten.X > at.X - 0.3f) _friendSince = t;
                else if (t > _friendSince + 0.1f) Now(1);
                return (Vector2.Zero, 0, false);
            case 1:
                // Once round it, running or not; then behind it.
                if (kitten.X < 3.2f && (_roundOnce || kitten.X < 1.8f || kitten.Z > -0.7f)) { _round = 0f; Now(2); break; }
                _roundOnce |= Mathf.Abs(_round) >= RoundFull;
                if (!_roundOnce && far < 1.1f) return Round();
                if (!_roundOnce && kitten.X > at.X + 0.3f && _player.Cat.Speed > 0.3f)
                {
                    // It comes running: off ahead of it, not to be left behind.
                    Hurry(0.45f * _player.Cat.Speed);
                    return Go(new Vector3(-1f, 0f, Mathf.Clamp(-2.2f - at.Z, -0.5f, 0.5f)), 2);
                }
                _friendGoes = far > (_friendGoes ? 0.55f : 0.85f);
                return _friendGoes ? After() : (Vector2.Zero, 0, false);
            case 2:
                // At the corner round it again, whatever it does, before leaving it to go on.
                if (Mathf.Abs(_round) >= RoundFull || kitten.Z > 1.2f || kitten.X > 5f || t > _friendSince + 25f) { Now(3); break; }
                if (far > 1.1f) return After();
                return Round();
            case 3:
                Hurry(_friend.Cat.Speed > 0.5f ? 0.9f : 0.35f);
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

        // After the kitten, quicker than it while it is behind.
        (Vector2, int, bool) After()
        {
            float fast = _player.Cat.Speed + 0.5f * (far - 0.5f);
            bool runs = fast > 0.62f || far > 1.3f;
            Hurry(runs ? Mathf.Max(fast, 0.75f) : fast);
            return Go(ByCorner(kitten) - at, runs ? 3 : 2);
        }

        // Round the kitten, near it, whether it stands or runs: the way to go is the kitten's own and, over it, the way
        // round. Where there is no room beside it, it turns back and goes round the other way.
        (Vector2, int, bool) Round()
        {
            var from = -to.Normalized();
            float angle = Mathf.Atan2(from.X, from.Z);
            _round += Mathf.Clamp(Mathf.AngleDifference(_roundAngle, angle), -0.1f, 0.1f);
            _roundAngle = angle;
            var next = kitten + from.Rotated(Vector3.Up, 0.6f * _roundWay) * RoundFar;
            var room = InLane(next);
            if ((room - kitten).Length() < 0.18f && t > _roundTurned + 1.5f) (_roundWay, _roundTurned) = (-_roundWay, t);
            float speed = _player.Cat.Speed;
            var goes = _player.GlobalBasis.Z * speed;
            var way = goes + ((ByCorner(room) - at) with { Y = 0f }).Normalized() * (speed > 0.6f ? 0.7f : speed > 0.05f ? 0.45f : 0.35f);
            if (speed > 0.25f)
            {
                // Falling behind it only slows: it neither stops nor turns back.
                var ahead = goes.Normalized();
                way += ahead * Mathf.Max(0f, 0.18f - way.Dot(ahead));
            }
            Hurry(way.Length());
            _roundRuns = speed > 0.6f || way.Length() > (_roundRuns ? 0.5f : 0.6f);
            if (Shot.Args.ContainsKey("roundlog") && Engine.GetPhysicsFrames() % 30 == 0) GD.Print($"ROUND {t:0.0}s been={Mathf.RadToDeg(_round):0} angle={Mathf.RadToDeg(Mathf.AngleDifference(_player.Rotation.Y, angle)):0} far={far:0.00} speed={_friend.Cat.Speed:0.00} kitten={speed:0.00} at={at:0.0}");
            return Go(way, _roundRuns ? 3 : 2);
        }

        // Not across the corner's wall: round it.
        Vector3 ByCorner(Vector3 p) => at.X > Width - 0.35f && p.X < Width - 0.1f && p.Z > -0.9f ? new Vector3(Width - 0.6f, 0f, -1.1f) : p;

        // The nearest place in the lane's free part: not in the walls, nor in the crate and the bin.
        Vector3 InLane(Vector3 p)
        {
            p.Z = Mathf.Max(p.Z, Corner + 0.25f);
            if (kitten.X > Width - 0.3f) p.Z = Mathf.Min(p.Z, p.X is > 6.4f and < 9.9f ? -1.55f : -0.75f);
            else p.X = Mathf.Clamp(p.X, 0.25f, p.Z > -0.75f ? Width - 0.25f : 99f);
            return p;
        }

        // How fast its legs go (metres a second), in the trot and in the run: longer strides, and quicker ones.
        void Hurry(float speed)
        {
            var f = _friend.Cat.Face;
            float dt = (float)GetPhysicsProcessDeltaTime();
            _hurry = Mathf.MoveToward(_hurry, Mathf.Clamp(speed, 0.2f, 1.6f), dt * 3f);
            float run = Mathf.Clamp(_hurry, 0.35f, 1.6f), trot = Mathf.Clamp(_hurry, 0.22f, 0.62f);
            f["runSweep"] = Mathf.Remap(run, 0.35f, 1.6f, 3.5f, 6.3f);
            f["runRate"] = run * 100f * f["runDuty"] / f["runSweep"];
            f["trotRate"] = trot * 100f * f["trotDuty"] / f["trotSweep"];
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
            : rest <= 0f ? [(new(1.6f, 0f, -1.9f), 99f), (new(1.9f, 0f, 1.9f), 99f)]
            : [(new(8.5f, 0f, -1.9f), 5f + rest), (new(1.5f, 0f, -1.6f), 13f + 2f * rest), (new(1.9f, 0f, 1.9f), 99f)];
        float fondAt = Shot.Number("fondat", 999f); // fondat=(s): E then, and on again nine seconds after
        _player.Driver = t =>
        {
            if (t >= fondAt) { fondAt = 999f; _player.Paw(); GD.Print($"FONDAT {t:0.0}s {_player.Cuddling}"); }
            if (_player.Cuddling && t < Shot.Number("fondat", 999f) + 16f) return (Vector2.Zero, 0, false);
            int leg = 0;
            while (leg < way.Length - 1 && (t > way[leg].Until || (rest <= 0f && _player.GlobalPosition.DistanceTo(way[leg].To) < 0.7f))) leg++;
            var to = (way[leg].To - _player.GlobalPosition) with { Y = 0f };
            return t < 0.5f || to.Length() < 0.12f ? (Vector2.Zero, 0, false) : (new Vector2(-to.X, to.Z).Normalized(), to.Length() < 0.6f ? 2 : (int)Shot.Number("gait", 3f), false);
        };
    }

    /// <summary>
    /// drive=fond: E near another cat: the one that washes at the corner, or with=shy the one by the box (tame=1 used to the
    /// kitten already), the kitten off= metres from it, round from= degrees (0 before it), turned facing= from it; away=(s)
    /// runs off then (again and again, once every so long, with round=1: from all round it).
    /// </summary>
    private void BeFond()
    {
        bool shy = Shot.Args.TryGetValue("with", out var with) && with == "shy";
        _player.View = null;
        if (!shy)
        {
            _friend.Position = WashAt with { Y = 0.07f };
            _friend.Rotation = new Vector3(0f, Mathf.Pi / 4f, 0f);
            (_friendDoes, _friend.Idle.Washes) = (4, true);
        }
        Node3D other = shy ? _boxCat : _friend;
        float off = Shot.Number("off", 0.45f), away = Shot.Number("away", 99f), said = 0f, began = 0f;
        bool pressed = false;
        int n = 0;
        void Place(float from)
        {
            var side = other.GlobalRotation.Y + Mathf.DegToRad(from);
            var at = other.GlobalPosition + new Vector3(Mathf.Sin(side), 0f, Mathf.Cos(side)) * off;
            at.Y = Walker.Floor(this, at, _player.GetRid(), default) ?? at.Y;
            (_player.Position, _player.Rotation) = (at + Vector3.Up * 0.005f, new Vector3(0f, side + Mathf.Pi + Mathf.DegToRad(Shot.Number("facing", 0f)), 0f));
        }
        bool set = false;
        _player.Driver = t =>
        {
            if (!set) { set = true; Place(Shot.Number("from", 0f)); }
            if (t - began > 1f && !pressed) { pressed = true; _player.Paw(); if (!_player.Cuddling && !_player.Romping) GD.Print($"NOFOND {t:0.0}s n={n} at={_player.GlobalPosition:0.00}"); }
            if (t > said && Shot.Args.ContainsKey("fondlog")) { said = t + 0.5f; GD.Print($"AT {t:0.0}s cat={_player.GlobalPosition:0.000} other={other.GlobalPosition:0.000} fond={_player.Cuddling}"); }
            if (Shot.Args.ContainsKey("round") && t - began > away + 9f) (began, pressed) = (t, false);
            if (began == t && t > 1f) Place(++n * 50f);
            return t - began > away && t - began < away + 1.5f ? (Vector2.Down, 2, false) : (Vector2.Zero, 0, false);
        };
    }
}
