---
name: rupture-unity-troubleshooting
description: Find out why something set up with the Rupture destruction library in Unity does not break, breaks wrongly, breaks late, or runs slowly, and fix it. Covers running the Scene Check from code, the usual causes (unreadable or open mesh, static batching, no collider, blow too weak, building not baked or baked out of date, pieces not joined), late breaks from an unfinished cut, and the performance limits. Use when a Breakable Object or building stays whole, falls at start, has bricks or parts that hang in the air, hitches, or the frame rate drops with rubble.
---

# When it does not work

## First: run the Scene Check

```csharp
// Editor script. The same as Window > Rupture > Scene Check.
foreach (var f in Rupture.Editor.RuptureChecker.Check())
{
    Debug.Log((f.Error ? "ERROR " : "note ") + f.Message, f.About);
    // f.Fix?.Invoke();   // the one-click fix, where there is one. Read the message first.
}
```

It finds most set-up mistakes: an unreadable mesh, a building not baked or baked before its pieces moved,
a piece nothing holds up, a blade with no collider. Fix what it reports before looking further. Then read
the Console: Rupture says once, by name, when an object cannot be cut.

The full list of symptoms is `Documentation~/Troubleshooting.md`. The common ones:

## It stays whole

| Check | Fix |
| --- | --- |
| Is the blow strong enough? Compare its energy (½ m v²) with `BreakableObject.BreakEnergy`. | Lower `toughness`, turn on `holdTogether` (a blow then has to free only one piece) or `damageAddsUp`. |
| Does the mesh have Read/Write on? | Tick it in the model's import settings. |
| Is the object Batching Static? | Untick Static. It then also works in a build. |
| Has it a collider? Is the striker fast? | Add a collider; put a `RuptureProjectile` on the striker. |
| `Break` works but collisions do not? | `breakOnCollision` on, and the striker's layer in `brokenBy`. |
| A building? | Bake it. A striker slower than `minStrikeSpeed` (4 m/s) only pushes. |
| A blade? | It needs a collider and a kinematic Rigidbody. |

## It breaks, but late

The ball lands, lies there, and the object breaks a second or two later. The object was still being cut
in the background when it was struck (a few hundred pieces take a second or two after the scene starts),
so the blow waited for the cut. Save the cut in the Editor and it breaks in the same frame:

```csharp
Rupture.Editor.BreakableObjectBaker.Bake(breakable);
```

Or lower `pieces`, or do not strike it in the first seconds. With `cutAhead` off every first blow waits
like this.

## It breaks wrongly

| What you see | Cause and fix |
| --- | --- |
| A building falls as the game starts | Nothing stands on the ground or pieces do not touch: lower it onto the ground, raise `groundHeight` or `contactGap`. |
| A building breaks the old way after an edit | The bake is out of date: bake again. |
| Bricks hang in the air above a hole in a building | Set `looseBricksFall = true` on its `BakedBuilding` (Baked Building > Brick > Loose Bricks Fall). No new bake. It is off for a building baked before there was such a setting, or by a script. The brick must be a Masonry material. A collapse costs a little more. |
| Bricks hang in the air above a hole in a single wall | Set `looseBricksFall = true` on its `BreakableObject`: it is off for one added by code and in older scenes. It needs `holdTogether` and a Masonry material. |
| Part of a building hangs in the air | It is still joined to something standing, or marked foundation. |
| Hollow pieces, a missing side, a failed cut | The mesh is open or self-intersecting: `closeHoles`, `sheetThickness` for a sheet, `separateIslands`, or clean the mesh. |
| All of it crumbles from one hit | `holdTogether` is off. |
| The wrong end stays standing | Put a `RuptureFoundation` box round the pieces that should stay. |
| A few pieces of a wall stay for good and the rest falls off its base | A `RuptureFoundation` box meant for something beside it reaches into the wall. Make it smaller, or add one along the wall's base. |
| Stretched texture on the broken faces | Set `inside` and `insideScale`; use tiling materials. |
| A broken character freezes | Animator Culling Mode: Always Animate. |
| A setting or a listener made by script is gone at the next play | Static settings and events of Rupture start afresh at every play: set them where the game starts (`Awake`, `Start`), not once in the Editor. |
| Everything happens twice | Two dust or sound components, or a `BreakableObject` inside a `BreakableBuilding`. |

