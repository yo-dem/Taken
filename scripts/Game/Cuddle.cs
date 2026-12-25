using System.Collections.Generic;
using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>Another cat the kitten may be fond of, and what it says to that.</summary>
public sealed class Companion
{
    public required CollisionObject3D Body;
    public required PaperCat Cat;

    /// <summary>Not frightened of it: else it only shuts its eyes at it, slowly.</summary>
    public System.Func<bool> Willing = () => true;

    /// <summary>The kitten has shut its eyes at it, which says it means no harm.</summary>
    public System.Action? Reassured;

    /// <summary>Taken up with the kitten (true): it leaves off what it was doing; then left to itself again.</summary>
    public required System.Action<bool> Held;
}

/// <summary>A cat walked to a place by whoever holds it, and turned there.</summary>
public sealed class Walker(Node3D body, PaperCat cat)
{
    public static readonly Gait Strolls = Gait.Walk with { Rate = 2.3f };
    private int _rung = -1;
    private float _spin;
    private bool _near;

    /// <summary>It runs, while it is far from where it goes.</summary>
    public bool Runs;

    /// <summary>Its legs are going already, at that.</summary>
    public void Going(int rung) => _rung = rung;

    /// <summary>It stands still.</summary>
    public bool Stands => _rung == 0 && cat.Speed < 0.02f && cat.CurrentPose == CatPose.Standing;

    /// <summary>Its legs: 0 still, 1 strolling, 2 trotting, 3 running.</summary>
    public void Legs(int rung)
    {
        if (rung == _rung) return;
        if (rung == 0 && cat.CurrentPose == CatPose.Standing) cat.SlowTo(Gait.Still, 0.2f);
        else cat.Transition(CatPose.Standing, rung switch { 0 => Gait.Still, 1 => Strolls, 2 => Gait.Trot, _ => Gait.Run }, rung == 0 ? 0.6f : 0.3f);
        _rung = rung;
    }

    /// <summary>A frame on its way to stand at a place, turned so; how it moves (metres a second).</summary>
    public Vector3 Go(Vector3 place, float yaw, float dt)
    {
        var to = (place - body.GlobalPosition) with { Y = 0f };
        float far = to.Length(), speed = cat.Speed;
        _near = far < (_near ? 0.06f : 0.012f + speed * 0.07f);
        // It comes to it from behind, so as to be turned the right way already.
        var facing = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
        var on = to - facing * Mathf.Min(0.5f * far, 0.12f);
        float turn = Mathf.AngleDifference(body.GlobalRotation.Y, _near ? yaw : Mathf.Atan2(on.X, on.Z));
        Legs(Runs && far > 0.3f && Mathf.Abs(turn) < 0.8f ? 3 : _near ? (Mathf.Abs(turn) > (_rung == 0 ? 0.12f : 0.05f) ? 1 : 0) : far > (_rung == 2 ? 0.22f : 0.3f) && Mathf.Abs(turn) < 0.6f ? 2 : 1);
        float spin = speed > 0.005f ? Mathf.Clamp(turn * 5f, -2.6f, 2.6f) : 0f;
        _spin += (spin - _spin) * (1f - Mathf.Exp(-dt * 10f));
        body.GlobalRotation = new Vector3(0f, body.GlobalRotation.Y + _spin * dt, 0f);
        return _near ? to * 4f : body.GlobalBasis.Z * speed * (Mathf.Abs(turn) < 0.8f ? 1f : 0.25f);
    }

    /// <summary>Moves one that has no physics of its own, over the floor as it rises and falls.</summary>
    public static void Carry(CollisionObject3D body, Vector3 by, Rid other)
    {
        var at = body.GlobalPosition + by;
        body.GlobalPosition = at with { Y = Floor(body, at, body.GetRid(), other) ?? at.Y };
    }

