---
name: rupture-unity
description: Start here for any work with the Rupture destruction library in Unity (package com.ianiterate.rupture). Says what Rupture does, which component or call fits a task, which other rupture-unity-* skill to read, and the rules that apply to all of them. Use when asked to make something breakable, destructible, shatter, collapse, explode, be sliced or cut, to make a wall in layers such as tiles on plaster on brick, or when code mentions Rupture, BreakableObject, BreakableBuilding or BakedBuilding.
---

# Rupture

Rupture breaks things in Unity 6 (6000.5 or later) with real physics. It works in the Built-in, Universal
and High Definition render pipelines. The package is `com.ianiterate.rupture`; in a project it is under
`Packages/com.ianiterate.rupture` (or `Library/PackageCache/com.ianiterate.rupture@...`).

The manual ships with the package in `Documentation~/`. Read the page before you set a field or call a
method you are not sure of. The component pages are generated from the source, so their tables are right:

- `Documentation~/index.md`: every component, one line each.
- `Documentation~/components/<Component>.md`: all settings with defaults, properties, methods, events.
- `Documentation~/scripting.md`: the calls a game makes, by task.
- `Documentation~/Troubleshooting.md`: symptoms, causes, fixes.
- `Documentation~/demos.md` and `Samples~/Demo`: eighteen working scenes, each with a short script.

## Pick the right thing

| The task | Use | Skill |
| --- | --- | --- |
| One object breaks: crate, column, pane, statue, rock, character | `BreakableObject` | `rupture-unity-breakable-object` |
| A wall of tiles on plaster on brick, each layer breaking by itself | `BreakableLayers` | `rupture-unity-breakable-object` |
| Bricks hang in the air above a hole, in a wall or a building | `looseBricksFall` on the `BreakableObject` or `BakedBuilding` | `rupture-unity-troubleshooting` |
| A building of many meshes stands on its supports and collapses | `BreakableBuilding`, baked to a `BakedBuilding` | `rupture-unity-buildings` |
| A body breaks what it hits (ball, vehicle, thrown thing) | `RuptureProjectile` on the body | `rupture-unity-weapons` |
| An explosion | `RuptureBlast.At` or `RuptureBomb` | `rupture-unity-weapons` |
| A saw, sword or laser cut | `RuptureBlade`, `BreakableObject.Slice` | `rupture-unity-weapons` |
| A hole, notch or core | `RuptureCutter`, `BreakableObject.Cut` | `rupture-unity-weapons` |
| Fire, melting, red-hot steel, a heat ray | `RuptureHeater` or `RuptureHeat.At`; `MeltableObject` for a mesh that sags and melts | `rupture-unity-heat` |
| Bullet holes | `RuptureMarks.Leave(hit)`; by itself for a small `RuptureProjectile` | `rupture-unity-weapons` |
| Dents in a car, a container, a lamp post | `DentableObject`; steel that breaks dents by itself | `rupture-unity-weapons` |
| Scripted destruction with no striker | `RuptureActivator` | `rupture-unity-weapons` |
| Dust, sound, wind, replay, restart, limits | scene components | `rupture-unity-scene` |
| What a change will cost, asked or not: many buildings, smaller pieces, more at once | `RuptureImpact.Forecast`, before making it | `rupture-unity-impact` |
| It does not break, breaks late or is slow | Scene Check | `rupture-unity-troubleshooting` |

Do not put a `BreakableObject` inside a `BreakableBuilding`: its pieces would break twice.

## Namespaces

- `Rupture`: nearly everything.
- `Rupture.Baked`: `BakedBuilding`, `BakedStructure`, `CollapseOrder`.
- `Rupture.Editor`: baking and checking from editor scripts. Editor code only, never in a build.

Scripts in plain `Assets/` see all of it. A project with its own assembly definitions references the
assemblies `Rupture` (runtime) and `Rupture.Editor` (editor only).

## Rules for every task

1. **Energies are joules, masses kilograms, sizes metres.** A hand grenade is about 0.5 MJ, a rocket a few
   MJ. Model at real scale: a breakable's weight comes from its mesh volume, its scale and its material's
   density.
2. **Meshes must be readable and closed.** Tick Read/Write in the model's import settings. Never mark
   anything breakable as Batching Static.
3. **Set fields before the object is active.** A `BreakableObject` starts cutting itself the moment it is
   enabled. From code, add it to an inactive object, set it up, then activate the object.
