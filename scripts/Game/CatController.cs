using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// The kitten as the player moves it. The stick (or the keys) says which way and how fast; the cat
/// picks the gait, and the body is carried over the floor at exactly the speed its paws push it,
/// so a planted paw never slides. Keys (or the right mouse button, ahead): it runs; with Shift held it
/// trots. Stick: part way it trots, all the way it runs; with the right shoulder held it trots. The walk is
/// left to the cat, on its way to a stop and round a turn: at 8 cm a second it is too slow to play with. Space (A) leaps, while running.
/// The head looks where the player looks, or where the cat is steered. The body turns only when
/// the player moves it: turning the camera alone leaves it where it stands.
/// </summary>
public partial class CatController : CharacterBody3D
{
    /// <summary>The camera the controls are read against: forward is away from it.</summary>
    public Node3D? View;

    /// <summary>For checking without hands: a script of moves in place of the controls.</summary>
    public System.Func<float, (Vector2 Way, int Rung, bool Leap)>? Driver;

    public PaperCat Cat { get; private set; } = null!;

    /// <summary>The cat to be, if not the player's kitten; it goes about by itself (<see cref="Driver"/>), neither hungry nor hurt, and notices nothing but what it is told to look at.</summary>
    public PaperCat? Other;

    /// <summary>What it looks at, one of those.</summary>
    public System.Func<Vector3?>? Regards;

    /// <summary>What the cat does by itself while the player leaves it alone.</summary>
    public CatIdle Idle { get; private set; } = null!;

    /// <summary>For checking: the same idle choices every run.</summary>
    public ulong? IdleSeed;

    /// <summary>The collision layer of the unseen slopes against small steps: they carry the cat's body, its paws stand on the step itself.</summary>
    public const uint SlopeLayer = 1u << 1;

    /// <summary>The layer of thin edges only the paws find: the body goes over them on unseen slopes.</summary>
    public const uint PawLayer = 1u << 9;

    /// <summary>
    /// A stair: the layer of the unseen incline through the middle of its slabs, that all but the paws take for the floor; and
    /// that of the slabs themselves, that only the paws find.
    /// </summary>
    public const uint StairLayer = 1u << 10, SlabLayer = 1u << 11;

    private int _rung; // the gait last asked for: 0 still, 1 walk, 2 trot, 3 run
    private float _time, _spin;

    /// <summary>The time its <see cref="Driver"/> is told.</summary>
    public float Clock => _time;
    private const float Gravity = 9.8f;

    public override void _Ready()
    {
        Controls.Ensure();
        Cat = Other ?? new PaperCat { Name = "Cat" };
        SetMeta(NoClimb, true); // no cat jumps onto another
        AddChild(Cat);
        Cat.Transition(Sleeps ? CatPose.Curled : CatPose.Sitting); // in its pose from the first frame
        Idle = new CatIdle(Cat, IdleSeed)
        {
            Log = Taken.Tools.Shot.Args.ContainsKey("idlelog"),
            // Room on the floor round it for a gesture or a pose that reaches out.
            Room = (half, ahead, behind) => !IsOnFloor() || (Supported(GlobalPosition, Rotation.Y, half, ahead, behind) && LevelUnder(half, ahead, behind)),
        };

        if (Sleeps) { Idle.Sleep(); Cat.Doze(); }

        // A capsule lying along the body, from the chest to the haunches, its bottom at the paws.
        AddChild(new CollisionShape3D
        {
            Shape = new CapsuleShape3D { Radius = 0.045f, Height = 0.17f },
            Position = new Vector3(0f, 0.046f, 0.01f),
            RotationDegrees = new Vector3(90f, 0f, 0f),
        });
        CollisionMask |= SlopeLayer | StairLayer;
        Cat.Grounded = () => IsOnFloor() || _turned;
        Cat.Ground = at =>
        {
            // The floor as it is seen: the unseen slopes at a kerb only carry the body.
            float y = GlobalPosition.Y;
            using var query = PhysicsRayQueryParameters3D.Create(at with { Y = y + SmallStep + 0.01f }, at with { Y = y - SmallStep - 0.01f }, uint.MaxValue ^ SlopeLayer ^ StairLayer);
            query.Exclude = [GetRid()];
            var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
            return hit.Count > 0 ? ((Vector3)hit["position"]).Y : null;
        };
        Cat.Incline = at =>
        {
            float y = GlobalPosition.Y;
            using var query = PhysicsRayQueryParameters3D.Create(at with { Y = y + SmallStep }, at with { Y = y - SmallStep }, StairLayer);
            var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
            return hit.Count > 0 ? ((Vector3)hit["position"]).Y : null;
        };
        FloorSnapLength = 0.09f; // down a small step (a kerb) it stays on its feet, never falling
        FloorMaxAngle = Mathf.DegToRad(40f);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        if (Other is null)
        {
            Live(dt);
            if (Faint(dt)) return;
            if (_leaving is { } left && left.Left(dt)) _leaving = null;
        }
        if (_isHeld) return;
        if (_romped is { } prey && prey.Left(dt)) _romped = null;
        var (way, rung, leap) = Driver?.Invoke(_time) ?? Read();
        SteeredWay = way;
        if (Rousing(dt, way, leap)) return;
        if (Driver is null && Input.IsActionJustPressed(Controls.Low)) Low();
        if (Driver is null)
        {
            PawHeld = Input.IsActionPressed(Controls.Paw);
            if (Controls.PawPressed) Paw();
        }
        if (_scuffle is not null && Scuffling(dt, way, leap)) return;
        StayLow(dt, way, ref rung, ref leap);
        if (leap && !Cat.Jumping && ByStair(Flat(GlobalBasis.Z))) leap = false; // on a stair, or right before it, it only walks and runs

        // A jump carries the cat by itself, from start to landing: the controls wait. So does an about-turn.
        // (Space meanwhile is kept a moment, for a jump over to another top.)
        if (leap || (Cat.Turning && _time - _leapLate < 0.1f)) _leapLate = _time;
        if (leap && Cat.Jumping && OverInstead(dt)) return;
        if (Cat.Jumping || _jumped)
        {
            Carry(dt, way.LengthSquared() > 0.01f, rung);
            return;
        }
        if (Cat.Turning || _turned)
        {
            // Nearly round: off at once if still asked to go, no pause; if not, its walk dies away.
            if (Cat.Turning && Cat.EndAbout(way.LengthSquared() < 0.01f ? Gait.Still : Able(rung)))
            {
                _turned = false;
                _rung = rung;
                _spin = 0f;
                if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"OFF {_time:0.00}s at={GlobalPosition}");
            }
            else
            {
                CarryRound();
                return;
            }
        }

        // Coming down off what it pushed, a step back: the controls wait that moment (Space is kept).
        if (_backing)
        {
            _leapAfter |= leap;
            BackOff(dt);
            return;
        }
        if (_leapAfter) (leap, _leapAfter) = (true, false);
        if (_startled > 0f && Startled(dt)) return;

        if (Crawling is not null)
        {
            Crawl(dt, way, rung);
            return;
        }

        // Which way, on the floor, from the camera's point of view.
        var forward = View is null ? Vector3.Back : -View.GlobalBasis.Z;
        forward = new Vector3(forward.X, 0f, forward.Z).Normalized();
        var right = forward.Cross(Vector3.Up);
        var wanted = forward * way.Y + right * way.X;
        float viewYaw = Mathf.Atan2(forward.X, forward.Z); // the model faces +Z
        wanted = HeldOut(way, wanted, viewYaw);
        wanted = HeldPushing(way, wanted);
        if (_boltFor > 0f) (_boltFor, wanted, rung, leap) = (_boltFor - dt, _boltWay, 3, false);
        if (_cuddle is not null && BeingFond(dt, way, wanted, leap)) return;
        if (_batting && Bat(dt, wanted, leap)) return;
        if (_bed is { } bed && GoToBed(bed, dt, wanted, leap)) return;
        if ((_rising -= dt) > 0f) (wanted, rung, leap) = (Vector3.Zero, 0, false); // backed out of a passage: up on its legs first
        bool mouth = ToCrawlway(ref wanted, ref rung, way); // a low passage it is led into
        if (mouth) leap = false;
        else ToPushable(ref wanted, ref rung);
        if (Crawling is not null)
        {
            Crawl(dt, way, rung);
            return;
        }
        bool still = wanted.LengthSquared() < 1e-4f;
        _held = !still;

