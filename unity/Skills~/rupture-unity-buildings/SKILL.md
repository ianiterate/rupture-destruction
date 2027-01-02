---
name: rupture-unity-buildings
description: Make a building destructible with Rupture in Unity so it stands on its supports and collapses by physics. Covers Breakable Building on a root of separate mesh objects, materials per building and per piece, foundations, baking from an editor script, the Baked Building calls (Break, Blast, Remove, RemoveBox, Collapse, Restore), events and limits. Use for houses, towers, bridges, walls and any structure made of many meshes that should lose pieces and fall when its support is gone, and for bricks that hang in the air in one.
---

# A building that comes down

A building is a root object whose children are separate mesh objects: walls, slabs, columns, panes. Scaled
cubes are fine. `Rupture.BreakableBuilding` on the root marks it. A **bake** in the Editor cuts every piece
ahead and saves a `BakedStructure` asset; a `Rupture.Baked.BakedBuilding` then plays it. Nothing is cut
while the game runs. Pieces stand until something frees them, are held up by what they rest on down to the
ground, and fall as connected parts when their support is gone.

Pages: `Documentation~/components/BreakableBuilding.md`, `BreakableElement.md`, `BreakableDecoration.md`, `BakedBuilding.md`.

## Build it so it bakes well

- Pieces that touch face to face are joined (within `contactGap`, 2 cm). Leave no gaps between a wall and
  the slab it carries, and do not let pieces pass through each other.
- Pieces whose bottom is within `groundHeight` (5 cm) of the building's lowest point stand on the ground.
  Everything else must be held up through joints down to those.
- One mesh object per structural piece: a wall panel, a column length, a floor slab. A whole building as
  one mesh cannot lose its supports.
- Meshes readable and closed, nothing Batching Static.
- The pieces' own colliders can stay: Unity's cubes with their Box Colliders bake and play as they are.

## Mark and bake, from an editor script

```csharp
using Rupture;
using Rupture.Editor;

var building = root.AddComponent<BreakableBuilding>();
building.material = brick;                       // a RuptureMaterial; empty is concrete
building.pieceMass = 220f;                       // parts are cut about this heavy, kg
building.maxPieces = 48;                         // the most parts one piece is cut into

var pane = window.AddComponent<BreakableElement>();   // "Breakable Piece" in the Inspector
pane.material = glass;                           // one piece that differs
footing.AddComponent<BreakableElement>().foundation = true;   // never falls for want of support
lamp.AddComponent<BreakableElement>().ignore = true;          // not part of the building

var structure = BreakableBuildingBaker.Bake(building);   // the Bake button
var baked = root.GetComponent<Rupture.Baked.BakedBuilding>();   // added to the same root object by the bake
```

Save the scene to disk before the first bake: the asset is written beside it as
`<Scene>_<Building>_Baked.asset`.

Bake again after any piece is moved, added, removed or given another material. A building never baked is
baked as Play starts in the Editor, but a build needs it baked: bake in the script and save the scene.

A `RuptureFoundation` box (GameObject > Rupture > Foundation Box) marks every piece with its middle inside
it as foundation, without touching the pieces.

`BreakableBuilding.keepSurface` (on when added in the Editor, by script too) keeps the parts' own normals, UVs and
vertex colours on the pieces. A building made before it existed has it off: switch it on and bake again.

### Decoration: tiles, icing, gutters, signs

```csharp
tiles.AddComponent<BreakableDecoration>();        // on the mesh, or on a parent for every mesh below it
```

- A mesh object of its own, never extra sub-meshes on the wall: the wall is cut as a solid, decoration is only drawn.
- It goes with the piece it is a child of, else with the nearest one. It adds no mass, joint or collider, so the
  building falls exactly as it does without it.
- Parts up to `wholeBelow` (0.5 m) go whole with one piece; longer ones are divided where the pieces are.
- Without the component such a mesh is baked as a structural piece. With `BreakableElement.ignore` it stays behind
  in the air when the wall falls.
- Keep the number of materials low: each adds up to a few draw calls while the building breaks.

## In play

```csharp
using Rupture.Baked;

var b = BakedBuilding.Of(hit.collider);                    // or GetComponentInParent<BakedBuilding>()
b.Break(hit.point, radius: 0.6f, velocity: shotVelocity);  // a shot or blow: frees what it reaches
b.Blast(centre, energy: 5e6f);                             // an explosion, joules
b.Remove(point, radius: 0.5f);                             // ground to dust
b.RemoveBox(centre, rotation, halfExtents);                // a saw's kerf
b.Slice(muzzle, lastAim, aim, reach: 150f, width: 0.15f);   // a laser's sweep this frame, right through
b.Collapse(share: 1f, seconds: 3f, CollapseOrder.BottomUp);// bring it down over time
b.Restore();                                               // whole again, nothing cut again
```

