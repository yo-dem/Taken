# Taken

A 3D exploration and puzzle adventure: a white low-poly papercraft kitten explores mysterious,
melancholic ruins built on a 1 m block grid. No combat, no digging or building: the cat jumps,
climbs, balances, squeezes through gaps, pushes and drops existing objects, opens doors, solves
puzzles. Wordless environmental storytelling. PC only (keyboard/mouse and gamepad).

Godot 4.8 .NET, C# (.NET 10). No Blender: level pieces come from Godot primitives, CSG and
GridMap or small C# generators; the cat is generated in C# as rigid papercraft segments on a
code-driven skeleton with procedural animation. The user is a software engineer learning Godot
(plan in `docs/FASE-0.md`). Reply in Italian; code, comments and this file in English.

## Layout

`project.godot`, `Taken.csproj` / `Taken.sln`; scenes in `scenes/`, C# in `scripts/` (namespace
`Taken`), docs in Italian in `docs/`. Main scene: `scenes/test_room.tscn` (the cat in a grey room,
`scripts/Game/`); the cat viewer is `scenes/cat_viewer.tscn`.

## Commands

Godot has no `godot` alias on this machine (winget had no admin rights). The console executable:
`%LOCALAPPDATA%\Microsoft\WinGet\Packages\GodotEngine.GodotEngine.Mono_Microsoft.Winget.Source_8wekyb3d8bbwe\Godot_v4.8-stable_mono_win64\Godot_v4.8-stable_mono_win64_console.exe`
(the editor is the same name without `_console`).

```
dotnet build                                        # compile the C#
<godot_console> --headless --path . --quit-after 10 # run a few frames without a window
<godot_console> --path . -e                         # open the editor
```

Checking the cat (`scripts/Viewer/CatViewer.cs`), after `<godot_console> --path . res://scenes/cat_viewer.tscn --`: `shot=<png>`
saves a frame and quits, `pose=1..11` (standing, sitting, walk, trot, run, stretch, lick, look around, head shake, wash, asleep curled up; keys 1-9, 0, Z; J leaps while running), `strip=8` puts moments of
one step cycle in one picture (add `still=1`), `gaits=1` / `gestures=1` print how well the paws keep to the floor; B jumps onto a half block in place (`jumpat=<s>` holds it), N climbs down off one (`jumpup=-0.5`), G turns about (skidding if it was going), F shows only the fur sliders, M only the nose and mouth ones (shown alone when the viewer opens) (fur: shells in `PaperCat.cs`, `FurShader`, the body and the face each with their own; whiskers `PaperMesh.Whisker`; coat and whisker colour, patches (`PatchCode`); no length, a white coat and no patches draw the cat exactly as before).
Also run without `strip`/`gaits`, with the cycle running freely: some errors only show there.
The room (`scripts/Game/TestRoom.cs`): `shot=<png> frames=<n>` as above, `drive=1` moves the cat by a
fixed script (walk, run, leap, curve, trot, circles walking and running, stop, then the camera turns aside and far round: only the head follows; then the idle, a short story down to sleep that `idlelog=1` prints and `idleseed=<n>` varies, and a wake-up run) instead of the controls; `drive=jump jumplog=1` jumps up a half block, from it onto the lone block, and down again, `drive=jumprun` runs at them with Space held, on over the top and down the far side in its stride (`spaceto=<s>` lets go of Space then, `spaceat=<s>` presses it again), `drive=wall` (`walltrot`) runs at the half block, stops short of it, then jumps, `drive=about` turns round: running (skidding), from standing, trotting, `drive=jump edgeback=<s>` stands at the far edge of the lone block that long, then turns back (it must stay on the block), `drive=start startat=<s>` leaves it to its idle, then runs off, `drive=stop` lets go of a run, `drive=back` pulls back on it (slows, turns, off again), `drive=sit` tries the sit key (C) (`camyaw=` `camdist=` place the camera).
The meadow (`scenes/meadow.tscn`, `scripts/Meadow/`, shaders in `scenes/meadow/`): an atmosphere test after the user's game Alone (C:\Users\yodem\Dev\Alone, commit e03a744): terraces of 0.5 m tiles in 14 cm steps (the cat takes a step of up to 20 cm up or down by itself, going on: `LowStep` in `CatController`), grass made near the camera, Alone's cosmic sky ported to a sky shader (its colours are shown as Alone shows them, with no gamma: see the end of `cosmic_sky.gdshader`), fireflies, butterflies, a pond. `shot=` `frames=` `camyaw=` `campitch=` `camdist=` as in the room; `drive=run` runs straight on over the steps, `poslog=1` prints where the cat is and the FPS, `holecheck=1` looks for holes in the ground's collision. The sky's light is redone incrementally and the grass is made only within 11 m: a sky redone whole every frame made this PC's integrated AMD card reset (Vulkan device lost). The cat's material is a small
shader: Godot's "vertex colour is sRGB" turns the skinned cat black away from the world's origin.
