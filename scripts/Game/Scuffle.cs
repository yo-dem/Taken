using Godot;
using Taken.Cat;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// A pounce on another cat, in play: lying low the kitten turns to it, wiggles its rump and springs; the other, startled too
/// late, goes over, shoulders first, onto its side, and hugs and kicks it from there while it scrabbles over it; it kicks
/// itself free; a moment low, eye to eye; then the other has its turn, up on its hind legs over the kitten, that sits back and
/// wards it off; the kitten backs out from under it, turns and runs off, and the other looks after it, then trots a little way aside. Nobody is hurt. The two never do the same at
/// the same time, and every part of a body follows the one before it, a little late and a little too far.
/// </summary>
public sealed class Scuffle
{
    private enum Part { Stalk, Wiggle, Spring, Floor, Loose, Clash, Apart, Turn, Away }

    private const float Far = 0.8f;                    // it springs from no further
    private const float Meet = 0.165f;                 // from middle to middle, landing on it
    private const float Wiggles = 1.35f, Floors = 2.1f, Looses = 0.95f, Clashes = 1.15f, Parts = 0.42f, Watches = 1.35f; // seconds

    /// <summary>One of the two.</summary>
    private sealed class Fighter(CollisionObject3D body, PaperCat cat)
    {
        public readonly CollisionObject3D Body = body;
        public readonly PaperCat Cat = cat;
        public readonly Walker Walk = new(body, cat) { Runs = true };
        public float Seed;
        public Vector3 From, To;                     // of the about-turn; where it runs to
        public float FromYaw, Yaw;
        public bool Turning, There;
        private float[] _now = new GestureKey(0f).Numbers();
        private readonly float[] _going = new float[GestureKey.Count];

        // How quickly each part answers, from the hips out: what hangs on another comes after it. (Radians a second.)
        private static float Answers(int i) => i switch
        {
            < 6 => 17f, < 9 => 15f, < 12 => 13.5f, < 15 => 13f, < 18 => 8f, < 27 => 18f, _ => 27f,
        };

        /// <summary>Swings into how it is to be, as something with weight does; on top of that, at once, what is quick.</summary>
        public void Be(GestureKey to, float dt, float quicker = 1f, float held = 0.62f, System.Action<GestureKey>? quick = null)
        {
            var n = to.Numbers();
            for (int i = 0; i < n.Length; i++)
            {
                float w = Answers(i) * quicker;
                _going[i] += (w * w * (n[i] - _now[i]) - 2f * held * w * _going[i]) * dt;
                _now[i] += _going[i] * dt;
            }
            var key = GestureKey.From((float[])_now.Clone());
            quick?.Invoke(key);
            Cat.Romp = key;
        }

        public void Done()
        {
            Cat.Romp = null;
            Cat.Roll(0f);
            _now = new GestureKey(0f).Numbers();
            System.Array.Clear(_going);
        }
    }

    private readonly Fighter _me, _it;
    private readonly RandomNumberGenerator _rng = new();
    private readonly bool _log = Shot.Args.ContainsKey("jumplog");
    private Part _part;
    private float _for, _wag, _facing, _round, _side, _spin;
    private Vector3 _ground;             // the middle of where they scuffle
    private Vector3 _start, _was;        // where the kitten sprang from; where the other sat
    private float _wasYaw, _gap, _kick, _yield, _chin, _watch;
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
                _me.Be(new GestureKey(0f) { Lift = new(0f, 0.9f * much, -0.5f), Pelvis = new(9f, 0f, 0f), Chest = new(-8f, 0f, 0f), Head = new(-3f, 0f, 0f), Ears = new(8f, 0f, 0f) }, dt, 0.8f, 1f, k =>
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
                    _it.Cat.Roll(0f, 0.045f * 4f * up * (1f - up));
                    _it.Be(new GestureKey(0f) { Pelvis = new(-16f, 0f, 0f), Neck = new(-24f, 0f, 0f), Head = new(10f, 0f, 14f * _side), Ears = new(-35f, 0f, 0f), Paw = Paws(new(0f, 2.5f, 2f), new(0f, 2.5f, 2f)) }, dt);
                    (_it.Cat.LookYaw, _it.Cat.Alert) = (null, false);
                }
                if (_me.Cat.OverReach < 1f) break;
                _gap = To.Length();
                (_me.Seed, _it.Seed) = (_rng.RandfRange(0f, 50f), _rng.RandfRange(0f, 50f));
                Now(Part.Floor);
                break;

