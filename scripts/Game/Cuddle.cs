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

    /// <summary>It stands still.</summary>
    public bool Stands => _rung == 0 && cat.Speed < 0.02f && cat.CurrentPose == CatPose.Standing;

    /// <summary>Its legs: 0 still, 1 strolling, 2 trotting.</summary>
    public void Legs(int rung)
    {
        if (rung == _rung) return;
        if (rung == 0 && cat.CurrentPose == CatPose.Standing) cat.SlowTo(Gait.Still, 0.2f);
        else cat.Transition(CatPose.Standing, rung switch { 0 => Gait.Still, 1 => Strolls, _ => Gait.Trot }, rung == 0 ? 0.6f : 0.3f);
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
        Legs(_near ? (Mathf.Abs(turn) > (_rung == 0 ? 0.12f : 0.05f) ? 1 : 0) : far > (_rung == 2 ? 0.22f : 0.3f) && Mathf.Abs(turn) < 0.6f ? 2 : 1);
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
/// Two cats fond of each other: they come up to each other, the kitten bumps its forehead on the other's, slides by, cheek
/// along cheek, goes along its flank, round behind it and up its other side, brushing it all the way; they sit down side by
/// side, and the other strokes it with its head, along its shoulder, its cheek, over its head, for as long as they are left to.
/// Never both at once: one does something and the other holds still for it, and nothing comes at even times.
/// </summary>
public sealed class Cuddle
{
    private const float Aside = 0.035f, Front = 0.235f; // face to face, before the bump: how far aside of each other, and ahead (their middles)
    private const float Apart = 0.088f, Flank = 0.07f;  // sliding by, cheek to cheek, and then along its flank
    private const float Beside = 0.108f, Behind = 0.105f; // side by side, sitting; how far behind its middle the kitten goes round it

    private enum Part { Blink, Come, Bump, Along, Beside }

    private readonly CollisionObject3D _body;
    private readonly PaperCat _cat;
    private readonly Walker _walk, _otherWalks;
    private float _press;     // how deep their heads are in each other (cm)
    private readonly bool _log = Taken.Tools.Shot.Args.ContainsKey("jumplog");
    private Part _part;
    private float _lean;      // how far they lean over, so that their heads just touch
    private float _for, _gone;
    private float _met = -1f, _from; // when their heads met; where the kitten slides off from (ahead of the other's middle)
    private readonly RandomNumberGenerator _rng = new();
    private int _strokes;     // still to come before a rest
    private float _beat, _long, _thanks; // how far in a stroke, or the wait before one (below 0); how long it is; the kitten's own rub after them
    private Stroke _stroke;   // this one, or the last

    /// <summary>A stroke of the head: how low, how turned to the other, how far down or up it is pushed, at its beginning and at its end.</summary>
    private readonly record struct Stroke(float Low, float Turn, float Up, float ToLow, float ToTurn, float ToUp);

    private static readonly Stroke[] Ways =
    [
        new(1f, 0.1f, -0.7f, 0.55f, 0.25f, 0.6f),  // along its shoulder and its neck
        new(0.6f, 0.2f, -0.8f, 0f, 0.3f, 0.75f),    // from under its chin up along its cheek
        new(0f, 0.25f, -0.3f, 0f, 0.4f, 0.75f),   // up over its temple and its head
        new(0.9f, 0f, -0.6f, 0.05f, 0.3f, 0.75f),    // all the way, from its shoulder to its head
    ];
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

    /// <summary>Asked again: stroked again.</summary>
    public void Again()
    {
        if (_strokes == 0) (_strokes, _beat) = (_rng.RandiRange(4, 6), 0f);
    }

    /// <summary>A frame of it: how the kitten moves (metres a second); null when it is over.</summary>
    public Vector3? Step(float dt)
    {
        _for += dt;
        var other = With.Cat;
        var move = Vector3.Zero;
        (_cat.Alert, _cat.LookPitch) = (false, 0f);
        _press = PaperCat.HeadsIn(_cat, other);
        if (_part == Part.Beside) _press = Mathf.Max(_press, PaperCat.HeadInFlank(other, _cat));
        float lean = _part == Part.Beside || _press > 0f ? Mathf.Clamp(0.25f - _press, -1f, 1f) * (_press > 0.6f ? 5f : 2.2f) : Mathf.Clamp(0.1f - _lean, -1f, 1f) * 4f;
        _lean = Mathf.Clamp(_lean + lean * dt, -0.9f, _part == Part.Beside ? 2.4f : 1.2f);
        // Side by side the kitten holds still: it is the other that leans to it.
        (_cat.FondLean, other.FondLean) = (_part == Part.Beside ? Mathf.MoveToward(_cat.FondLean, 0f, dt * 0.6f) : _lean, _lean);
        if (_log && (int)(_for * 2f) != (int)((_for - dt) * 2f)) GD.Print($"HEADS {_part} {_for:0.0}s in={_press:0.00}cm lean={_lean:0.00}");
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
                _gone = 0f;
                _from = Mathf.Max(0.15f, (_body.GlobalPosition - _at).Rotated(Vector3.Up, -_yaw).Z);
                Now(Part.Along);
                break;

            case Part.Along:
                float whole = Path(float.MaxValue, out _, out _);
                bool there = _gone > whole - 0.004f - _cat.Speed * 0.1f;
                _walk.Legs(there ? 0 : 1);
                Path(_gone, out var here, out _);
                Path(_gone + 0.002f, out var next, out _);
                _gone = Mathf.Min(whole, _gone + _cat.Speed * dt * (there ? 1f : 0.002f / Mathf.Max(0.001f, (next - here).Length())));
                Path(_gone, out var at, out float turned);
                move = ((Local(at) - _body.GlobalPosition) with { Y = 0f }) / dt;
                _body.GlobalRotation = new Vector3(0f, Mathf.LerpAngle(_body.GlobalRotation.Y, _yaw + turned, 1f - Mathf.Exp(-dt * 14f)), 0f);
                // The other leans to wherever it is, and lets it go by behind.
                float aside = Mathf.Clamp(at.X / Flank, -1f, 1f);
                // (Its cheek rubbed up along the other's, once, as it slides by.)
                Fond(_cat, _side, up: Mathf.Lerp(-0.6f, 0.9f, Mathf.Clamp(_gone / 0.09f, 0f, 1f)) * Mathf.SmoothStep(0.2f, 0.1f, _gone));
                Fond(other, aside, up: 0.25f * Mathf.SmoothStep(0.2f, 0.08f, _gone));
                if (there && _walk.Stands)
                {
                    _cat.Transition(CatPose.Sitting, null, 0.9f);
                    other.Transition(CatPose.Sitting, null, 1.2f);
                    (_strokes, _beat) = (_rng.RandiRange(5, 7), -1.5f);
                    Now(Part.Beside);
                }
                break;

            default:
                move = (Local(new Vector3(-_side * Beside, 0f, 0f)) - _body.GlobalPosition) with { Y = 0f } * 3f;
                Stroked(dt);
                // Hearts, now one and now two close together, more of them while it is stroked.
                if ((_heart -= dt) <= 0f)
                {
                    _heart = _rng.Randf() < 0.25f ? 0.18f : _strokes > 0 ? _rng.RandfRange(0.3f, 0.75f) : _rng.RandfRange(0.55f, 1.2f);
                    Heart?.Invoke(_cat.Crown.Lerp(other.Crown, _rng.RandfRange(0.15f, 0.85f)));
                }
                break;
        }
        return move;
    }

    private static void Fond(PaperCat cat, float side, float bow = 0f, float up = 0f, float turn = 0f, float low = 0f)
    {
        (cat.Fond, cat.FondSide, cat.FondBow, cat.FondUp) = (1f, side, bow, up);
        (cat.FondTurn, cat.FondLow, cat.FondEyes, cat.LookYaw) = (turn, low, 1f, null);
    }

    /// <summary>
    /// Side by side: the other strokes the kitten with its head, now along its shoulder, now up its cheek, now over its head,
    /// never two alike, staying pressed to it a moment after each; the kitten holds still, its head tipped over to it. Then
    /// the kitten rubs its own head up along it, once, and they rest.
    /// </summary>
    private void Stroked(float dt)
    {
        _beat += dt;
        _thanks = Mathf.Max(0f, _thanks - dt);
        if (_beat >= _long && _long > 0f)
        {
            // Done, that one.
            (_long, _beat) = (0f, -_rng.RandfRange(0.25f, 0.9f));
            if (--_strokes == 0) (_beat, _thanks) = (-_rng.RandfRange(4.5f, 8f), 1.5f);
        }
        else if (_beat >= 0f && _long <= 0f)
        {
            if (_strokes == 0) _strokes = _rng.RandiRange(4, 7);
            var was = _stroke;
            while (_stroke == was) _stroke = Ways[_rng.RandiRange(0, Ways.Length - 1)];
            (_long, _beat) = (_rng.RandfRange(1.1f, 2f), 0f);
        }
        bool at = _strokes > 0 && _for > 0.9f;
        // First to where it begins, then pushing up, slower at the end; waiting, it stays there, pressed to it.
        float u = _long > 0f ? Mathf.SmoothStep(0.28f, 1f, _beat / _long) : 1f;
        if (!at) Fond(With.Cat, -_side);
        else Fond(With.Cat, -_side, bow: 0.3f * (1f - u), up: Mathf.Lerp(_stroke.Up, _stroke.ToUp, u), turn: Mathf.Lerp(_stroke.Turn, _stroke.ToTurn, u), low: Mathf.Lerp(_stroke.Low, _stroke.ToLow, u));
        // The kitten's head gives a little as it is pushed.
        Fond(_cat, _side, bow: at ? 0.7f - 0.2f * u - 0.35f * Mathf.Lerp(_stroke.Low, _stroke.ToLow, u) : 0f, up: _thanks is > 0.5f and < 1.3f ? 0.9f : 0f);
        _cat.FondOffer = at ? 1f : 0f;
    }

    /// <summary>The kitten is off: both let go of it. The other stays as it is until the kitten is out of its way (<see cref="Left"/>).</summary>
    public void Over()
    {
        (_cat.Fond, _cat.FondOffer, With.Cat.Fond) = (0f, 0f, 0f);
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

    /// <summary>The kitten's way about the other, so far along (metres): down its flank, round behind it, up beside it. Gives how long it all is.</summary>
    private float Path(float gone, out Vector3 at, out float turned)
    {
        const float Round = (Flank + Beside) / 2f, About = Mathf.Pi * Round;
        float down = _from + Behind;
        gone = Mathf.Clamp(gone, 0f, down + About + Behind);
        if (gone < down)
        {
            // Aside round its head, cheek along cheek, then nearer, along its flank; turned out a little as it goes aside.
            float z = _from - gone, out1 = Mathf.SmoothStep(_from, 0.145f, z);
            float x = Mathf.Lerp(Aside, Apart, out1) + (Flank - Apart) * Mathf.SmoothStep(0.09f, 0f, z);
            (at, turned) = (new Vector3(_side * x, 0f, z), Mathf.Pi - _side * 0.45f * Mathf.Sin(Mathf.Pi * out1));
        }
        else if (gone < down + About)
        {
            float a = (gone - down) / Round;
            at = new Vector3(_side * ((Flank - Beside) / 2f + Round * Mathf.Cos(a)), 0f, -Behind - Round * Mathf.Sin(a));
            turned = Mathf.Pi + _side * a;
        }
        else (at, turned) = (new Vector3(-_side * Beside, 0f, -Behind + gone - down - About), 0f);
        return down + About + Behind;
    }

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
        const float Wide = 0.13f, Fore = 0.3f, Back = -0.26f;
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
