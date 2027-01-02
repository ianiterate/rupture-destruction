---
name: rupture-godot-scene
description: Set up the scene-wide parts of Rupture in Godot. Covers dust and sound at every break (RuptureDustCloud, RuptureSounds), signals for score and camera shake (RuptureWatcher), small debris, wind and twister forces on loose pieces, fields such as a shockwave, an earthquake, a gust or a weak zone (RuptureZone), recording and rewinding a break (RuptureReplay), restarting a level by restoring everything, the same collapse every round (RuptureRepeat), limits and time budgets (RuptureLimits) and the physics layers. Use when adding effects, an earthquake, a shockwave, score, replay, level restart or performance limits around destruction.
---

# Around the destruction

Each of these is one node anywhere in the scene, a script of `addons/rupture/nodes/`. Keep one of each kind: two dust or sound nodes double everything.

## Effects and score

| Node | What it does |
| --- | --- |
| `RuptureDustCloud` | Pale dust and chips at every break and blast. `most_in_the_air` (1500) bounds what it costs the graphics card. |
| `RuptureSounds` | Plays your sounds (`Breaking`, `Striking`, `Blasting`: arrays of AudioStream) where it happens, louder the more broke, on the audio bus `Bus`. |
| `RuptureSmallDebris` | How many small bits there may be (`capacity`, 8000), on which layers they land (`ground`), how they go. Not needed: without it the usual numbers hold. |
| `RuptureWatcher` | Signals for everything else: a score, a shaking camera, effects of your own. |

```gdscript
$Watcher.Fractured.connect(func(at, energy, matter, volume): score += int(volume * 100.0))   # cubic metres; matter is a name: "Concrete"
$Watcher.Exploded.connect(func(at, energy, radius): camera.shake(energy))
$Watcher.Struck.connect(func(at, velocity): sparks_at(at))
RuptureSmallDebris.Throw(point, velocity, 20, material)                                       # a handful of bits of your own
```

`Fractured`'s energy is what that one break took, not the whole blow. Do not hang the rules of the game on `Struck`: a striker that starts touching its target may break it
without. Use `Broken` on the object or `Broke` and `StandingShare` on the building.

## Restart a level without loading

```gdscript
RuptureLimits.RestoreAll()    # every object, building and meltable, and the rubble and debris they left
```

Nothing is cut again. Put your own things back yourself (vehicles, balls, score), in the same physics step; charges do not go off again until `Explode()`.

## The same collapse every round

For a puzzle, a score or a test put one `RuptureRepeat` (a plain Node) in the level. The same blows then give the same collapse after every `RestoreAll()`, on the same
computer. Each round has a new physics world:

- when its signal `RoundBegan` is raised, ask `get_world_3d()` again for a space or a direct state you keep;
- strike in physics steps, not on timers, and put balls and vehicles back in the same step as `RestoreAll()`;
- give a body its speed with `linear_velocity` or `apply_impulse`.

## Forces on loose pieces

`RuptureWindBox` blows along its forward axis (-Z) inside a box (`size`, `strength`, `gusts`). `RuptureTwister` swings things round a column, draws them in and lifts them (`radius`, `height`,
`swirl`, `pull`, `lift`). Dust and small debris go along. Rubble that has settled into the ground stays.

## Fields: a shockwave, an earthquake, a weak zone

A `RuptureZone` acts on all that is in it. Each effect is a number, 0 is off, and zones in one place add up. It acts from the start unless `from_start` is off; then call `Fire()`.

```gdscript
var wave := RuptureZone.new()
wave.set("from_start", false)
wave.set("radius", 40.0)
wave.set("wave_speed", 60.0)     # it goes out from the middle as a front of
wave.set("wave_length", 6.0)     # 6 m, instead of acting everywhere at once
wave.set("damage", 120.0)        # kJ for each cubic metre: glass breaks at 2, brick at 40, concrete at 150, steel at 2000
wave.set("falloff", 0)           # 0 quick: much harder nearby than far off, 1 even, 2 none
wave.set("outward", 300.0)       # m/s2, on what is loose, and on what the wave breaks
add_child(wave)
wave.Fire()
```

