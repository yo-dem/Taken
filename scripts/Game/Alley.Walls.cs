using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>For checking: the cat's legs may never go while its body does not, whatever it is up against.</summary>
public partial class Alley
{
    /// <summary>
    /// drive=walls (seed=<n>, only=<n> that try alone, space=1 with Space now and then, garage=1 only in the garage): set down anywhere in the level, again and again, it goes one way, then a little aside
    /// (or, one in three, the way held turns slowly, as the view does when playing). ONSPOT tells each time its legs went on with it held still.
    /// </summary>
    private void AgainstWalls()
    {
        const float Each = 3.6f, From = 0.9f;
        _player.View = null;
        var random = new RandomNumberGenerator();
        int seed = (int)Shot.Number("seed", 1f), only = (int)Shot.Number("only", -1f), shown = -1, spells = 0, tries = 0;
        var (way, gait, then, turning) = (Vector3.Back, 3, 0f, false);
        var (was, legs, spot, worst) = (Vector3.Zero, 0f, 0f, 0f);
        var (began, start) = (Vector3.Zero, Vector3.Zero);
        void Told(float t)
        {
            if (spot > 0.12f)
            {
                spells++;
                GD.Print($"ONSPOT seed={seed} try={shown} {t % Each:0.0}s for={spot:0.00}s legs={worst:0.00} at={began:0.00} from={start:0.00} way={Mathf.RadToDeg(Mathf.Atan2(way.X, way.Z)):0} then={Mathf.RadToDeg(then):0}{(turning ? " slowly" : "")} faces={Mathf.RadToDeg(_player.Rotation.Y):0} gait={gait} pushing={_player.Pushing}");
            }
            (spot, worst) = (0f, 0f);
        }
        _player.Driver = t =>
        {
            int n = only >= 0 ? only : (int)(t / Each);
            var at = _player.GlobalPosition;
            if (n != shown)
            {
                Told(t);
                if (n % 40 == 0) GD.Print($"TRIES {n} spells={spells}");
                shown = n;
                random.Seed = (ulong)(seed * 100003 + n);
                do start = Shot.Args.ContainsKey("garage") ? _end.ToGlobal(new Vector3(random.RandfRange(RoomLeft, RoomRight), 0f, random.RandfRange(RoomBack, -0.9f))) : random.Randf() < 0.3f ? new Vector3(random.RandfRange(0.1f, 13.9f), 0f, random.RandfRange(-3.4f, -0.6f)) : new Vector3(random.RandfRange(0.1f, 2.9f), 0f, random.RandfRange(-0.5f, 27.5f));
                while (!Free(ref start) && ++tries < 100000);
                way = Vector3.Back.Rotated(Vector3.Up, random.Randf() * Mathf.Tau);
                (gait, turning) = (random.Randf() < 0.25f ? 2 : 3, random.Randf() < 0.35f);
                then = random.RandfRange(-1.5f, 1.5f);
                _player.Position = start;
                _player.Rotation = new Vector3(0f, Mathf.Atan2(way.X, way.Z), 0f);
                _player.Velocity = Vector3.Zero;
                (was, legs) = (start, 0f);
                return (Vector2.Zero, 0, false);
            }
            const float Dt = 1f / 60f;
            float went = Mathf.Max(0f, (at - was).Dot(_player.GlobalBasis.Z)) / Dt;
            bool plain = _player.Settled && !_player.Cat.Turning && _player.Crawling is null;
            // Run into at speed: HIT, it should have slowed for it.
            if (t % Each > From && plain && legs > 0.5f && went < legs * 0.4f && spot == 0f) GD.Print($"HIT seed={seed} try={n} {t % Each:0.0}s legs={legs:0.00} at={at.X:0.00};{at.Z:0.00} faces={Mathf.RadToDeg(_player.Rotation.Y):0} way={Mathf.RadToDeg(Mathf.Atan2(way.X, way.Z)):0}");
            if (t % Each > From && plain && legs > 0.12f && went < legs * 0.5f)
            {
                if (spot == 0f) began = at;
                spot += Dt;
                worst = Mathf.Max(worst, legs);
            }
            else Told(t);
            (was, legs) = (at, _player.Cat.Speed);
            float into = t % Each;
            var held = turning ? way.Rotated(Vector3.Up, then * Mathf.Clamp((into - From) / 2.5f, 0f, 1f)) : into > 2.3f ? way.Rotated(Vector3.Up, then) : way;
            if (n % 4 == 0 && into > From + 0.7f) return (Vector2.Zero, 0, false); // one in four is let go of, running
            return into < From ? (Vector2.Zero, 0, false) : (new Vector2(-held.X, held.Z), gait, Shot.Args.ContainsKey("space") && (into + n * 0.23f) % 0.7f < 0.017f);
        };

        // Room for the cat there, on the ground.
        bool Free(ref Vector3 at)
        {
            var space = GetWorld3D().DirectSpaceState;
            using var down = PhysicsRayQueryParameters3D.Create(at + Vector3.Up * 0.3f, at + Vector3.Down * 0.2f, uint.MaxValue ^ CatController.SlopeLayer);
            down.HitFromInside = true;
            down.Exclude = [_player.GetRid()];
            var hit = space.IntersectRay(down);
            if (hit.Count == 0 || (Vector3)hit["normal"] == Vector3.Zero || ((Vector3)hit["position"]).Y > 0.07f) return false;
            at.Y = ((Vector3)hit["position"]).Y + 0.002f;
            using var room = new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = 0.13f }, Transform = new Transform3D(Basis.Identity, at + Vector3.Up * 0.16f), CollisionMask = uint.MaxValue ^ CatController.SlopeLayer, Exclude = [_player.GetRid()] };
            return space.IntersectShape(room, 1).Count == 0;
        }
    }
}