            case Part.Floor: Floor(dt); break;
            case Part.Loose: Loose(dt); break;
            case Part.Clash: Clash(dt); break;

            case Part.Apart:
                // The kitten has had enough: it backs out from under the other, that only comes down on its paws where it is.
                Near("Apart", dt);
                _it.Be(Watching(_for), dt, 1f, 0.8f);
                Put(_it, _it.From, _it.FromYaw, dt, 20f);
                _it.Cat.LookYaw = YawOf(-To);
                _me.Be(Backing(_for), dt, 1.2f, 0.8f);
                _gap = Mathf.MoveToward(_gap, 0.25f, dt * 0.26f);
                Put(_me, _it.From - Way(_round) * _gap, _round, dt, 20f);
                if (_for < Parts) break;
                Turned(_me);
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
    private static float Rise(float t, float from, float to) => Mathf.SmoothStep(from, to, t);

    /// <summary>Wandering between about -1 and 1, never twice the same way.</summary>
    private static float Drift(float t, float seed) => (Mathf.Sin(t + seed) + 0.7f * Mathf.Sin(2.3f * t + 1.7f * seed) + 0.45f * Mathf.Sin(3.9f * t + 2.9f * seed)) / 1.7f;

    private static Vector3[] Paws(Vector3 left, Vector3 right) => [Vector3.Zero, left, Vector3.Zero, right];

    private const int LH = GestureKey.LeftHind, LF = GestureKey.LeftFront, RH = GestureKey.RightHind, RF = GestureKey.RightFront;

    /// <summary>The front paws gone round with the shoulders, turned so far over against the hips (degrees).</summary>
    private static Vector3 Round(bool left, float twist)
    {
        var from = new Vector3(left ? 1.9f : -1.9f, -5.1f, 0f);
        return from.Rotated(Vector3.Back, Mathf.DegToRad(twist)) - from;
    }

    private void Put(Fighter one, Vector3 at, float yaw, float dt, float quick)
    {
        one.Body.GlobalPosition = one.Body.GlobalPosition.Lerp(at, 1f - Mathf.Exp(-dt * quick));
        one.Body.GlobalRotation = new Vector3(0f, Mathf.LerpAngle(one.Body.GlobalRotation.Y, yaw, 1f - Mathf.Exp(-dt * quick * 0.8f)), 0f);
        one.Cat.LookYaw = null;
    }

    /// <summary>
    /// Down on its side it keeps its head off the floor, as a falling cat does: the neck bent toward what is up for it, rolled over so far
    /// (degrees), as much as it takes and a little before.
    /// </summary>
    private System.Action<GestureKey> ChinUp(float over, float dt)
    {
        float low = _it.Cat.HeadLow() - 1.4f;
        _chin = Mathf.Clamp(_chin + (low < 0f ? -low * 130f : -Mathf.Min(low, 4f) * 30f) * dt, 0f, 62f);
        float a = Mathf.DegToRad(over), much = Mathf.Max(_chin, (_part == Part.Floor ? 22f + 42f * Bell(_for, 0.28f, 0.2f) : 18f) * Mathf.Max(0f, Mathf.Sin(a)));
        var up = new Vector3(-Mathf.Cos(a), -_side * Mathf.Sin(a), 0f) * much;
        return k => (k.Neck, k.Head) = (k.Neck + up * 0.65f, k.Head + up * 0.35f);
    }