    /// <summary>The floor that carries a body there, the unseen slopes too.</summary>
    public static float? Floor(Node3D world, Vector3 at, Rid one, Rid other)
    {
        using var query = PhysicsRayQueryParameters3D.Create(at + Vector3.Up * 0.1f, at + Vector3.Down * 0.1f, uint.MaxValue ^ CatController.PawLayer);
        query.Exclude = [one, other];
        var hit = world.GetWorld3D().DirectSpaceState.IntersectRay(query);
        return hit.Count > 0 ? ((Vector3)hit["position"]).Y : null;
    }
}

/// <summary>
/// Two cats fond of each other: they come up to each other, the kitten bumps its forehead on the other's; the other sits
/// down, and face to face they rub their heads on each other's, for as long as they are left to. Never both alike nor at
/// even times: mostly one rubs and the other holds still for it, its head tipped over, then the other way about.
/// </summary>
public sealed class Cuddle
{
    private const float Aside = 0.035f, Front = 0.235f; // face to face, before the bump: how far aside of each other, and ahead (their middles)

    private const float Close = 0.8f; // how deep their heads are to be in each other face to face (cm): as measured, corners that pass by each other count

    private enum Part { Blink, Come, Bump, Face }

    private readonly CollisionObject3D _body;
    private readonly PaperCat _cat;
    private readonly Walker _walk, _otherWalks;
    private float _press;     // how deep their heads are in each other (cm)
    private readonly bool _log = Taken.Tools.Shot.Args.ContainsKey("jumplog");
    private Part _part;
    private float _lean, _reach; // how far they lean over, and put their heads forward, so that these just touch
    private float _for;
    private float _met = -1f; // when their heads met
    private readonly RandomNumberGenerator _rng = new();
    private readonly Rub _mine, _others;
    private Rub _last;        // whose turn it was
    private float _next, _stands; // until the next rub; how long the kitten has stood close enough

    /// <summary>A rub of the head: how bowed, how far down or up along the other's, how turned to it, at its beginning and at its end.</summary>
    private readonly record struct Way(float Bow, float Up, float Turn, float ToBow, float ToUp, float ToTurn);

    private static readonly Way[] Ways =
    [
        new(0.5f, -1.2f, 0f, 0f, 1.4f, 0.25f),    // the cheek, up along the other's
        new(1.1f, -0.2f, 0f, 0.1f, 0.9f, 0.1f),   // the forehead, pushed up
        new(0f, 1.2f, 0.25f, 0.7f, -0.9f, 0f),    // and down again along the cheek
        new(0.9f, -0.8f, 0.2f, 0.1f, 1.1f, -0.15f), // from under the chin, the head turned out as it comes up
    ];

    /// <summary>One of the two as it rubs its head on the other's.</summary>
    private sealed class Rub(PaperCat cat)
    {
        public readonly PaperCat Cat = cat;
        public Way Way;
        public float Beat = 99f, Long = 1f;
        public bool On => Beat < Long;
    }

    private Vector3 _at;      // where the other stands
    private float _yaw;       // and turned
    private float _side;      // the kitten to its left (1) or right (-1)

    public readonly Companion With;

    /// <summary>A heart goes up, from there.</summary>
    public System.Action<Vector3>? Heart;

    private float _heart = 1.2f; // until the next

    private Cuddle(CollisionObject3D body, PaperCat cat, Companion with)
    {
        (_body, _cat, With) = (body, cat, with);
        (_mine, _others) = (new Rub(cat), new Rub(with.Cat));
        _last = _mine;
        (_walk, _otherWalks) = (new Walker(body, cat), new Walker(with.Body, with.Cat));
    }

    /// <summary>The two together, if there is room for it near them; null if not.</summary>
    public static Cuddle? Of(CollisionObject3D body, PaperCat cat, Companion with)
    {
        var it = new Cuddle(body, cat, with);
        if (!with.Willing()) it._part = Part.Blink;
        else
        {
            if (!it.FindRoom()) return null;
            it._part = Part.Come;
            with.Held(true);
        }
        it.Say();
        return it;
    }

    private void Say()
    {
        if (_log) GD.Print($"FOND {_part} at={_body.GlobalPosition:0.000} other={With.Body.GlobalPosition:0.000} far={_body.GlobalPosition.DistanceTo(With.Body.GlobalPosition):0.000}");
    }

