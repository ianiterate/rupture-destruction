# Rupture

Destruction for Unity 6. A building is pre-cut in the Editor into every piece it can break into, then
played with real physics: pieces stand as part of the building until something breaks them free, are
held up by what they rest on down to the ground, and fall as connected parts when their support is gone.
Nothing is cut or cooked while the game runs. Single objects (a crate, a pane, a statue, a character)
break with no bake at all, with **Breakable Object**.

![The testing hall](Documentation~/images/hall_house.jpg)

To see all of it, import the **Testing Hall** from Rupture's page in the Package Manager (Samples): fourteen chapters with everything Rupture
does, every option to turn while it plays, and a shooting range to walk through. It needs Unity 6.7 with the Universal Render Pipeline and the
Input System, and installs what is missing at one click. See [the demos](Documentation~/demos.md).

For small scenes to read and copy from, import the **Demo** and open
`Rupture Demo`: a three-storey building, a crane with a wrecking ball, a gun, explosions, and crates and a
pane of glass. Keys 1 to 3, or click to fire. The building bakes itself the first time the scene opens (about a second).
Eighteen more scenes in `Scenes` show one thing each: a column, glass, a collapse, a blade, a bomb, a replay,
carving with a shape, an animated mesh, a twelve-storey tower, every fracture pattern, wind and a vortex,
damage that adds up, a span on foundations, an activator, towers that knock each other over, heat, a shockwave and an earthquake. `Rupture Demos` lists them all and opens
one at a click; the manual says how to make a build of them.

**The manual** is in [Documentation~](Documentation~/index.md): getting started, the demo scenes, render
pipelines, a page for every component with all its settings, and the calls a game makes.

## Install

In the Package Manager, **+ > Install package from git URL** and enter
`https://github.com/ianiterate/rupture-destruction.git?path=/unity`. To work on Rupture itself, copy this folder into your project's `Packages` folder.

## Quick start

1. **Mark a building.** Add **Breakable Building** (Add Component > Rupture) to the root object of a
   building made of mesh objects: walls, slabs, columns, panes. Scaled cubes are fine. Pieces that touch
   face to face are joined; pieces at the building's lowest point stand on the ground.
   To try it first: **GameObject > Rupture > Sample Building** makes a small three-storey one.
   **Sample Tower** makes a twelve-storey tower of columns, floor plates, panels and glass.
   While it is selected the scene view shows each piece outlined in its material's colour, the joints
   between pieces (green), where it stands on the ground (orange) and any piece nothing holds up (red,
   also listed in the inspector with a Select button). The inspector's material buttons set Concrete,
   Brick, Glass, Timber or Steel in one click.
2. **Press Bake** in its inspector. The building is cut into pieces and saved next to the scene as
   `<Scene>_<Building>_Baked.asset`; a **Baked Building** is added to play it. Bake again after an edit.
   A building never baked is baked for you as Play starts, and one whose baked asset is missing (the demo
   just imported, a project opened in another Unity version) is baked again as its scene opens. **Pull apart** in the inspector spreads the baked parts out in the scene
   view, so you can see how every piece was cut.
3. **Press Play** and hit it with something heavy. Anything with a Rigidbody and a **Rupture Projectile**
   breaks what it strikes by its own mass and speed (a wrecking ball, a car, a thrown crate):

   ```csharp
   ball.AddComponent<Rupture.RuptureProjectile>();
   ```

   Or break it from code (a shot, a blast):

   ```csharp
   var building = hit.collider.GetComponentInParent<Rupture.Baked.BakedBuilding>();
   building.Break(hit.point, radius: 0.6f, velocity: shotVelocity);   // free what the blow reaches
   building.Blast(centre, energy: 5e6f);                               // an explosion, joules
   ```

## Objects that break with no bake

Add **Breakable Object** to anything with a closed mesh (Mesh Filter, or Skinned Mesh Renderer). It is cut
in the background as soon as it is enabled, so it breaks with no pause when something strikes it with more
energy than its material takes: a collision, a Rupture Projectile, or a call.