A body with a `RuptureProjectile` breaks it by its own mass and speed with no call. `RuptureBlast.At`
reaches every building and object in range (see the `rupture-unity-weapons` skill).

What to read and listen to:

- `b.StandingShare`: share of the mass still standing, 0 to 1. Use it for scores and win conditions.
- `b.Broke` (how many pieces, where), `b.CollapseStarted`, `b.Restored`.
- `collapseBelow`: once less than this share stands, the rest comes down by itself.
- `BakedBuilding.All`, `BakedBuilding.RestoreAll()` (also clears rubble and debris).

## Keeping it fast

- `maxBodies` on the `RuptureManager` caps moving parts over all buildings (1200; `maxBodiesWebAndPhones`, 300, on WebGL, iOS and
  Android). `BakedBuilding.MaxBodies` sets it from code and then wins in every scene; `debrisBelow` turns light pieces into
  visual debris with no body.
- Loose pieces are drawn as one mesh per material (`mergeDraws`) and placed by the graphics card (`mergeOnGpu`). Leave
  both on, on the web too; switch `mergeOnGpu` off only if a target's graphics driver misbehaves. WebGL has no compute shaders: there
  the processor merges the parts with few corners, without a copy of the building's meshes, and larger ones are drawn by themselves.
  For a web game whose building materials use a shader of the project's own (HLSL, Universal), add Rupture's lines to it, in every pass: the property
  `[HideInInspector] [NoScaleOffset] _RupturePlaces ("", 2D) = "black" {}`, `#include "Packages/com.ianiterate.rupture/Shaders/RupturePlaced.hlsl"` after Core.hlsl,
  `RUPTURE_PIECE` last in the vertex input struct, and `RUPTURE_PLACE(i, i.at, i.normal, i.tangent)` first in the vertex stage (`RUPTURE_PLACE_NORMAL(i, i.at, i.normal)` or
  `RUPTURE_PLACE_POSITION(i, i.at)` in a pass that has less; the names are those of the struct's own fields). Shapes are then sent once and only places in a frame.
  `TEXCOORD7` has to be free. Shader Graph and Rupture's own or Unity's Lit materials cannot do it and need nothing: they work the other way.
  Vertex colours are merged too. A mesh with a second set of texture coordinates, without normals or tangents, or not readable is drawn
  piece by piece, and so is what is see-through: `RuptureChecker.Check()` says how many parts of a building, and why.
- Settled rubble is frozen and merged into the scene's rubble field by itself, and stays: nothing breaks it any more.
- "Let me keep smashing the rubble": `rubbleBreaks = true` on the building, then bake again (the bake cuts the smaller pieces).
  Struck rubble is loose parts again where it is hit, and breaks a size smaller each time: pieces, smaller pieces, crumbs. What lay on
  top falls. It costs time only while rubble is struck. Leave it off when nothing strikes the rubble.
- Small rubble that should disappear ("clean up the debris after ten seconds", "keep the road clear"): `pieceLife = 10f` on the
  Baked Building (seconds; 0, the default, is off). Pieces lighter than `pieceLifeBelow` (50 kg) and all chunks then leave; heavier ones
  stay. `pieceEnd` is `PieceEnd.Shrink` (default), `Sink` or `Remove`, over `endTime` (1.5 s); `lifeFromRest = true` counts from when
  a piece comes to rest. Pieces under `debrisBelow` are chunks already, so to clear more than chunks set `pieceLifeBelow` well above
  it (the Sample Tower has `debrisBelow` 150: use 300 or more). What lay on a piece comes down when it goes. Do not write a script that destroys the pieces,
  and do not offer it to make a game faster: settled rubble costs next to nothing.
- Add layers named Rubble, Debris and Vehicle to the project so light rubble skips colliding with itself
  and with vehicles (see the `rupture-unity-scene` skill).
- Bigger or finer rubble: `chunkSize` (0.5 fine, 1 usual, 2.5 big chunks) and `chunkAmount` (0 none, 2 twice as
  many) on the Baked Building. They change the picture only, never how it falls. To keep more real pieces instead of
  crumbs, lower `debrisBelow` and `crushedBelow` (costs physics). Dust has its own amount on `RuptureDust`.
  A tower already fills `RuptureDebris.capacity` (8,000 chunks): for more rubble that stays, raise that too.
- How a storey fails: `giveWayTime` (0.5 s) is how long it takes to break from the hit side to the far one, and
  `raggedBreak` (0.6) how much of the storeys next to it is torn out with it. "A whole floor pops at once" means
  `giveWayTime` is 0 or very small. Longer (0.8 to 1.2) is a slower, heavier collapse.
- Columns that take over each other's load: `strain = true` (off by default). Then `safety` holds for each column,
  wall and floor; use 1.3 to 1.6 for a tower on few columns. `strainTime` (0.4 s) is how long a part lasts under twice its
  limit. Subscribe to `Strained` for creaks, read `StrainAt(point)` for a warning. It costs about nothing on average, and
  up to 3 ms more in the slowest frame of one tower's collapse.
- Set `uneven` (0.08) to 0 when a player has to be able to reason about which column goes: columns that are alike are then equally strong.
  Cut the slab on them in even pieces too (a material whose style is Voxels, or Radial with `randomRays`, `randomRings` and
  `ringFocus` at 0): in the usual random lumps a slab leans harder on one column than on the next,
  the more so the fewer pieces it has.
- Buildings that knock each other over like dominoes: works by default. A falling part pushes what it strikes over, away
  from the blow. Stand them no further apart than about half their height; one twice as heavy and deep holds.
  With `strain` on a push goes on through a whole row, and a few millimetres at the start do not change how far it gets.
  `pushShare` (1) on the building that is hit: lower makes it harder to knock over, 0 counts only the weight of what fell on it. For a
  push from a script call `Loaded(point, weight, push)` (N; for a blow, momentum over `BlowTime`), each frame for a lasting one.
- Patterns for floors with `strain` on: Voxels is the most even; Voronoi, Slabs, Splinters, Hexagon, Bricks, Radial and
  Thickness bring a column's load down into the post right below it (within 15% of even in tests on four posts). Do not
  use Tets for a floor: now and then a post is passed over.
- After every bake read the Console: "nothing joins these to the ground" names each part that floats, with its weight. Such a
  part falls at the first blow and is left out of the loads. Move it against what should hold it, or make it a
  `BreakableDecoration`. A pane in an opening is joined by its rim when the gap is within `contactGap` (0.02 m).
- Beams, floors and bridge decks that snap when what holds them is taken away: `bending = true` next to `strain = true`
  (off by default, about 0.04 ms a frame for a tower). Material and thickness decide: concrete snaps where steel holds.
  `bendingSafety` (2) is the least each part can take, as a multiple of what it is bent in the whole building.
  A road or parapet on a deck weighs on it and breaks with it. Subscribe to `Snapped` for its sound. Only steel sags first (`showDents`); concrete cracks (`showCracks`).
- To see the loads without Play, tell the person to select the building: **Preview loads** colours it in the Scene view
  and **Take parts away** shows what goes when a column is clicked.
- Cracks and bent steel show what is about to give way: `showCracks` and `showDents`, both on, both only a look. With
  `strain` on they warn the player before a column goes.
- Windows of which a shot takes out a part, with the rest cracked in its frame: `BreakableBuilding.glassPieces` (20 when
  added by hand in the Inspector, 0 from any script and in older buildings, 0 breaks most panes whole). Then bake again. The glass carries
  nothing of the building in such a bake.
- Many of the Baked Building's settings tune how a collapse looks. Leave them at their defaults unless the
  task is about that look, and change one at a time.

## Check

1. `RuptureChecker.Check()` reports a building not baked, baked before its pieces moved, or a piece nothing
   holds up. Fix all of these before Play.
2. In Play, before any blow, `StandingShare` stays 1 for a few seconds. If it drops, pieces are not joined
   or nothing stands on the ground.
3. After `Collapse(1f, 3f)`, `StandingShare` falls towards 0 within a few seconds.

## A tower that comes down well

- `SampleTower.Create(position, storeys, baysWide, baysDeep)` in `Rupture.Editor` (GameObject > Rupture > Sample
  Tower) makes a concrete frame with floor plates, wall panels and glass, 12 x 4 x 3 bays by default, 4,795 pieces.
  It stands on its position and measures 12.4 m wide (x), 38.65 m tall and 9.4 m deep (z) at the default size.
  Bake it with `BreakableBuildingBaker.Bake(tower)`: about eight seconds.
- It comes with the settings that give a quick, dusty collapse, on its Baked Building: `debrisBelow` 150 (small
  pieces crumble to rubble) and `safety` 1.15 (a tower on few columns). Keep them; a hole in one bay still leaves
  it standing.
- A wall panel, slab or roof panel that comes loose by itself cracks into a few big parts when it lands harder than
  `breakSpeed`, or when a striker hits it. One that must stay whole gets a Breakable Piece with Cut on Keep Whole.
- It also comes with the settings that make what is cut off land heavily. If a block of storeys of your own tower
  rolls off in one piece like a box, give its Baked Building the same: `toppleLanding` 0, `breakSpeed` 1,
  `breakReach` 0.6, `splitAbove` 1.5, `crushAbove` 2.5, `crushDepth` 1, `stillSpeed` 0.5.
- A tower that comes apart in upright slices on its way down wants `landingCrackReach` at about two storeys (6 m): its foot
  is crushed and the rest stays one part, which lands again storey after storey, or goes over and breaks across its length on
  the ground. A few storeys may stay whole on the rubble. 0 (the default) cracks it over its whole height.
- A block that falls and cracks at odd angles, is ground to crumbs, or lies on the ground as one large part, wants `largeToSmall` (off by
  default): what lands comes off as whole floors and lengths of outside wall, those break into walls and slabs, and those into small pieces.
  No storey stays standing on the rubble. The building has to be baked by a version that finds storeys (`structure.elements[0].storey > 0`):
  bake an older one again. It makes more loose bodies, so measure.
- **Bricks that hang in the air** above a hole: `BakedBuilding.looseBricksFall = true` (Inspector: Baked Building > Brick > Loose Bricks Fall; `bricksStickOut`
  0.25 m). Pieces of a Masonry material then stand only on what is under them. No new bake is needed, unless you change the material of the walls: an empty one is concrete. It is on for a building that a person bakes for the first
  time in the Editor. **It is off for one that was there already and for one your script bakes with `BreakableBuildingBaker.Bake`: set it.** (The bake that Play or Scene Check does for you turns it on.) Floors, beams and lintels are left out; Scene Check names
  those that are brick. It costs more, for more falls: four brick mills that come down 3.8 to 4.2 ms a frame on average, 14 to 20 in the slowest. Tell the person so when you turn it on. Under the two settings the Inspector says how large the largest stretch of brick is: up to 700 pieces
  is fine, above that measure, and turn it off if it is too much.
- Something hangs in the air above the rubble: raise `boxesApart` (24), up to which number of whole elements a loose part collides as
  what is seen of it.
- A part that comes to rest taller than `proppedAbove` (3 m) stays when it lies firmly, and comes down in large parts when it
  only stands or leans there. Do not raise `proppedAbove` to stop parts from bursting at rest: they no longer do. A game that
  wants that burst sets `burstAtRest`.
- A big part does not stay up on a few loose pieces or a few stumps of wall: these are crushed and it comes down.
  `rubbleCarries` (10) is how many times its own weight a loose piece carries. Lower it when a house still stands on its
  rubble, raise it when big parts sink through rubble that looks solid, and 0 switches it off.
- To bring it down, take out a band: a ball of about 60 t, radius 1.4 m, through the middle at 30 m/s or so, with
  a `RuptureProjectile`. Keep the ball's radius under `bluntAbove` (1.5 m): wider strikers count as a vehicle's hull
  and only dent. It is down (`StandingShare` under 0.1) within about ten seconds.
- Add a `RuptureDust` for the pale dust and chips.

## Making a small building come down

- A building with a hole stands as long as the walls round the hole carry it. A one-storey house that loses a corner,
  about a tenth of its mass, stays up at the default `safety` of 3. That is intended.
- To bring it down, take out a whole wall with the charge and set `collapseBelow` on the Baked Building (for example
  0.9 with `collapseTime` 1.5): once less than that share still stands, the rest gives way over that time. Or call
  `Collapse()` yourself.
- Do not lower `safety` towards its minimum to force a collapse: below about 1.2 the storey gives way in the same
  frame as the blast, with no moment of standing.
- Size the charge from `RuptureBlast.RadiusFor(energy)` and the distance to the walls it must reach, and keep the
  roof out of its reach if the roof is to fall because its walls went. Measure `StandingShare` just before the blast,
  just after it and a few seconds later.
- Piece size: `pieceMass` 50 with `maxPieces` 200 gave 810 pieces for a 6 x 3 x 5 m brick house with 0.3 m walls, and
  the Scene Check passed.

## Fire

A `RuptureHeater` near its columns weakens them by material until the building gives way, with no set-up on the
building: see the `rupture-unity-heat` skill.
