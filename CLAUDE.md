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
`Taken`), docs in Italian in `docs/`. Main scene: `scenes/alley.tscn` (the lane by night, below); the grey test room is `scenes/test_room.tscn` (the cat in a grey room,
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
one step cycle in one picture (add `still=1`), `gaits=1` / `gestures=1` print how well the paws keep to the floor; B jumps onto a half block in place (`jumpat=<s>` holds it), N climbs down off one (`jumpup=-0.5`), G turns about (a small U it walks round, slowing first if it was going), F shows only the fur sliders, M only the nose and mouth ones (shown alone when the viewer opens) (fur: shells in `PaperCat.cs`, `FurShader`, the body and the face each with their own; whiskers `PaperMesh.Whisker`; coat and whisker colour, patches (`PatchCode`); no length, a white coat and no patches draw the cat exactly as before).
Also run without `strip`/`gaits`, with the cycle running freely: some errors only show there.
The room (`scripts/Game/TestRoom.cs`, run as `<godot_console> --path . res://scenes/test_room.tscn -- ...`, it is no longer the main scene): `shot=<png> frames=<n>` as above, `drive=1` moves the cat by a
fixed script (walk, run, leap, curve, trot, circles walking and running, stop, then the camera turns aside and far round: only the head follows; then the idle, a short story down to sleep that `idlelog=1` prints and `idleseed=<n>` varies, and a wake-up run) instead of the controls; `drive=jump jumplog=1` jumps up a half block, from it onto the lone block, and down again, `drive=jumprun` runs at them with Space held, on over the top and down the far side in its stride (`spaceto=<s>` lets go of Space then, `spaceat=<s>` presses it again), `drive=wall` (`walltrot`) runs at the half block, stops short of it, then jumps, `drive=about` turns round: running, from standing, trotting (`pawlog=1` prints the cat's place, its paws and how long its legs are drawn, each frame), `drive=jump edgeback=<s>` stands at the far edge of the lone block that long, then turns back (it must stay on the block), `drive=start startat=<s>` leaves it to its idle, then runs off, `drive=stop` lets go of a run, `drive=back` pulls back on it (slows, turns, off again), `drive=sit` tries the sit key (C) (`camyaw=` `camdist=` place the camera).
The night room (`scenes/night_room.tscn`, `scripts/Game/NightRoom.cs`): a light test, the test room as it is (its drives too) by night, after a city lane: small coloured lights with no shadow but the lantern's, glow, haze and volumetric fog (`vfog=0` without), a wet floor (puddles in its roughness, a reflection probe made once). Keep it cheap: this PC has an integrated AMD card. `gpulog=1` prints the graphics card's time a frame (also shown on screen), `camyaw=` `campitch=` `camdist=` place the camera. What the night scenes share is in `scripts/Game/Night.cs` (`Night`: environment, wet floor, panels, lamps, bulbs, lantern; `NightWatch`: a light on its own render layer that lights only the cat, and the GPU time).
The camera may look up to 82°, as Roads does: past level it comes down nearly to the ground behind the cat, closer, and tilts its view up; the cat truly in the way looking up (big on the screen over its middle; never seen from above), or with the camera right on it, turns to a ghost as Roads draws its trees: its depth alone first, then nearly clear faces with the edges of its facets marked, no fur (`PaperCat.Fade`, `FollowCamera.FadeCat`).
The about-turn (`PaperCat.About.cs`) is walked, never spun: speed, steps and the bend at the waist go on unbroken from the gait before it to the gait after it (`EndAbout`); its path is worked out as it starts, and checked against the edges (`AboutPivot`).
In `CatController` move the body with `Slide()`, never `MoveAndSlide()`: the floor snap now and then sinks it into the floor for a frame.
The alley (`scenes/alley.tscn`, `scripts/Game/Alley.cs`): a low-poly city lane by night built from boxes, 3 m wide and 20 m long, a 6 cm pavement (run up and down, never jumped: unseen slopes against its edges, `Alley.Ramp`, on a collision layer of their own, `CatController.SlopeLayer`: they carry the body, while each paw stands on the step itself and the body tips after the paws, `PaperCat.Footing.cs`, laid over any pose last and touching nothing on a level floor, going down it leans out, rump high, and is lifted clear of the edge (`Clearance`); `SmallStep` and `StepOnto` in `CatController` for other small steps), a dead end behind, a cross street and a bright facade ahead; shops, shutters, doors, windows, signs, bulbs, a lantern, a crate and a bin to climb (same layout every run). Surfaces are `scenes/alley/rough.gdshader` (`Night.Rough`: grain, blotches, puddles, bricks, slabs, bumps from the grain worked out on screen; on walls `age`: dirt, streaks, damp, patches, plaster fallen to bricks), bills, newspapers and tags `scenes/alley/bill.gdshader` (`Alley.Bills`, its own random numbers so the layout stays), the sky `scenes/alley/night_sky.gdshader` (city glow, stars (nearly half still, the others trembling each at its own pace), a thin moon, clouds, a plane). Mist lies along the walls (`mist.gdshader`, a fog volume; `mist=<how much>`), steam rises from gratings at the kerb and a manhole (`steam.gdshader`, an upright quad lit alike from every side and kept nearly white and faint, or it looks like fire by the red sign; `steam=<how much>`; `Alley.Drains`). `drive=kerb` (`side=-1` the other way) crosses onto the pavement and off it, `drive=along` runs up the lane close by the kerb, weaving, and at last onto it, `drive=step` goes square at it (`gait=` `slant=` `down=1` `stop=<s>` halts half way, `sit=1` sits there), `footlog=1` prints each paw's floor, the tip, how deep body/legs are in the kerb (`in=`) and the longest leg, `poslog=1` prints the cat's position, `at=x,z` puts it there; shop fronts and windows are `scenes/alley/window.gdshader` (`Pane`; each shop something else (`_shopScenes`): a bar, a store room, a workshop, a laundry, clothes, a florist, on three planes drawn with parallax), a worn yellow line on the asphalt (`stripe` in rough.gdshader), with striped awnings, a slatted crate, a dumpster, a carton and rubbish bags; `drive=run` runs up the lane, `drive=bin` climbs the crate and the bin and goes down off its end; `shot=` `frames=` `cam...=` `gpulog=1` as above.
shader: Godot's "vertex colour is sRGB" turns the skinned cat black away from the world's origin.