    private void Now(Part part)
    {
        (_part, _for) = (part, 0f);
        Say();
    }

    /// <summary>The way it is turned to the other, for the eyes.</summary>
    public Vector3 To => (With.Body.GlobalPosition - _body.GlobalPosition) with { Y = 0f };

    /// <summary>It is still on its way to it.</summary>
    public bool Coming => _part == Part.Come;

    /// <summary>Asked again: no waiting for the next.</summary>
    public void Again() => _next = 0f;

    /// <summary>A frame of it: how the kitten moves (metres a second); null when it is over.</summary>
    public Vector3? Step(float dt)
    {
        _for += dt;
        var other = With.Cat;
        var move = Vector3.Zero;
        (_cat.Alert, _cat.LookPitch) = (false, 0f);
        _press = PaperCat.HeadsIn(_cat, other);
        float lean = _part != Part.Face && _press > 0f ? Mathf.Clamp(0.25f - _press, -1f, 1f) * (_press > 0.6f ? 5f : 2.2f) : Mathf.Clamp(0.1f - _lean, -1f, 1f) * 4f;
        _lean = Mathf.Clamp(_lean + lean * dt, -0.9f, 1.2f);
        // Face to face they put their heads forward, or draw them back.
        _reach = _part == Part.Face ? Mathf.Clamp(_reach + Mathf.Clamp(Close - _press, -1f, 1f) * (_press > Close + 0.4f ? 5f : 2.2f) * dt, -1f, _stands < 0.4f ? 0.35f : 1f) : 0f; // (stepping up to it, not stretched out already, or it would go a step too far)
        (_cat.FondLean, other.FondLean, _cat.FondReach, other.FondReach) = (_lean, _lean, _reach, _reach);
        if (_log && (int)(_for * 2f) != (int)((_for - dt) * 2f)) GD.Print($"HEADS {_part} {_for:0.0}s in={_press:0.00}cm lean={_lean:0.00} reach={_reach:0.00} far={To.Length():0.000}");
        switch (_part)
        {
            case Part.Blink:
                // The eyes shut slowly, and opened again: so a cat says it means no harm.
                _cat.LookYaw = Mathf.Atan2(To.X, To.Z);
                (_cat.Fond, _cat.FondSide, _cat.FondEyes) = (_for is > 0.4f and < 1.7f ? 1f : 0f, 0f, 1f);
                (other.Fond, other.FondSide, other.FondEyes) = (_for is > 1.3f and < 2.3f ? 1f : 0f, 0f, 1f);
                if (_for < 2.9f) break;
                With.Reassured?.Invoke();
                return null;

            case Part.Come:
                var place = Local(new Vector3(_side * Aside, 0f, Front));
                move = _walk.Go(place, _yaw + Mathf.Pi, dt);
                Walker.Carry(With.Body, _otherWalks.Go(_at, _yaw, dt) * dt, _body.GetRid());
                // Their eyes on each other; at last, near, they shut.
                _cat.LookYaw = Mathf.Atan2(To.X, To.Z);
                other.LookYaw = Mathf.Atan2(-To.X, -To.Z);
                if (_walk.Stands && _otherWalks.Stands) Now(Part.Bump);
                else if (_for > 9f) return null;
                break;

            case Part.Bump:
                // A look; then up to it, head down, and its forehead against the other's, which holds still for it: a push,
                // up along it, and a smaller push.
                Fond(_cat, _side, bow: _for < 0.3f ? 0f : 0.9f);
                Fond(other, _side, bow: _met < 0f ? 0.1f : 0.45f);
                if (_met < 0f)
                {
                    _walk.Legs(_for > 0.3f ? 1 : 0);
                    move = _body.GlobalBasis.Z * _cat.Speed;
                    if (_press > 0.1f || _for > 2f) { _met = _for; _walk.Legs(0); }
                    break;
                }
                float since = _for - _met;
                if (since is > 0.42f and < 0.95f) (_cat.FondBow, _cat.FondUp) = (0.35f, 0.9f);
                else if (since > 0.95f) (_cat.FondBow, _cat.FondUp) = (0.8f, 0f);
                // It keeps its forehead there as it does.
                move = _body.GlobalBasis.Z * Mathf.Clamp((0.25f - _press) * 0.06f, -0.06f, 0.05f);
                if (since < 1.35f) break;
                other.Transition(CatPose.Sitting, null, 1.2f);
                _next = 0.9f;
                Now(Part.Face);
                break;

            default:
                // The other sits back a little as it sits: the kitten comes after it, a step, and then stays where it stands.
                if (_stands < 0.4f && _for > 0.7f)
                {
                    bool near = _press > Close - 0.4f || To.Length() < 0.195f; // (never nearer, however their heads are held just then)
                    _walk.Legs(near ? 0 : 1);
                    _stands = near ? _stands + dt : 0f;
                    move = _body.GlobalBasis.Z * _cat.Speed;
                }
                if (_press > Close + 0.5f) move = _body.GlobalBasis.Z * Mathf.Max(-0.05f, (Close + 0.5f - _press) * 0.06f);
                Rubbed(dt);
                // Hearts, now one and now two close together, more of them while they rub.
                if ((_heart -= dt) <= 0f)
                {
                    _heart = _rng.Randf() < 0.25f ? 0.18f : _mine.On || _others.On ? _rng.RandfRange(0.3f, 0.75f) : _rng.RandfRange(0.55f, 1.2f);
                    Heart?.Invoke(_cat.Crown.Lerp(other.Crown, _rng.RandfRange(0.15f, 0.85f)));
                }
                break;
        }
        return move;
    }

