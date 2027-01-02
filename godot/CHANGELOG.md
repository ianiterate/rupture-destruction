# Changelog

All notable changes to the Godot version. What changes in the shared code is in the Unity version's changelog
(`../unity/CHANGELOG.md`) and holds here too.

## [0.5.1] - 2027-01-02

### Documentation
- Only the README at the top of the public repository and its benchmark page are new. Nothing in the addon changed.

## [0.5.0] - 2027-01-02

### Changed
- `pieces_ahead_time` on a `RuptureLimits`: how long a frame works on making pieces ahead. `PiecesWait` on a RuptureObject says whether all its pieces are made. The scene check says when a scene has more pieces than are made ahead.
- RuptureObject, the cracks round the first hole: the shapes they follow are read a few in each frame, so they show a few frames after the blow. Before, all
  pieces were read in the frame of the blow. Working them out costs less too, and several walls struck at once share the frames.
- RuptureObject that holds together: a contact too weak to free any piece costs next to nothing. Before, each of them weighed every piece, which made a
  long frame when the first rubble met the wall. What comes loose is the same.
- RuptureFoundationBox: the scene check names a box that reaches into more than one object, and the manual says what that does: it holds the pieces in it of each, and those
  objects no longer stand on their bases. What a box does is the same.

## [0.4.1] - 2027-01-01

### Changed
- The licence names the price of a company licence: $249, once, for everyone in the company and all its projects. Before, a company had to write for it.

### Fixed
- "gchandle.is_released()" and "Handle is not initialized", now and then, when a bake or a matter was loaded again: Rupture keeps hold of its own resources
  for as long as the game uses them.

## [0.4.0] - 2026-12-31

### Added
- RuptureObject, **Loose Bricks Fall** and **Bricks Stick Out**, off by default: in a wall of brick (a Masonry material, with `hold_together`) a brick stands only on what is
  under it, or leans out a little from one beside it. Before, bricks could hang from those above a hole. Arches, and the bricks over a window, stay as they were
  built until what they lean on is gone. What comes down does so in clumps of a few bricks. Concrete, steel and timber are as they were.
- RuptureBuilding has the same two settings. On for one made with Rupture > A Building, off for those you have, those from Add Node and those a script makes. No new bake is needed. Floors, beams and lintels are left out. The inspector says how much brick can come
  down together.
- RuptureObject, **Fixed To**: what a coat hangs on, as tiles do on plaster and plaster on a wall. Each breaks by itself, and a piece of the coat falls when too
  little of the wall behind it is left.
- **RuptureLayers**: a plain wall that is parted into tiles, plaster and brick, or any other layers, as the scene starts. Rupture > A Wall in Layers puts it round
  the wall you selected.

### Fixed
- A game could close without warning, once in very many times, while a blade felt what it touched or something swept through the scene. Godot 4.8 uses the address
  of what is inside a list or a dictionary in C#, and .NET's garbage collector may move that meanwhile. What Rupture asks the physics, and the meshes it reads, are now held still
  as long as they are used. A test provokes it: it ended 2 of 6 runs before, and none of 20 now.
- The testing hall could say "Handle is not initialized" when another tool was taken.

## [0.3.0] - 2026-12-30

### Added
- **Rupture > Updates** above the 3D view: which version you have, and whether there is a newer one. The editor looks once a day, and the window opens once for each
  newer version; a switch in it turns that off. It reads the version number from GitHub and sends nothing about you or your project.

### Changed
- Dust costs the graphics card about a third of what it did: it is lit at its corners, and without the light that comes back from what stands around. In a
  scene with SDFGI a cloud of it took longer to draw than all the rest.
- The testing hall is faster on a sharp screen. Medium does without bounced light; High keeps it.

### Fixed
- The first break of a scene no longer waits for the look of the dust: it is made ready as the scene starts.
- The testing hall stood still for half a minute the first time it was started on a Mac.

## [0.2.0] - 2026-12-30

### Added
- The testing hall lets the daylight in over its buildings: the roof is open there, and behind a great gate lie a yard and a town. The brick house has
  painted windows, lintels and a green door, and brick, boards and broken faces have real depth.
- The testing hall's saw is easy to steer: it can be seen before the button goes down, follows the mouse along a wall and round its corner at an even
  depth, and turns the way it is drawn. The wheel sets how deep.
- **RuptureSaw** saws a slot as wide as Kerf Width through a building, where it took out every piece it touched. **Whole Pieces** (`whole_pieces`) keeps
  the old way, for a saw on a vehicle.