    /// <summary>How far their heads are in each other; as they come to touch, the two give way a little (<see cref="_yield"/>, metres), and only slowly come back.</summary>
    private void Near(string what, float dt)
    {
        float into = PaperCat.HeadsIn(_me.Cat, _it.Cat) + 0.5f;
        _yield = Mathf.Clamp(_yield + (into > 0f ? into * 0.3f : Mathf.Max(into, -1f) * 0.03f) * dt, 0f, 0.03f);
        if (_log && (int)(_for * 20f) != (int)((_for - dt) * 20f)) GD.Print($"HEADS {what} {_for:0.00}s in={into - 0.5f:0.00}cm low={_it.Cat.HeadLow():0.0} {_me.Cat.HeadLow():0.0} far={To.Length():0.000}");
    }

    // ----- The scuffle -----

    /// <summary>
    /// Bowled over: its shoulders go first and the hips after them, round until its belly is to the kitten; curled up, it hugs
    /// it and kicks with both hind paws, in bursts, writhing. The kitten over it, down in front, scrabbling with its hind legs, nips at its neck.
    /// </summary>
    private void Floor(float dt)
    {
        Fly(dt);
        Near("Floor", dt);
        float t = _for, s = _side, free = Rise(t, Floors - 0.3f, Floors); // at last it kicks itself free
        // Over: the front quick, the rear later, each a little too far; then rocking between its side and its back.
        float rocks = Rise(t, 0.35f, 0.8f);
        float front = 108f * Rise(t, 0f, 0.24f) + 6f * Bell(t, 0.3f, 0.12f) + rocks * 15f * Drift(t * 4.2f, _it.Seed);
        float rear = 100f * Rise(t, 0.09f, 0.4f) + 9f * Bell(t, 0.45f, 0.14f) + rocks * 15f * Drift(t * 4.2f - 0.7f, _it.Seed);
        float down = Rise(t, 0.05f, 0.38f), twist = -s * (front - rear);
        _it.Cat.Roll(s * rear, 0.012f * Bell(t, 0.06f, 0.08f) + 0.026f * Bell(t, 0.3f, 0.15f) + 0.006f * Bell(t, 0.5f, 0.07f));

        // Kicks: a burst, a breath, a burst; the last the hardest.
        float bursts = Mathf.Clamp(Rise(Drift(t * 3.1f, _it.Seed + 9f), -0.15f, 0.25f) + free, 0f, 1f) * Rise(t, 0.45f, 0.6f);
        _kick += dt * Mathf.Tau * 5.2f;
        float kick = free > 0f ? Rise(t, Floors - 0.2f, Floors - 0.06f) : bursts * (0.5f - 0.5f * Mathf.Cos(_kick)), late = bursts * (0.5f - 0.5f * Mathf.Cos(_kick - 0.6f));
        float writhe = rocks * Drift(t * 5.3f, _it.Seed + 4f), hug = Rise(t, 0.2f, 0.5f) * (1f - free);
        var key = new GestureKey(0f)
        {
            Pelvis = new Vector3(-20f + 16f * kick, 11f * writhe, 0f) * down, Chest = new(32f * down - 6f * kick, -17f * writhe, twist),
            Neck = new(6f * down, -8f * writhe, 14f * s * down), Head = new(8f * down + 7f * rocks * Drift(t * 6.1f, _it.Seed + 2f), 10f * rocks * Drift(t * 3.7f, _it.Seed + 6f), 26f * s * down),
            Tail = new(-40f * down, 70f * Drift(t * 4.4f, _it.Seed + 1f), 0f), Ears = new(-34f, 10f, 0f), Shut = 0.3f * down + 0.4f * bursts,
        };
        // Drawn up to its belly, and out at the kitten.
        key.Paw[LH] = new Vector3(-0.3f, Mathf.Lerp(3.4f, -0.9f, kick), 2.2f + 0.9f * kick) * down;
        key.Paw[RH] = new Vector3(0.3f, Mathf.Lerp(3f, -0.9f, late), 1.8f + 0.9f * late) * down;
        key.Turn[LH] = key.Turn[RH] = new Vector3(30f * down, 0f, 0f);
        // Its front paws round the kitten's neck, now drawn in, now slipping off and grabbing again.
        float pulls = 0.5f + 0.5f * Drift(t * 4.9f, _it.Seed + 12f), slips = Rise(Drift(t * 3.3f, _it.Seed + 20f), 0.35f, 0.7f) * rocks;
        key.Paw[LF] = Round(true, twist) + new Vector3(1f, 1.4f + 1.3f * pulls, 1.6f) * down + new Vector3(0.6f, -1.8f, 1.8f) * slips * hug;
        key.Paw[RF] = Round(false, twist) + new Vector3(-1f, 2.2f + 1.1f * (1f - pulls), 2.3f) * down + new Vector3(-0.4f, -1.4f, -0.8f) * slips * hug;
        key.Turn[LF] = new Vector3(-25f, 0f, -20f) * hug;
        key.Turn[RF] = new Vector3(-25f, 0f, 20f) * hug;
        _it.Be(key, dt, 1f, 0.5f, ChinUp(front, dt));

        // The kitten: after its landing down onto it, then this way and that, held and shaken.
        float on = Rise(t, 0.12f, 0.42f) * (1f - free), nips = Rise(Drift(t * 3.6f, _me.Seed), -0.1f, 0.35f) * on;
        float pull = Drift(t * 4.6f, _me.Seed + 3f) * on, tread = t * Mathf.Tau * 2.6f;
        var mine = new GestureKey(0f)
        {
            Lift = new(0.7f * pull, -0.9f * on, 0.6f * on), Pelvis = new(9f * on - 14f * free, 9f * pull, 6f * pull), Chest = new(5f * on, -13f * pull, -9f * pull),
            Neck = new(16f * on + 9f * nips - 18f * free - 700f * _yield, 9f * Drift(t * 5.1f, _me.Seed + 8f) * on, 0f),
            Head = new(8f * on + 8f * nips * Mathf.Sin(t * 26f), 16f * nips * Mathf.Sin(t * 19f), 15f * Drift(t * 4f, _me.Seed + 5f) * on),
            Tail = new(-10f * on, 80f * Drift(t * 4.9f, _me.Seed + 1f), 0f), Ears = new(-26f * on, 8f, 0f), Shut = 0.35f * nips,
        };
        // One paw holding it down, the other shifting its hold; the hind ones braced wide, stepping.
        float shifts = Rise(Drift(t * 3.9f, _me.Seed + 15f), 0f, 0.5f) * on;
        mine.Paw[LF] = new Vector3(0.7f, 3.1f + 2.2f * shifts, 2.7f + 1.2f * shifts) * on;
        mine.Paw[RF] = new Vector3(-0.8f, 3.9f - 0.6f * shifts, 1.9f + 0.7f * pull) * on;
        mine.Paw[LH] = new Vector3(0.7f, 0.9f * Mathf.Max(0f, Mathf.Sin(tread)) * Mathf.Abs(pull), -0.5f) * on;
        mine.Paw[RH] = new Vector3(-0.7f, 0.9f * Mathf.Max(0f, -Mathf.Sin(tread)) * Mathf.Abs(pull), -1f) * on;
        _me.Be(mine, dt, 1f, 0.55f);
        _me.Cat.Roll(0f);

        // The other knocked back, and round; the two together drift a little about.
        float turned = s * (Mathf.DegToRad(74f) * Rise(t, 0.02f, 0.42f) + 0.16f * rocks * Drift(t * 2.7f, _it.Seed + 7f));
        float yaw = _facing + Mathf.Pi + turned;
        var way = Way(_facing);
        var middle = _ground + way * (Mathf.Lerp(Meet / 2f + 0.02f, 0.066f, down) + 0.006f * pull) - Way(yaw) * (0.03f * down);
        Put(_it, middle, yaw, dt, 24f);
        if (_me.Cat.Jumping) return;
        var across = way.Rotated(Vector3.Up, Mathf.Pi / 2f);
        Put(_me, _ground + way * (-0.062f - 0.03f * free - _yield) + across * (0.016f * pull), _facing + 0.2f * pull, dt, 9f);
        if (_for < Floors) return;
        _round = _facing;
        Now(Part.Loose);
    }

