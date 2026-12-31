using System.Collections.Generic;
using Godot;
using Taken.Tools;

namespace Taken.Game;

/// <summary>
/// The way out of the cellar: its shutter is down; away from it, on the left wall between the rack of bottles and the still's cask, at a cat's height, a button blinks orange
/// (<see cref="WallButton"/>): its pipe, along the walls to the motor, tells what it is for. Pressed (the paw key), the motor over the way in starts, trembling, its shaft turning, and
/// draws the shutter up, as far as it always stuck. For good: nobody is ever shut in. (A cask on ropes to be let go of by a knot was tried
/// and taken out: the user found it far-fetched.) All in the first lane's space.
/// </summary>
public partial class Alley
{
    private const float Shut = 0.012f, MotorPace = 0.17f;                // how far up the shutter is at first; how fast it goes up (metres a second)
    private static readonly Vector3 ButtonAt = new(CellarLeft + 0.015f, 0.135f, -3.17f), MotorAt = new(DoorX + 0.2f, DoorHigh + 0.2f, CellarFront - 0.015f);

    private StaticBody3D _cellarShutter = null!;
    private OmniLight3D _cellarSpill = null!;
    private WallButton _button = null!;
    private Node3D _motor = null!, _shaft = null!;
    private float _motorOn = -1f, _motorSpeed; // since it was started

    private void Motor(Pieces p)
    {
        // (The button on the left wall: out of it is +x. The motor on the wall round the way in: out of it is -z.)
        Color box = new(0.36f, 0.4f, 0.42f), yellow = new(0.8f, 0.6f, 0.18f);
        var plate = new Node3D { Position = ButtonAt, RotationDegrees = new Vector3(0f, 90f, 0f) };
        _cellar.AddChild(plate);
        Part(plate, new Vector3(0f, 0f, 0.008f), new Vector3(0.085f, 0.11f, 0.016f), yellow);
        Part(plate, new Vector3(0f, 0f, 0.0175f), new Vector3(0.06f, 0.06f, 0.004f), Iron);
        var cap = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.02f, BottomRadius = 0.022f, Height = 0.014f, RadialSegments = 14, Rings = 1 },
            Position = new Vector3(0f, 0f, 0.0255f), RotationDegrees = new Vector3(90f, 0f, 0f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
        };
        plate.AddChild(cap);
        var light = new OmniLight3D { Position = new Vector3(0f, 0.01f, 0.09f), OmniRange = 0.75f, OmniAttenuation = 1.2f, LightVolumetricFogEnergy = 0.3f, LightSpecular = 0.3f };
        plate.AddChild(light);
        _button = new WallButton { Name = "Button", Cap = cap, Light = light, Pressed = () => _motorOn = 0f };
        plate.AddChild(_button);

        // Its pipe: up the wall, over the shelves to the corner, along the next wall and down to the motor; held by clips.
        const float High = 1.72f, Round = 0.04f;
        float side = ButtonAt.X + 0.009f, z = MotorAt.Z - 0.009f, down = MotorAt.X;
        Vector3 up = new(side, High, ButtonAt.Z), corner = new(side, High, z), over = new(down, High, z);
        p.Bent(0.007f, Steel * 0.8f, ButtonAt + new Vector3(0.009f, 0.05f, 0f), up + Vector3.Down * Round, up + new Vector3(0f, -0.012f, 0.012f), up + Vector3.Back * Round,
            corner + Vector3.Forward * Round, corner + new Vector3(0.012f, 0f, -0.012f), corner + Vector3.Right * Round,
            over + Vector3.Left * Round, over + new Vector3(-0.012f, -0.012f, 0f), over + Vector3.Down * Round, new Vector3(down, MotorAt.Y + 0.08f, z));
        foreach (float y in new[] { 0.45f, 0.95f, 1.45f }) p.Box(new Vector3(side, y, ButtonAt.Z), new Vector3(0.02f, 0.012f, 0.032f), Iron);
        foreach (float at in new[] { -2.75f, -2.2f, -1.65f, -1.1f }) p.Box(new Vector3(side, High, at), new Vector3(0.02f, 0.032f, 0.012f), Iron);
        foreach (float at in new[] { -0.45f, 0.05f }) p.Box(new Vector3(at, High, z), new Vector3(0.012f, 0.032f, 0.02f), Iron);

