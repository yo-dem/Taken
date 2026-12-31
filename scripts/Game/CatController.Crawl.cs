using System.Collections.Generic;
using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// Crawling through a low place: near its mouth the cat is led onto its middle line, goes down flat, and creeps
/// along that line; steered back it turns round in there, tightly, bent double, and goes back nose first (only right at a
/// mouth, too narrow, backwards), until it is out at either end.
/// </summary>
public partial class CatController
{
    /// <summary>
    /// A passage too low to walk in: the middle of its floor from one mouth to the other, and which way along the
    /// floor lies to the right on the screen, seen from the side. It may bend on the way; Closed, one comes back out as one went in.
    /// </summary>
    public sealed record Crawlway(Vector3 From, Vector3 To, Vector3 Right)
    {
        /// <summary>Points in between, where it is not straight.</summary>
        public Vector3[] Bends = [];
        public bool Closed;

        /// <summary>The side there is more room on, to turn round by, going From to To: 1 left, -1 right.</summary>
        public int Roomier = 1;

        /// <summary>All of it, from the end one goes in by.</summary>
        public Vector3[] Line(bool turned) => turned ? [To, .. System.Linq.Enumerable.Reverse(Bends), From] : [From, .. Bends, To];

        /// <summary>So far along a line: where, and which way it goes there; on straight past its ends.</summary>
        public static (Vector3 At, Vector3 Way) On(Vector3[] line, float along)
        {
            for (int i = 1; ; i++)
            {
                var to = Level(line[i] - line[i - 1]);
                float far = to.Length();
                if (along <= far || i == line.Length - 1) return (line[i - 1] + to / far * along, to / far);
                along -= far;
            }
        }

        public static float Long(Vector3[] line)
        {
            float all = 0f;
            for (int i = 1; i < line.Length; i++) all += Level(line[i] - line[i - 1]).Length();
            return all;
        }
    }

    public readonly List<Crawlway> Crawlways = [];

    /// <summary>The passage it is in, flat on its belly; none otherwise.</summary>
    public Crawlway? Crawling { get; private set; }

    /// <summary>The way it went in, or, going back, the way out behind it.</summary>
    public Vector3 CrawlWay { get; private set; }

    // From the mouth (metres, the cat's middle): down from here, and up again so far out, past the far end and backing out.
    private const float CrawlFrom = 0.2f, CrawlOut = 0.09f, CrawlBackOut = 0.24f;

    private const float LedFrom = 1.2f;    // so near a mouth, along or aside, going on that way leads it in

    private Vector3[] _crawlLine = [];     // the passage, from where it went in
    private Vector3 _through;              // the way through, where it is now
    private float _crawlLong, _crawled;    // how long it is, and how far along it the cat is
    private int _crawlRight;               // on is to the right on the screen (1), or to the left (-1)
    private float _rising;                 // backed out: getting up, before it turns round
    private int _crawlTo;                  // 1 on, -1 backwards, 0 lying there, 2 turning round
    private int _crawlFace = 1;            // its nose on the way it went in, or (-1) back
    private float _crawlUp = 1f;           // -1: it went in with the key that is down (that one goes on, up is back)
    private float _crawlRound, _crawlSide; // turning round in there: how far (0 to 1), and which way
    private const float RoundFor = 1.05f, RoundRoom = 0.24f; // seconds; no nearer a mouth than this (there it goes backwards)
    private Vector2? _crawlHeld;           // the way held as it went in: on, as long as it is
    private (Vector2 Held, float Yaw)? _heldOut; // the way held as it came out, and the way it went, against the view