    /// <summary>Kicked off, the kitten hops back and stays down in front, rump up; the other rolls onto its belly, gathers its legs under it and gets up.</summary>
    private void Loose(float dt)
    {
        Near("Loose", dt);
        float t = _for, s = _side;
        // Hips and shoulders come round the other way about: this time the front is up first.
        float front = 100f * (1f - Rise(t, 0f, 0.26f)), rear = 100f * (1f - Rise(t, 0.07f, 0.4f)), lies = 1f - Rise(t, 0.3f, 0.62f), low = Rise(t, 0f, 0.2f) * lies, twist = -s * (front - rear);
        float ready = Rise(t, 0.6f, Looses); // about to go for it
        _it.Cat.Roll(s * rear);
        var key = new GestureKey(0f)
        {
            Lift = new(0f, -2.6f * low - 1.3f * (1f - lies), -0.8f * ready), Pelvis = new(-3f * low - 5f * ready, 0f, 0f), Chest = new(9f * low, 0f, twist), Neck = new(8f, 0f, 6f * s * low),
            Head = new(-6f, 7f * Drift(t * 5f, _it.Seed), 12f * s * low), Tail = new(-20f, 95f * Drift(t * 5.5f, _it.Seed + 1f), 0f), Ears = new(-38f, 10f, 0f), Shut = 0.2f,
        };
        key.Paw[LF] = Round(true, twist) + new Vector3(0.3f, 0f, 1f) * low;
        key.Paw[RF] = Round(false, twist) + new Vector3(-0.3f, 0f, 0.4f) * low;
        float under = rear / 100f;
        key.Paw[LH] = new Vector3(0.4f * low, 2.6f * under, 1.4f * low);
        key.Paw[RH] = new Vector3(-0.4f * low, 2.6f * under, 0.7f * low);
        _it.Be(key, dt, 1f, 0.65f, ChinUp(front, dt));

        // A bow: down in front, its rump up, then drawn back a little as the other is about to come.
        float hop = Mathf.Clamp(t / 0.26f, 0f, 1f), bow = Rise(t, 0.16f, 0.4f);
        _me.Cat.Roll(0f, 0.035f * 4f * hop * (1f - hop));
        var mine = new GestureKey(0f)
        {
            Lift = new(0f, -0.9f * bow, -1.2f * bow - 0.8f * ready), Pelvis = new(15f * bow - 13f * ready, 6f * bow * Mathf.Sin(t * 19f) * (1f - ready), 0f), Chest = new(7f * bow - 5f * ready, 0f, 0f),
            Neck = new(-7f * bow, 0f, 0f), Head = new(-12f * bow, 0f, 11f * s * bow), Tail = new(25f * bow, 60f * Mathf.Sin(t * 9f), 0f), Ears = new(6f - 30f * ready, 0f, 0f),
        };
        mine.Paw[LF] = new Vector3(0.5f, 0f, 1.5f) * bow;
        mine.Paw[RF] = new Vector3(-0.5f, 0f, 0.8f) * bow;
        _me.Be(mine, dt, 1f, 0.6f);

        var way = Way(_facing);
        Put(_it, _ground + way * 0.1f, _facing + Mathf.Pi + s * Mathf.DegToRad(74f) * (1f - Rise(t, 0.05f, 0.5f)), dt, 16f);
        Put(_me, _ground - way * Mathf.Lerp(0.082f, 0.122f, Rise(hop, 0f, 1f)), _facing, dt, 22f);
        if (_for < Looses) return;
        _gap = To.Length();
        _spin = 0f;
        Now(Part.Clash);
    }