        // Trotting up to a block to jump onto it, from too far to jump at once: on toward it, until
        // close enough to jump; steering away, or taking too long, gives it up (and a moment passes
        // before Space can start another).
        if (_runUp > 0f)
        {
            _runUp -= dt;
            var ahead0 = Flat(GlobalBasis.Z);
            if (_runUp <= 0f || (!still && wanted.Normalized().Dot(ahead0) < 0.5f)) _runUp = -0.3f;
            else
            {
                if (still) (wanted, still, rung) = (ahead0, false, 2);
                leap = true;
            }
        }
        else if (_runUp < 0f) _runUp = Mathf.Min(0f, _runUp + dt);
        if (_low && still) { } // lying low: the idle waits
        else if (still && !leap)
            Idle.Step(_drawnTo is null ? dt : dt * 0.4f); // with a drawing to look at, the rest comes seldom
        else Idle.Wake();

        // Another top across a gap: with Space, over to it, turning round first if need be.
        if ((leap || _time - _leapLate < 0.5f) && _overTo is null && _runUp <= 0f && !mouth && IsOnFloor()
            && (FindOver(still ? Flat(GlobalBasis.Z) : wanted.Normalized()) || (still && FindOver(forward)))) (leap, _leapLate) = (false, -9f);
        KeepOver(ref wanted, ref rung, ref still, dt);
        if (_overTo is not null) leap = false;

