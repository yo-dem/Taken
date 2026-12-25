using Godot;
using Taken.Cat;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// A pounce on another cat, in play: lying low the kitten turns to it, wiggles its rump and springs; the other, startled too
/// late, is bowled over onto its side and bats back at it from there; up again, both rear up and box, going round each
/// other; then they spring apart, turn about and run off, each its own way. Nobody is hurt.
/// </summary>
public sealed class Scuffle
{
    private enum Part { Stalk, Wiggle, Spring, Sprawl, Box, Apart, Turn, Away }

    private const float Far = 0.8f;                    // it springs from no further
    private const float Meet = 0.165f, Boxing = 0.165f;  // from middle to middle: landing on it; reared up, boxing
    private const float Wiggles = 1.35f, Sprawls = 1.35f, Boxes = 1.9f, Parts = 0.34f; // seconds

    /// <summary>One of the two.</summary>
    private sealed class Fighter(CollisionObject3D body, PaperCat cat)
    {
        public readonly CollisionObject3D Body = body;
        public readonly PaperCat Cat = cat;
        public readonly Walker Walk = new(body, cat) { Runs = true };
        public readonly float[] Swat = [9f, 9f];     // how long ago each front paw struck (left, right; seconds)
        public float Next, Duck;                     // until it strikes again; its head drawn back from a blow
        public int Paw;
        public float Roll, Hop, HopAt = -1f;
        public Vector3 From, To;                     // of the about-turn; where it runs to
        public float FromYaw, Yaw;
        public bool Turning, There;
        private float[] _now = new GestureKey(0f).Numbers();

        /// <summary>Eases into how it is to be, and on top of that, at once, what is quick.</summary>
        public void Be(GestureKey to, float dt, float rate = 15f, System.Action<GestureKey>? quick = null)
        {
            var n = to.Numbers();
            float k = 1f - Mathf.Exp(-dt * rate);
            for (int i = 0; i < n.Length; i++) _now[i] += (n[i] - _now[i]) * k;
            var key = GestureKey.From((float[])_now.Clone());
            quick?.Invoke(key);
            Cat.Romp = key;
        }

        public void Done()
        {
            Cat.Romp = null;
            (Roll, Hop, HopAt) = (0f, 0f, -1f);
            Cat.Roll(0f);
            _now = new GestureKey(0f).Numbers();
        }
    }

    private readonly Fighter _me, _it;
    private readonly RandomNumberGenerator _rng = new();
    private readonly bool _log = Shot.Args.ContainsKey("jumplog");
    private Part _part;
    private float _for, _wag, _facing, _round, _side, _spin;
    private Vector3 _ground;             // the middle of where they scuffle
    private Vector3 _start, _was;        // where the kitten sprang from; where the other sat
    private float _wasYaw, _gap;
    private bool _legs;                  // the kitten's legs going, as it turns to it
    private float _stay = 2.2f;          // how long the other sits looking, before it goes back to what it did

    public readonly Companion With;

    /// <summary>Just sprung (whoever sees it sets it back).</summary>
    public bool Sprang;

    /// <summary>Not sprung yet.</summary>
    public bool Stalking => _part <= Part.Wiggle;

    /// <summary>It may be called off now, or left.</summary>
    public bool CanLeave => Stalking || _part == Part.Away;

    /// <summary>It puts the kitten in its place itself, the floor's physics waiting.</summary>
    public bool Carries => _part is not (Part.Stalk or Part.Wiggle or Part.Away);

    private Scuffle(CollisionObject3D body, PaperCat cat, Companion with) => (_me, _it, With) = (new(body, cat), new(with.Body, with.Cat), with);

    /// <summary>The kitten at the other, if there is room for it; null if not.</summary>
    public static Scuffle? Of(CollisionObject3D body, PaperCat cat, Companion with)
    {
        var it = new Scuffle(body, cat, with);
        if (!it.FindRoom()) return null;
        it._side = it._rng.Randf() < 0.5f ? 1f : -1f;
        with.Held(true);
        if (with.Cat.CurrentPose == CatPose.Standing) it._it.Walk.Legs(0);
        it.Now(Part.Stalk);
        return it;
    }

    private void Now(Part part)
    {
        (_part, _for) = (part, 0f);
        if (_log) GD.Print($"ROMP {part} at={_me.Body.GlobalPosition:0.000} other={_it.Body.GlobalPosition:0.000} far={To.Length():0.000}");
    }