    /// <summary>
    /// Its turn: up on its hind legs over the kitten, both paws wide, to pull it down, leaning on it and slipping off to one side. The kitten,
    /// back on its haunches and turned half away, wards it off with one paw and hooks at it with the other.
    /// </summary>
    private void Clash(float dt)
    {
        Near("Clash", dt);
        float t = _for, s = _side, over = Rise(t, 0f, 0.26f) * (1f - Rise(t, Clashes - 0.32f, Clashes)), grips = Rise(t, 0.16f, 0.36f) * (1f - Rise(t, Clashes - 0.42f, Clashes - 0.2f));
        float sway = Drift(t * 4.4f, _it.Seed) * over, leans = Rise(t, 0.3f, Clashes - 0.2f), tread = t * Mathf.Tau * 2.9f;
        var key = new GestureKey(0f)
        {
            Lift = new(0.7f * sway, -0.7f * over, 1.6f * over), Pelvis = new(-39f * over + 8f * grips * leans, 7f * sway, s * (4f + 10f * leans) * over + 6f * sway), Chest = new((6f + 8f * leans) * over, -11f * sway, 6f * s * leans * over),
            Neck = new(14f * over + 13f * grips - 30f * Bell(t, 0.13f, 0.22f) - 26f * Bell(t, Clashes - 0.04f, 0.2f), 9f * sway, 0f), Head = new(15f * over, 8f * Drift(t * 5.7f, _it.Seed + 2f), -s * 15f * over),
            Tail = new(30f * over, 80f * Drift(t * 4.7f, _it.Seed + 1f), 0f), Ears = new(-36f, 10f, 0f), Shut = 0.35f * over,
        };
        // Wide, then closed on the kitten's shoulders, one higher than the other, pulling in turns.
        float tug = Drift(t * 6f, _it.Seed + 5f) * grips;
        key.Paw[LF] = new Vector3(Mathf.Lerp(2.6f, 0.5f, grips), 8.3f - 1.1f * leans + 0.9f * tug, Mathf.Lerp(3.2f, 5.7f, grips) - 0.8f * tug) * over;
        key.Paw[RF] = new Vector3(-Mathf.Lerp(2.9f, 0.7f, grips), 7.1f - 1.6f * leans - 0.9f * tug, Mathf.Lerp(2.7f, 5.1f, grips) + 0.8f * tug) * over;
        key.Turn[LF] = new Vector3(-30f + 40f * grips, 0f, -15f) * over;
        key.Turn[RF] = new Vector3(-30f + 40f * grips, 0f, 15f) * over;
        key.Paw[LH] = new Vector3(0.6f, 0.9f * Mathf.Max(0f, Mathf.Sin(tread)), 0.9f) * over;
        key.Paw[RH] = new Vector3(-0.6f, 0.9f * Mathf.Max(0f, -Mathf.Sin(tread)), -0.5f) * over;
        _it.Be(key, dt, 1f, 0.55f);
        _it.Cat.Roll(0f);

        // The paw on the far side fends, the near one hooks: twice, not at even times.
        float back = Rise(t, 0.06f, 0.32f) * (1f - Rise(t, Clashes - 0.25f, Clashes)), hook = Bell(t, 0.45f, 0.11f) + 0.8f * Bell(t, 0.71f, 0.09f), wind = Bell(t, 0.3f, 0.12f) + 0.7f * Bell(t, 0.6f, 0.07f);
        var (fends, hooks, o) = s > 0f ? (LF, RF, -1f) : (RF, LF, 1f);
        var mine = new GestureKey(0f)
        {
            Lift = new(-0.6f * sway, -2.1f * back, -0.7f * back), Pelvis = new((-25f - 7f * leans) * back, 9f * s * back, s * 9f * back - 5f * sway), Chest = new(4f * back, 12f * s * back - o * 13f * hook, 5f * s * back),
            Neck = new(11f * back - 10f * wind - 14f * Bell(t, 0.13f, 0.22f) - 14f * Bell(t, Clashes - 0.04f, 0.2f), -10f * s * back, 0f), Head = new(6f * back, -12f * s * back + 8f * Drift(t * 5f, _me.Seed + 2f), 17f * s * back),
            Tail = new(-25f * back, 70f * Drift(t * 5.1f, _me.Seed + 1f), 0f), Ears = new(-32f * back, 10f, 0f), Shut = 0.25f + 0.4f * hook,
        };
        mine.Paw[fends] = new Vector3(0.4f * o, 5.9f + 0.9f * tug, 3.9f - 1f * leans) * back;
        mine.Paw[hooks] = (new Vector3(o * 0.9f, 3.6f, 1.5f) + new Vector3(o * 2.4f, 2.4f, -0.6f) * wind + new Vector3(-o * 1.9f, 3.9f, 4.4f) * hook) * back;
        mine.Turn[fends] = new Vector3(-45f, 0f, 0f) * back;
        mine.Turn[hooks] = new Vector3(-20f + 40f * hook, 0f, -o * 25f * wind) * back;
        mine.Paw[LH] = new Vector3(0.6f, 0f, 1f) * back;
        mine.Paw[RH] = new Vector3(-0.6f, 0f, 1.3f) * back;
        _me.Be(mine, dt, 1.1f, 0.6f);
        _me.Cat.Roll(0f);

        // The one comes on, the other gives way before it, and they wheel round a little.
        _spin = Mathf.Lerp(_spin, s * 1.1f * over, 1f - Mathf.Exp(-dt * 5f));
        _round += _spin * dt;
        _gap = Mathf.MoveToward(_gap, Mathf.Lerp(0.2f, 0.155f, over), dt * 0.32f);
        var mid = _ground - Way(_facing) * (0.012f * Rise(t, 0f, 0.5f));
        Put(_it, mid + Way(_round) * (_gap / 2f + _yield), _round + Mathf.Pi, dt, 18f);
        Put(_me, mid - Way(_round) * (_gap / 2f + _yield), _round, dt, 14f);
        if (_for < Clashes) return;
        _gap = To.Length();
        (_it.From, _it.FromYaw, _watch) = (_it.Body.GlobalPosition, _it.Body.GlobalRotation.Y, 0f);
        Flee();
        Now(Part.Apart);
    }