    private static void Fond(PaperCat cat, float side, float bow = 0f, float up = 0f, float turn = 0f)
    {
        (cat.Fond, cat.FondSide, cat.FondBow, cat.FondUp) = (1f, side, bow, up);
        (cat.FondTurn, cat.FondEyes, cat.LookYaw) = (turn, 1f, null);
    }

    /// <summary>
    /// Face to face: now one rubs its head on the other's and now the other, each time some other way and for some other
    /// time, one beginning now and then before the other is done; with a rest between, forehead to forehead.
    /// </summary>
    private void Rubbed(float dt)
    {
        if ((_next -= dt) <= 0f)
        {
            var who = _last = _rng.Randf() < 0.75f ? (_last == _mine ? _others : _mine) : _last;
            var was = who.Way;
            while (who.Way == was) who.Way = Ways[_rng.RandiRange(0, Ways.Length - 1)];
            (who.Beat, who.Long) = (0f, _rng.RandfRange(0.9f, 1.7f));
            _next = who.Long * _rng.RandfRange(0.75f, 1.2f) + (_rng.Randf() < 0.18f ? _rng.RandfRange(1.2f, 2.6f) : 0f);
        }
        foreach (var (it, off) in new[] { (_mine, _others), (_others, _mine) })
        {
            it.Beat += dt;
            // First to where it begins, then along, slower at the end; the one that holds still gives a little.
            float u = Mathf.SmoothStep(0.25f, 1f, it.Beat / it.Long);
            var w = it.Way;
            if (it.On) Fond(it.Cat, _side, Mathf.Lerp(w.Bow, w.ToBow, u), Mathf.Lerp(w.Up, w.ToUp, u), Mathf.Lerp(w.Turn, w.ToTurn, u));
            else Fond(it.Cat, _side, bow: off.On ? 0.45f : 0.3f);
            it.Cat.FondOffer = !it.On && off.On ? 0.8f : 0.2f;
        }
    }

    /// <summary>The kitten is off: both let go of it. The other stays as it is until the kitten is out of its way (<see cref="Left"/>).</summary>
    public void Over()
    {
        (_cat.Fond, _cat.FondOffer, With.Cat.Fond, With.Cat.FondOffer) = (0f, 0f, 0f, 0f);
        if (_part == Part.Come) _otherWalks.Legs(0);
        if (_part != Part.Blink) With.Cat.LookYaw = null;
        if (_log) GD.Print($"FOND over ({_part}) after {_for:0.0}s");
        _for = 0f;
    }