```csharp
crate.AddComponent<Rupture.BreakableObject>();                  // concrete unless its material says otherwise
breakable.Break(hit.point, shotVelocity);                       // break it now
breakable.Broken += (b, point) => PlayCrash(point);             // what a game listens to
```

**Hold together** (on by default) makes it break like stone: a blow frees only the pieces its energy can
around the point struck, the rest stands while it still rests on its base, and what no longer does falls as
one block and breaks again where it lands. Off, the whole object breaks at once.

How it breaks is set on the component: the pattern (Voronoi, Splinters, Slabs, **Radial** (a spider's web, as glass breaks: on glass it centres where it is struck), **Thickness**, smaller pieces where the mesh is thin, **Hexagon** columns (by number, or with a **Cell Size** so they lie on the cells of your model), **Voxels** cubes, **Slices** (cutting planes you place and turn in the scene view), **Decompose** (no cracks, the mesh's separate parts only), or **Custom**, one piece round each point you place with the red dots in the scene view, or a cluster of small ones with Cluster Amount),
the number of pieces, a point the cracks gather around, how uneven the pieces are, and the crack width.
**Break preview** shows it in the scene view, from whole, to cracked, to torn apart.
To try it: **GameObject > Rupture > Sample Column**.

An animated (skinned) mesh is cut ahead in its rest pose, and when it breaks each piece is put where its bone
is at that moment and thrown with the bone's motion, so nothing is cut at the blow. **Skinned Cut: In Pose**
cuts at the blow instead, in the exact pose. With **Follow Bones** the pieces stay on the bones and go on
moving until struck off. The mesh must be readable (Read/Write in the model's import settings) and closed.

### The broken faces and separate parts

- **Inside Scale** sets how large the inside's texture is drawn on the broken faces; **Use Inside Region** draws them from one part of the texture only.
- **Smooth Inside** shades the broken faces smooth, for worn-looking breaks.
- **Close Holes** (on by default) fills the holes of an open mesh before it breaks, so its pieces are solid; a flat sheet such as Unity's Plane is given **Sheet Thickness** instead, and **Shell** gives any open mesh that thickness, so a bowl breaks as a bowl. Hollow meshes (an outer surface with an inner one facing in) break as they are.
- **Clusters** joins the pieces into that many larger chunks of irregular outline.
- **Drop Inner** leaves out the pieces deep inside, so the object breaks hollow; **Drop Smaller Than** leaves out the smallest.
- **Save pieces as prefab** (under Preview) saves the pieces as they are cut now, with their meshes, materials and colliders.
- **Separate Islands** (on by default) breaks each part of the mesh that does not touch the others on its own, so no piece holds bits of two. Parts smaller than **Element Size** stay whole, and **Combine Islands** joins those into one piece.

### Cut in the Editor and saved

By default an object is cut in play, in the background as the scene starts. Press **Save Cut** on a Breakable Object and its pieces are cut there and then and saved as an asset beside its scene or prefab: in play nothing is cut, and it breaks the moment it is struck from the first frame. A cube of 400 pieces struck in its first frame breaks in about 20 ms with a saved cut, against half a second when it still has to be cut.

- The Inspector says when the mesh, the scale or a cut setting has changed since the cut was saved; press Save Cut again.
- Objects with the same mesh, scale and settings can share one saved cut. Pieces are cut at real size, so an object at another scale needs its own; one that does not fit is cut in play, with a warning.
- From an editor or build script: `BreakableObjectBaker.Bake(breakable)`.
- A skinned mesh cut ahead (Skinned Cut: Ahead) can have a saved cut too; one cut In Pose is always cut when struck.

## Putting it back

A level can be restarted without loading it again:

```csharp
breakable.Restore();                          // one object: its pieces go, it stands whole where it started
building.Restore();                           // one baked building: every piece stands, every link holds
Rupture.RuptureManager.RestoreAll();          // everything broken, cut or melted, and the rubble and debris it left
```

Nothing is cut or cooked again, so it is quick. Both raise a `Restored` event. `RubbleField.Clear()` and `RuptureDebris.Clear()` remove merged rubble and visual debris on their own.

## Explosions

One call breaks every baked building and breakable object in reach and throws what is loose:

```csharp
Rupture.RuptureBlast.At(point, energy: 6e6f);   // joules: a grenade ~0.5 MJ, a rocket a few MJ
```

The same with options, or as a component with a gizmo and a delay, the **Rupture Bomb**:

```csharp
Rupture.RuptureBlast.At(point, 6e6f, new Rupture.BlastOptions
{
    radius = 8f,                          // 0: worked out from the energy
    falloff = Rupture.BlastFalloff.Even,  // Quick (the default), Even or None
    shieldedBy = wallLayers,              // what is behind these is left alone
    affects = breakableLayers, tag = "",  // which layers and tag it reaches
});
```

## Damage, pieces and prepared versions

All on Breakable Object, all off until set:

- **Damage Adds Up**: blows too weak to break it are remembered, so it breaks after several. A game's own
  weapon calls `ApplyDamage(energy, point)`, which returns true when it broke; `Damage` and `DamageShare`
  say how far gone it is, and `Damaged` is raised at each blow. **Broken By** picks the layers whose
  collisions count.
- **Break Again**: its pieces can break again, to the depth set, each time into fewer pieces
  (**Again Pieces**) and never below **Again Min Size**. `Restore` puts all of it back.
- **Broken Versions**: break into a prefab made by hand instead of being cut, picked at random from the list.
- **Piece Life** and **Piece End**: when its life is over a piece is removed, sinks into the ground, shrinks
  away, or freezes into scenery with no body. **Life From Rest** starts the clock when it comes to rest.
- **Use Break Region**: only what lies inside a box breaks; the rest stays in a few large pieces.
- **Follow Bones**: the pieces of a skinned mesh that holds together stay on their bones and go on moving
  with the animation until a blow frees them.

On the **Rupture Manager**: **Max Loose Pieces** caps the pieces of breakable objects in the scene (the
oldest leave first) and **Break Budget** is the time breaking may take in one frame; breaks past it wait
for the next frame.

## Slicing

`breakable.Slice(plane)` cuts an object in two along a plane while the game runs. Each part is a body and a
Breakable Object of its own, so it can be sliced or broken again. A **Rupture Blade** does it for whatever
its collider passes through: objects are sliced, pieces that hold together are struck loose, and a baked
building loses the pieces in the blade's kerf. A moving blade's cut is worked out on another thread (`SliceSoon`), so the parts appear a frame or two later and the frame is not held up; `Slice` cuts at once. As a guide, `Slice` on a 2,700 triangle mesh takes about 4 ms in the Editor; use `SliceSoon` from your own code too when the parts need not be there in the same frame.

## Cutting with a shape

`breakable.Cut(mesh, matrix, mode)` cuts with any convex mesh instead of one plane: **Carve** leaves a hole
the shape of the mesh, **Split** keeps the plug and what was round it as two parts, **Keep** only the plug.
What is left round a hole collides as convex blocks, so things pass through it, and it can be carved, sliced
or broken again. A **Rupture Cutter** (GameObject > Rupture > Cutter) does it for everything its shape
reaches. Each face of the shape costs a slice: a box through a wall is about 5 ms in the Editor, a 20-sided
cylinder 14 ms; `CutSoon` and the cutter's **Off The Frame** work it out on another thread.

## Bringing a building down

```csharp
building.Collapse(share: 1f, seconds: 3f, Rupture.Baked.CollapseOrder.BottomUp);
```

makes that share of a baked building's standing pieces give way, over that time, lightest first, bottom
up, top down or at random; what they leave unsupported falls by physics. **Collapse Below** on the Baked Building
does it by itself once less than that share still stands.

A **Rupture Foundation** box marks what is fixed: building pieces with their middle inside it are baked as
foundation, and the pieces of an object that holds together inside it are the ones that stay put.

## Scene components

| Component | What it does |
|---|---|
| **Rupture Dust** | Puffs pale dust at every break and blast. Give it your own particle system to set the look. |
| **Rupture Sound** | Plays one of your clips at every break, strike and blast, louder the more broke. |
| **Rupture Wind** | A box in which loose bodies, dust and small debris are blown along, with gusts. |
| **Rupture Vortex** | A column that swings loose bodies, dust and small debris round, draws them in and lifts them. |
| **Rupture Field** | A zone, or a wave through it, that pushes, pulls, spins, lifts or holds what is loose and damages, weakens, loads, heats or shakes what stands. Ready-made: a shockwave, an earthquake, a gust, a weak zone and a hold in mid-air. A slider shows before Play what it does. |
| **Rupture Heater** | Fire or a hot laser: what it reaches loses strength by its material. Steel columns bow, glow and give way, and the building with them. |
| **Meltable Object** | A mesh that sags and bends when it is hot, melts from the hot side in, runs down, pools and sets as it cools. |
| **Rupture Activator** | A ball that breaks whatever it reaches as it is moved through the scene: scripted destruction with no striker. |
| **Rupture Recorder** | Records a break and plays it back from the standing building on, dust and all, in slow motion or backwards; can keep just the last seconds. A rewind ends with everything restored. |

## When something is wrong

A problem with an object is shown at the top of its own Inspector, with a Fix button where one click puts it right.

**Window > Rupture > Scene Check** looks through the open scenes for set-ups that will not break as meant
(an unreadable mesh, a building not baked or baked before its pieces moved, a piece nothing holds up, a
blade with no collider) and fixes the simple ones with a click; `RuptureChecker.Check()` does the same from
code. [Troubleshooting](Documentation~/Troubleshooting.md) lists what you may see, why, and what to do.

## What it costs

**Window > Rupture > Benchmark** measures breaking on the machine it runs on: it stands 1 to 200 objects,
breaks them in the same frame, and reports the break time, the frame times and frame rate, the graphics
card's time, draw calls and memory, on screen and as a text and a .csv file. Put a **Rupture Benchmark** in
the first scene of a build to measure a real player, or call `RuptureBenchmark.Run()`.
[Performance](Documentation~/performance.md) shows one machine's numbers and how to stay inside a frame.

## For AI coding agents

The package ships seven skills in `Skills~` that tell an AI agent (Claude Code, or any that reads `SKILL.md`
files) how to work with Rupture: which component fits a task, the calls to make from editor scripts in place
of the Inspector's buttons, the rules that keep a break working, and how to check the result.
**Window > Rupture > Install AI Skills** copies them to `.claude/skills` in the project folder;
`RuptureSkills.Install(folder)` puts them anywhere else. Install again after updating Rupture.

## Updates

**Window > Rupture > Updates** shows which version you have and whether there is a newer one. Once a day the Editor looks by
itself, and the window opens once for each newer version. Turn that off with **Look for updates once a day** in the window; it
holds for all projects on your computer. It reads one file with the version number from GitHub and sends nothing about you or
your project. A build machine (`-batchmode`) never looks, and none of it is in your game.
[What is new in each version](https://github.com/ianiterate/rupture-destruction/releases).

To update, press **Update** on Rupture's page in the Package Manager.

## Materials

A piece is concrete unless told otherwise. Ready-made materials are in `Packages/com.ianiterate.rupture/Materials`:
**Concrete**, **Brick**, **Glass**, **Timber** and **Steel**. Set one for the whole building on Breakable
Building, or for one piece with a **Breakable Piece** on it, which also marks a piece as foundation, keeps
it whole, sets how many parts it is cut into, or leaves it out. Make your own with
**Create > Rupture > Material**: density, strengths, the energy it takes to break, how it fails
(Brittle, Masonry, Glass, Fibrous, Ductile), the pattern it is cut in and the shape of its small debris.

The renderer's first material is the outside surface; the cut faces inside use **Inside** on Breakable
Building or Breakable Piece (or the renderer's second material).

## Layers (optional)

Light rubble can skip colliding with itself and with vehicles, which is most of a collapse's physics cost.
Name three layers **Rubble**, **Debris** and **Vehicle** in Tags and Layers and put your vehicles' colliders
on Vehicle. Without them everything still works; every fragment just collides with everything. Add a
**Rupture Manager** to a scene to change the limits (`rubbleMass`, `vehicleIgnoresBelow`) or pick other
layers.

## What is here

| Part | What it does |
|---|---|
| `BreakableObject` | One object that breaks while the game runs, nothing baked: cut ahead in the background, or at the blow around the point struck. Meshes and skinned meshes. |
| `BakedPieces`, `BreakableObjectBaker` (Editor) | A breakable object's pieces cut in the Editor and saved, so nothing is cut in play: the Save Cut button, or `BreakableObjectBaker.Bake(breakable)`. |
| `RuptureBlast`, `BlastOptions`, `RuptureBomb` | An explosion in one call, for buildings, objects and loose bodies alike; with a radius, falloff, shielding layers and filters; and as a component with a delay. |
| `RuptureCutter`, `BreakableObject.Cut`, `ShapeCut`, `MeshSlicer.Carve` | Cutting with a convex shape while the game runs: a hole, both sides, or only the inside. |
| `SkinnedCut` | Whether an animated mesh is cut ahead in its rest pose or at the blow in the pose it holds. |
| `RuptureBlade`, `BreakableObject.Slice`, `IRuptureBladeTarget` | Slicing along a plane while the game runs; a game's own breakable is cut through the interface. |
| `IRuptureActivatorTarget` | What a Rupture Activator sets off. It is an `IRuptureBlastTarget` too, registered the same way. |
| `RuptureFoundation` | A box that marks what is fixed, for buildings and for objects that hold together. |
| `RuptureDust`, `RuptureSound`, `RuptureWind`, `RuptureVortex`, `RuptureActivator`, `RuptureRecorder` | Scene components: dust and sound at every break, forces on loose bodies, scripted destruction, record and rewind. |
| `RuptureMarks` | Bullet marks pressed onto what was struck, a look for each material, that stay on their piece: by itself for small projectiles, `RuptureMarks.Leave(hit)` for a gun that works with rays. |
| `DentableObject` | Dents in metal that nothing breaks. Breakable steel, and the steel in a building, dent and bend by themselves. |
| `RuptureField`, `IRuptureFieldTarget` | A zone that acts on all that is in it. A game's own things take part through the interface, and `ShakingAt` says how the ground goes in an earthquake. |
| `RuptureSkills` (Editor) | Installs the skills for AI coding agents: `RuptureSkills.Install()` or Window > Rupture > Install AI Skills. |
| `RuptureChecker` (Editor) | The scene check: `RuptureChecker.Check()` or Window > Rupture > Scene Check. |
| `BreakableBuilding`, `BreakableElement` | Mark a building and, where needed, its pieces; the Bake button cuts it. |
| `BreakableLayers` | Parts a plain wall into layers when the game starts, such as tiles on plaster on brick, each a `BreakableObject` fixed to the next. |
| `BreakableDecoration` | Marks meshes that only sit on a building or a breakable object (tiles, icing, a gutter): they weigh nothing and go with the piece they sit on. |
| `BreakableBuildingBaker` (Editor) | The same bake from code: `BreakableBuildingBaker.Bake(building)`. |
| `StructureBaker` (Editor) | The bake underneath, for buildings described in code: elements (wall panels, column lengths, slabs) and the joints between them go in, a `BakedStructure` comes out. |
| `BakedStructure` | The baked asset: pieces, elements, sections and links. |
| `BakedBuilding` | Plays a `BakedStructure`. Weapons act through `Break`, `Remove`, `RemoveBox` (a saw's kerf), `Slice` (a laser's sweep) and `Blast`. What loses support falls as one body per connected part, from a fixed pool, and breaks up again where it lands. `Broke` and `LoadedBy` tell a game what happened. |
| `RuptureProjectile`, `IRuptureTarget` | A real striker: frees what it will reach one step before contact, then moves the freed pieces by contact alone, so momentum is kept. |
| `RuptureDebris` | Thousands of small visual rubble pieces with no object or body, drawn in one or two calls. |
| `RubbleField` | Merges settled rubble into one mesh and one static collider per ground cell, so heaps stay for good at almost no cost. |
| `RuptureManager` | The layers rubble, debris and machines sit on, and a cap on physics steps per frame under load. Made with defaults on first use. |
| `RuptureEvents` | Fractured, Struck and Exploded events, for a game's own dust, sound and score. |
| `RuptureMaterial` | Density, strengths, energies, break behaviour, fracture pattern and debris shape. |
| `Fracture`, `MeshSlicer`, `SurfaceUV` | The cutting the bake uses: Voronoi, Splinters, Slabs, Radial, Slice, Tets and Bricks into closed, capped fragments with real-scale UVs. Thread-safe. |
| `BrickLayout` | Bed and head joints of a masonry surface over a texture tile, measured from its height map (`Assets > Rupture > Brick Layout From Height Map`). |
| `RupturePipeline` | Which render pipeline the project uses, and a material's main texture and colour whichever it is for. |
| `SampleMaterialFitter` (Editor) | Fits an imported sample's materials to the project's render pipeline: by itself on import, or Window > Rupture > Fit Sample Materials To Render Pipeline. |
| `RupturePerf` | Where a slow frame's destruction time went. The same parts are in Unity's Profiler by name, with `Rupture.` in front. |

## Reading the source

`BreakableObject` and `BakedBuilding` hold their settings, their events and what a game calls. The work behind them is done by
small classes with one job each, in `Runtime/Breakable/` (the cut, the pieces that hold together, slicing, heat) and
`Runtime/Baked/Building/` (the pieces, the joints between them, what holds what up, the loads, landing, drawing).
`BreakableObject.Workings.cs` and `BakedBuilding.Workings.cs` list those classes in order. A class asks only the ones listed
before it, so the source can be read from the first of them on.

## Code analysis (for working on Rupture)

`Analysis~/analyze.sh` compiles Rupture outside Unity with Unity's own analyzers (Microsoft.Unity.Analyzers),
Sonar's rules (SonarAnalyzer.CSharp), Roslynator, StyleCop and the .NET analyzers, checks that no source file is over 500 lines, writes SARIF reports to
`Analysis~/reports/` and lists the findings by rule. Settings are in `.editorconfig`. It needs the .NET SDK
and a Unity project that has compiled Rupture once (by default the one this package sits in). Unity skips
folders ending in `~`, so none of this ships or runs in a user's project.

## Requirements

Unity 6.5 (6000.5) or later; Burst comes with it. Tested on 6.5 and 6.7 in empty projects, in the Editor on macOS.

The Built-in, Universal and High Definition render pipelines all work: the package's own materials and the
demo's come in a set for each, picked by the pipeline in use, and the dust draws the same in all three.
Small debris is drawn in one or two draw calls under the Universal pipeline and instanced with each
material's own shader under the other two. See [Render pipelines](Documentation~/render-pipelines.md).

The tests (`Tests/Editor`) run from the Test Runner once Rupture is listed under `testables` in the
project's `Packages/manifest.json`; one of them bakes the sample building, plays it and breaks it.

## Licence

Free for anything that earns no money. $15 once, for one person and all their projects, when you earn money with what you made:
[buy a licence](https://ianthedev.itch.io/rupture). A company that earned EUR 500,000 or more last year needs a
company licence: $249, once, for everyone in the company.
It is not open source. The terms are one page: [LICENSE.md](LICENSE.md).