    // ----- Apart -----

    /// <summary>The other, come down again: low, its ears back, its eyes on the kitten; then easing up.</summary>
    private static GestureKey Watching(float t)
    {
        float low = Rise(t, 0f, 0.3f) * (1f - Rise(t, Parts + Watches - 0.45f, Parts + Watches - 0.1f));
        return new GestureKey(0f) { Lift = new(0f, -1.3f * low, -0.6f * low), Neck = new(-6f * low, 0f, 0f), Tail = new(0f, 60f * low * Mathf.Sin(t * 8f), 0f), Ears = new(-26f * low, 8f * low, 0f) };
    }

    /// <summary>The kitten going backwards, low, in quick short steps, its paws staying where they are set down.</summary>
    private static GestureKey Backing(float t)
    {
        const float Stroke = 1.5f, Beat = 0.21f; // cm; seconds a step cycle
        float much = Rise(t, 0f, 0.08f) * (1f - Rise(t, Parts - 0.12f, Parts));
        var key = new GestureKey(0f) { Lift = new(0f, -1f * much, 0f), Neck = new(-14f * much, 0f, 0f), Ears = new(-26f * much, 0f, 0f) };
        foreach (int paw in new[] { LH, LF, RH, RF })
        {
            float p = Mathf.PosMod(t / Beat + (paw is LH or RF ? 0f : 0.5f), 1f);
            // Down, the floor carries it forward under the body; up, it goes back.
            key.Paw[paw] = (p < 0.5f ? new Vector3(0f, 0f, Mathf.Lerp(-Stroke, Stroke, p * 2f)) : new Vector3(0f, 1.1f * Mathf.Sin((p - 0.5f) * Mathf.Tau), Mathf.Lerp(Stroke, -Stroke, p * 2f - 1f))) * much;
        }
        return key;
    }