    /// <summary>
    /// The controls, near a passage's mouth and going on that way, however far to its side: led to its middle line.
    /// True if it is right at it, no faster than a trot then, and nothing there is a wall to it; lined up, it goes down.
    /// </summary>
    private bool ToCrawlway(ref Vector3 wanted, ref int rung, Vector2 way)
    {
        if (!IsOnFloor() || wanted.LengthSquared() < 1e-4f || _runUp > 0f || _pushing) return false;
        foreach (var crawlway in Crawlways)
            foreach (bool turned in new[] { false, true })
            {
                if (turned && crawlway.Closed) continue;
                var line = crawlway.Line(turned);
                var (from, to) = (line[0], line[1]); // (as far as its first bend)
                var on = Level(to - from).Normalized();
                var off = Level(GlobalPosition - from);
                float along = off.Dot(on);
                var aside = off - on * along;
                // (In already, by a turn that took it past the mouth: it goes down there, never through on its legs.)
                bool within = along > 0f && along < Level(to - from).Length() - 0.05f && aside.Length() < 0.2f;
                if (along < -LedFrom || along > 0f && !within || aside.Length() > LedFrom || Mathf.Abs(GlobalPosition.Y - from.Y) > 0.09f || wanted.Normalized().Dot(on) < 0.6f) continue;
                // Lined up near enough: the less, the nearer it is (creeping in, it is drawn to the middle).
                float near = within ? 0.12f : Mathf.Clamp(-along * 0.6f, 0.05f, 0.09f);
                bool close = along > -0.55f && aside.Length() < 0.32f;
                float turn = Mathf.Abs(Mathf.AngleDifference(Rotation.Y, Mathf.Atan2(on.X, on.Z)));
                if (Cat.CurrentPose == CatPose.Standing && !Cat.Gesturing && along > -CrawlFrom && aside.Length() < near && turn < 0.35f)
                {
                    (Crawling, CrawlWay, _through, _crawlLine, _crawlLong, _crawled) = (crawlway, on, on, line, Crawlway.Long(line), along);
                    _crawlRight = Mathf.Sign(crawlway.Right.Dot(Crawlway.On(crawlway.Line(false), 0f).Way)) * (turned ? -1 : 1);
                    (_crawlTo, _crawlHeld, _spin, _braking, _edgeBraking, _stuck) = (0, way, 0f, false, false, null);
                    _crawlUp = way.Y < -0.5f ? -1f : 1f;
                    (_crawlFace, _crawlRound) = (1, 0f);
                    _crawlSide = turned ? -crawlway.Roomier : crawlway.Roomier;
                    if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"CRAWL {_time:0.00}s at={GlobalPosition}");
                    return true;
                }
                // To the line, and along it: aimed at a point of it a little ahead, but not in before it is lined up.
                // (Close by the wall it goes along it, hardly drawing back.)
                float aim = aside.Length() < near ? along + 0.2f
                    : Mathf.Max(Mathf.Min(along + 0.35f, -0.16f - Mathf.Min(0.2f, aside.Length() * 0.4f)), along - aside.Length() * 0.35f);
                wanted = (from + on * aim - GlobalPosition) with { Y = 0f };
                wanted = wanted.Normalized();
                bool round = wanted.Dot(Flat(GlobalBasis.Z)) < 0.75f;
                if (close) rung = Mathf.Min(rung, round ? 1 : 2);
                return close;
            }
        return false;
    }

    private void Crawl(float dt, Vector2 way, int rung)
    {
        Idle.Wake();
        int want = CrawlAsked(way);
        if (want > 0 && Crawling!.Closed && _crawled > _crawlLong - 0.15f) want = 0; // as far as it goes
        // The other way: round first, where there is room; once begun it goes right round.
        if (_crawlRound <= 0f && want == -_crawlFace && _crawled > RoundRoom && (Crawling!.Closed || _crawled < _crawlLong - RoundRoom)) _crawlRound = 1e-4f;
        int go = _crawlRound > 0f ? 2 : want * _crawlFace;
        if (go != _crawlTo || Cat.Speed == 0f && go is 1 or -1)
        {
            Cat.SlowTo(go switch { 2 => CrawlTurn, 1 => CrawlOn, -1 => CrawlOff, _ => Gait.Lie }, go == 2 ? 0.18f : _rung == CrawlRung ? 0.35f : 0.28f);
            _crawlTo = go;
        }
        else if (_rung != CrawlRung) Cat.SlowTo(Gait.Lie, 0.28f);
        _rung = CrawlRung;
        if (want != 0) CrawlWay = _through * want;

        // Along the line, drawn to its middle and turned its way as it goes.
        float speed = Cat.Speed, share = 1f - Mathf.Exp(-dt * 7f);
        if (_crawlRound > 0f)
        {
            float was = Mathf.SmoothStep(0f, 1f, _crawlRound);
            _crawlRound = Mathf.Min(1f, _crawlRound + dt / RoundFor);
            Rotation = Rotation with { Y = Rotation.Y + _crawlSide * _crawlFace * Mathf.Pi * (Mathf.SmoothStep(0f, 1f, _crawlRound) - was) };
            Cat.Curl = _crawlSide * _crawlFace * Mathf.Sin(Mathf.Pi * _crawlRound);
            if (_crawlRound >= 1f)
            {
                (_crawlRound, _crawlFace, Cat.Curl) = (0f, -_crawlFace, 0f);
                if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"CRAWL ROUND {_time:0.00}s at={GlobalPosition:0.00}");
            }
        }
        else Rotation = Rotation with { Y = Rotation.Y + Mathf.AngleDifference(Rotation.Y, Mathf.Atan2(_through.X * _crawlFace, _through.Z * _crawlFace)) * share };
        var off = Level(GlobalPosition - Crawlway.On(_crawlLine, _crawled).At);
        var aside = off - _through * off.Dot(_through);
        var ahead = (_crawlTo == 2 ? Flat(GlobalBasis.Z) : _through * _crawlFace) * speed - (aside * 6f).LimitLength(Mathf.Abs(speed) * 0.6f);
        Velocity = ahead with { Y = IsOnFloor() ? 0f : Velocity.Y - Gravity * dt };
        Slide();
        Cat.LookYaw = Rotation.Y;
        Cat.LookPitch = 0f;
        Cat.Alert = false;
        Cat.PushOn(0f, PaperCat.PushNear);

        _crawled += Level(GlobalPosition - Crawlway.On(_crawlLine, _crawled).At).Dot(_through);
        _through = Crawlway.On(_crawlLine, _crawled).Way;
        float along = _crawled;
        bool first = along > 0f == _crawlFace > 0; // nose first
        float past = along > 0f ? along - _crawlLong : -along;
        if (past < (first ? CrawlOut : CrawlBackOut)) return;
        // Out: up on its legs, and off as it is asked; the way held goes on meaning the way it was going, until let go of.
        Crawling = null;
        (Cat.Curl, _crawlRound) = (0f, 0f);
        // (Going low by its own will: on as it is.)
        _rung = rung;
        if (_low) GoLow(rung);
        else Cat.Transition(CatPose.Standing, Able(first ? rung : 0), 0.4f);
        if (!first && !_low) (_rung, _rising) = (0, 0.42f);
        var forward = View is null ? Vector3.Back : -View.GlobalBasis.Z;
        _heldOut = way.LengthSquared() > 0.01f ? (way.Normalized(), Mathf.Atan2(CrawlWay.X, CrawlWay.Z) - Mathf.Atan2(forward.X, forward.Z)) : null;
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"OUT OF CRAWL {_time:0.00}s at={GlobalPosition}");
    }

    private static Vector3 Level(Vector3 v) => v with { Y = 0f };

    // A passage near by, or something to push: it looks at its mouth a moment, ears up, once as it comes near, and again now and then standing there.
    private const float NoticeFrom = 1.2f, NoticeFor = 1.5f, NoticeAgain = 15f;
    private Vector3? _noticed;             // the mouth it has seen
    private float _noticing;               // since when
    private float _noticePitch = -8f;      // how far up it looks at it (degrees)

    // Passages call it, and again; other things only from right by them (measured from its middle: its nose is 10 cm on), then not
    // again for minutes, and never one after another: turning to every plant it seemed distracted (the user's wish, asked twice).
    private const float LoadFrom = 0.7f, SmallFrom = 0.4f, PlantFrom = 0.3f, SmallFor = 0.9f, NoticeRest = 180f, GlanceRest = 15f;
    private float _glanced = -GlanceRest; // when it last glanced at such a thing
    private readonly System.Collections.Generic.Dictionary<object, float> _seenLast = [];
    private bool _glance; // only a glance at it, then on

    /// <summary>It looks at something there a moment, up on a wall perhaps.</summary>
    public void Behold(Vector3 at)
    {
        var eyes = GlobalPosition + Vector3.Up * 0.1f;
        (_noticed, _noticing, _glance, _noticePitch) = (at, 0f, false, Mathf.RadToDeg(Mathf.Atan2(at.Y - eyes.Y, Level(at - eyes).Length())));
    }

    /// <summary>After the head has been told where to look: a passage takes its eye. Shows the player where a cat fits in.</summary>
    private void Notice(float dt, bool still)
    {
        _noticing += dt;
        if (Drawn(dt)) return;
        var eyes = GlobalPosition + Vector3.Up * 0.1f;
        if (_noticed is { } last && ((_glance && _noticing > SmallFor) || eyes.DistanceTo(last) > NoticeFrom + 0.5f || (still && _noticing > NoticeAgain))) _noticed = null;
        if (_noticed is null)
        {
            foreach (var crawlway in Crawlways)
                foreach (bool turned in new[] { false, true })
                    if (!(turned && crawlway.Closed) && crawlway.Line(turned) is var line)
                        See(line[0] + Vector3.Up * 0.07f, line[1] - line[0], NoticeFrom);
            foreach (var thing in Pushables)
                foreach (float side in new[] { -1f, 1f })
                    if (thing.WayFor(thing.Line * side) is { } push)
                        See(thing.FaceFor(push) - push * 0.03f + Vector3.Up * 0.12f, push, LoadFrom, thing);
            // A button that opens the way on: as a passage does.
            foreach (var button in Buttons)
                if (button.Stands) See(button.Place, Level(button.Place - GlobalPosition), NoticeFrom);
            // Food and rest only when it needs them.
            foreach (var bowl in Bowls)
                if (bowl.Milk > 0f && Life.Food < 0.8f * Life.Most) See(bowl.GlobalPosition + Vector3.Up * 0.045f, Level(bowl.GlobalPosition - GlobalPosition), SmallFrom, bowl);
            if (Life.Health < 0.8f * Life.Most)
                foreach (var cushion in Cushions) See(cushion + Vector3.Up * 0.02f, Level(cushion - GlobalPosition), SmallFrom, cushion);
            // Plants, only for play: near enough to bat at, and not as it runs by.
            if (Cat.Speed < 0.5f)
                foreach (var plant in Plants)
                    if (plant.Stands && Level(plant.GlobalPosition - GlobalPosition) is var toPlant)
                        See(plant.GlobalPosition + Vector3.Up * 0.08f - toPlant.Normalized() * (Plant.Radius + 0.02f), toPlant, PlantFrom, plant);
            if (Cat.Speed < 0.5f)
                foreach (var wool in Wools) See(wool.GlobalPosition, Level(wool.GlobalPosition - GlobalPosition), SmallFrom, wool);
        }

        // From in front of it only, not from right by it, nor with its back to it, nor through things.
        void See(Vector3 at, Vector3 onward, float within, object? once = null)
        {
            var to = Level(at - eyes);
            if (_noticed is not null || to.Length() > within || to.Length() < (once is null or Pushable ? 0.35f : 0.12f) || to.Dot(Level(onward)) < 0f || Mathf.Abs(at.Y - eyes.Y) > 0.4f) return;
            if (Mathf.Abs(Mathf.AngleDifference(Rotation.Y, Mathf.Atan2(to.X, to.Z))) > (once is null ? 1.7f : 0.8f) || Ray(eyes, at).Count > 0) return;
            if (once is not null)
            {
                if (_time - _glanced < GlanceRest) return;
                if (_seenLast.TryGetValue(once, out float then) && _time - then < NoticeRest) return;
                _seenLast[once] = _glanced = _time;
            }
            (_noticed, _noticing, _glance, _noticePitch) = (at, 0f, once is not null, -8f);
            if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"NOTICE {_time:0.00}s {at} from {GlobalPosition}");
        }

        bool now = _noticed is not null && _noticing < (_glance ? SmallFor : NoticeFor);
        Cat.Alert = now;
        if (!now) return;
        var way = Level(_noticed!.Value - eyes);
        Cat.LookYaw = Mathf.Atan2(way.X, way.Z);
        Cat.LookPitch = _noticePitch;
    }

    /// <summary>The drawings not taken yet, where they hang and which way they face: they call it, again and again, until it goes to them.</summary>
    public System.Func<System.Collections.Generic.IEnumerable<(Vector3 At, Vector3 Front)>>? Drawings;

    private const float DrawnFrom = 3.2f, DrawnFor = 1.6f, DrawnRest = 0.8f; // from how far (metres), how long it looks, and how long between (seconds)
    private float _drawn;      // since it began to look at this one
    private Vector3? _drawnTo;

    /// <summary>Its head turns to a drawing, ears up, a moment; then as before, and to it again; with two, to one and the other.</summary>
    private bool Drawn(float dt)
    {
        if (Cat.Gesturing || Idle.Asleep)
        {
            // Washing, asleep: let be, and to it at once when that is done.
            (_drawn, _drawnTo, Cat.LooksSitting) = (0f, null, false);
            if (Idle.Asleep) Cat.Alert = false;
            return Idle.Asleep;
        }
        _drawn += dt;
        if (_drawnTo is null || _drawn > DrawnFor + DrawnRest || (_drawn < DrawnFor && !Sees(_drawnTo.Value)))
        {
            // The nearest first; after it the other, if it sees that too.
            Vector3? next = null;
            float best = float.MaxValue;
            foreach (var (at, front) in Drawings?.Invoke() ?? [])
            {
                float far = Level(at - GlobalPosition).Length() + (at == _drawnTo && !Beholding ? 10f : 0f);
                if (far >= best || (GlobalPosition - at).Dot(front) < 0.05f || !Sees(at)) continue;
                (best, next) = (far, at);
            }
            if (next is not null && Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"DRAWN {_time:0.00}s to {next:0.00} from {GlobalPosition:0.00}");
            (_drawnTo, _drawn) = (next, 0f);
        }
        bool now = _drawnTo is not null && (_drawn < DrawnFor || Beholding);
        Cat.LooksSitting = now;
        if (!now) return false;
        var to = _drawnTo!.Value - GlobalPosition - Vector3.Up * 0.12f;
        (Cat.LookYaw, Cat.LookPitch, Cat.Alert) = (Mathf.Atan2(to.X, to.Z), Mathf.RadToDeg(Mathf.Atan2(to.Y, Level(to).Length())), true);
        return true;

        // Near enough, not right behind it, and no wall between (asked as high up as it hangs, over what stands on the floor).
        bool Sees(Vector3 at)
        {
            var way = Level(at - GlobalPosition);
            return way.Length() < DrawnFrom && Hung.SameFloor(GlobalPosition.Y, at.Y) && Mathf.Abs(Mathf.AngleDifference(Rotation.Y, Mathf.Atan2(way.X, way.Z))) < 2.1f
                && Ray(GlobalPosition with { Y = at.Y }, at - way.Normalized() * 0.05f).Count == 0;
        }
    }

    private const int CrawlRung = -2;

    // In a passage a little quicker than when it creeps about by its own will; turning round, small quick steps.
    private static readonly Gait CrawlOn = Gait.Crawl with { Rate = 2.9f }, CrawlOff = Gait.CrawlBack with { Rate = -2.3f }, CrawlTurn = Gait.Crawl with { Rate = 3.4f, Sweep = 1.6f, Twist = 5f };

    /// <summary>On, back or neither: forward is on the way it went in; left and right are the screen's, seen from the side.</summary>
    private int CrawlAsked(Vector2 way)
    {
        if (way.LengthSquared() < 0.04f) { _crawlHeld = null; return 0; }
        var d = way.Normalized();
        if (_crawlHeld is { } held && held.Normalized().Dot(d) > 0.8f) return 1;
        _crawlHeld = null;
        float on = Mathf.Abs(d.Y) >= Mathf.Abs(d.X) ? d.Y * _crawlUp : d.X * _crawlRight;
        return on > 0f ? 1 : -1;
    }

    /// <summary>Just out of a passage, the way still held goes on the way it was going, whatever the view has done.</summary>
    private Vector3 HeldOut(Vector2 way, Vector3 wanted, float viewYaw)
    {
        if (_heldOut is not { } held) return wanted;
        if (way.LengthSquared() < 0.01f || way.Normalized().Dot(held.Held) < 0.8f) { _heldOut = null; return wanted; }
        return Vector3.Back.Rotated(Vector3.Up, viewYaw + held.Yaw) * way.Length();
    }
}
