---
name: rupture-unity-scene
description: Set up the scene-wide parts of Rupture in Unity. Covers dust and sound at every break (Rupture Dust, Rupture Sound, RuptureEvents), wind and vortex forces on loose pieces, fields (shockwave, earthquake, gust, weak zone, hold), recording and rewinding a break (Rupture Recorder), restarting a level by restoring everything, the Rupture Manager's limits and time budget, the Rubble, Debris and Vehicle layers, and render pipeline materials. Use when adding effects, a shockwave or an earthquake, score, replay, level restart or performance limits around destruction.
---

# Around the destruction

Each of these is one component in the scene, made from **GameObject > Rupture > ...** or
`new GameObject().AddComponent<...>()`. Keep one of each kind: two dust or sound components double
everything. Pages are in `Documentation~/components/`.

## Effects and score

| Component | What it does |
| --- | --- |
| `RuptureDust` | Pale dust at every break and blast. Give it a particle system of your own for the look, and always in a build that strips unused shaders. |
| `RuptureSound` | Plays your clips at every break, strike and blast, louder the more broke. `output` sends them through a group of the game's audio mixer. |

For anything else (score, camera shake, a game's own effects) listen to the scene-wide events:

```csharp
Rupture.RuptureEvents.Fractured += (point, energy, material, volume) => AddScore(volume);   // m3 that broke; material may be null
Rupture.RuptureEvents.Exploded += (point, energy, radius) => Shake(energy);
Rupture.RuptureEvents.Struck += (point, velocity) => Spark(point);
```

Unsubscribe in `OnDisable`: the events are static and outlive the scene.

- `Fractured`'s energy is what that one break took, not the whole blow: a 5 MJ blast on a house reports
  far less for the house. Use `Exploded` for the blast's own energy.
- `Struck` is raised by a Rupture Projectile when it breaks into something in flight. A projectile that
  starts already touching its target may break it without raising `Struck`, so do not hang game rules on
  it; use `Broken` on the object or `Broke` on the building.

## The same collapse every round

For a puzzle, a score or a test, put one `RuptureWorld` in the level. The same blows then give the same collapse
after every `BakedBuilding.RestoreAll()`, on the same computer. The level lives in a physics world of its own, so:
use `RuptureWorld.Physics` for rays and overlaps, call `RuptureWorld.Adopt(go)` on every parentless object with a
collider or body that is made in play, and strike on physics steps (`FixedUpdate`), not on timers.
Put projectiles and vehicles back in the same frame as `RestoreAll`. Rupture's own parts act at execution orders 100 to 130,
after your scripts. Give each script of yours that calls `Break`, `Remove` or `RuptureBlast.At` from `FixedUpdate` its own
`[DefaultExecutionOrder(...)]` below 100, or Unity may swap them between rounds.

## Forces on loose pieces

`RuptureWind` blows loose bodies along inside a box, with gusts. `RuptureVortex` swings them round a
column, draws them in and lifts them. Dust, chips and small debris go along (`movesDust`, on by default). Rubble that has settled and been merged into
the ground is no longer a body and stays.

## Fields: shockwaves, earthquakes, weak zones

`RuptureField` is a zone (ball, box, column, plane or path) that acts on all that is in it. Each effect is a number, 0 is off,
and fields in one place add up. `outward`, `forward`, `spin`, `lift` (m/s2) and `hold` act on what is loose; `damage`
(kJ for each m3: glass breaks at 2, brick at 40, concrete at 150, timber at 200, steel at 2000), `weaken` (0 to 1, until restored), `load`
(share of its own weight), `temperature` and `shake` (share of gravity) act on what stands.

```csharp
var wave = new GameObject("Shockwave").AddComponent<RuptureField>();
wave.fromStart = false;                       // it waits for Fire
wave.radius = 40f; wave.waveSpeed = 60f; wave.waveLength = 6f;
wave.falloff = BlastFalloff.Quick;             // much harder nearby than far off
wave.damage = 120f; wave.outward = 300f;
wave.Fire();
```

- A field never makes a building fall by itself: it breaks, weakens or loads parts, and the loads decide. `load` and `shake` need
  `BakedBuilding.strain` on. The scene check warns when it is off.
- What a wave breaks goes along with it by `outward`, `forward`, `spin` and `lift`, walls and panes straight out of their own plane: a blast outside
  drives them into the building, one inside drives them out. With those at 0 what breaks drops where it stood.
- It may be smaller than a part (a corner of a window, one part of a wall, a thin box as a blade): it breaks the pieces that it touches.
  How small the hole is depends on the bake: `pieceMass`, and `glassPieces` for windows (0: a pane goes whole).
- A field that ends (`lasts`) or passes as a wave gives its `damage` once. One that stays gives it every second.
- An earthquake is `shake` 0.1 (light) to 0.6 (little stays up) with `shakeRate`. A building of 10 m suffers most from 3.5 a second, one of
  40 m from 1.3.
- `wakesRubble` also moves rubble that has come to rest. It costs the most, so leave it off unless the scene needs it.
- For the game's own things: `IRuptureFieldTarget` with `RuptureField.Register(this)`, `StrengthAt(point)`, `RuptureField.ShakingAt(point)`.

## Record and rewind

```csharp
recorder.Record();      // before the destruction
recorder.Stop();
recorder.Rewind();      // plays backwards; with restoreAfterRewind everything ends whole
recorder.Play(0.25f);   // or forwards from the whole building on, in slow motion, dust and all
recorder.Speed = 1f;    // change speed while it plays
```

For a killcam set `recordAtStart` and `keepLast`: only the last `longest` seconds are kept. Removed pieces are kept
out of sight for the playback: call `Forget()` when the recording is no longer needed. Backwards there is no dust.

## Restart a level without loading

```csharp
Rupture.RuptureManager.RestoreAll();   // every breakable and meltable object and baked building, merged rubble and visual debris
```

Nothing is cut again. Reset the game's own objects yourself: vehicles, score, projectiles back at their
start, and bombs, which do not go off again until `Explode()` is called.

## Limits: the Rupture Manager

One `RuptureManager` is made with defaults on first use. Add one (**GameObject > Rupture > Manager**) to change them.
One counts at a time: with more of them loaded, the next takes over when that one goes.

- `maxLoosePieces`: most loose pieces of breakable objects at once; the oldest leave first.
- `breakBudget`: milliseconds breaking may take in one frame; later breaks wait for the next frame. 4 is a good value. Leave it at 0 with a `RuptureWorld`: it goes by the clock.
- `piecesAhead` (3000): how many pieces are made while the objects still stand, so that the frame of a break is shorter. Raise it for a level with more objects that
  can break soon; each takes a few kB. They wait switched on but not drawn, 10 km up (see `readyForFirstBlow` and `readyToBurst`): in code that searches the whole scene
  skip what is above 9 km.
- `readyForFirstBlow`: those pieces wait with their colliders and all come in at the first blow, so that its frame has little to do. Leave it on. What breaks is the same.
- `readyToBurst` (on, also without a manager): the same for objects with `holdTogether` off: their pieces wait as sleeping bodies 10 km up. The slowest frame of a burst is about a fifth shorter; until
  then each frame pays about 0.1 ms for 3,000 pieces. Leave it on. Code that goes through all Rigidbodies has to skip
  those that wait: `if (body.position.y > 9000f) continue;`. Look for such code in the project when you add or update Rupture.
  Does nothing with a `RuptureWorld`.
- `mergeLoosePieces` (on, also without a manager): draws the pieces of broken Breakable Objects in shared meshes, from 150 pieces on, where there are compute shaders (not in WebGL). Leave it on.
  Code that changes a piece's renderer, material or property block has to call `RuptureManager.DrawAlone(piece)` just before, or the change shows a second or two late: look for such code
  in the project when you add or update Rupture. Merged pieces have no motion vectors: turn it off where the game relies on motion blur or temporal anti-aliasing and the rubble smears.
- `piecesAheadTime` (0.5 ms): what a frame spends on making them. More while a level loads has them ready sooner; `BreakableObject.PiecesWait` says when an object's all are
  (never for one that does not fit under `piecesAhead`, so wait with a time limit; performance.md has the script).
- `maxStepsPerFrame`: under load the game slows for a moment instead of running more physics steps.
- `maxBodies` (1200) and `maxBodiesWebAndPhones` (300): most parts of baked buildings that move at once. Past it the smallest
  become visual debris; parts of more than six pieces always move. `maxSettled` (1500): most settled rubble kept.
  To clear small rubble after a time, use `pieceLife` on the Baked Building (`rupture-unity-buildings`), not this.
- `adaptBodies` (off): moves that limit with the frame time, between `fewestBodies` (100) and the maximum, so that the physics
  keeps to `physicsShare` (0.4) of a frame at `frameRateToKeep` (60), and while parts are loose the whole frame to that frame rate:
  a loose part costs drawing as well as physics. At its lowest with frames still too long, settled rubble is merged sooner. Turn it on for
  web builds and for machines you do not know; on the web try `fewestBodies` 60. In play the Inspector shows what the physics and the drawing take
  (`PhysicsMs`, `DrawMs`, `FrameMs`, `RuptureManager.LooseDraws` from code). Not together with a `RuptureWorld`: there it does nothing.
- `freezeBehind` (off): for a camera that does not look back (a runner, a flight, a side-scroller). Loose pieces out of view of
  `behindCamera` (none: the main camera) for `behindTime` (0.7 s) and by `behindDistance` (6 m) are frozen; with `removeBehind`
  they are removed, for when nobody comes back there. Pieces that carry something that stays, or that may hit a building in
  view, are left alone. `Restore` still brings everything back. Building parts held for 5 s are put down and merged
  into the rubble field, except above a building's standing remains: those stay bodies up to `maxSettled`. With a low
  `maxBodies` it frees no time, because pieces in view take the places. With a `RuptureWorld`, move the camera in `FixedUpdate`, the
  same way each round, or rounds can differ.
- `rubbleMass`, `vehicleIgnoresBelow`: light rubble skips colliding with itself and with vehicles.

The last two need three layers named **Rubble**, **Debris** and **Vehicle** in Tags and Layers, with the
vehicles' colliders on Vehicle. Without the layers everything still works, only slower in a big collapse.

## Render pipelines

The package's materials come in a set for each pipeline and the right one is picked by itself. After
importing the Demo sample into a Built-in or HDRP project, run **Window > Rupture > Fit Sample Materials To
Render Pipeline** if anything is pink. `Rupture.RupturePipeline.Current` says which pipeline is in use.
See `Documentation~/render-pipelines.md`.

## Check

Break something in Play and confirm one puff of dust and one sound per break, that `RestoreAll` returns
the number of things broken, and that `RuptureManager.LoosePieces` stays under the cap you set.