    /// <summary>It turns round to where it goes.</summary>
    private static void Turned(Fighter one)
    {
        one.Done();
        one.Cat.Roll(0f);
        (one.From, one.FromYaw, one.Turning) = (one.Body.GlobalPosition, one.Body.GlobalRotation.Y, true);
        one.Cat.AboutTurn(Mathf.AngleDifference(one.FromYaw, one.Yaw), 0f);
    }

    /// <summary>Round, and off; there, the other sits down. How it moves (metres a second).</summary>
    private Vector3 RunOff(Fighter one, float dt)
    {
        // The kitten runs; the other looks after it first, then trots off a little way aside.
        bool runs = one == _me;
        if (!runs && _watch < Watches)
        {
            _watch += dt;
            one.Be(Watching(Parts + _watch), dt, 1f, 0.8f);
            one.Cat.LookYaw = YawOf(-To);
            if (_watch < Watches) return Vector3.Zero;
            one.Cat.LookYaw = null;
            Turned(one);
        }
        if (one.Turning)
        {
            if (one.Cat.EndAbout(runs ? Gait.Run : Gait.Trot) || !one.Cat.Turning)
            {
                one.Turning = false;
                one.Walk.Going(runs ? 3 : 2);
                one.Walk.Runs = runs;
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

    /// <summary>Where each goes: the kitten far off, the other a little way and aside, never the one the other's mirror image.</summary>
    private void Flee()
    {
        foreach (var (one, away) in new[] { (_me, _round + Mathf.Pi), (_it, _round) })
        {
            float best = float.MinValue, most = one == _me ? 1f : 0.45f, aside = one == _me ? 0.2f * _side : 0.85f * _side;
            var from = one == _me ? _it.From - Way(_round) * 0.25f : _it.From;
            foreach (float off in new[] { 0f, 0.35f, -0.35f, 0.7f, -0.7f, 1f, -1f })
                foreach (float part in new[] { 1f, 0.8f, 0.6f, 0.4f })
                {
                    float yaw = away + off, far = most * part, worth = far - 0.15f * Mathf.Abs(off - aside);
                    if (worth <= best || !Free(from, yaw, far)) continue;
                    (best, one.To, one.Yaw) = (worth, from + Way(yaw) * far, yaw);
                }
            if (best > float.MinValue) continue;
            (one.To, one.Yaw) = (from + Way(away) * 0.05f, away);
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
        if (_it.There) _it.Cat.LookYaw = YawOf(-To);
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
                if (cost >= best || !Level(ref at) || Blocked(a + Vector3.Up * 0.06f, at + Vector3.Up * 0.06f)) continue;
                (best, _ground) = (cost, at);
            }
        return best < float.MaxValue;
    }

    private bool Level(ref Vector3 at)
    {
        const float Wide = 0.25f;
        if (FloorAt(at) is not { } level) return false;
        at.Y = level;
        for (int i = 0; i < 12; i++)
        {
            var off = Way(i * Mathf.Tau / 12f) * Wide;
            if (FloorAt(at + off) is not { } y || Mathf.Abs(y - level) > 0.008f || FloorAt(at + off * 0.55f) is not { } y1 || Mathf.Abs(y1 - level) > 0.008f) return false;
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
            if (FloorAt((from + way * d) with { Y = before }) is not { } y || Mathf.Abs(y - before) > (d > far - 0.12f ? 0.004f : 0.07f)) return false;
            before = y;
        }
        return true;
    }

    private float? FloorAt(Vector3 at) => Walker.Floor(_me.Body, at, _me.Body.GetRid(), _it.Body.GetRid());

    private bool Blocked(Vector3 from, Vector3 to)
    {
        using var query = PhysicsRayQueryParameters3D.Create(from, to, uint.MaxValue ^ CatController.SlopeLayer);
        (query.Exclude, query.HitFromInside) = ([_me.Body.GetRid(), _it.Body.GetRid()], true);
        return _me.Body.GetWorld3D().DirectSpaceState.IntersectRay(query).Count > 0;
    }
}