    /// <summary>After <see cref="Over"/>, a frame: true once the other has been left to itself.</summary>
    public bool Left(float dt)
    {
        if (_part == Part.Blink) return true;
        _for += dt;
        if (To.Length() < 0.24f && _for < 4f) return false;
        With.Held(false);
        return true;
    }

    // ----- Where -----

    private Vector3 Local(Vector3 at) => _at + at.Rotated(Vector3.Up, _yaw);

    /// <summary>
    /// Where the other is to stand, and turned which way: level floor and nothing in the way all round it, for both of
    /// them, the nearest to where the two are and the way they are turned.
    /// </summary>
    private bool FindRoom()
    {
        Vector3 a = _body.GlobalPosition, b = With.Body.GlobalPosition;
        var tries = new List<(float Cost, Vector3 At, float Yaw, float Side)>();
        float faces = With.Body.GlobalRotation.Y;
        foreach (float far in new[] { 0f, 0.08f, 0.16f, 0.26f, 0.38f, 0.5f, 0.65f })
            for (int d = 0; d < (far == 0f ? 1 : 12); d++)
                for (int t = 0; t < 16; t++)
                    foreach (float side in new[] { 1f, -1f })
                    {
                        (_at, _yaw, _side) = (b + new Vector3(far, 0f, 0f).Rotated(Vector3.Up, d * Mathf.Tau / 12f), faces + t * Mathf.Tau / 16f, side);
                        var mine = Local(new Vector3(side * Aside, 0f, Front));
                        float cost = 1.3f * far + ((mine - a) with { Y = 0f }).Length()
                            + 0.09f * Mathf.Abs(Mathf.AngleDifference(faces, _yaw)) + 0.07f * Mathf.Abs(Mathf.AngleDifference(_body.GlobalRotation.Y, _yaw + Mathf.Pi));
                        tries.Add((cost, _at, _yaw, side));
                    }
        tries.Sort((x, y) => x.Cost.CompareTo(y.Cost));
        var seen = new Dictionary<Vector3I, float?>(); // the floor, looked at once every two centimetres
        foreach (var it in tries)
        {
            (_, _at, _yaw, _side) = it;
            if (Room(seen)) return true;
        }
        return false;
    }

    private bool Room(Dictionary<Vector3I, float?> seen)
    {
        const float Wide = 0.1f, Fore = 0.3f, Back = -0.13f;
        float? level = null;
        foreach (float z in new[] { 0f, Fore, Back, Fore / 2f, Back / 2f })
            foreach (float x in new[] { 0f, Wide, -Wide })
            {
                var p = Local(new Vector3(x, 0f, z));
                var key = new Vector3I(Mathf.RoundToInt(p.X * 50f), 0, Mathf.RoundToInt(p.Z * 50f));
                if (!seen.TryGetValue(key, out var y)) seen[key] = y = Walker.Floor(_body, new Vector3(key.X / 50f, p.Y, key.Z / 50f), _body.GetRid(), With.Body.GetRid());
                if (y is not { } at || Mathf.Abs(at - (level ??= at)) > 0.008f) return false;
            }
        _at.Y = level!.Value;
        // Nothing standing there: looked for along its sides and across it, low.
        Vector3[] round = [new(Wide, 0.05f, Fore), new(Wide, 0.05f, Back), new(-Wide, 0.05f, Back), new(-Wide, 0.05f, Fore), new(Wide, 0.05f, Fore), new(-Wide, 0.05f, Back), new(0f, 0.05f, Back), new(0f, 0.05f, Fore)];
        for (int i = 0; i < round.Length - 1; i++)
        {
            using var query = PhysicsRayQueryParameters3D.Create(Local(round[i]), Local(round[i + 1]), uint.MaxValue ^ CatController.SlopeLayer);
            (query.Exclude, query.HitFromInside) = ([_body.GetRid(), With.Body.GetRid()], true);
            if (_body.GetWorld3D().DirectSpaceState.IntersectRay(query).Count > 0) return false;
        }
        return true;
    }
}