4. **A field's code name is its Inspector name in camelCase** (`Hold Together` is `holdTogether`).
5. **Nothing in the package may be edited to fit a game.** Put game choices in the game's own scripts.
6. **Say what it will cost before you add or recut buildings.** Forecast it and tell the person first (the
   `rupture-unity-impact` skill).
7. **Use tiling materials on things that break.** Pieces get new UVs laid out in metres.
8. **Know what should break, and what should break it.** If the person did not say, and the project does not show it, ask that first. Start with one thing,
   and test it before you do the rest.

## Working without the Inspector

An agent cannot click, so do the Editor work from an editor script (a `[MenuItem]` or a method run in batch
mode). Everything the buttons do has a call:

```csharp
using Rupture;
using Rupture.Editor;

BreakableBuildingBaker.Bake(building);     // the Bake button
BreakableObjectBaker.Bake(breakable);      // the Save Cut button
foreach (var f in RuptureChecker.Check())  // Window > Rupture > Scene Check
    Debug.Log((f.Error ? "ERROR " : "note ") + f.Message, f.About);
```

Mark the scene dirty and save it after changing components from a script
(`EditorSceneManager.MarkSceneDirty`, `EditorSceneManager.SaveOpenScenes`).

Ready-made things to test with: `SampleColumn.Create(position)`, `SampleGlass.Create(position)` and
`SampleBuilding.Create(position, storeys)` in `Rupture.Editor`. For a tall building that comes down the way a
real one does, use `SampleTower.Create(position)` (see the rupture-unity-buildings skill).

## Always check the result

1. Run `RuptureChecker.Check()` after setting a scene up and deal with every finding, not only the ones
   with `Error` set. `Error` marks what cannot work at all; a piece that will fall at start, a stale bake
   and a stale saved cut come back as notes and still need fixing. A finding with a `Fix` action can be
   fixed by calling it.
2. Enter Play mode and break the thing for real: a call to `Break`, a blast, or a thrown body. Then read
   `IsBroken` and `Pieces.Count` on an object, or `StandingShare` on a building, and say what you measured.
3. Look at it. A picture after the break shows a wrong inside material, a piece hanging in the air or a
   building that never moved, which no number will.

### Play mode with no Editor window

Run Unity in batch mode with `-executeMethod` and **without** `-quit`. The method opens the scene and calls
`EditorApplication.EnterPlaymode()`. A MonoBehaviour in the scene does the test and ends the run:

```csharp
void Awake() { if (Application.isBatchMode) Time.captureDeltaTime = Time.fixedDeltaTime; }   // one physics step a frame
// ... break things, log what you measure with Debug.Log, then:
// UnityEditor.EditorApplication.Exit(failures == 0 ? 0 : 1);   (inside #if UNITY_EDITOR)
```

### Play mode in an Editor that is open

When the Editor is open and you drive it (a command line link, a script eval), enter and leave Play mode
through it and time your checks by the game's clock (`Time.timeSinceLevelLoad`), not the wall clock: the game
can run slower than real time while it breaks things, so a check timed by the wall clock lands too early.

For a picture, render a camera into a RenderTexture (`camera.targetTexture`, `camera.Render()`), read it
into a Texture2D and write a PNG. Read the log file for your lines and for Rupture's warnings.

## Things a first run gets wrong

- **Where the package is.** It may be a `file:` reference to a folder outside the project. Read its path from
  `Packages/manifest.json` before looking for `Documentation~` or `Skills~`.
- **Looks.** The package's materials (Concrete, Brick, Glass, Timber, Steel) are physical: they set weight and
  strength, not appearance. For stone use Concrete. The sample looks are in the package's `Materials` folder (stone,
  glass and what the demo sample adds); there is no brick look, so bring your own textured material for brick.
- **Keys.** Read keys with the input API the project has turned on (Player Settings, Active Input Handling). With the
  Input System only, `UnityEngine.Input` throws.
- **Pictures in a headless run.** Render the camera from a `LateUpdate` with a late `[DefaultExecutionOrder]`, one
  picture per frame. From a coroutine the loose pieces of a building can be missing from the picture.
- **Neighbours.** Pieces thrown from one breakable strike what stands near it, and a ball that brings less than the
  object's `BreakEnergy` bounces back and can roll into something else. Leave room, or check what stands before the
  next event.