        // The motor in its housing, fins on it, on a bracket; a shaft from it along the lintel to the other side, a drum on it.
        _motor = new Node3D { Position = MotorAt };
        _cellar.AddChild(_motor);
        var m = new Pieces();
        m.Box(new Vector3(0f, 0f, -0.012f), new Vector3(0.2f, 0.17f, 0.02f), Iron);
        m.Box(new Vector3(0f, 0f, -0.07f), new Vector3(0.17f, 0.13f, 0.1f), box);
        for (int i = 0; i < 6; i++) m.Box(new Vector3(-0.06f + i * 0.024f, 0f, -0.07f), new Vector3(0.007f, 0.146f, 0.114f), box * 0.8f);
        m.Box(new Vector3(-0.045f, 0f, -0.129f), new Vector3(0.05f, 0.05f, 0.004f), yellow);
        m.Into(_motor, Plain);
        float right = DoorX + DoorWide - 0.02f - MotorAt.X;
        p.Box(MotorAt + new Vector3(right, 0f, -0.045f), new Vector3(0.03f, 0.11f, 0.09f), Iron);
        _shaft = new Node3D { Position = MotorAt + new Vector3(0f, 0f, -0.07f) };
        _cellar.AddChild(_shaft);
        var s = new Pieces();
        s.Rod(new Vector3(0.085f, 0f, 0f), new Vector3(right, 0f, 0f), 0.013f, Steel, 6);
        foreach (float x in new[] { 0.2f, right - 0.09f })
        {
            s.Disc(new Vector3(x, 0f, 0f), Vector3.Right, 0.042f, 0.03f, yellow, 8);
            s.Disc(new Vector3(x, 0f, 0f), Vector3.Right, 0.03f, 0.046f, Iron, 8);
        }
        s.Into(_shaft, Plain);
        // (For checking other things: opened=1, or going the roof's way: it is open already.)
        if (!Shot.Args.ContainsKey("opened") && Shot.Args.GetValueOrDefault("drive") != "roof") return;
        _button.Already();
        _motorOn = 99f;
        Raise(HalfUp);
    }

    private void Raise(float up)
    {
        _cellarShutter.Position = _cellarShutter.Position with { Y = up };
        _cellarSpill.LightEnergy = Mathf.Lerp(0.3f, 1f, (up - Shut) / (HalfUp - Shut));
    }

    /// <summary>A frame of it: it starts a moment after the button, takes up its speed, and stops with a jolt where the shutter sticks.</summary>
    private void RunMotor(float dt)
    {
        if (_motorOn is < 0f or > 20f) return;
        float was = _motorOn;
        _motorOn += dt;
        if (was < 0.35f && _motorOn >= 0.35f)
        {
            // (Told as a point close by: what is far off it soon lets be.)
            var eyes = _player.GlobalPosition + Vector3.Up * 0.1f;
            _player.Behold(eyes + (_cellarShutter.GlobalPosition + Vector3.Up * 0.25f - eyes).Normalized());
        }
        if (_motorOn < 0.35f) return;
        float up = _cellarShutter.Position.Y;
        if (up < HalfUp) _view.Show(_first.ToGlobal(new Vector3(0.5f, 0.75f, -2.35f)), _first.ToGlobal(new Vector3(DoorX + DoorWide / 2f, 0.55f, EndWall)));
        if (up < HalfUp && _motorOn > 1f) // (it hums a moment first: the view is there as the shutter begins to move)
        {
            _motorSpeed = Mathf.MoveToward(_motorSpeed, MotorPace, dt * 0.35f);
            up = Mathf.Min(HalfUp, up + _motorSpeed * dt);
            Raise(up);
            _shaft.RotateX(-_motorSpeed / 0.042f * dt);
            if (up >= HalfUp)
            {
                (_button.Done, _motorOn, _motorSpeed) = (true, 10f, 0f);
                if (Shot.Args.ContainsKey("jumplog")) GD.Print($"SHUTTER up {up:0.00}");
            }
        }
        // It trembles while it works; stopped, it settles.
        float shake = up < HalfUp ? 1f : Mathf.Max(0f, 1f - (_motorOn - 10f) * 4f);
        _motor.Position = MotorAt + new Vector3(Mathf.Sin(_motorOn * 97f), Mathf.Sin(_motorOn * 131f + 1f), 0f) * 0.0012f * shake;
        if (shake <= 0f) _motorOn = 99f;
    }

    // ---- For checking ----

    /// <summary>
    /// drive=button: at the shut shutter (BARRED), at the button (BUTTON, SHUTTER), out under it at once, not waiting (OUT), and in again (IN); LATE: held somewhere, THROUGH: got by it shut.
    /// from=&lt;degrees&gt; off=&lt;metres&gt; facing=&lt;degrees&gt;: begins so far from the button, that much aside. away=&lt;s&gt;: stands still so long after pressing it (0.8: steered then, the view goes back sooner).
    /// </summary>
    private void PressButton()
    {
        _player.View = null;
        Vector3[] route = [new(0.8f, 0f, -1.1f), new(0.8f, 0f, 0f), new(0.3f, 0f, -2.2f), new(-0.2f, 0f, -3.1f), Vector3.Zero, new(0.3f, 0f, -2.2f), new(0.8f, 0f, -1.1f), new(0.8f, 0f, 0.6f), new(0.8f, 0f, -1.4f)];
        string[] says = ["", "", "", "", "PRESSED", "", "", "OUT", "IN"];
        int leg = 0;
        float began = 1f, pressed = 0f;
        var start = new Vector3(0.6f, 0.02f, -2.2f);
        if (Shot.Args.ContainsKey("from")) (leg, start) = (4, ButtonAt with { Y = 0.02f } + Vector3.Right.Rotated(Vector3.Up, Mathf.DegToRad(Shot.Number("from", 0f))) * Shot.Number("off", 0.35f));
        _player.Position = _first.ToGlobal(start);
        _player.Rotation = new Vector3(0f, _first.Rotation.Y + Mathf.DegToRad(Shot.Number("facing", 0f)), 0f);
        _player.Driver = t =>
        {
            if (t < 1f || leg >= route.Length) return (Vector2.Zero, 0, false);
            var at = _first.ToLocal(_player.GlobalPosition);
            void Next(string said)
            {
                if (said != "") GD.Print($"{said} {t:0.0}s at={at:0.00} shutter={_cellarShutter.Position.Y:0.000}");
                (leg, began) = (leg + 1, t);
            }
            if (leg == 4)
            {
                if (t > pressed && _button.Stands) { pressed = t + 2f; _player.Paw(); }
                if (!_button.Stands && t > pressed - 1f) Next(says[4]);
                else if (t > began + 9f) { GD.Print($"LATE at the button at={at:0.00}"); leg = 99; }
                return (Vector2.Zero, 0, false);
            }
            if (leg == 5 && t < began + Shot.Number("away", 0f)) return (Vector2.Zero, 0, false);
            var off = route[leg] - at;
            if (leg == 1) { if (t > began + 3f) Next(at.Z < EndWall ? "BARRED" : "THROUGH"); }
            else if (new Vector2(off.X, off.Z).Length() < 0.15f) Next(says[leg]);
            else if (t > began + 9f) { GD.Print($"LATE {leg} at={at:0.00}"); leg = 99; return (Vector2.Zero, 0, false); }
            var w = _first.GlobalBasis * off;
            return (new Vector2(-w.X, w.Z).Normalized(), 3, false);
        };
    }
}