- The skills for AI coding agents have names of their own, `rupture-godot` and `rupture-godot-...` (`rupture-godot-buildings`, `rupture-godot-weapons`): the Unity version's had the same
  names, and a tool that lists skills by name kept only one of the two. Installing them takes away the eight copies under the old names, `rupture` and
  `rupture-...`, where they are Rupture's own and nothing else is in the folder.
- **Rubble Breaks** (`rubble_breaks`) on a RuptureBuilding, off by default: rubble can be broken as often as it is hit, see the Unity version's
  changelog. A baked file holds the smaller pieces for it when it is on; files baked before are read as they are.
- The benchmark can strike the rubble (`RuptureBench.Strikes`, `--strikes 15`).
- The benchmark can give the buildings bullet marks (`RuptureBench.Marks`, `--marks 500`) and settings of their own (`With`, `--with strain=true,safety=1.3`), to see what those cost.
- The benchmark's numbers are kept in `docs/benchmarks`, measured in an exported release, and each change to Rupture is measured against them before it goes in. `docs/performance.md` shows them.
- The manual says how to use Rupture from a game in GDScript, with an example.

### Changed
- No blow, bullet or blast breaks a `RuptureObject` of steel, or of another Ductile material, any more: it dents and bends. Blades, lasers, great heat and `Break`
  still part it. **Blows Break Steel** (`blows_break_steel`), off by default, gives the old way.
- A `RuptureObject` breaks in a shorter frame: its pieces are made while it stands, a few in each frame, and wait out of the physics. A hundred blocks of 30 pieces in one frame: about 15 ms
  in the slowest frame where it was 20. `pieces_ahead` on a `RuptureLimits` (3,000) says how many may wait in all; 0 makes them in the blow, as before.
- Pieces take part in the physics in the order in which they come into it, not in which they were made. Loose pieces of single objects may come to lie a little differently than
  before; the same blows still give the same fall every time. Buildings fall as they did.
- The slowest frame of a break is shorter, mostly half as long or less, and nothing looks or falls differently. A tower that comes down: 7 ms where it was 28. Four towers at once: 14 where it
  was 27. A hundred blocks that break into 3,000 pieces in one frame: 20 where it was 58, and 7 ms on average where it was 13. What was done for it:
  - The pieces of one object are drawn as one mesh, one draw for each material: 462 draws for those 3,000 pieces, and it was 12,300. What is seen through, has a shader of the game's own or
    is stretched is drawn piece by piece as before.
  - Finding the ground under what falls, and making meshes for the graphics card, leaves nothing behind for .NET's garbage collector.
  - A piece that comes loose takes less of the physics engine: room for 64 contacts, and more as soon as it has them. It was 256 for each.
  - Where bodies touch is only asked for when a script wants to hear of it.
  - Meshes that are filled again and again (cracks, bullet marks) keep their memory, and what a projectile asks the physics engine is let go of at once: the garbage collector comes less
    often, and each time it held up a frame for 4 to 12 ms.
  - Heaps of rubble: a very large one is drawn as a few meshes, waking one looks up where each part lies once a step, and at the limit on moving parts finding the lightest one takes less
    than half the time. Four overloaded towers: 19 ms where it was 25.
  - The manual says which line to put in your `.csproj` so that .NET does not run new code slowly to learn from it (`TieredPGO`): the frame in which four towers break
    takes 14 ms and not 19. Rupture's own programs have it.

### Fixed
- A game could end without warning, once in very many breaks, while the meshes of pieces were made. Godot 4.8's C# lets go of a list by writing to where that list was, and .NET's garbage
  collector may just have moved it. Meshes are now handed to Godot without letting go of any. A test provokes it: it ended 13 of 40 runs before, and none of 60 now.

## [0.1.0] - 2026-12-28

The first public version.

### Added
- Buildings whose materials show vertex colours (Vertex Color > Use as Albedo) are drawn merged like any other; they were drawn piece by piece. Twelve coloured blocks coming down: 2 draws in place of 70, and
  the same picture. A baked file holds such colours in four bytes in place of sixteen; files baked before are read as they are.
- Rupture Check says how many parts of a building with Merge Draws on cannot be merged because their material is a shader of your own. Below the setting the inspector says it too, with what is see-through.
- The licence, the same as for the Unity version (see `LICENSE.md`).
- The testing hall can be exported as a program: a preset for the Mac, an icon and a solution file. A game build leaves Rupture's own tests out.
- The testing hall draws no more than about 2.8 million pixels a frame (1.8 at Medium, which it begins with) and makes the rest from them and the frames before, so on a large screen it runs
  three times as fast: 27 to 88 frames a second at 5120 x 2160 on an M5 Pro. `--picture Medium` on its command line says how fine it is drawn.