        // Asked to go back the way it came: it turns round on the spot (skidding first, if running)
        // rather than run round a wide curve.
        float? lookRound = null;
        bool reversing = false; // slowing to turn round: going on straight is not pushing on
        // (No leaping on the way it is asked to turn back from: round first. Space would keep it going that way.)
        if (leap && !still && _runUp <= 0f && Mathf.Abs(Mathf.AngleDifference(Rotation.Y, Mathf.Atan2(wanted.X, wanted.Z))) > AboutFrom) leap = false;
        if (!still && !leap && !_low && _upFor <= 0f && _runUp <= 0f && IsOnFloor() && Cat.CurrentPose == CatPose.Standing && !Cat.Gesturing)
        {
            float target = Mathf.Atan2(wanted.X, wanted.Z);
            float turn = Mathf.AngleDifference(Rotation.Y, target);
            // (Slowing for an edge already, it turns at once: there is no room to slow on.)
            if (Mathf.Abs(turn) > AboutFrom && Cat.Speed > AboutSpeed && !_edgeBraking)
            {
                reversing = true;
                // Going: first it slows, straight on, looking round already, its legs stepping all the way;
                // the last of its speed it loses in the turn itself.
                // (With a wall close ahead, in the room there is.)
                float room = NearestAhead(Flat(GlobalBasis.Z), 0.1f, most: 1.5f) - Nose - 0.03f;
                // (Begun afresh each time: slowed once, steered on, then back again, it would take itself for slowing already and run straight on, for ever.)
                if (!_slowing || _time - _slowedAt > 0.05f) Cat.SlowTo(Gait.Walk, Mathf.Clamp(1.6f * room / Cat.Speed, 0.12f, Cat.Face["aboutBrake"]));
                (_slowing, _slowedAt) = (true, _time);
                rung = _rung = 1;
                wanted = Flat(GlobalBasis.Z);
                lookRound = target;
            }
            else if (Mathf.Abs(turn) > AboutFrom)
            {
                Idle.Wake();
                _slowing = false;
                // No skid where it would slide over an edge or into a wall.
                float coming = Cat.Speed;
                if (Drop(0.07f + coming * 0.12f) is not null || NearestAhead(Flat(GlobalBasis.Z), 0.1f) < 0.2f) coming = 0f;
                // (This frame's stride first: the turn itself starts moving it from the next.)
                var on = Flat(GlobalBasis.Z) * coming * dt;
                if (coming > 0f && Supported(GlobalPosition + on, Rotation.Y)) GlobalPosition += on;
                _roundFrom = GlobalPosition;
                _roundYaw = Rotation.Y;
                // Round in a small U, as a rule; near an edge a tighter one, or round its front paws; facing one, round its hind ones, the body staying
                // back from it; where no way round keeps its paws on the floor, no about-turn: it turns
                // on the spot as ever, a step at a time.
                float? pivot = AboutPivot(turn, ref coming, out float wide);
                if (pivot is null) goto turning;
                Cat.AboutTurn(turn, coming, pivot.Value, wide);
                if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"ABOUT {_time:0.00}s turn={Mathf.RadToDeg(turn):0} pivot={pivot} coming={coming:0.00} from={GlobalPosition}");
                _rung = -1; // after it, whatever gait is asked for, at once
                _spin = 0f;
                CarryRound();
                return;
            }
        }

        turning: // (no room for an about-turn: on from here, never back to it, or the game hangs)

        // At an edge with a drop ahead it goes on down, in its stride; only trotting (Shift held), or if there is
        // no way down, it stops at it, and Space jumps down. (Only going the way it is steered: not off an edge it merely swings past, turning.) Space toward something it can reach jumps up onto it.
        if (!reversing) _slowing = false;
        var facing = Flat(GlobalBasis.Z);
        if (_overTo is { } over1 && !reversing)
        {
            GoOver(over1, dt);
            _rung = -1;
            return;
        }
        var asked = wanted; // the way the player pushes, whatever is there
        if (!still && !reversing && !mouth && IsOnFloor()) wanted = Along(wanted);
        bool toward = !still && _overTo is null && wanted.Normalized().Dot(facing) > 0.5f;
        // How far ahead the edge is, if near: it runs on until it must slow to stop at it, as at a wall.
        float? edgeAt = IsOnFloor() ? EdgeAhead(EdgeStop + Stopping(0.9f) + 0.12f) : null;
        bool edge = edgeAt is { } slit && !StepBeyond(facing, slit) && !((leap || _runUp > 0f) && SeatBefore(facing, slit));
        // Space toward a top across that is out of its reach, over a drop that would hurt: it stays up there, as long as that way is held.
        var onWay = still ? facing : wanted.Normalized();
        if (leap && edge && OutOfReach(onWay, edgeAt!.Value)) (_stays, leap) = (onWay, false);
        else if (_stays is { } off0 && (still || !edge || onWay.Dot(off0) < 0.7f)) _stays = null;
        // Space going at an edge, even slowing for it already: on, and down in its stride, never stopping.
        // A low step down (a terrace) needs no Space: down it goes, as it comes to it.
        // (Low, it goes down off nothing.)
        bool lowDown = edge && !_low && Drop(edgeAt!.Value + 0.03f) is { } fall0 && fall0 >= -LowStep;
        if (edge && toward && (leap || lowDown) && Cat.Speed > 0.05f) _runOff = true;
        if (!toward || still || !edge || _stays is not null) _runOff = false; // (an edge only glimpsed past a corner: else Space would do nothing from then on)
        if (_runOff || (edge && toward && wanted.Normalized().Dot(facing) > 0.85f && rung != 2 && !_low && !reversing && !_pushing && _stays is null && CanDown(facing, Mathf.Max(0f, edgeAt!.Value - 0.19f))))
        {
            if (IsOnFloor() && Drop(0.25f) is not null)
            {
                // This frame's stride first, then down from there: never a frame standing still.
                // (Not yet: back where it was, or it would go twice as far this frame.)
                var stood = GlobalPosition;
                Velocity = facing * Cat.Speed;
                Slide();
                if (TryDown(facing)) { _runOff = false; return; }
                GlobalPosition = stood;
            }
            edge = false;
            leap = false;
        }
        if (edge && toward)
        {
            // Once it has begun to slow for it, it goes on slowing, until it turns away.
            if (edgeAt - EdgeStop < Stopping(Cat.Speed)) _edgeBraking = true;
            if (_edgeBraking) rung = 0; // slows to a stop at the edge
        }
        else _edgeBraking = false;

        // A wall or a block ahead: going at it without Space, it slows in time to stop short of it,
        // where it would jump from, never running into it. (Space there jumps up, if it can.)
        var way0 = still ? facing : wanted;
        var sight = !mouth && _overTo is null && _runUp <= 0f && (still || wanted.Normalized().Dot(facing) > 0.3f) ? WallAhead(facing, way0) : null;
        float? wall = sight?.Distance;
        float stopAt = Cat.Face["jumpTakeoff"] * PaperMesh.Cm;
        // A low step up (a terrace) ahead: no slowing for it; near enough, up it goes, as with Space.
        if (!_low && sight is { Rise: { } rise } low && rise <= LowStep)
        {
            wall = null;
            if (toward && low.Distance <= stopAt + Cat.Speed * 0.25f && IsOnFloor() && TryUp(facing)) return;
        }
        // Something that can be pushed: stopped at it and still pushing on, it puts its forehead to it and pushes.
        bool pushed = _pushing;
        var load = !still && !leap && !_low && !reversing && _runUp <= 0f && IsOnFloor() ? LoadAhead(facing, asked) : null;
        if (load is null) (_leaning, _pushing) = (0f, false);
        else if (!_pushing && load.Value.Distance < stopAt + 0.2f && Cat.Speed < 0.15f && (_leaning += dt) > 0.08f) _pushing = true;
        if (pushed && !_pushing && _pushShare > 0f)
        {
            // Done with it: down on all fours again, a step back from it. (The way still held goes on that way, steered by the view again.)
            if (_pushHeld is { } kept) _heldOut = (kept.Held, Mathf.Atan2(kept.Way.X, kept.Way.Z) - viewYaw);
            _pushHeld = null;
            _leapAfter |= leap;
            _backing = true;
            _backFrom = Mathf.Max(0.001f, Nose - NearestAhead(facing, 0.08f));
            _rung = 0;
            Cat.SlowTo(Gait.Still, 0.2f);
            BackOff(dt);
            return;
        }
        if (_pushing)
        {
            // Close enough, up go its front paws onto it.
            float near1 = Mathf.Clamp((0.17f - load!.Value.Distance) / 0.065f, 0f, 1f); // (no higher than its paws reach)
            _pushShare = Mathf.Max(_pushShare, Mathf.Min(near1, _pushShare + dt / 0.28f));
            (wall, _stuck, wanted) = (null, null, load!.Value.Way);
            _pushHeld ??= (way.Normalized(), load.Value.Way);
            rung = 2;
        }
        // Once it has begun to slow for it, it goes on slowing (never speeding up again as it slows),
        // until it turns away.
        if (!still && !reversing && wall is { } w && w - stopAt < Stopping(Cat.Speed))
        {
            // Come upon late (round a corner): it stops in the room there is.
            if (!_braking && w - stopAt < Stopping(Cat.Speed) * 0.6f && Cat.Speed > 0.15f)
            {
                Cat.SlowTo(Gait.Still, Mathf.Clamp(2f * (w - Nose) / Cat.Speed, 0.15f, 0.6f));
                _rung = 0;
            }
            _braking = true;
        }
        else if (still || reversing || wall is null || wall > stopAt + Stopping(0.9f) + 0.3f) _braking = false;
        // What it stopped short of has gone on (a cart, rolling): after it.
        if (_braking && Cat.Speed < 0.03f && wall > stopAt + 0.15f) _braking = false;
        // Whatever it did not see coming: its legs going and its body not, it stops, until steered elsewhere.
        if (_stuck is { } at0 && (still || asked.Normalized().Dot(at0) < 0.8f)) _stuck = null;
        if (_stuck is not null && !reversing) _braking = true;
        if (leap)
        {
            if (IsOnFloor() && (edge ? TryDown(facing) : TryUp(facing))) return;
            // (Facing along a block it was pushed at slantwise: that one.)
            if (leap && !edge && IsOnFloor() && !still && asked.Normalized().Dot(facing) > 0.2f && TryUp(asked.Normalized())) return;
            if (wall < stopAt + Stopping(Cat.Speed) + 0.1f || _stuck is not null) leap = false; // nor a leap into a wall
            // Only with the way clear for the whole of it, where it faces and where it is turning to.
            if (leap && !(Clear(facing, LeapLong) && (still || Clear(wanted.Normalized(), LeapLong)))) leap = false;
            if (LowAhead(facing)) leap = false; // nor under something low
            if (edge || _runUp > 0f) leap = false; // no running leap off an edge, nor on the way to a block
        }

        if (Cat.Leaping && !Cat.LeapSure && !Clear(facing, Cat.LeapLeft * Cat.Speed)) Cat.NoLeap(); // turned toward something meanwhile
        if (_braking && _runUp <= 0f) rung = 0;
        // Something before its nose or a shoulder that it neither slows for already nor goes round in time: it slows down, in the room there is.
        _tight -= dt;
        if (!_braking && !_pushing && !_low && !mouth && !leap && !reversing && !Cat.LeapSure && Cat.Speed > 0.3f && IsOnFloor() && Before(facing) - Nose is var gap && gap < 0.16f * Cat.Speed)
        {
            if (_runUp > 0f) _runUp = -0.3f; // (on its way up to a jump it would have jumped by now)
            if (_tight <= 0f)
            {
                Cat.SlowTo(still ? Gait.Still : Gait.Walk, Mathf.Clamp(2f * gap / Cat.Speed, 0.12f, 0.3f));
                _rung = still ? 0 : 1;
            }
            _tight = 0.25f;
        }
        // Held up: no faster than a walk until it is clear.
        if (_tight > 0f && !_pushing) rung = Mathf.Min(rung, 1);
        // Turning away from a wall it stands at: round first, at a walk, then off.
        if (!_braking && rung > 1 && !still && !_pushing && wanted.Normalized().Dot(facing) < 0.98f && NearestAhead(facing, 0.1f) < stopAt + 0.06f)
        {
            rung = 1;
            if (_rung != 1 && IsOnFloor() && Cat.CurrentPose == CatPose.Standing && !Cat.Gesturing)
            {
                Cat.SlowTo(Gait.Walk, 0.25f);
                _rung = 1;
            }
        }

        // The head: where it is steered, or where the player looks.
        Cat.LookYaw = lookRound ?? (still ? viewYaw : Mathf.Atan2(asked.X, asked.Z));
        if (_pushing) (Cat.LookYaw, Cat.LookPitch) = (Rotation.Y, 0f);
        else if (View is not null) Cat.LookPitch = Mathf.RadToDeg(View.GlobalRotation.X) + 14f;
        if (Other is not null)
        {
            var eyes = GlobalPosition + Vector3.Up * 0.1f;
            if (Regards?.Invoke() is { } it) (Cat.LookYaw, Cat.LookPitch) = (Mathf.Atan2(it.X - eyes.X, it.Z - eyes.Z), Mathf.RadToDeg(Mathf.Atan2(it.Y - eyes.Y, Level(it - eyes).Length())));
            else if (still) (Cat.LookYaw, Cat.LookPitch) = (Rotation.Y, 0f);
        }
        else if (lookRound is null && !_pushing) Notice(dt, still);
        else Cat.Alert = false;

        if (rung != _rung)
        {
            _rung = rung;
            // Let go of, it runs on a while, slowing; stopping at an edge or short of a wall, it stops in time.
            bool letGo = still && rung == 0 && !_braking && !edge && !(wall - stopAt < Cat.Speed * Cat.Face["runStop"] * 0.6f);
            float seconds = _quick ? 0.1f : _gentle ? 0.3f : letGo ? Cat.Face["runStop"] : 0.6f;
            if (_low) GoLow(rung);
            else Cat.Transition(CatPose.Standing, Able(rung), seconds);
        }
        // Let go of, and running on toward a wall: it stops in time for it.
        else if (still && !_low && wall - stopAt < Stopping(Cat.Speed) && Cat.Speed > 0.1f)
        {
            if (!_stopShort) Cat.Transition(CatPose.Standing, Gait.Still, 0.6f);
            _stopShort = true;
        }
        if (!still || wall is null) _stopShort = false;
        _quick = _gentle = false;
        if (still) _slowing = false;
        if (leap && Cat.Leap())
        {
            Life.Tire(Life.Leapt);
            if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"LEAP {_time:0.00}s over={Cat.LeapLeft * Cat.Speed:0.00}m wall={wall:0.00}");
        }
        // Turning toward the way wanted, faster when slow: a cat turns on the spot more easily. The
        // turn gathers and eases off, never a fixed rate started and stopped at once.
        float speed = Cat.Speed, spin = 0f;
        if (wanted.LengthSquared() > 1e-4f && speed > 0.005f)
        {
            float target = Mathf.Atan2(wanted.X, wanted.Z);
            float turn = Mathf.AngleDifference(Rotation.Y, target);
            float most = Mathf.Lerp(1.7f, 2.4f, Mathf.Clamp(speed / 0.9f, 0f, 1f));
            spin = Mathf.Clamp(turn * 4f, -most, most);
        }
        _spin += (spin - _spin) * (1f - Mathf.Exp(-dt * 8f));
        // In a leap it does not turn toward what it would fly into.
        if (Cat.LeapSure && Mathf.Abs(_spin) > 0.05f && !Clear(facing.Rotated(Vector3.Up, 0.2f * Mathf.Sign(_spin)), Cat.LeapLeft * Cat.Speed)) _spin = 0f;
        // Never a paw over an edge: a turn, or a step, that would leave one in the air is not taken
        // (whatever has its paws on the floor keeps them there).
        bool standing = IsOnFloor() && Supported(GlobalPosition, Rotation.Y);
        bool pinned = standing && !Supported(GlobalPosition, Rotation.Y + _spin * dt);
        if (pinned) _spin = 0f;
        Rotation = Rotation with { Y = Rotation.Y + _spin * dt };

        var ahead = GlobalBasis.Z * speed;
        if (IsOnFloor() && Drop(0.05f) is not null) ahead = Vector3.Zero; // never over the edge by itself
        if (standing && !Supported(GlobalPosition + ahead * dt, Rotation.Y)) ahead = Vector3.Zero;
        if (wall is { } near && near <= Nose) ahead = Vector3.Zero;        // nor into a wall
        // No room at an edge to turn, nor to go on: back a little, until it can turn (or it would run on the spot for ever).
        pinned &= !still && !_pushing && ahead == Vector3.Zero;
        if (pinned && GlobalBasis.Z * -0.15f is var back && Supported(GlobalPosition + back * dt, Rotation.Y)) ahead = back;
        // Pushing: it goes as far as what it pushes gives way.
        if (_pushing && ahead != Vector3.Zero)
        {
            float free = Mathf.Max(0f, load!.Value.Distance - Mathf.Lerp(Nose, PaperCat.PushNear, _pushShare)), step = speed * dt;
            if (step > free) ahead = load.Value.Way * ((free + load.Value.Body.Push(load.Value.Way, step - free)) / dt);
        }
        Cat.PushOn(_pushShare, _pushing ? Mathf.Min(load!.Value.Distance, 0.2f) : PaperCat.PushNear);
        float fall = IsOnFloor() ? 0f : Velocity.Y - Gravity * dt;
        Velocity = new Vector3(ahead.X, fall, ahead.Z);
        if (IsOnFloor()) StepOnto(ahead, dt);
        var before = GlobalPosition;
        Slide();
        float went = dt > 0f ? (GlobalPosition - before).Dot(GlobalBasis.Z) / dt : speed;
        if (!pinned && speed > 0.04f && went < speed * 0.5f && ahead != Vector3.Zero && IsOnFloor())
        {
            // Caught on the brink of a kerb: eased up over it.
            var over = GlobalPosition + GlobalBasis.Z * 0.1f;
            var top = Ray(over + Vector3.Up * (SmallStep + 0.02f), over, solid: true);
            if (top.Count > 0 && (Vector3)top["normal"] != Vector3.Zero && ((Vector3)top["position"]).Y - GlobalPosition.Y is > 0.002f and var rise1)
                GlobalPosition += Vector3.Up * Mathf.Min(rise1 + 0.002f, 0.006f) + ahead * dt * 0.5f;
        }
        // Never its legs going and its body not, whatever holds it, seen coming or not: come round to where it is
        // pushed it stops at once, until steered elsewhere; still coming round, it only walks.
        _blocked = !pinned && !_pushing && speed > 0.04f && went < speed * 0.5f && IsOnFloor() ? _blocked + dt : 0f;
        if (_blocked > 0.045f && !Cat.LeapSure && reversing) Cat.SlowTo(Gait.Still, 0.08f); // held up while slowing to turn back: it turns from there
        else if (_blocked > 0.045f && !Cat.LeapSure)
        {
            if (_runUp > 0f) _runUp = -0.3f; // no way up to where it meant to jump from: it gives that up
            if (still)
            {
                if (!_low && _tight <= 0f) Cat.SlowTo(Gait.Still, 0.12f); // let go of, running on into it
                _tight = 0.25f;
            }
            else if (wanted.Normalized().Dot(Flat(GlobalBasis.Z)) > 0.9f)
            {
                if (_stuck is null && !_low)
                {
                    Cat.SlowTo(Gait.Still, 0.12f);
                    _rung = 0;
                }
                _stuck ??= asked.Normalized();
            }
            else
            {
                if (_tight <= 0f && _rung > 1 && !_low)
                {
                    Cat.SlowTo(Gait.Walk, 0.12f);
                    _rung = 1;
                }
                _tight = 0.25f;
            }
        }
    }

    private float _pushShare;       // how far up on what it pushes it is, 0 (on all fours) to 1
    private bool _backing;          // coming down off it, stepping back
    private float _backFrom;        // how far back it has to go
    private float _leapLate = -9f;  // when Space was last pressed
    private bool _leapAfter;        // Space pressed meanwhile

    private void BackOff(float dt)
    {
        float was = PaperCat.PushGone(_pushShare);
        _pushShare = Mathf.Max(0f, _pushShare - dt / 0.32f);
        GlobalPosition -= Flat(GlobalBasis.Z) * _backFrom * (PaperCat.PushGone(_pushShare) - was);
        Velocity = Vector3.Zero;
        Cat.PushOn(_pushShare, PaperCat.PushNear + _backFrom * PaperCat.PushGone(_pushShare), _backFrom);
        Cat.LookYaw = Rotation.Y;
        if (_pushShare <= 0f) _backing = false;
    }

    /// <summary>The things about that it can push.</summary>
    public readonly System.Collections.Generic.List<Pushable> Pushables = [];

    /// <summary>Up against something, pushing it.</summary>
    public bool Pushing => _pushing;

    private const float PushFrom = 1.3f, PushAside = 0.3f, PushAlong = 0.6f; // how far before a face, how far past its sides, and how nearly that way

    /// <summary>
    /// Going on, near the face of something it can push, more or less the way that would go: led to stand square
    /// before it, well within its width, and kept at it as it pushes. Steered away from it, it goes free.
    /// </summary>
    private void ToPushable(ref Vector3 wanted, ref int rung)
    {
        if (_low || _backing || _runUp > 0f || !IsOnFloor() || wanted.LengthSquared() < 1e-4f) return;
        var push = wanted.Normalized();
        foreach (var thing in Pushables)
        {
            if (thing.WayFor(thing.Line * (push.Dot(thing.Line) < 0f ? -1f : 1f)) is not { } way || push.Dot(way) < PushAlong) continue;
            var off = Level(GlobalPosition - thing.FaceFor(way));
            float along = off.Dot(way), wide = thing.Face.Wide;
            var aside = off - way * along;
            if (along is < -PushFrom or > -0.05f || aside.Length() > wide + PushAside || Mathf.Abs(GlobalPosition.Y - thing.GlobalPosition.Y) > 0.09f) continue;
            if (_pushing) { wanted = way; return; }
            var far = aside - aside.LimitLength(Mathf.Max(0.04f, wide - 0.1f)); // from where it would be well placed
            if (far.Length() > 0.02f && push.Dot(aside.Normalized()) > 0.25f) continue; // steered past it
            // To its place, then along to the face; not in close before it is lined up, or it would meet the corner.
            float on = far.Length() < 0.03f ? 0.3f : Mathf.Max(Mathf.Min(0.35f, -0.3f - along), -0.35f * far.Length());
            // Only a little out of place: slantwise, never straight aside (on a shelf it would face the wall, and stop).
            if (far.Length() < 0.15f) on = Mathf.Max(on, far.Length());
            wanted = (way * on - far).Normalized();
            if (along > -0.6f) rung = Mathf.Min(rung, wanted.Dot(Flat(GlobalBasis.Z)) < 0.75f ? 1 : 2);
            return;
        }
    }

    private float _leaning;   // how long it has pushed on, stopped at something that can be pushed
    private bool _pushing;
    private (Vector2 Held, Vector3 Way)? _pushHeld; // the way held as it began to push, and the way it pushes

    /// <summary>
    /// Pushing, the same way still held goes on pushing, however the view is turned: the player may go round the
    /// cat to look at it. Another way held is steering again, as the view stands now.
    /// </summary>
    private Vector3 HeldPushing(Vector2 way, Vector3 wanted)
    {
        if (_pushHeld is not { } held) return wanted;
        if (way.LengthSquared() < 0.01f || way.Normalized().Dot(held.Held) < 0.8f) { _pushHeld = null; return wanted; }
        return held.Way * way.Length();
    }

    /// <summary>What it could push, right ahead, squarely: how far its face is, and the way it would go.</summary>
    private (Pushable Body, float Distance, Vector3 Way)? LoadAhead(Vector3 facing, Vector3 asked)
    {
        var from = GlobalPosition + Vector3.Up * 0.08f;
        var hit = Ray(from, from + facing * 0.5f, solid: true);
        if (hit.Count == 0 || (Node)hit["collider"] is not Pushable body) return null;
        if (body.WayFor(facing) is not { } way || way.Dot(asked.Normalized()) < 0.8f || Flat((Vector3)hit["normal"]).Dot(-way) < 0.9f) return null;
        return (body, ((Vector3)hit["position"] - GlobalPosition).Dot(facing), way);
    }

    /// <summary>What the cat stands on has moved: the cat goes with it.</summary>
    public void Ride(Vector3 by)
    {
        GlobalPosition += by;
        _roundFrom += by; // an about-turn under way goes with it too
        Cat.Ride(by);
    }

    /// <summary>Whether it is on its feet somewhere, not in the middle of a jump.</summary>
    public bool Settled => !Cat.Jumping && !_jumped && IsOnFloor();

    private float _slowedAt = -1f; // when it last slowed to turn back
    private bool _stopShort;  // let go of, stopping sooner for a wall
    private float _blocked;   // how long its legs have gone and its body not
    private Vector3? _stuck;  // the way it was pushed when something stopped it
    private float _tight;     // held up while turning: how long it only walks yet

    /// <summary>
    /// Moves the body on. Now and then the engine's snap to the floor puts a body that rides right on the
    /// floor under it for a frame (the whole cat sinking in, and out again): put back on it at once.
    /// </summary>
    private void Slide()
    {
        bool stood = IsOnFloor();
        float was = GlobalPosition.Y;
        MoveAndSlide();
        var at = GlobalPosition;
        if (!stood || was - at.Y < 0.004f) return;
        var hit = Ray(at with { Y = was + 0.02f }, at);
        if (hit.Count > 0 && ((Vector3)hit["position"]).Y is var floor && floor > at.Y + 0.003f) GlobalPosition = at with { Y = floor };
    }

    /// <summary>A step lower than this (a kerb) is walked up, not jumped: no gathering, no pause.</summary>
    private const float SmallStep = 0.08f;

    /// <summary>
    /// Going at a small step (a kerb): as its body reaches it, it is lifted onto it, and goes on (a
    /// body sliding on the floor would stop dead against its face).
    /// </summary>
    private void StepOnto(Vector3 ahead, float dt)
    {
        float speed = ahead.Length();
        if (speed < 0.01f) return;
        var way = ahead / speed;
        var from = GlobalPosition + Vector3.Up * 0.012f;
        var hit = Ray(from, from + way * (0.12f + speed * dt), body: true);
        if (hit.Count == 0 || Flat((Vector3)hit["normal"]).Dot(-way) < 0.25f) return; // going at it, or slanting on
        if (((Vector3)hit["normal"]).Y > 0.3f) return; // a slope: walked up as it is
        var over = (Vector3)hit["position"] + way * 0.03f;
        var top = Ray(over + Vector3.Up * (SmallStep + 0.02f), new Vector3(over.X, GlobalPosition.Y, over.Z), body: true);
        if (top.Count == 0) return;
        float rise = ((Vector3)top["position"]).Y - GlobalPosition.Y;
        if (rise > 0.004f && rise < SmallStep) GlobalPosition += Vector3.Up * (rise + 0.002f);
    }

    // ----- Jumping up and down -----

    private bool _jumped;            // a jump has just ended: one more frame to settle on the floor
    private bool _runOff;            // Space running at an edge: down in its stride
    private bool _edgeBraking;       // slowing to stop at an edge
    private const float EdgeStop = 0.05f; // where it stops, short of an edge (it never goes over by itself)

    /// <summary>How far ahead an edge with a drop is, within <paramref name="most"/> metres.</summary>
    private float? EdgeAhead(float most)
    {
        for (float a = 0f; a <= most; a += 0.015f) if (Drop(a) is not null) return a;
        return null;
    }

    private float _runUp;            // walking up to a block to jump onto it: how long it may still take
    private bool _held;              // a way asked for this frame
    private bool _braking;           // slowing to stop short of a wall ahead
    private bool _quick;             // just landed: off again at once, at full speed if asked
    private Vector3 _jumpFrom;       // where the jump began
    private float _jumpYaw;

    /// <summary>Whether something open underneath to get up on (a seat, planks) begins before that edge, or as good as: with Space it goes up there, not down.</summary>
    private bool SeatBefore(Vector3 facing, float edge)
    {
        for (float high = 0.1f; high < HighestUp; high += 0.02f)
        {
            var at = GlobalPosition + Vector3.Up * high;
            if (Ray(at, at + facing * (edge + NarrowGap)) is { Count: > 0 } hit && ((Node)hit["collider"]).HasMeta(Seat)) return true;
        }
        return false;
    }

    /// <summary>The highest it jumps up onto (metres): half a block. And the furthest it jumps down.</summary>
    private const float HighestUp = 0.56f, DeepestDown = 2.2f;

    /// <summary>A step no higher (nor deeper) than this, a terrace, is taken going on, with no Space and no stop.</summary>
    private const float LowStep = 0.2f;

    /// <summary>
    /// How high the top of what a ray met is, just past its face (metres); none if it is higher than
    /// anything the cat could get onto (looked for from above, it is still inside).
    /// </summary>
    private float? RiseOf(Vector3 met, Vector3 way)
    {
        var over = met + way * 0.06f;
        var top = Ray(over + Vector3.Up * (GlobalPosition.Y - over.Y + HighestUp + 0.3f), new Vector3(over.X, GlobalPosition.Y, over.Z), solid: true);
        if (top.Count == 0) return 0f;
        if (((Node)top["collider"]).HasMeta(NoClimb)) return null; // low or not, a wall: no keeping off it to jump
        return (Vector3)top["normal"] == Vector3.Zero ? null : ((Vector3)top["position"]).Y - GlobalPosition.Y;
    }

    private static Vector3 Flat(Vector3 v) => new Vector3(v.X, 0f, v.Z).Normalized();

    /// <param name="solid">Only what is solid (not the unseen slopes), met from inside it too, with no normal.</param>
    private Godot.Collections.Dictionary Ray(Vector3 from, Vector3 to, bool solid = false, bool body = false)
    {
        using var query = PhysicsRayQueryParameters3D.Create(from, to); // freed at once: many a frame
        query.Exclude = [GetRid()];
        query.CollisionMask = uint.MaxValue ^ SlabLayer;
        if (solid) (query.HitFromInside, query.CollisionMask) = (true, uint.MaxValue ^ SlabLayer ^ SlopeLayer);
        if (body) query.CollisionMask = uint.MaxValue ^ SlabLayer ^ PawLayer; // only what the body itself meets
        return GetWorld3D().DirectSpaceState.IntersectRay(query);
    }

    /// <summary>Whether a ray has met a stair from above: floor going up or down, no wall.</summary>
    private static bool Stair(Godot.Collections.Dictionary hit) =>
        hit.Count > 0 && ((Vector3)hit["normal"]).Y > 0.5f && ((CollisionObject3D)hit["collider"]).CollisionLayer == StairLayer;

    /// <summary>Whether it is on a stair, or one goes up or down right ahead.</summary>
    private bool ByStair(Vector3 facing)
    {
        var low = GlobalPosition + Vector3.Up * 0.04f;
        if (Stair(Ray(low, low + facing * 0.95f))) return true;
        foreach (float on in new[] { 0f, 0.3f, 0.6f, 0.9f })
            if (Stair(Ray(low + facing * on, low + facing * on + Vector3.Down * 0.35f))) return true;
        return false;
    }

    /// <summary>
    /// How far the floor drops (metres, negative) a little ahead, along the way it faces; none if the
    /// floor goes on there (a step it can walk down is no drop), nor if something stands in the way
    /// there (a wall going up is no drop).
    /// </summary>
    private float? Drop(float ahead)
    {
        var at = GlobalPosition + Flat(GlobalBasis.Z) * ahead;
        var low = Vector3.Up * 0.04f;
        if (Ray(GlobalPosition + low, at + low).Count > 0) return null;
        var hit = Ray(at + Vector3.Up * 0.05f, at + Vector3.Down * 0.08f);
        if (hit.Count > 0) return null;
        // Down a stair, or off its foot, the floor goes on, lower the further ahead.
        hit = Ray(at + Vector3.Up * 0.05f, at + Vector3.Down * (0.08f + 0.3f * ahead));
        if (hit.Count > 0 && (Stair(hit) || Stair(Ray(GlobalPosition + low, GlobalPosition - low)))) return null;
        hit = Ray(at + Vector3.Up * 0.05f, at + Vector3.Down * 3f);
        return hit.Count > 0 ? ((Vector3)hit["position"]).Y - GlobalPosition.Y : -3f;
    }

    /// <summary>A mark on a chair's leg: not a wall, it goes round it; and on its seat: jumped up onto by its edge, open under it.</summary>
    public const string Leg = "leg", Seat = "seat";

    /// <summary>The leg of a chair right in its way: the way past it, on the side it is nearer to already; none if there is none.</summary>
    private Vector3? RoundLeg(Vector3 way)
    {
        var side = way.Cross(Vector3.Up);
        float reach = 0.16f + 0.25f * Cat.Speed;
        foreach (float aside in new[] { 0f, -HalfWide, HalfWide })
        {
            var from = GlobalPosition + Vector3.Up * 0.1f + side * aside;
            var hit = Ray(from, from + way * reach, solid: true);
            if (hit.Count == 0 || !((Node)hit["collider"]).HasMeta(Leg)) continue;
            var to = Level(((Node3D)hit["collider"]).GlobalPosition - GlobalPosition);
            float off = to.Dot(side), clear = HalfWide + 0.04f - Mathf.Abs(off);
            if (clear <= 0f) continue;
            return (way * Mathf.Max(0.04f, to.Dot(way) - 0.05f) - side * (off < 0f ? -1f : 1f) * clear).Normalized();
        }
        return null;
    }

    /// <summary>A mark (metadata) on a body the cat never jumps onto, however low it is.</summary>
    public const string NoClimb = "no_climb";

    /// <summary>Whether what looks like an edge is but a slit before something higher (a bench, the chair drawn up to it): not a way down.</summary>
    private bool StepBeyond(Vector3 facing, float edge)
    {
        var from = GlobalPosition + Vector3.Up * 0.04f;
        return Ray(from, from + facing * (edge + 0.08f), solid: true).Count > 0;
    }

    /// <summary>
    /// Something it can jump up onto, ahead: the face of a block within reach, roughly the way it faces,
    /// its top no higher than half a block, with room on top. It jumps the way it is going, aslant too.
    /// </summary>
    private bool TryUp(Vector3 facing)
    {
        var from = GlobalPosition + Vector3.Up * 0.04f;
        var hit = Ray(from, from + facing * 1.0f);
        // (Or just past a corner, that its shoulder would meet.)
        var beside = facing.Cross(Vector3.Up) * 0.05f;
        if (hit.Count == 0) hit = Ray(from + beside, from + beside + facing * 1.0f);
        if (hit.Count == 0) hit = Ray(from - beside, from - beside + facing * 1.0f);
        // A seat on legs: its edge, over what lies beyond under it.
        bool seat = false;
        for (float high = 0.1f; high < HighestUp && !seat; high += 0.02f)
        {
            var at = GlobalPosition + Vector3.Up * high;
            if (Ray(at, at + facing * 1.0f) is not { Count: > 0 } edge || !((Node)edge["collider"]).HasMeta(Seat)) continue;
            if (hit.Count > 0 && !((Node)hit["collider"]).HasMeta(Leg) && Level((Vector3)hit["position"] - at).Length() < Level((Vector3)edge["position"] - at).Length()) break;
            (hit, seat) = (edge, true);
        }
        if (hit.Count == 0) return false;
        if (((Node)hit["collider"]).HasMeta(NoClimb)) return false;
        var normal = Flat((Vector3)hit["normal"]);
        if (normal.Dot(-facing) < 0.4f) return false; // too slanting
        var way = -normal;
        var face = (Vector3)hit["position"];
        float distance = (face - GlobalPosition).Dot(way);
        var over = face + way * 0.12f;
        var top = Ray(over + Vector3.Up * (HighestUp + 0.3f), new Vector3(over.X, GlobalPosition.Y, over.Z));
        if (top.Count == 0) return false;
        float up = ((Vector3)top["position"]).Y - GlobalPosition.Y;
        if (up < 0.08f || up > HighestUp) return false;
        // (Not through its back.)
        if (seat && Ray(GlobalPosition + Vector3.Up * (up + 0.1f), over with { Y = GlobalPosition.Y + up + 0.1f }, solid: true).Count > 0) return false;
        var landing = over + Vector3.Up * (up + 0.02f);
        if (Ray(landing, landing + Vector3.Up * 0.22f).Count > 0) return false; // no room on top
        var head = GlobalPosition + Vector3.Up * 0.1f;
        if (Ray(head, head + Vector3.Up * (up + 0.12f)).Count > 0) return false; // something overhead (under a table)

        // Too far to jump from here at the speed it goes: a cat walks up close first, it never springs
        // at a wall from afar. Coming at speed it starts further out: its speed slides it on as it gathers.
        float takeoff = Cat.Face["jumpTakeoff"] * PaperMesh.Cm;
        if (distance > takeoff + Cat.Speed * 0.25f + 0.02f)
        {
            if (_runUp == 0f) _runUp = 4f;
            return false;
        }
        _runUp = 0f;
        if ((Node)hit["collider"] is Pushable rolling) rolling.Brake();
        // The way it faces already, square to the edge or not, as far as its paws can still take the edge together
        // (turned square to it, it jerked round). Well onto it, not over its corner: at the nearest place on the edge
        // with room on both sides; what is left it goes sideways on its way up.
        var side = way.Cross(Vector3.Up);
        var heads = Flat(GlobalBasis.Z);
        float headed = Mathf.Clamp(Mathf.Atan2(heads.Dot(side), heads.Dot(way)), -MostSlant, MostSlant);
        float aim = OnTop(way, side, distance + 0.08f, up, (face - GlobalPosition).Dot(side), distance * Mathf.Tan(headed));
        float slant = Mathf.Clamp(Mathf.Atan2(aim, distance), -MostSlant, MostSlant);
        way = (way * Mathf.Cos(slant) + side * Mathf.Sin(slant)).Normalized();
        _jumpAside = side * (aim - distance * Mathf.Tan(slant));
        distance /= Mathf.Cos(slant);
        Begin(way, up, distance + 0.1f, distance, slant);
        return true;
    }

    private const float MostSlant = 0.6f;    // radians: how far from square it jumps up
    private const float OffCorner = 0.1f;    // how far from the ends of the edge it comes up onto it
    private Vector3 _jumpAside;              // how far it goes sideways on its way up

    /// <summary>
    /// Where along the edge of what it jumps onto to come up (metres to its side): at <paramref name="wish"/>, unless the top
    /// ends near there. Known to be there at <paramref name="known"/>; in the middle if it is narrow.
    /// </summary>
    private float OnTop(Vector3 way, Vector3 side, float ahead, float up, float known, float wish)
    {
        bool There(float s)
        {
            var at = GlobalPosition + way * ahead + side * s;
            var hit = Ray(at + Vector3.Up * (up + 0.25f), at + Vector3.Up * (up - 0.04f), solid: true);
            return hit.Count > 0 && (Vector3)hit["normal"] != Vector3.Zero && ((Vector3)hit["position"]).Y < GlobalPosition.Y + up + 0.04f;
        }
        // As far as it matters: past where it stands, with room to spare.
        float low = known, high = known, least = Mathf.Min(known, wish) - 2f * OffCorner, most = Mathf.Max(known, wish) + 2f * OffCorner;
        while (low > least && There(low - 0.02f)) low -= 0.02f;
        while (high < most && There(high + 0.02f)) high += 0.02f;
        return high - low < 2f * OffCorner ? (low + high) / 2f : Mathf.Clamp(wish, low + OffCorner, high - OffCorner);
    }

    private const float Square = 0.8f; // going at a wall more squarely than this (a cosine) it stops; less, it goes along it
    private const float Nose = 0.12f; // no nearer a wall than this (its middle to it)
    private const float HalfWide = 0.045f;

    /// <summary>
    /// What stands ahead, square enough across the way it wants to go (metres; none within reach), and,
    /// if it is low, how high it rises. A kerb is nothing: walked up, and looked past.
    /// </summary>
    private (float Distance, float? Rise)? WallAhead(Vector3 facing, Vector3 way)
    {
        (float Distance, float? Rise)? nearest = null;
        foreach (float high in new[] { 0.04f, 0.1f, 0.15f })
        {
            var from = GlobalPosition + Vector3.Up * high;
            var hit = Ray(from, from + facing * 1.5f, solid: true);
            if (hit.Count == 0 || Flat((Vector3)hit["normal"]).Dot(-way.Normalized()) < Square) continue;
            if (((Node)hit["collider"]).HasMeta(Leg) || Stair(hit)) continue; // it goes round that; and up a stair
            var met = (Vector3)hit["position"];
            float distance = (met - GlobalPosition).Dot(facing);
            if (nearest is { } n && n.Distance <= distance + 0.01f) continue;
            float? rise = RiseOf(met, facing);
            if (rise < SmallStep) continue;
            nearest = (distance, rise);
        }
        return nearest;
    }

    /// <summary>How far ahead the nearest thing is that its body, as wide as it is, would run into (metres; far if none): not a kerb, nor a chair's leg.</summary>
    /// <param name="square">How squarely it must stand to count (a cosine): less, it slides along it.</param>
    private float Before(Vector3 facing, float reach = 0.32f, float square = 0.5f)
    {
        float nearest = 99f;
        foreach (float aside in new[] { 0f, -HalfWide * 0.9f, HalfWide * 0.9f })
            foreach (float high in new[] { 0.04f, 0.1f })
            {
                var from = GlobalPosition + Vector3.Up * high + facing.Cross(Vector3.Up) * aside;
                var hit = Ray(from, from + facing * reach, solid: true);
                if (hit.Count == 0 || Flat((Vector3)hit["normal"]).Dot(-facing) < square || ((Node)hit["collider"]).HasMeta(Leg) || Stair(hit)) continue; // (glancing: it slides along)
                var met = (Vector3)hit["position"];
                float distance = (met - from).Length();
                if (distance < nearest && !(RiseOf(met, facing) < SmallStep)) nearest = distance;
            }
        return nearest;
    }

    private const float LeapLong = 0.9f; // metres, from Space to out of the leap at a run (measured: 0.64 to 0.89)

    /// <summary>Whether nothing stands in the way for so far, and room to stop after it.</summary>
    private bool Clear(Vector3 way, float far) => Before(way, far + Nose + 0.1f, 0.25f) > 90f;

    /// <summary>Whether something hangs low over it, or over where a running leap would take it.</summary>
    private bool LowAhead(Vector3 facing)
    {
        foreach (float on in new[] { 0f, 0.2f, 0.4f, 0.6f })
        {
            var from = GlobalPosition + facing * on + Vector3.Up * 0.08f;
            var hit = Ray(from, from + Vector3.Up * 0.3f, solid: true);
            if (hit.Count == 0) continue;
            return (Vector3)hit["normal"] != Vector3.Zero; // (begun inside something: that stands on the floor, it is no roof)
        }
        return false;
    }

    /// <summary>How far ahead anything stands, whichever way it lies, at a height (metres; far if nothing).</summary>
    private float NearestAhead(Vector3 way, float high, float aside = 0f, float most = 0.5f)
    {
        var from = GlobalPosition + Vector3.Up * high + way.Cross(Vector3.Up) * aside;
        var hit = Ray(from, from + way * most, solid: true);
        return hit.Count == 0 || Stair(hit) ? 99f : ((Vector3)hit["position"] - from).Length();
    }

    /// <summary>
    /// The way it goes, pushed one way: slantwise at a wall it turns to go along it, a little off it,
    /// rather than run into it; and round a corner it would only clip with a shoulder.
    /// </summary>
    private Vector3 Along(Vector3 wanted)
    {
        var way = wanted.Normalized();
        if (RoundLeg(way) is { } round) return round;
        var from = GlobalPosition + Vector3.Up * 0.1f;
        var hit = Ray(from, from + way * 1.2f, solid: true);
        if (hit.Count > 0 && !Stair(hit))
        {
            var normal = Flat((Vector3)hit["normal"]);
            float across = -normal.Dot(way);
            if (across is > 0.02f and < Square)
            {
                // From far enough out to come round in time at the speed it goes.
                float off = ((Vector3)hit["position"] - from).Length() * across;
                const float Keep = HalfWide + 0.03f;
                float room = 0.03f + 0.4f * Cat.Speed * across;
                float share = Mathf.Clamp((Keep + room - off) / room, 0f, 1.2f);
                share = share < 1f ? Mathf.Sqrt(share) : share; // most of it at once: it takes time to come round
                return (way + normal * across * share).Normalized();
            }
            if (across >= Square) return way;
        }
        float reach = 0.12f + 0.3f * Cat.Speed;
        float left = NearestAhead(way, 0.1f, -HalfWide, reach), right = NearestAhead(way, 0.1f, HalfWide, reach);
        if (left > 90f == right > 90f) return way; // clear, or a gap too narrow (it stops there)
        float near = 1f - Mathf.Min(left, right) / reach;
        return way.Rotated(Vector3.Up, (left < right ? -1f : 1f) * Mathf.Lerp(0.25f, 0.7f, near));
    }

    /// <summary>How far it goes on, slowing down to a stop from a speed (metres), a gait at a time (measured with drive=wall and walltrot).</summary>
    private static float Stopping(float speed) => speed > 0.01f ? 0.13f + 0.18f * speed : 0f;

    /// <summary>Down from the edge it stands at, if the floor below is no deeper than it can jump.</summary>
    private bool TryDown(Vector3 facing)
    {
        if (!CanDown(facing) || Drop(0.3f) is not { } down) return false;
        // How far ahead the edge is: it leans out over it.
        float edge = 0.3f;
        for (float a = 0f; a < 0.3f; a += 0.005f)
            if (Drop(a) is not null) { edge = a; break; }
        _jumpAside = Vector3.Zero;
        Begin(facing, down, 0.3f, edge);
        return true;
    }

    /// <summary>Whether it could go down from there, once it is <paramref name="on"/> metres further on.</summary>
    private bool CanDown(Vector3 facing, float on = 0f)
    {
        if (Drop(on + 0.3f) is not { } down || down > -0.08f || down < -DeepestDown) return false;
        // Nor onto what is not to be climbed.
        var start = GlobalPosition + facing * on;
        var below = start + facing * 0.3f;
        var land = Ray(below + Vector3.Up * 0.05f, below + Vector3.Down * 3f);
        if (land.Count > 0 && ((Node)land["collider"]).HasMeta(NoClimb)) return false;
        // Never down against a wall, nor into a gap it could not turn round in.
        foreach (float high in new[] { 0.1f, down + 0.1f })
        {
            var from = start + facing * (high > 0f ? 0f : 0.2f) + Vector3.Up * high;
            if (Ray(from, start + facing * 0.5f + Vector3.Up * high, solid: true).Count > 0) return false;
        }
        return true;
    }

    private void Begin(Vector3 way, float up, float ahead, float face = -1f, float slant = 0f)
    {
        _jumpFromYaw = Rotation.Y;
        _jumpFrom = GlobalPosition;
        _jumpYaw = Mathf.Atan2(way.X, way.Z);
        Idle.Wake();
        // The speed it comes with slides it on while it gathers, never closer to the face than where
        // it would take off from standing.
        float near = face >= 0f ? face - Cat.Face["jumpTakeoff"] * PaperMesh.Cm : ahead - 0.25f;
        float coming = up < 0f ? Cat.Speed : Mathf.Min(Cat.Speed, Mathf.Max(0f, near) * 2f / 0.5f); // down, it goes on with its speed
        Cat.Jump(up, ahead, coming, face, goOn: _held, slant: slant, turn: Mathf.AngleDifference(Rotation.Y, _jumpYaw), spin: _spin);
        _jumpSlide = (new Vector3(Mathf.Sin(Rotation.Y), 0f, Mathf.Cos(Rotation.Y)) - way) * coming;
        Life.Tire(coming > 0.5f ? Life.Leapt : Life.Jumped);
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"JUMP {_time:0.00}s up={up:0.00} ahead={ahead:0.00} coming={coming:0.00} aside={_jumpAside.Length():0.00} slant={Mathf.RadToDeg(slant):0} turn={Mathf.RadToDeg(Mathf.AngleDifference(Rotation.Y, _jumpYaw)):0} from={GlobalPosition}");
        _rung = -1; // after the landing it takes up whatever gait is asked for
        _spin = 0f;
    }

    private float _jumpFromYaw;  // the way it faced as the jump began
    private Vector3 _jumpSlide;  // its speed then, over the jump's own way

    /// <summary>Carries the cat along its jump, turned the way it goes while it gathers.</summary>
    private void Carry(float dt, bool going, int rung)
    {
        // Up on top and asked to go on: it goes, rather than settle first.
        bool down = Cat.JumpGoal.Up < 0f || Cat.JumpingOver;
        if (going) Cat.EndJump(Able(rung));
        else if (Cat.JumpingOver && Cat.JumpSettling && RunOut() is { } stop)
        {
            // Over a gap and nothing more asked: it does not stop dead, its way carries it on a few steps, slower and slower.
            Cat.EndJump(Asked(3));
            Cat.SlowTo(Gait.Still, stop);
            (going, rung) = (true, 0);
        }
        if (!Cat.Jumping)
        {
            // Landed: on the floor again, from the next frame moved as ever, quick into its gait. Down
            // and going on, it is already gathering into its gait, from the speed it landed with.
            _jumped = false;
            _quick = true;
            if (going && down) _rung = rung;
            if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"LANDED {_time:0.00}s at={GlobalPosition}");
            Velocity = going && down ? GlobalBasis.Z * Cat.Speed : Vector3.Zero; // running on: no frame standing still
            Slide();
            return;
        }
        _jumped = true;
        bool up = !Cat.JumpingOver && Cat.JumpGoal.Up > 0f && Cat.JumpGoal.Face >= 0f;
        Rotation = Rotation with { Y = up ? _jumpFromYaw + Cat.JumpTurned : Mathf.LerpAngle(Rotation.Y, _jumpYaw, 1f - Mathf.Exp(-dt * 14f)) };
        var c = Cat.JumpCarry;
        var basis = Basis.FromEuler(new Vector3(0f, _jumpYaw, 0f));
        GlobalPosition = _jumpFrom + basis * new Vector3(0f, c.Y, c.Z) + _jumpAside * Mathf.SmoothStep(0f, 1f, Cat.JumpReach);
        // (Its speed goes on the way it was going, and only then bends into the jump's.)
        if (up) GlobalPosition += _jumpSlide * 0.5f * Cat.JumpReach * (1f - Cat.JumpReach) * (1f - Cat.JumpReach);
        Velocity = Vector3.Zero;
        Cat.LookYaw = Rotation.Y;
    }

    // ----- Turning round -----

    private const float AboutFrom = 2.1f; // radians: asked to turn further than this, it turns round on the spot
    private const float AboutSpeed = 0.24f; // metres a second: slowed to this, it goes into the turn
    private bool _slowing;                 // slowing down to turn round
    private bool _gentle;                  // just turned round: off again, smoothly
    private Vector3 _roundFrom;
    private float _roundYaw;
    private bool _turned; // an about-turn has just ended

    /// <summary>
    /// Where to turn round so that its paws stay on the floor all the way round: the front paws, the
    /// middle, or the hind ones (cm ahead of the middle); null if none will do. Coming at speed, and
    /// that carries it too far, it turns without the drift.
    /// </summary>
    private float? AboutPivot(float turn, ref float coming, out float wide)
    {
        var start = Basis.FromEuler(new Vector3(0f, _roundYaw, 0f));
        // Clear of the walls too, if any way round is; if none, at least on the floor.
        foreach (bool clear in new[] { true, false })
        foreach (float c in coming > 0f ? [coming, 0f] : new[] { 0f })
            foreach (var (pivot, across) in new[] { (0f, 1f), (0f, 0.4f), (PaperCat.AboutPivotFront, 0.4f), (PaperCat.AboutPivotHind, 0.7f) })
            {
                bool all = true;
                foreach (var (yaw, at) in Cat.AboutPreview(turn, c, pivot, across))
                    if (!Supported(_roundFrom + start * at, _roundYaw + yaw) || Walled(start * at) || (clear && !Fits(_roundFrom + start * at, _roundYaw + yaw))) { all = false; break; }
                if (!all) continue;
                (coming, wide) = (c, across);
                return pivot;
            }
        wide = 1f;
        return null;
    }

    /// <summary>Whether a wall stands between where the about-turn begins and that far from it: never into one.</summary>
    private bool Walled(Vector3 off) =>
        off.Length() > 0.002f && Ray(_roundFrom + Vector3.Up * 0.1f, _roundFrom + Vector3.Up * 0.1f + off + off.Normalized() * 0.03f, solid: true).Count > 0;

    /// <summary>Whether the cat, there and so turned, would have its nose and its rump clear of the walls.</summary>
    private bool Fits(Vector3 at, float yaw)
    {
        var along = Basis.FromEuler(new Vector3(0f, yaw, 0f)).Z;
        var up = Vector3.Up * 0.1f;
        return Ray(at + up, at + up + along * 0.09f, solid: true).Count == 0 && Ray(at + up, at + up - along * 0.07f, solid: true).Count == 0;
    }

    /// <summary>
    /// Whether the cat, its middle at <paramref name="at"/> and turned to <paramref name="yaw"/>, has
    /// floor under all its paws: a box round them, <paramref name="half"/> to either side, from
    /// <paramref name="behind"/> back to <paramref name="ahead"/> on (metres).
    /// </summary>
    public bool Supported(Vector3 at, float yaw, float half = 0.018f, float ahead = 0.04f, float behind = 0.04f)
    {
        var basis = Basis.FromEuler(new Vector3(0f, yaw, 0f));
        foreach (var corner in new[] { new Vector3(-half, 0f, ahead), new Vector3(half, 0f, ahead), new Vector3(-half, 0f, -behind), new Vector3(half, 0f, -behind) })
        {
            var p = at + basis * corner;
            if (Ray(p + Vector3.Up * (SmallStep + 0.01f), p + Vector3.Down * (SmallStep + 0.01f), solid: true).Count == 0) return false; // a small step (a kerb), up or down, still holds it
        }
        return true;
    }

    /// <summary>Whether the floor round it is all at one height: no lying down across a kerb.</summary>
    private bool LevelUnder(float half, float ahead, float behind)
    {
        float low = float.MaxValue, high = float.MinValue;
        foreach (var corner in new[] { new Vector3(-half, 0f, ahead), new Vector3(half, 0f, ahead), new Vector3(-half, 0f, -behind), new Vector3(half, 0f, -behind) })
            if (Cat.Ground?.Invoke(ToGlobal(corner)) is { } y) (low, high) = (Mathf.Min(low, y), Mathf.Max(high, y));
        return high - low < 0.01f;
    }

    /// <summary>Carries the cat round its about-turn; once round, off again at once.</summary>
    private void CarryRound()
    {
        if (!Cat.Turning)
        {
            _turned = false;
            _gentle = true; // off again smoothly
            if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"ROUND {_time:0.00}s at={GlobalPosition}");
            return;
        }
        _turned = true;
        var (yaw, at) = Cat.AboutCarry;
        Rotation = Rotation with { Y = _roundYaw + yaw };
        GlobalPosition = _roundFrom + Basis.FromEuler(new Vector3(0f, _roundYaw, 0f)) * at;
        // On a stair, or at its ends, at the height it has there.
        if (Ray(GlobalPosition + Vector3.Up * 0.12f, GlobalPosition + Vector3.Down * 0.12f) is { Count: > 0 } floor && (Stair(floor) || Stair(Ray(_roundFrom + Vector3.Up * 0.05f, _roundFrom + Vector3.Down * 0.05f))))
            GlobalPosition = GlobalPosition with { Y = ((Vector3)floor["position"]).Y };
        Velocity = Vector3.Zero;
        Cat.LookYaw = Rotation.Y;
    }

    private static Gait Asked(int rung) => rung switch { 0 => Gait.Still, 1 => Gait.Walk, 2 => Gait.Trot, _ => Gait.Run };

    /// <summary>The way asked for just now (x right, y forward), whatever it is doing.</summary>
    public Vector2 SteeredWay { get; private set; }

    /// <summary>The controls: a way to go (x right, y forward), the gait for it, and a leap.</summary>
    private static (Vector2 Way, int Rung, bool Leap) Read()
    {
        var keys = Input.GetVector(Controls.Left, Controls.Right, Controls.Back, Controls.Forward);
        var stick = Input.GetVector(Controls.StickLeft, Controls.StickRight, Controls.StickBack, Controls.StickForward);
        bool leap = Input.IsActionJustPressed(Controls.Leap);
        bool trot = Input.IsActionPressed(Controls.Trot);
        if (keys.LengthSquared() > 0.01f)
            return (keys.Normalized(), trot ? 2 : 3, leap);
        float push = stick.Length();
        if (push < 0.2f) return (Vector2.Zero, 0, leap);
        return (stick / push, trot || push < 0.85f ? 2 : 3, leap);
    }
}