## It is slow

| What you see | Fix |
| --- | --- |
| A hitch when objects with `holdTogether` off burst, with their pieces made ahead | See that `readyToBurst` on the Rupture Manager is on (it is by default; it does nothing with a `RuptureWorld`) and that all pieces fit under `piecesAhead`. Else a `breakBudget` of 4. |
| The game's code finds Rigidbodies 10 km up, or counts too many since 0.5.0 | Pieces that wait for their blow. Skip them (`body.position.y > 9000f`), or set `readyToBurst` off. |
| Many loose pieces are slow to draw | See that `mergeLoosePieces` on the Rupture Manager is on (it is by default; it needs compute shaders, so not in WebGL). In WebGL: fewer `pieces`, or a `pieceLife`. |
| `mergeLoosePieces` is on and the Inspector says no pieces are drawn together | Fewer than 150 pieces; see-through; or a mesh with a second set of texture coordinates (Generate Lightmap UVs) in a custom shader: remove that set. |
| A piece shows a new material late, or goes on being seen after its renderer was switched off, since 0.5.0 | `mergeLoosePieces`: call `RuptureManager.DrawAlone(piece)` before changing its renderer. |
| Rubble without motion blur, or smearing with temporal anti-aliasing, since 0.5.0 | `mergeLoosePieces` off. |
| A hitch at the first blow | `cutAhead` on, or save the cut. Then see that its pieces are made before the blow: `piecesAhead` on the Rupture Manager (3000 by default, 0 makes none) has to hold the pieces of all objects that can be struck soon, and `readyForFirstBlow` has to be on. In the first second after a level starts they may not be there yet: wait for `PiecesWait` with a time limit, or raise `piecesAheadTime`. |
| A hitch when many objects break at once | `breakBudget` on the Rupture Manager, 4 ms to begin with. |
| Frame rate drops as rubble piles up | `pieceLife` and `pieceEnd` on objects, `maxLoosePieces` on the manager, fewer `pieces`. |
| Small rubble of a building should disappear, or only its chunks do | `pieceLife` (s) on the Baked Building; `pieceLifeBelow` (kg) above `debrisBelow`. |
| A collapse hitches | Lower `maxBodies` on the Rupture Manager (`maxBodiesWebAndPhones` on WebGL and phones) or turn on `adaptBodies`, which follows the physics and the whole frame, raise `debrisBelow`, or bring it down over time with `Collapse`. |
| Buildings behind the player still cost time | `freezeBehind` on the Rupture Manager; `removeBehind` too if nobody comes back. |
| A web build stutters on Windows when a building breaks, and not on a Mac | Update Rupture: versions up to 0.4.1 built shader programs in mid-game and made the browser wait for the graphics card. For less work in every frame, add the lines of `Shaders/RupturePlaced.hlsl` to the project's own shader (see rupture-unity-buildings). |
| Rubble jams under a vehicle | Layers Rubble, Debris, Vehicle and `vehicleIgnoresBelow`. |
| Slow loading | Many objects cutting at start: save their cuts. |

`Rupture.RupturePerf` says where a slow frame's destruction time went. In Unity's Profiler the same parts are listed by
name, with `Rupture.` in front.

To measure what breaking costs on a machine, run the benchmark: **Window > Rupture > Benchmark** in the Editor,
or `RuptureBenchmark.Run(template)` in a scene that is playing (a `BreakableObject` prefab, or none for a
concrete block). When `Finished` is raised, `Results` holds for each number of objects the break time, the
frame times, the graphics card's time, draw calls and memory, and `Report` the same as text; it is also
written to `ReportPath`. Numbers from the Editor only compare settings: budgets come from a built player. Every run does the same work
(the `checksum` of each result proves it), and a run is compared with the one before it or with the .csv named
in `compareWith`: read `Comparison` and `IsSlower`. Its runs have physics of their own, apart from the level's. Start Play afresh for each run whose times you compare.

## Report what you found

Say what the Scene Check reported, what you changed, and what you measured afterwards in Play (`IsBroken`,
`Pieces.Count`, `StandingShare`, the frame time). Do not report a fix you have not seen work.
