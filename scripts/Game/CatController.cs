using Godot;
using Taken.Cat;

namespace Taken.Game;

/// <summary>
/// The kitten as the player moves it. The stick (or the keys) says which way and how fast; the cat
/// picks the gait, and the body is carried over the floor at exactly the speed its paws push it,
/// so a planted paw never slides. The player only trots or runs (the walk is left to the cat, on its
/// way from standing to a run and back). Keys (or the right mouse button, ahead): run; Shift trots.
/// Stick: part way trots, all the way runs (the right shoulder trots). Space (A) leaps, while running.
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

    /// <summary>What the cat does by itself while the player leaves it alone.</summary>
    public CatIdle Idle { get; private set; } = null!;

    /// <summary>For checking: the same idle choices every run.</summary>
    public ulong? IdleSeed;

    private int _rung; // the gait last asked for: 0 still, 1 walk, 2 trot, 3 run
    private float _time, _spin;
    private const float Gravity = 9.8f;

    public override void _Ready()
    {
        Controls.Ensure();
        Cat = new PaperCat { Name = "Cat" };
        AddChild(Cat);
        Cat.Transition(CatPose.Sitting); // sits, in its pose, from the first frame
        Idle = new CatIdle(Cat, IdleSeed)
        {
            Log = Taken.Tools.Shot.Args.ContainsKey("idlelog"),
            // Room on the floor round it for a gesture or a pose that reaches out.
            Room = (half, ahead, behind) => !IsOnFloor() || Supported(GlobalPosition, Rotation.Y, half, ahead, behind),
        };

        // A capsule lying along the body, from the chest to the haunches, its bottom at the paws.
        AddChild(new CollisionShape3D
        {
            Shape = new CapsuleShape3D { Radius = 0.045f, Height = 0.17f },
            Position = new Vector3(0f, 0.046f, 0.01f),
            RotationDegrees = new Vector3(90f, 0f, 0f),
        });
        FloorSnapLength = 0.09f; // down a small step (a kerb) it stays on its feet, never falling
        FloorMaxAngle = Mathf.DegToRad(40f);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        var (way, rung, leap) = Driver?.Invoke(_time) ?? Read();
        if (Driver is null && Input.IsActionJustPressed(Controls.Sit)) Sit();
        // Asked to sit: it lets go of the controls, slows and sits. Sat down with a direction still
        // held, it waits for it to be let go of before that can raise it again.
        if (_sitHold)
        {
            if (way.LengthSquared() < 0.01f && !leap) _sitHold = false;
            else (way, rung, leap) = (Vector2.Zero, 0, false);
        }
        if (_sitWanted) (way, rung, leap) = (Vector2.Zero, 0, false);

        // A jump carries the cat by itself, from start to landing: the controls wait. So does an about-turn.
        if (Cat.Jumping || _jumped)
        {
            Carry(dt, way.LengthSquared() > 0.01f);
            return;
        }
        if (Cat.Turning || _turned)
        {
            // Nearly round and still asked to go: off at once, no pause.
            if (Cat.Turning && way.LengthSquared() > 0.01f && Cat.EndAbout(rung switch { 2 => Gait.Trot, _ => Gait.Run }))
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
        turning:

        // Which way, on the floor, from the camera's point of view.
        var forward = View is null ? Vector3.Back : -View.GlobalBasis.Z;
        forward = new Vector3(forward.X, 0f, forward.Z).Normalized();
        var right = forward.Cross(Vector3.Up);
        var wanted = forward * way.Y + right * way.X;
        float viewYaw = Mathf.Atan2(forward.X, forward.Z); // the model faces +Z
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
        if (_sitWanted) { } // about to sit: the idle waits
        else if (still && !leap) Idle.Step(dt);
        else Idle.Wake();

        // Asked to go back the way it came: it turns round on the spot (skidding first, if running)
        // rather than run round a wide curve.
        bool reversing = false; // slowing to turn round: going on straight is not pushing on
        if (!still && !leap && _runUp <= 0f && IsOnFloor() && Cat.CurrentPose == CatPose.Standing && !Cat.Gesturing)
        {
            float target = Mathf.Atan2(wanted.X, wanted.Z);
            float turn = Mathf.AngleDifference(Rotation.Y, target);
            // (Slowing for an edge already, it turns at once: there is no room to slow on.)
            if (Mathf.Abs(turn) > AboutFrom && Cat.Speed > Cat.WalkSpeed + 0.02f && !_edgeBraking)
            {
                reversing = true;
                // Going: first it slows almost to a stop, straight on, its legs stepping all the way;
                // then it turns.
                if (!_slowing) Cat.SlowTo(Gait.Walk, Cat.Face["aboutBrake"]);
                _slowing = true;
                rung = _rung = 1;
                wanted = Flat(GlobalBasis.Z);
            }
            else if (Mathf.Abs(turn) > AboutFrom)
            {
                Idle.Wake();
                _slowing = false;
                // No skid where it would slide over an edge or into a wall.
                float coming = Cat.Speed;
                if (Drop(0.07f + coming * 0.12f) is not null || WallAhead(Flat(GlobalBasis.Z)) is < 0.15f) coming = 0f;
                _roundFrom = GlobalPosition;
                _roundYaw = Rotation.Y;
                // Round its front paws, as a rule; facing an edge, round its hind ones, the body staying
                // back from it; where no way round keeps its paws on the floor, no about-turn: it turns
                // on the spot as ever, a step at a time.
                float? pivot = AboutPivot(turn, ref coming);
                if (pivot is null) goto turning;
                Cat.AboutTurn(turn, coming, pivot.Value);
                if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"ABOUT {_time:0.00}s turn={Mathf.RadToDeg(turn):0} pivot={pivot} coming={coming:0.00} from={GlobalPosition}");
                _rung = -1; // after it, whatever gait is asked for, at once
                _spin = 0f;
                CarryRound();
                return;
            }
        }

        // At an edge with a drop ahead it stops rather than fall; pushing on toward it a moment, or
        // Space, jumps down. Space toward something it can reach jumps up onto it.
        var facing = Flat(GlobalBasis.Z);
        bool toward = !still && wanted.Normalized().Dot(facing) > 0.5f;
        // How far ahead the edge is, if near: it runs on until it must slow to stop at it, as at a wall.
        float? edgeAt = IsOnFloor() ? EdgeAhead(EdgeStop + Stopping(0.9f) + 0.12f) : null;
        bool edge = edgeAt is not null;
        // Space going at an edge, even slowing for it already: on, and down in its stride, never stopping.
        // A low step down (a terrace) needs no Space: down it goes, as it comes to it.
        bool lowDown = edge && Drop(edgeAt!.Value + 0.03f) is { } fall0 && fall0 >= -LowStep;
        if (edge && toward && (leap || lowDown) && Cat.Speed > 0.05f) _runOff = true;
        if (!toward || still) _runOff = false;
        if (_runOff)
        {
            if (IsOnFloor() && Drop(0.25f) is not null)
            {
                // This frame's stride first, then down from there: never a frame standing still.
                Velocity = facing * Cat.Speed;
                MoveAndSlide();
                if (TryDown(facing)) { _runOff = false; return; }
            }
            edge = false;
            leap = false;
        }
        if (edge && toward)
        {
            // Once it has begun to slow for it, it goes on slowing, until it turns away.
            if (edgeAt - EdgeStop < Stopping(Cat.Speed)) _edgeBraking = true;
            if (_edgeBraking) rung = 0; // slows to a stop at the edge
            if (Cat.Speed < 0.15f && !reversing) _pressing += dt; // pushing on, stopped there: down
        }
        else (_pressing, _edgeBraking) = (0f, false);

        // A wall or a block ahead: going at it without Space, it slows in time to stop short of it,
        // where it would jump from, never running into it. (Space there jumps up, if it can.)
        float? wall = toward && !leap && _runUp <= 0f ? WallAhead(facing) : null;
        float stopAt = Cat.Face["jumpTakeoff"] * PaperMesh.Cm;
        // A low step up (a terrace) ahead: no slowing for it; near enough, up it goes, as with Space.
        if (wall is { } low && StepAhead(facing) is { } rise && rise <= LowStep)
        {
            wall = null;
            // (Lower than a small step, a kerb, it is not jumped at all: walked up, below.)
            if (rise >= SmallStep && low <= stopAt + Cat.Speed * 0.25f && IsOnFloor() && TryUp(facing)) return;
        }
        // Once it has begun to slow for it, it goes on slowing (never speeding up again as it slows),
        // until it turns away.
        if (wall is { } w && w - stopAt < Stopping(Cat.Speed)) _braking = true;
        else if (wall is null || wall > stopAt + Stopping(0.9f) + 0.3f) _braking = false;
        if (_braking) rung = 0;
        if (leap || _pressing > 0.7f)
        {
            if (IsOnFloor() && (edge ? TryDown(facing) : TryUp(facing)))
            {
                _pressing = 0f;
                return;
            }
            if (edge || _runUp > 0f) leap = false; // no running leap off an edge, nor on the way to a block
        }

        // The head: where it is steered, or where the player looks.
        Cat.LookYaw = still ? viewYaw : Mathf.Atan2(wanted.X, wanted.Z);
        if (View is not null) Cat.LookPitch = Mathf.RadToDeg(View.GlobalRotation.X) + 14f;

        if (rung != _rung)
        {
            _rung = rung;
            // Let go of, it runs on a while, slowing; stopping at an edge or short of a wall, it stops in time.
            bool letGo = still && rung == 0 && !_braking && !edge;
            float seconds = _quick ? 0.1f : _gentle ? 0.3f : letGo ? Cat.Face["runStop"] : 0.6f;
            Cat.Transition(CatPose.Standing, rung switch { 0 => Gait.Still, 1 => Gait.Walk, 2 => Gait.Trot, _ => Gait.Run }, seconds);
        }
        _quick = _gentle = false;
        if (still) _slowing = false;
        if (leap) Cat.Leap();
        // Asked to sit, and stopped: it sits; left alone, the idle goes on from there.
        if (_sitWanted && Cat.Speed < 0.02f && IsOnFloor() && Cat.CurrentPose == CatPose.Standing && !Cat.Gesturing)
        {
            Idle.Wake();
            Cat.Transition(CatPose.Sitting, null, 0.8f);
            _sitWanted = false;
            _sitHold = true;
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
        // Never a paw over an edge: a turn, or a step, that would leave one in the air is not taken
        // (whatever has its paws on the floor keeps them there).
        bool standing = IsOnFloor() && Supported(GlobalPosition, Rotation.Y);
        if (standing && !Supported(GlobalPosition, Rotation.Y + _spin * dt)) _spin = 0f;
        Rotation = Rotation with { Y = Rotation.Y + _spin * dt };

        var ahead = GlobalBasis.Z * speed;
        if (IsOnFloor() && Drop(0.05f) is not null) ahead = Vector3.Zero; // never over the edge by itself
        if (standing && !Supported(GlobalPosition + ahead * dt, Rotation.Y)) ahead = Vector3.Zero;
        if (wall is { } near && near <= stopAt) ahead = Vector3.Zero;      // nor into a wall
        float fall = IsOnFloor() ? 0f : Velocity.Y - Gravity * dt;
        Velocity = new Vector3(ahead.X, fall, ahead.Z);
        if (IsOnFloor()) StepOnto(ahead, dt);
        Hop(ahead, dt);
        MoveAndSlide();
    }

    private float _hop = -1f; // how far through a little hop at a kerb (seconds), or none
    private float _hopRest;

    /// <summary>How far ahead the ground changes level by a kerb's height, up or down, if it does within a metre.</summary>
    private float? KerbAhead(Vector3 ahead)
    {
        float speed = ahead.Length();
        if (speed < 0.01f) return null;
        var way = ahead / speed;
        for (float d = 0.1f; d <= 1f; d += 0.05f)
        {
            var over = GlobalPosition + way * d;
            if (Ray(GlobalPosition + Vector3.Up * 0.1f, over + Vector3.Up * 0.1f).Count > 0) return null; // a wall before it
            var hit = Ray(over + Vector3.Up * (SmallStep + 0.02f), over + Vector3.Down * (SmallStep + 0.02f));
            if (hit.Count == 0) return null; // a drop, not a kerb
            float change = Mathf.Abs(((Vector3)hit["position"]).Y - GlobalPosition.Y);
            if (change > SmallStep) return null;
            if (change > 0.025f) return d;
        }
        return null;
    }

    /// <summary>
    /// A moment before the ground changes level by a kerb's height, up or down, a little hop: the
    /// body lifts a few centimetres and comes down past the edge (only the drawing: the body that
    /// collides goes on as it was, over the slope that is there).
    /// </summary>
    private void Hop(Vector3 ahead, float dt)
    {
        const float Time = 0.22f, High = 0.03f;
        // Running, it takes the kerb as it takes a leap with Space: the same leap, timed to be in the
        // air over the edge. Slower, a little hop of the body alone.
        if (_hopRest > 0f) _hopRest -= dt;
        if (_rung == 3 && _hop < 0f && _hopRest <= 0f && IsOnFloor() && !Cat.Leaping && Cat.Speed > 0.4f
            && KerbAhead(ahead) is { } kerb && kerb < 0.9f && !(WallAhead(Flat(GlobalBasis.Z)) is { } before && (before < kerb - 0.15f || (before > kerb + 0.1f && before < kerb + 0.4f))))
        {
            if (Cat.LeapOver(kerb / Mathf.Max(ahead.Length(), 0.1f))) { _hopRest = 1f; if (System.Array.IndexOf(OS.GetCmdlineUserArgs(), "poslog=1") >= 0) GD.Print($"KERBLEAP kerb={kerb:0.00}m t={_time:0.00}"); }
        }
        if (_rung == 3 || Cat.Leaping) { Cat.Position = Vector3.Zero; return; }
        if (_hop >= 0f)
        {
            _hop += dt;
            float t = Mathf.Clamp(_hop / Time, 0f, 1f);
            Cat.Position = new Vector3(0f, High * Mathf.Sin(Mathf.Pi * t), 0f);
            if (t >= 1f) (_hop, _hopRest) = (-1f, 0.35f);
            return;
        }
        Cat.Position = Vector3.Zero;
        if (_hopRest > 0f) return; // one hop a step, not another on its slope
        float speed = ahead.Length();
        if (speed < 0.3f || !IsOnFloor()) return;
        var way = ahead / speed;
        float reach = 0.1f + speed * Time * 0.6f; // where it will be at the hop's height
        var over = GlobalPosition + way * reach;
        var hit = Ray(over + Vector3.Up * (SmallStep + 0.02f), over + Vector3.Down * (SmallStep + 0.02f));
        if (hit.Count == 0) return;
        float change = Mathf.Abs(((Vector3)hit["position"]).Y - GlobalPosition.Y);
        if (change > 0.025f && change < SmallStep) _hop = 0f;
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
        var hit = Ray(from, from + way * (0.12f + speed * dt));
        if (hit.Count == 0 || Flat((Vector3)hit["normal"]).Dot(-way) < 0.25f) return; // going at it, or slanting on
        if (((Vector3)hit["normal"]).Y > 0.3f) return; // a slope: walked up as it is
        var over = (Vector3)hit["position"] + way * 0.03f;
        var top = Ray(over + Vector3.Up * (SmallStep + 0.02f), new Vector3(over.X, GlobalPosition.Y, over.Z));
        if (top.Count == 0) return;
        float rise = ((Vector3)top["position"]).Y - GlobalPosition.Y;
        if (rise > 0.004f && rise < SmallStep) GlobalPosition += Vector3.Up * (rise + 0.002f);
    }

    // ----- Jumping up and down -----

    private bool _jumped;            // a jump has just ended: one more frame to settle on the floor
    private float _pressing;         // how long the player has pushed on toward an edge
    private bool _runOff;            // Space running at an edge: down in its stride
    private bool _edgeBraking;       // slowing to stop at an edge
    private const float EdgeStop = 0.05f; // where it stops, short of an edge (it never goes over by itself)

    /// <summary>How far ahead an edge with a drop is, within <paramref name="most"/> metres.</summary>
    private float? EdgeAhead(float most)
    {
        for (float a = 0f; a <= most; a += 0.015f) if (Drop(a) is not null) return a;
        return null;
    }

    private bool _sitWanted; // asked to sit: slowing to sit down
    private bool _sitHold;   // sat down with a direction held: it waits for it to be let go of
    private float _runUp;            // walking up to a block to jump onto it: how long it may still take
    private bool _held;              // a way asked for this frame
    private bool _braking;           // slowing to stop short of a wall ahead
    private bool _quick;             // just landed: off again at once, at full speed if asked
    private Vector3 _jumpFrom;       // where the jump began
    private float _jumpYaw;

    /// <summary>The highest it jumps up onto (metres): half a block. And the furthest it jumps down.</summary>
    private const float HighestUp = 0.56f, DeepestDown = 2.2f;

    /// <summary>A step no higher (nor deeper) than this, a terrace, is taken going on, with no Space and no stop.</summary>
    private const float LowStep = 0.2f;

    /// <summary>How high the top of what stands ahead is, just past its face (metres); none if nothing is within reach.</summary>
    private float? StepAhead(Vector3 facing)
    {
        var from = GlobalPosition + Vector3.Up * 0.04f;
        var hit = Ray(from, from + facing * 1.0f);
        if (hit.Count == 0) return null;
        var over = (Vector3)hit["position"] + facing * 0.06f;
        var top = Ray(over + Vector3.Up * (HighestUp + 0.3f), new Vector3(over.X, GlobalPosition.Y, over.Z));
        return top.Count == 0 ? null : ((Vector3)top["position"]).Y - GlobalPosition.Y;
    }


    private static Vector3 Flat(Vector3 v) => new Vector3(v.X, 0f, v.Z).Normalized();

    private Godot.Collections.Dictionary Ray(Vector3 from, Vector3 to)
    {
        using var query = PhysicsRayQueryParameters3D.Create(from, to); // freed at once: many a frame
        query.Exclude = [GetRid()];
        return GetWorld3D().DirectSpaceState.IntersectRay(query);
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
        hit = Ray(at + Vector3.Up * 0.05f, at + Vector3.Down * 3f);
        return hit.Count > 0 ? ((Vector3)hit["position"]).Y - GlobalPosition.Y : -3f;
    }

    /// <summary>
    /// Something it can jump up onto, ahead: the face of a block within reach, roughly the way it faces,
    /// its top no higher than half a block, with room on top. It turns square to the face and jumps.
    /// </summary>
    private bool TryUp(Vector3 facing)
    {
        var from = GlobalPosition + Vector3.Up * 0.04f;
        var hit = Ray(from, from + facing * 1.0f);
        if (hit.Count == 0) return false;
        var normal = Flat((Vector3)hit["normal"]);
        if (normal.Dot(-facing) < 0.55f) return false; // too slanting
        var way = -normal;
        var face = (Vector3)hit["position"];
        float distance = (face - GlobalPosition).Dot(way);
        var over = face + way * 0.12f;
        var top = Ray(over + Vector3.Up * (HighestUp + 0.3f), new Vector3(over.X, GlobalPosition.Y, over.Z));
        if (top.Count == 0) return false;
        float up = ((Vector3)top["position"]).Y - GlobalPosition.Y;
        if (up < 0.08f || up > HighestUp) return false;
        var landing = over + Vector3.Up * (up + 0.02f);
        if (Ray(landing, landing + Vector3.Up * 0.22f).Count > 0) return false; // no room on top

        // Too far to jump from here at the speed it goes: a cat walks up close first, it never springs
        // at a wall from afar. Coming at speed it starts further out: its speed slides it on as it gathers.
        float takeoff = Cat.Face["jumpTakeoff"] * PaperMesh.Cm;
        if (distance > takeoff + Cat.Speed * 0.25f + 0.02f)
        {
            if (_runUp == 0f) _runUp = 4f;
            return false;
        }
        _runUp = 0f;
        Begin(way, up, distance + 0.1f, distance);
        return true;
    }

    /// <summary>How far ahead a wall is, low down, square enough across the way it faces (metres); none within reach.</summary>
    private float? WallAhead(Vector3 facing)
    {
        var from = GlobalPosition + Vector3.Up * 0.04f;
        var hit = Ray(from, from + facing * 1.5f);
        if (hit.Count == 0 || Flat((Vector3)hit["normal"]).Dot(-facing) < 0.55f) return null;
        return ((Vector3)hit["position"] - GlobalPosition).Dot(facing);
    }

    /// <summary>How far it goes on, slowing down to a stop from a speed (metres), a gait at a time (measured with drive=wall and walltrot).</summary>
    private static float Stopping(float speed) => speed > 0.01f ? 0.13f + 0.18f * speed : 0f;

    /// <summary>Down from the edge it stands at, if the floor below is no deeper than it can jump.</summary>
    private bool TryDown(Vector3 facing)
    {
        if (Drop(0.3f) is not { } down || down > -0.08f || down < -DeepestDown) return false;
        // How far ahead the edge is: it leans out over it.
        float edge = 0.3f;
        for (float a = 0f; a < 0.3f; a += 0.005f)
            if (Drop(a) is not null) { edge = a; break; }
        Begin(facing, down, 0.3f, edge);
        return true;
    }

    private void Begin(Vector3 way, float up, float ahead, float face = -1f)
    {
        _jumpFrom = GlobalPosition;
        _jumpYaw = Mathf.Atan2(way.X, way.Z);
        Idle.Wake();
        // The speed it comes with slides it on while it gathers, never closer to the face than where
        // it would take off from standing.
        float near = face >= 0f ? face - Cat.Face["jumpTakeoff"] * PaperMesh.Cm : ahead - 0.25f;
        float coming = up < 0f ? Cat.Speed : Mathf.Min(Cat.Speed, Mathf.Max(0f, near) * 2f / 0.5f); // down, it goes on with its speed
        Cat.Jump(up, ahead, coming, face, goOn: _held);
        if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"JUMP {_time:0.00}s up={up:0.00} ahead={ahead:0.00} coming={coming:0.00} from={GlobalPosition}");
        _rung = -1; // after the landing it takes up whatever gait is asked for
        _spin = 0f;
    }

    /// <summary>Carries the cat along its jump, turned square to it while it gathers.</summary>
    /// <summary>
    /// The sit key: standing, it sits (stopping first, if going); sitting or curled up, it stands.
    /// Pressed again while slowing to sit, it changes its mind. In a jump or a turn it does nothing.
    /// </summary>
    public void Sit()
    {
        if (Cat.Jumping || _jumped || Cat.Turning || _turned) return;
        if (Cat.CurrentPose == CatPose.Sitting || Cat.CurrentPose == CatPose.Curled)
        {
            (_sitWanted, _sitHold) = (false, false);
            Idle.Wake();
            Cat.Transition(CatPose.Standing, Gait.Still, 0.8f);
            _rung = 0;
            return;
        }
        _sitWanted = !_sitWanted;
        if (_sitWanted) Idle.Wake(); // a gesture under way stops
    }

    private void Carry(float dt, bool going)
    {
        // Up on top and asked to go on: it goes, rather than settle first.
        bool down = Cat.JumpGoal.Up < 0f;
        if (going) Cat.EndJump();
        if (!Cat.Jumping)
        {
            // Landed: on the floor again, from the next frame moved as ever, quick into its gait. Down
            // and going on, it is already gathering into its run, from the speed it landed with.
            _jumped = false;
            _quick = true;
            if (going && down) _rung = 3;
            if (Taken.Tools.Shot.Args.ContainsKey("jumplog")) GD.Print($"LANDED {_time:0.00}s at={GlobalPosition}");
            Velocity = going && down ? GlobalBasis.Z * Cat.Speed : Vector3.Zero; // running on: no frame standing still
            MoveAndSlide();
            return;
        }
        _jumped = true;
        Rotation = Rotation with { Y = Mathf.LerpAngle(Rotation.Y, _jumpYaw, 1f - Mathf.Exp(-dt * 14f)) };
        var c = Cat.JumpCarry;
        var basis = Basis.FromEuler(new Vector3(0f, _jumpYaw, 0f));
        GlobalPosition = _jumpFrom + basis * new Vector3(0f, c.Y, c.Z);
        Velocity = Vector3.Zero;
        Cat.LookYaw = Rotation.Y;
    }

    // ----- Turning round -----

    private const float AboutFrom = 2.1f; // radians: asked to turn further than this, it turns round on the spot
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
    private float? AboutPivot(float turn, ref float coming)
    {
        var start = Basis.FromEuler(new Vector3(0f, _roundYaw, 0f));
        foreach (float c in coming > 0f ? [coming, 0f] : new[] { 0f })
            foreach (float pivot in new[] { PaperCat.AboutPivotFront, 0f, PaperCat.AboutPivotHind })
            {
                bool all = true;
                foreach (var (yaw, at) in Cat.AboutPreview(turn, c, pivot))
                    if (!Supported(_roundFrom + start * at, _roundYaw + yaw)) { all = false; break; }
                if (!all) continue;
                coming = c;
                return pivot;
            }
        return null;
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
            if (Ray(p + Vector3.Up * 0.02f, p + Vector3.Down * (SmallStep + 0.01f)).Count == 0) return false; // a small step down (a kerb) still holds it
        }
        return true;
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
        Velocity = Vector3.Zero;
        Cat.LookYaw = Rotation.Y;
    }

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
        int rung = trot || push < 0.85f ? 2 : 3;
        return (stick / push, rung, leap);
    }
}