- `RuptureObject.CutNext()` has an object cut before all others that still wait for it, for what the player comes to next.
- The testing hall (`showcase/`, and what Play opens now): fourteen chapters with everything Rupture does, and every option of every node to
  turn while it plays. The last is a shooting range to walk through in the first person, with a rifle, a cannon and grenades. See `docs/demos.md`. The small scenes are in `demo/demos.tscn` as before.
- `RuptureBuilding`: bake a building from the meshes under it, in the editor or in play, and break it with blows, blasts and cuts.
  What is cut off falls as one part and breaks where it lands.
- `RuptureElement`, `RuptureMatter` and `RuptureStructure`: what a part is made of and how it is cut, and the baked file.
- `RuptureStriker`: a rigid body with it breaks what it runs into. Bodies without it lie on the building and on its rubble.
- `RuptureCharge`, `RuptureFlame`, `RuptureWindBox` and `RuptureTwister`. The editor draws what each of them reaches.
- `RuptureZone`: a field, a zone that acts on everything in it, or a wave that goes through it. It pushes, pulls, spins, lifts or holds what is loose, and
  damages, weakens, loads, heats or shakes what stands: a shockwave, an earthquake, a gust, a weak zone. Five ready-made ones are in the Rupture
  menu. The inspector says in plain words what one does as it is set, a slider shows it before the game runs, and Rupture Check says when a building's Strain is off that needs it.
  Two demos show it: `shockwave` and `earthquake`.
- What a wave of a `RuptureZone` breaks goes along with it: a blast in the street drives windows and walls into the building, one inside drives them out.
  The ready-made Shockwave weakens quicker with distance and pushes harder.
- `large_to_small` on a `RuptureBuilding`, off by default: what lands comes off as whole floors and room-wide lengths of outside wall, those break
  into single walls and slabs, and those into small pieces, further the harder it came down. The baked file keeps the storeys and rooms; one from
  before is read as it was, and Rupture Check asks for a new bake when the setting is on. A tower cut on one side
  goes over that side, as it does without it.