- Its form: `shape` (0 ball, 1 box, 2 column, 3 all that is in front of it, 4 a path along the Node3Ds under it), `radius`, `size`, `core`, `falloff`; when: `delay`, `lasts`.
- What is loose: `outward`, `forward`, `spin`, `lift`, `hold` (stops it in mid-air), `wakes_rubble` (rubble at rest too; costs the most, off by default).
- What stands: `damage` (adds up; a zone that ends or passes as a wave gives it once, one that stays every second), `weaken` (0 to 1), `load` (a share of its own weight that it carries on top), `temperature`, `shake` (share of gravity) with `shake_rate` (shakes a second).
- What a wave breaks goes along with it by `outward`, `forward`, `spin` and `lift`, walls and panes straight out of their own plane: a blast outside drives them into the building, one inside drives them out. With those at 0 what breaks drops where it stood.
- It may be smaller than a part (a corner of a window, one part of a wall, a thin box as a blade): it breaks the pieces that it touches. How small the hole is depends on the bake: `piece_mass`, and `glass_pieces` for windows (0: a pane goes whole).
- A zone never makes a building fall by itself: it breaks, weakens or loads parts, and the loads decide. **For `load` and `shake` the building needs `strain` on.**
- An earthquake: `shake` 0.35, `shake_rate` 2, `lasts` 12, `wave_length` 0. A slow one fells tall buildings, a quick one low ones.
- For the game's own things: `StrengthAt(point)`, `DamageAt(point)`, and `ShakingAt(point)` for a camera.

## Record and rewind

```gdscript
$Replay.Record()             # before the destruction
$Replay.Stop()
$Replay.Rewind()             # backwards; at the start everything ends whole (restore_after_rewind)
$Replay.Play(0.25)           # or forwards from the start, in slow motion, dust and all
$Replay.PlaySpeed = 1.0      # change the speed while it plays
$Replay.Forget()             # when it is no longer needed: it keeps what was removed out of sight
```

For a killcam set `record_at_start` and `keep_last`: only the last `longest` seconds are kept. The signal `Finished(backwards)` says it is done.

## Limits: RuptureLimits

Without the node the usual limits hold; add one to change them.

- `max_bodies` (1200; `max_bodies_web_and_phones`, 300, on phones): most parts of buildings that move at once. Past it the smallest become small debris.
- `max_settled` (1500): most settled rubble kept. To clear small rubble after a time, use `piece_life` on the building (`rupture-godot-buildings`), not this.
- `max_loose_pieces` (0, no limit): most loose pieces of single objects; the oldest leave first.
- `break_budget` (0, no limit): ms that breaking may take in one frame; later breaks wait for the next frame. 1 is a good value.
- `pieces_ahead` (3000): how many pieces are made while the objects still stand, so that the frame of a break is shorter. Raise it for a level with more objects that
  can break soon; each takes a few kB.
- `pieces_ahead_time` (0.5 ms): what a frame spends on making them. More while a level loads has them ready sooner; `PiecesWait` on a RuptureObject says when all of its are
  (never for one that does not fit under `pieces_ahead`, so wait with a time limit; docs/performance.md has the script).
- `max_steps_per_frame` (2): under load the game slows for a moment instead of running more physics steps.
- `adapt_bodies` (off): lowers the limit on moving parts while the physics takes more than `physics_share` of a frame at `frame_rate_to_keep`, or while parts are
  loose and whole frames are longer than that. At its lowest with frames still too long, settled rubble is merged sooner. For computers you do not know. Not together with a `RuptureRepeat`: there it does nothing.
- `freeze_behind` (off): for a camera that does not look back (a runner, a flight). Loose pieces out of view for `behind_time` and by `behind_distance` stop; with `remove_behind` they are
  taken away. `BehindCamera`: empty is the one in use.
- `vehicle_ignores_below` (250 kg): lighter rubble does not stop what is on the layer named in `VehicleLayer` (1 to 28).

## Layers

What breaks and its large pieces are on physics layer 32, light rubble on 29 and 30. Use 1 to 28 for your own. Rigid and character bodies are made to meet them by themselves;
your own rays need layer 32 in their mask (`1 << 31`). Masks on nodes (`affects`, `shielded_by`, `broken_by`, `cut_layers`) are ordinary Godot layer masks.

## Check

Break something in play and confirm one puff of dust and one sound for each break, that `RestoreAll()` returns the number of things that were broken, and that the frame time
stays under what you set out to keep.