    private Vector3 To => (_it.Body.GlobalPosition - _me.Body.GlobalPosition) with { Y = 0f };
    private static float YawOf(Vector3 way) => Mathf.Atan2(way.X, way.Z);
    private static Vector3 Way(float yaw) => new(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));

    /// <summary>A frame of it: how the kitten moves (metres a second), when it is not carried; null when it is over for it.</summary>
    public Vector3? Step(float dt)
    {
        _for += dt;
        var move = Vector3.Zero;
        float yaw = YawOf(To);
        switch (_part)
        {
            case Part.Stalk:
                // Flat, round to it, and nearer if it is far.
                float turn = Mathf.AngleDifference(_me.Body.GlobalRotation.Y, YawOf(_ground - _me.Body.GlobalPosition)), far = To.Length();
                bool goes = Mathf.Abs(turn) > (_legs ? 0.05f : 0.14f) || far > (_legs ? Far - 0.05f : Far);
                if (goes != _legs || _for == dt) _me.Cat.SlowTo(goes ? Gait.Crawl : Gait.Cower, 0.25f);
                _legs = goes;
                _spin = Mathf.Lerp(_spin, goes ? Mathf.Clamp(turn * 5f, -2.6f, 2.6f) : 0f, 1f - Mathf.Exp(-dt * 10f));
                _me.Body.GlobalRotation += new Vector3(0f, _spin * dt, 0f);
                (_me.Cat.LookYaw, _me.Cat.LookPitch, _me.Cat.Alert) = (yaw, 0f, true);
                if (goes && far > Far - 0.05f && Mathf.Abs(turn) < 0.7f) move = _me.Body.GlobalBasis.Z * _me.Cat.Speed;
                if (!goes && _me.Cat.Speed < 0.02f && _for > 0.3f) Now(Part.Wiggle);
                else if (_for > 6f) { Leave(); return null; }
                break;

            case Part.Wiggle:
                // The rump up a little and from side to side, treading with the hind paws; a breath; again, quicker.
                float share = _for / Wiggles;
                float much = Mathf.SmoothStep(0f, 0.2f, share) * (1f - 0.85f * Bell(share, 0.5f, 0.1f)) * (1f - Mathf.SmoothStep(0.9f, 1f, share));
                _wag += dt * Mathf.Tau * (share < 0.5f ? 2.9f : 4.1f);
                float wag = Mathf.Sin(_wag) * much;
                _me.Be(new GestureKey(0f) { Lift = new(0f, 0.9f * much, -0.5f), Pelvis = new(9f, 0f, 0f), Chest = new(-8f, 0f, 0f), Head = new(-3f, 0f, 0f), Ears = new(8f, 0f, 0f) }, dt, 9f, k =>
                {
                    k.Lift.X += 1.25f * wag;
                    k.Pelvis += new Vector3(0f, 14f * wag, 8f * wag);
                    k.Chest += new Vector3(0f, -13f * wag, -7f * wag);
                    k.Tail += new Vector3(0f, -46f * Mathf.Sin(_wag * 0.5f) * much, 0f);
                    k.Paw[GestureKey.LeftHind].Y += 0.55f * Mathf.Max(0f, -wag);
                    k.Paw[GestureKey.RightHind].Y += 0.55f * Mathf.Max(0f, wag);
                });
                // The other hears something, at the last.
                if (share > 0.72f) (_it.Cat.LookYaw, _it.Cat.LookPitch, _it.Cat.Alert) = (yaw + Mathf.Pi, 0f, true);
                if (_for < Wiggles) break;
                (_start, _facing) = (_me.Body.GlobalPosition, YawOf(_ground - _me.Body.GlobalPosition));
                (_was, _wasYaw) = (_it.Body.GlobalPosition, _it.Body.GlobalRotation.Y);
                _me.Cat.JumpOver(_ground.Y - _start.Y, Mathf.Max(0.1f, (_ground - _start).Length() - Meet / 2f - 0.03f), 0.012f, 0f);
                Sprang = true;
                Now(Part.Spring);
                break;

            case Part.Spring:
                _me.Be(new GestureKey(0f), dt);
                Fly(dt);
                // The other starts up, round to it, and hops back: too late.
                float up = Mathf.Clamp((_me.Cat.OverReach - 0.52f) / 0.46f, 0f, 1f);
                if (up > 0f)
                {
                    if (_it.Cat.CurrentPose != CatPose.Standing) _it.Cat.Transition(CatPose.Standing, Gait.Still, 0.22f);
                    var place = _ground + Way(_facing) * (Meet / 2f + 0.02f);
                    _it.Body.GlobalPosition = _was.Lerp(place, Mathf.SmoothStep(0f, 1f, up));
                    _it.Body.GlobalRotation = new Vector3(0f, Mathf.LerpAngle(_wasYaw, _facing + Mathf.Pi, Mathf.SmoothStep(0f, 1f, up)), 0f);
                    _it.Hop = 0.045f * 4f * up * (1f - up);
                    _it.Cat.Roll(0f, _it.Hop);
                    _it.Be(new GestureKey(0f) { Pelvis = new(-16f, 0f, 0f), Neck = new(-24f, 0f, 0f), Head = new(10f, 0f, 14f * _side), Ears = new(-35f, 0f, 0f), Paw = Paws(new(0f, 2.5f, 2f), new(0f, 2.5f, 2f)) }, dt);
                    (_it.Cat.LookYaw, _it.Cat.Alert) = (null, false);
                }
                if (_me.Cat.OverReach < 1f) break;
                _gap = To.Length();
                (_me.Next, _it.Next) = (0.05f, 0.25f);
                Now(Part.Sprawl);
                break;

            case Part.Sprawl:
                Fly(dt);
                // Bowled over onto its side, batting and kicking; the kitten over it, a paw and then the other.
                float down = Mathf.SmoothStep(0f, 0.22f, _for) * (1f - Mathf.SmoothStep(Sprawls - 0.36f, Sprawls, _for));
                _it.Roll = _side * down * (96f + 7f * Mathf.Sin(_for * 9f));
                _it.Cat.Roll(_it.Roll, 0.02f * Bell(_for, 0.1f, 0.12f) + 0.025f * Bell(_for, Sprawls - 0.18f, 0.16f));
                float kick = Mathf.Sin(_for * 21f);
                Fight(_it, dt, new GestureKey(0f)
                {
                    Pelvis = new(14f * down, 0f, 0f), Chest = new(-6f * down, 0f, 0f), Neck = new(-24f + 18f * down, 0f, 0f), Head = new(-6f * down, 0f, -20f * _side * down), Ears = new(-38f, 8f, 0f), Shut = 0.35f,
                    Paw = [new(0f, 3f * down + 1.2f * kick * down, 1.5f * down + 1.8f * kick * down), Vector3.Zero, new(0f, 3f * down - 1.2f * kick * down, 1.5f * down - 1.8f * kick * down), Vector3.Zero],
                }, guard: new Vector3(0f, 2.6f, 3f) * down, strike: new Vector3(0f, 3.4f, 6.8f) * down, every: 0.2f);
                // The other getting up, it rears up and draws its head out of the way.
                float up1 = Mathf.SmoothStep(Sprawls - 0.6f, Sprawls - 0.25f, _for);
                Fight(_me, dt, Reared(Mathf.Lerp(0.5f, 0.9f, up1), Mathf.Lerp(46f * Mathf.SmoothStep(0.05f, 0.3f, _for), -14f, up1)), guard: new(0f, 4.6f, 3.4f), strike: new(0f, 4.2f, 6.6f), every: 0.24f);
                Close(dt, Meet + 0.035f * up1, Way(_facing));
                if (_for < Sprawls) break;
                _round = _facing;
                _spin = 0f;
                Now(Part.Box);
                break;

            case Part.Box:
                // Both up on their hind legs, boxing, going round each other.
                Fly(dt);
                float rears = Mathf.SmoothStep(0f, 0.22f, _for);
                _it.Cat.Roll(0f, Hops(_it, dt));
                _me.Cat.Roll(0f, Hops(_me, dt));
                float tread = Mathf.Sin(_for * 24f);
                foreach (var (one, sign) in new[] { (_me, 1f), (_it, -1f) })
                {
                    var key = Reared(rears, one.Duck > 0f ? -9f : 4f);
                    key.Paw[GestureKey.LeftHind] = new(0f, 0.8f * Mathf.Max(0f, sign * tread) * rears, 0f);
                    key.Paw[GestureKey.RightHind] = new(0f, 0.8f * Mathf.Max(0f, -sign * tread) * rears, 0f);
                    Fight(one, dt, key, guard: new(0f, 8.2f, 4f), strike: new(0f, 9.4f, 7.4f), every: 0.27f);
                }
                _spin = Mathf.Lerp(_spin, _side * 1.5f * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, _for / Boxes)), 1f - Mathf.Exp(-dt * 6f));
                _round += _spin * dt;
                Close(dt, Boxing + 0.012f * Mathf.Sin(_for * 7f), Way(_round));
                if (_for < Boxes) break;
                (_me.HopAt, _it.HopAt) = (0f, 0f);
                Flee();
                Now(Part.Apart);
                break;

            case Part.Apart:
                // Down, and a spring back from each other.
                foreach (var one in new[] { _me, _it })
                {
                    float u = Mathf.Min(1f, _for / Parts);
                    one.Be(new GestureKey(0f) { Neck = new(-20f * (1f - u), 0f, 0f) }, dt, 20f);
                    one.Cat.Roll(0f, 0.03f * 4f * u * (1f - u));
                }
                Close(dt, Boxing + 0.09f * Mathf.SmoothStep(-0.4f, 0.45f, _for / Parts), Way(_round), quick: true);
                if (_for < Parts) break;
                foreach (var one in new[] { _me, _it })
                {
                    one.Done();
                    (one.From, one.FromYaw, one.Turning) = (one.Body.GlobalPosition, one.Body.GlobalRotation.Y, true);
                    one.Cat.AboutTurn(Mathf.AngleDifference(one.FromYaw, one.Yaw), 0f);
                }
                Now(Part.Turn);
                break;

            case Part.Turn:
                RunOff(_it, dt);
                move = RunOff(_me, dt);
                if (!_me.Turning) Now(Part.Away);
                break;

            default:
                move = RunOff(_me, dt);
                RunOff(_it, dt);
                _me.Cat.LookYaw = _me.There ? YawOf(To) : null; // looking back at it
                if (_me.There && _for > 1f || _for > 5f) return null;
                break;
        }
        return move;
    }

    /// <summary>Through the air to it, and down.</summary>
    private void Fly(float dt)
    {
        if (!_me.Cat.Jumping) return;
        var c = _me.Cat.JumpCarry;
        _me.Body.GlobalRotation = new Vector3(0f, Mathf.LerpAngle(_me.Body.GlobalRotation.Y, _facing, 1f - Mathf.Exp(-dt * 14f)), 0f);
        _me.Body.GlobalPosition = _start + Way(_facing) * c.Z + Vector3.Up * c.Y;
        _me.Cat.LookYaw = _facing;
        _gap = To.Length();
    }

    private static float Bell(float t, float at, float wide) => Mathf.Exp(-(t - at) * (t - at) / (wide * wide * 0.5f));

    private static Vector3[] Paws(Vector3 left, Vector3 right) => [Vector3.Zero, left, Vector3.Zero, right];

    /// <summary>Reared up on its hind legs, so much (0 to 1), its head put forward or drawn back.</summary>
    private static GestureKey Reared(float much, float head) => new(0f)
    {
        Lift = new Vector3(0f, -1.3f, 1.2f) * much, Pelvis = new(-44f * much, 0f, 0f), Chest = new(-6f * much, 0f, 0f), Neck = new((22f + head) * much, 0f, 0f), Head = new(24f * much, 0f, 0f),
        Tail = new(40f * much, 0f, 0f), Ears = new(-34f, 8f, 0f), Shut = 0.25f,
    };

    /// <summary>How it strikes: now one paw, now the other, now two quick ones, never at even times.</summary>
    private void Fight(Fighter one, float dt, GestureKey key, Vector3 guard, Vector3 strike, float every)
    {
        one.Duck -= dt;
        if ((one.Next -= dt) <= 0f)
        {
            one.Paw = _rng.Randf() < 0.75f ? 1 - one.Paw : one.Paw;
            one.Swat[one.Paw] = 0f;
            one.Next = every * _rng.RandfRange(0.55f, 1.7f);
            var hit = one == _me ? _it : _me;
            if (_rng.Randf() < 0.45f) hit.Duck = 0.22f;
        }
        for (int p = 0; p < 2; p++)
        {
            float t = one.Swat[p] += dt, out1 = Mathf.SmoothStep(0f, 0.07f, t) * (1f - Mathf.SmoothStep(0.1f, 0.24f, t));
            int paw = p == 0 ? GestureKey.LeftFront : GestureKey.RightFront;
            float side = p == 0 ? 1f : -1f;
            // From outside, over and inward, the paw turned down as it lands.
            key.Paw[paw] = guard.Lerp(strike, out1) + new Vector3(-side * 1.1f * out1 + side * 0.5f * (1f - out1), 1.6f * Bell(t, 0.05f, 0.06f), 0f) * Mathf.Min(1f, guard.Length() / 3f);
            key.Turn[paw] = new Vector3(-35f + 55f * out1, 0f, 0f) * Mathf.Min(1f, guard.Length() / 5f);
            key.Chest += new Vector3(0f, -side * 9f * out1, 0f);
            key.Head += new Vector3(0f, side * 6f * out1, 0f);
        }
        one.Be(key, dt, 24f);
        one.Cat.LookYaw = null;
    }

    /// <summary>A small hop now and then, as it boxes (metres off the floor).</summary>
    private float Hops(Fighter one, float dt)
    {
        const float Long = 0.2f;
        if (one.HopAt < 0f && _for > 0.3f && _for < Boxes - 0.3f && _rng.Randf() < dt * 1.6f) one.HopAt = 0f;
        if (one.HopAt < 0f) return 0f;
        float u = (one.HopAt += dt) / Long;
        if (u < 1f) return 0.018f * 4f * u * (1f - u);
        one.HopAt = -1f;
        return 0f;
    }

    /// <summary>The two about the middle, that far from each other, face to face, their heads never in each other.</summary>
    private void Close(float dt, float far, Vector3 way, bool quick = false)
    {
        float into = PaperCat.HeadsIn(_me.Cat, _it.Cat);
        if (_log && (int)(_for * 20f) != (int)((_for - dt) * 20f)) GD.Print($"HEADS {_part} {_for:0.00}s in={into:0.00}cm far={To.Length():0.000}");
        if (_me.Cat.Jumping) return;
        float to = quick ? far : Mathf.Clamp(_gap + (into > -0.2f ? 0.02f : 0f), far, far + 0.05f);
        _gap = Mathf.MoveToward(_gap, to, dt * (quick ? 1.1f : 0.16f));
        foreach (var (one, sign) in new[] { (_me, -1f), (_it, 1f) })
        {
            var at = _ground + way * (sign * _gap / 2f);
            one.Body.GlobalPosition = one.Body.GlobalPosition.Lerp(at, 1f - Mathf.Exp(-dt * 20f));
            one.Body.GlobalRotation = new Vector3(0f, Mathf.LerpAngle(one.Body.GlobalRotation.Y, YawOf(way * -sign), 1f - Mathf.Exp(-dt * 12f)), 0f);
        }
    }

    // ----- Apart -----

    /// <summary>Round, and off; there, the other sits down. How it moves (metres a second).</summary>
    private Vector3 RunOff(Fighter one, float dt)
    {
        if (one.Turning)
        {
            if (one.Cat.EndAbout(Gait.Run) || !one.Cat.Turning)
            {
                one.Turning = false;
                one.Walk.Going(3);
            }
            else
            {
                var (yaw, at) = one.Cat.AboutCarry;
                one.Body.GlobalRotation = new Vector3(0f, one.FromYaw + yaw, 0f);
                one.Body.GlobalPosition = one.From + Basis.FromEuler(new Vector3(0f, one.FromYaw, 0f)) * at;
                return Vector3.Zero;
            }
        }
        if (one.There) return Vector3.Zero;
        var move = one.Walk.Go(one.To, one.Yaw, dt);
        if (one == _it) Walker.Carry(one.Body, move * dt, _me.Body.GetRid());
        if (one.Walk.Stands)
        {
            one.There = true;
            if (one == _it) one.Cat.Transition(CatPose.Sitting, null, 0.9f);
        }
        return move;
    }

    /// <summary>Where each runs to: away from the other, as far as there is room.</summary>
    private void Flee()
    {
        foreach (var (one, away) in new[] { (_me, _round + Mathf.Pi), (_it, _round) })
        {
            float best = float.MinValue;
            foreach (float off in new[] { 0f, 0.35f, -0.35f, 0.7f, -0.7f, 1f, -1f })
                foreach (float far in new[] { 1f, 0.8f, 0.6f, 0.45f, 0.3f, 0.18f })
                {
                    float yaw = away + off;
                    var from = _ground + Way(away) * 0.14f;
                    if (far - 0.15f * Mathf.Abs(off) <= best || !Free(from, yaw, far)) continue;
                    (best, one.To, one.Yaw) = (far - 0.15f * Mathf.Abs(off), from + Way(yaw) * far, yaw);
                }
            if (best > float.MinValue) continue;
            (one.To, one.Yaw) = (_ground + Way(away) * 0.16f, away);
        }
    }

    /// <summary>Called off, or left by the kitten: it is its own again. The other goes on by itself (<see cref="Left"/>).</summary>
    public void Leave()
    {
        _me.Done();
        (_me.Cat.LookYaw, _me.Cat.Alert) = (null, false);
        if (!Stalking) return;
        (_it.Cat.LookYaw, _it.Cat.Alert) = (null, false);
        With.Held(false);
        if (_log) GD.Print($"ROMP off ({_part})");
    }

    /// <summary>After the kitten is out of it, a frame: true once the other has been left to itself.</summary>
    public bool Left(float dt)
    {
        RunOff(_it, dt);
        _it.Cat.LookYaw = _it.There ? YawOf(-To) : null;
        if (!_it.There || (_stay -= dt) > 0f) return false;
        _it.Cat.LookYaw = null;
        With.Held(false);
        if (_log) GD.Print("ROMP over");
        return true;
    }

    // ----- Where -----

    /// <summary>The nearest place to the other with level floor and nothing standing in it for them to go round each other in.</summary>
    private bool FindRoom()
    {
        Vector3 a = _me.Body.GlobalPosition, b = _it.Body.GlobalPosition;
        var way = To.Normalized();
        float best = float.MaxValue;
        foreach (float far in new[] { 0f, 0.1f, 0.2f, 0.3f, 0.42f, 0.55f })
            for (int d = 0; d < (far == 0f ? 1 : 12); d++)
            {
                var at = b - way * (Meet / 2f) + new Vector3(far, 0f, 0f).Rotated(Vector3.Up, d * Mathf.Tau / 12f);
                float leap = ((at - a) with { Y = 0f }).Length();
                // (Not so near that there is nothing to spring over.)
                float cost = far + 0.5f * Mathf.Max(0f, 0.3f - leap) + 0.2f * Mathf.Max(0f, leap - Far);
                if (cost >= best || !Round(ref at) || Blocked(a + Vector3.Up * 0.06f, at + Vector3.Up * 0.06f)) continue;
                (best, _ground) = (cost, at);
            }
        return best < float.MaxValue;
    }

    private bool Round(ref Vector3 at)
    {
        const float Wide = 0.25f;
        if (Floor(at) is not { } level) return false;
        at.Y = level;
        for (int i = 0; i < 12; i++)
        {
            var off = Way(i * Mathf.Tau / 12f) * Wide;
            if (Floor(at + off) is not { } y || Mathf.Abs(y - level) > 0.008f || Floor(at + off * 0.55f) is not { } y1 || Mathf.Abs(y1 - level) > 0.008f) return false;
            if (Blocked(at + Vector3.Up * 0.05f, at + off + Vector3.Up * 0.05f)) return false;
        }
        return true;
    }

    private bool Free(Vector3 from, float yaw, float far)
    {
        Vector3 way = Way(yaw), across = Way(yaw + Mathf.Pi / 2f) * 0.06f, up = Vector3.Up * 0.05f;
        foreach (float s in new[] { -1f, 0f, 1f })
            if (Blocked(from + across * s + up, from + across * s + way * (far + 0.12f) + up)) return false;
        float before = from.Y;
        for (float d = 0f; d <= far + 0.1f; d += 0.05f)
        {
            // (Over a kerb, yes, but never stopping across it.)
            if (Floor((from + way * d) with { Y = before }) is not { } y || Mathf.Abs(y - before) > (d > far - 0.12f ? 0.004f : 0.07f)) return false;
            before = y;
        }
        return true;
    }

    private float? Floor(Vector3 at) => Walker.Floor(_me.Body, at, _me.Body.GetRid(), _it.Body.GetRid());

    private bool Blocked(Vector3 from, Vector3 to)
    {
        using var query = PhysicsRayQueryParameters3D.Create(from, to, uint.MaxValue ^ CatController.SlopeLayer);
        (query.Exclude, query.HitFromInside) = ([_me.Body.GetRid(), _it.Body.GetRid()], true);
        return _me.Body.GetWorld3D().DirectSpaceState.IntersectRay(query).Count > 0;
    }
}