- `RuptureObject.Of(hit.rid)` and `RuptureBuilding.Of(hit.rid)` say which object or building a ray met. (What stands of them has no node for
  `hit.collider`; the manual's example went by it and never found one.)
- `RuptureDustCloud`: dust and chips. `RuptureLimits`: how much may move and lie at once.
- `adapt_bodies` on `RuptureLimits` follows the whole frame too, not only the physics, and merges settled rubble sooner when its lowest limit is not
  enough. The inspector shows in play what the physics and the drawing take.
- With Godot's Physics Interpolation on (Project Settings, Physics, Common), falling pieces are drawn between the physics steps too, as your own bodies are: smooth on a screen with more frames than there are steps.
- `RuptureCharge.Explode()` goes off where the charge is at that moment. One that was moved and set off in the same step went off where it had been.
- An object held up by a `RuptureFoundationBox` keeps hanging there when a blade or a carver goes through it: only what was cut off falls.
- `RuptureBricks` shows only the settings that count: with a height map the bricks are those in the picture. A large height map is read many times faster.
- The inspector says what `RuptureSaw.Size` and `RuptureMatter.Sounds` are.
- A `RuptureCarver` may be given another shape while the game runs: the next cut has it.
- A body that gets its shapes after it entered the scene, such as a vehicle that puts itself together, is met by what it touches. It used to be nothing to Rupture.
- `focus` and `break_region` of a `RuptureObject` read back as they were set.
- The last small rubble no longer stays on screen after everything was put back.
- `RuptureLimits.RestoreAll()` also takes the dust and chips out of the air.
- `RuptureMatter.Sounds`: what is heard when something of that matter breaks. Without any it is what `RuptureSounds` has.
- `RuptureReplay`: a collapse plays forwards and backwards.
- `RuptureObject`: single things that break without baking, such as a column, a vase, a pane or a crate. They hold together or shatter, take
  damage that adds up, can be sliced, and can be put back. `RuptureFoundationBox` says where one is held up.
- `RuptureSaw`: a blade that slices objects along its plane and saws through buildings.
- What each part of a building carries, as colours from green to red: in the editor before the game runs, where a click takes a part away to
  see what the others carry then, and in play with Show Loads.
- Small debris without bodies, everything loose drawn merged, and settled rubble that becomes part of the ground.
- Small rubble of a building can leave after a while: `piece_life` on `RuptureBuilding` (off by default), with `piece_life_below` as the size limit in kg.
- In the editor: a Bake button, a slider that pulls the pieces of a building or an object apart, and a tooltip on every setting.
- `RuptureDecoration`: icing, ivy or snow that breaks with what it lies on. Animated characters break in the pose they are in.
- `RuptureCarver` and `RuptureObject.Cut`: cut any convex shape out of an object. `RuptureBricks`: an object breaks along its own bricks, from
  a height map. Broken versions made by hand, and cuts that are saved beforehand.
- `RuptureTouch` breaks what comes into its ball; `RuptureSounds` plays the sounds of a break; `RuptureRepeat` makes every round the same.
- `RuptureMeltable`: an object that sags in the heat, melts, runs down and sets.
- A Rupture menu over the 3D view, with every node and with a sample building, tower, column and pane, that can also be made in code (`RuptureSamples`).
- A building that was not baked is baked by itself when the game is run from the editor; an export names every building that is not baked.
- Rupture Check, a dock at the bottom of the editor: it lists what will not break as it is meant to, and puts the simple things right. The same
  is said by the yellow triangles in the scene tree, and by `RuptureChecker.Check` in code.
- What a change will cost, before it is made: the Rupture Impact dock, a line in a building's inspector, and `ForecastImpact` in code. It is fitted
  to 60 measured collapses in Godot.
- The benchmark (`RuptureBench`, the Rupture menu, a scene of its own with a command line): objects and buildings are broken at once, always the same
  way, and the report is compared with the run before it.
- Handles in the 3D view for the reach of charges, flames, blades, wind, twisters and foundations; a preview of what a flame reaches and how soon it gives
  way; slow motion; buttons in the inspector that work while the game runs (Explode, Collapse, Record, Restore).
- `RuptureWatcher`: signals for every break, blow and blast in the scene, for a score, a shaking camera or effects of your own. `RuptureSmallDebris`: how
  many small bits there may be and how they go.
- Everything can be used from GDScript: settings, calls and signals, tried by a game in the tests that is written in it.
- A Godot node group does what a tag does in Unity: a charge with `tag` breaks only what is in that group.
- For AI agents and build scripts: a command line that bakes, cuts, checks and forecasts (`addons/rupture/command/command.tscn`), and eight skills that say
  how to use Rupture (**Rupture > Install AI Skills**).
- Bullet marks: a `RuptureStriker` as small as a bullet leaves one by itself, and `RuptureBulletMarks.Leave(hit)` does it for a gun that works with rays, on
  anything: a building, an object, a wall or a car of your own. Each material has its own look, and a mark stays on its piece when that falls.
- Things crack before they break, each material its own way, and steel dents and bends: `show_cracks` and `show_dents` on `RuptureBuilding` and
  `RuptureObject`. `RuptureDentable` does it for the metal of a body of your own. All of it is a look: nothing falls or collides differently.
- `RuptureBuilding.GlassPieces`: a shot takes out part of a pane, and the rest stays in its frame, cracked.
- 20 demo scenes with a list to choose from, the automatic tests, a manual of eight pages and a page with every setting.

### Fixed
- An object, a building, a charge, a flame, a wind box, a twister, a striker or a watcher that is taken out of the scene and put in again, or moved to another parent, begins
  anew. It stayed as it was left, or did nothing.
- A mesh of the samples and of the testing hall could be missing, with "Handle is not initialized" in the console: .NET's garbage collector could take it while its node
  was still being given it.
- The benchmark says so and leaves a word out that needs a value and has none. It stopped with an error.
- When a scene with Rupture in it closed, "Attempt to disconnect a nonexistent connection" could stand in the console. It did no harm.
- The bridge demo's wall could not be broken by a shot: it took three times what one brings. One shot knocks its middle out now.
- A scene that ends in the very frame it began in leaves nothing behind. Its bodies stayed, and the next scene could crash on them.
- A body with a `RuptureStriker` that is as small as a bullet no longer flies through what is thinner than its way in one physics step: it strikes the first thing it meets, and only that, and hands its momentum over. Continuous CD is not needed for it.
- A part of a building lighter than `PieceMass` is one piece again, as it was before panes could be cut in parts: a pane, a mullion or a board was cut in two or more on the next bake, with `GlassPieces` at 0 too. If you baked with the version in between, bake once more.
- In the Compatibility renderer triangles were missing from what is drawn merged, such as a wall with a hole in it.
- Parts of the same size that share a material but not a matter were cut as one of them.
- A baked building took six times the memory it needs.
- A building cut in many small pieces (voxels) stuttered as it gave way: a storey's shapes were handed to the physics engine one at a time, and it went
  through all of them for each. Eight such towers at once: from 700 ms to about 60 in the slowest frame.
- Loose pieces of single objects cost less: 100 objects broken at once, from 300 ms to 96 in the slowest frame.
- The push of a `RuptureTouch` and the middle of a `RuptureFoundationBox` turn with the node.
- `RuptureBuilding.Blast` before anything of Rupture is in the scene does nothing; it was an error.
