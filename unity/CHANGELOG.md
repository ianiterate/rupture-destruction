# Changelog

All notable changes to this package are listed here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the package follows [Semantic Versioning](https://semver.org/).

## [0.5.1] - 2027-01-02

### Documentation
- A picture of a wall in layers, which the README at the top of the public repository shows. Nothing else in the package changed.

## [0.5.0] - 2027-01-02

### Added
- **Shaders/RupturePlaced.hlsl**: with a few lines of it in a shader of your own, the graphics card puts a baked building's loose pieces in their places in a browser too. Their shapes are
  sent once, and in a frame only where they are. Rupture sees by itself which materials can. For shaders written for the Universal Render Pipeline; how is in the manual, Performance,
  In a browser. With the build set to Web, the Inspector of a Baked Building says which of its materials can, under **Merge On Gpu**.

### Changed
- The pieces of broken Breakable Objects, loose or still holding together, are drawn in one mesh for each material, put in their places by the graphics card. Before, each took up to four
  draws. 3,000 pieces on an M5 Pro: the average frame goes from 4.9 to 3.3 ms, and from 4.3 to 0.6 ms once they lie still. The slowest frame is as long as it was. The price: the slowest
  1% of frames, just after a blow, take 0.4 to 1.5 ms longer. It begins at 150 pieces and needs compute shaders, so WebGL draws as before. This is on in scenes you already have too;
  untick **Merge Loose Pieces** on the Rupture Manager to have it as it was. What to look at when you update:
  - **Your code changes the material of a piece, or hides its renderer**: call the new `RuptureManager.DrawAlone(piece)` just before. Without it the change shows a second or two late.
  - Merged pieces leave no motion vectors, which shows in motion blur and temporal anti-aliasing. Where a pipeline allows a few lights for each object, many small lights on one heap can
    look different.
- Breakable Objects that do not hold together: their pieces wait as sleeping bodies, 10 km up and not drawn, and come in at the blow. Before, the blow had to switch each of them on.
  3,000 pieces at once on an M5 Pro: the slowest frame goes from 25 to 20 ms. Until the blow, each frame pays about 0.1 ms for 3,000 waiting pieces. What breaks is the same; where the
  rubble comes to rest can differ a little. This is on in scenes you already have too. **If your code goes through every Rigidbody in the scene, leave out those above 9 km**: the manual
  has the line, Performance, Ready to burst. Untick **Ready To Burst** on the Rupture Manager to have it as it was. Not with a Rupture World.
- Breakable Object, the first blow on something that stands and holds together: its pieces wait complete, with their colliders, out of reach and not drawn, and
  come in all at once. Before, the frame of that blow had to put each of them up. What the blow breaks off is the same; where the rubble comes to rest can differ a little from 0.4.1. Rupture Manager, **Ready For First Blow** says
  whether they do, and `BreakableObject.PiecesWait` whether all of them are there. The price: until they wait, about a second a wall, each frame takes
  0.1 to 0.4 ms longer.
- Rupture Manager, **Pieces Ahead Time**: how long a frame works on making pieces ahead. The scene check says when a scene has more pieces than are made ahead.
- Breakable Object, the cracks round the first hole: the shapes they follow are read a few in each frame, so they show a few frames after the blow. Before, all
  pieces were read in the frame of the blow. Working them out costs less too, and several walls struck at once share the frames.
  In a browser, which has no other thread, the lines they follow are looked for a little in each frame as well.
- Breakable Object that holds together: a contact too weak to free any piece costs next to nothing. Before, each of them weighed every piece, which made a
  long frame when the first rubble met the wall. What comes loose is the same.
- Breakable Object that holds together, of brick: the same blows bring the same collapse more often. Two things went by numbers that are others with every run: when a stuck clump
  of bricks comes apart, and which of two parts that run into each other strikes the other.
- The pieces that wait for the first blow (new in this version) come into the physics one object at a time, in a step of its own: how rubble falls does not hang on how a level got ready.
- Rupture Foundation: the scene check names a box that reaches into more than one object, and the manual says what that does: it holds the pieces in it of each, and those
  objects no longer stand on their bases. What a box does is the same.
- The scene check no longer says that a small box in the middle of a wall holds nothing.

### Fixed
- A game in a browser stuttered when a house broke, on Windows above all, on strong computers too. Two causes, both gone without changing anything in your project:
  - The browser built shader programs in the middle of the game, one for each size of instanced draw. There are four sizes now, and all are built while the game starts.
  - Where the processor merges loose pieces, a part of a large mesh was written in each frame, and the browser waited for the graphics card each time. Those meshes are small now and written whole.

## [0.4.1] - 2027-01-01

### Changed
- The licence names the price of a company licence: $249, once, for everyone in the company and all its projects. Before, a company had to write for it. Nothing else changed in the
  Unity version.

## [0.4.0] - 2026-12-31

### Added
- Breakable Object, **Loose Bricks Fall**: in a wall of brick (a Masonry material that holds together) a brick stands only on what is under it, or leans out a
  little from one beside it (**Bricks Stick Out**, 0.25 m). Before, a brick stayed while it touched any other that stood, so bricks could hang from those above
  a hole. Arches, and the bricks over a window, stay as they were built until what they lean on is gone. On for a component added in the Editor, off in
  scenes you already have and for one added by a script. Concrete, steel and timber are as they were.
  What comes down does so in clumps of a few bricks, and a clump that gets stuck comes apart.
- Baked Building, **Loose Bricks Fall** and **Bricks Stick Out**: the same for what is made of brick in a building. On for a building you bake for the first time, off for
  those you have and for those a script bakes, which fall as they did. The brick over a hole comes down,
  and its concrete frame stays. No new bake is needed.
  Floors, beams and lintels are left out, also those said to be of brick, and the Inspector names them. It says as well how much brick can come down together, right under the two settings.
- Breakable Object, **Fixed To**: what a coat hangs on, as tiles do on plaster and plaster on a wall. Each breaks by itself, and a piece of the coat falls when
  too little of the wall behind it is left.
- **Breakable Layers**: put it on a plain wall and list its layers. When the game starts the wall is parted into them: tiles on plaster on brick, or any others.

### Fixed
- The testing hall in the editor: from the second time it was played, every key that was held gave an error.
- Rupture Projectile: of several things within one step of it, it strikes the nearest first. Unity gives them in no order, so a heavy ball could give its
  full blow to the inner leaf of a wall and what was left to the outer one.

### Changed
- A wall of brick is quicker to stand up in its pieces at the first blow.
- With Loose Bricks Fall a blow takes the nearest bricks first, so it leaves one hole and no single bricks out round it.

## [0.3.0] - 2026-12-30

### Added
- **Window > Rupture > Updates**: which version you have, and whether there is a newer one. The Editor looks once a day, and the window opens once for each newer
  version; a switch in it turns that off. It reads the version number from GitHub and sends nothing about you or your project.

### Changed
- The testing hall in a browser draws no more pixels than a laptop keeps up with, and what flies about is drawn for one lamp instead of three: on a sharp
  screen it runs two to three times as fast.

### Fixed
- The testing hall in a browser: walking on the shooting range stopped after two steps. A key that was held picked a field among the options, and the hall
  took it that someone was typing there.

## [0.2.0] - 2026-12-30

### Added
- The testing hall lets the daylight in over its buildings: the roof is open there, and behind a great gate lie a yard and a town. The brick house has
  painted windows, lintels and a green door, and brick, boards and broken faces have real depth.
- The testing hall's saw is easy to steer: it can be seen before the button goes down, follows the mouse along a wall and round its corner at an even
  depth, and turns the way it is drawn. The wheel sets how deep.
- A `RuptureBlade` saws through a baked building and leaves a slot as wide as `kerfWidth`, straight through the pieces the building was cut into: each half
  stays with what it hangs on, and what nothing holds any more comes down. It used to take out every piece it touched, whole, and still does with
  `wholePieces` on, which suits a saw on a vehicle that has to drive through the gap. Glass still breaks out whole. `RemoveBox` is as it was.
- A blade makes one cut in a thing as long as it stays in that cut: it does not shave the two parts as it is moved on. And its teeth take the upper part
  along a little, so that a straight cut through something that stands can be seen.
- `RuptureMaterial.Of(hit)`: what a ray hit is made of, an object, a loose piece or that part of a building, for the sparks, dust or sound of a shot. The
  testing hall uses it: steel gives sparks wherever it is, where its frames and beams threw up the dust and chips of concrete.
- The skills for AI coding agents have names of their own, `rupture-unity` and `rupture-unity-...` (`rupture-unity-buildings`, `rupture-unity-weapons`): the Godot version's had the same
  names, and a tool that lists skills by name kept only one of the two. Installing them takes away the eight copies under the old names, `rupture` and
  `rupture-...`, where they are Rupture's own and nothing else is in the folder.
- `BakedBuilding.rubbleBreaks`, off by default: rubble can be broken as often as it is hit. Merged rubble is loose parts again where something strikes
  it, and only there; what lay on that falls, crumbs too; and what lies still is merged again. A loose piece goes into about four smaller pieces at the
  next blow, and those into crumbs: bake a building again after you switch it on, for the smaller pieces are cut there (the scene check says so when
  that was forgotten). The same blows end the same with a Rupture World, and a recording shows it. With it off every building falls and lies as before.
- Benchmark: `RuptureBenchmark.strikes` lets the buildings come down and lie still, and then measures while so many heavy balls strike the rubble.
- Benchmark: `RuptureBenchmark.marks` gives each building that falls so many bullet marks first, spread over its sides, to see what marks cost.
- The benchmark's numbers are kept in `Documentation~/benchmarks`, and each change to Rupture is measured against them before it goes in: blocks, towers, a street, a tower with 500
  bullet marks and overloaded towers. `Documentation~/performance.md` shows them.

### Changed
- A `BreakableObject` of steel (a Ductile material) stays in one piece however hard it is hit: a blow, a bullet or a blast dents and bends it, where it
  broke into pieces like stone. Blades, lasers, great heat and `Break` part it as before. `BreakableObject.blowsBreakSteel` lets blows break it again.
- What is cut from a dented or bent object stays dented and bent, with the bullet marks on it. It was straight again after the cut.
- A `BreakableObject` breaks in a shorter frame: its pieces are made while it stands, a few in each frame, and wait switched off. Ten blocks of 30 pieces in one frame: 7 ms in the
  slowest frame where it was 10; a hundred: 24 where it was 32. They look and fall the same. `RuptureManager.piecesAhead` (3,000) says how many may wait in all; 0 makes them in
  the blow, as before. Code that looks for switched-off objects (`FindObjectsInactive.Include`) finds those that wait too.
- The slowest frame is shorter when many buildings come down at once, and nothing looks or falls differently. Four towers: 12 ms where it was 17. Four overloaded towers: 22 where it was 29. What was done for it:
  - The mesh that loose parts are drawn as is made larger before it is full, one such mesh a frame for all buildings. A very large heap is drawn as a few meshes: making one for all of it held up a frame.
  - At the limit on moving parts, finding the lightest one to make room for a new one takes less than half the time.
  - Waking a settled heap looks up where each part lies once a step, not once for everything that goes from under it: 5 ms where it was 19 for a large heap.
  - The pieces round a blow, which do not meet what struck them for a moment, are let go of in one go: under 1 ms where it was 5.
  - The cracks of all sections that change in a frame are gathered in one pass.
- An object that breaks asks Unity less in the frame it breaks in: the names of its pieces are known ahead. Nothing looks or falls differently.

### Fixed
- Rupture compiles in Unity 6.5 again: the scene check used a call that only newer versions of Unity have.
- A blade cuts the long pieces of a baked building, such as a length of a column, wherever it goes through them. It passed through where it did not
  come near their middle. (`RemoveBox` takes what it took before.)
- Leaving a scene while a replay plays in it gave an error.

## [0.1.0] - 2026-12-28

The first public version.

### Added
- The sample **Testing Hall**: fourteen chapters with everything Rupture does, and every option of every component to turn while it plays. The last is a
  shooting range to walk through in the first person, with a rifle, a cannon and grenades. For Unity 6.7 with the Universal Render Pipeline; a window
  installs what a project lacks at one click. See `Documentation~/demos.md`.
- The testing hall draws no more pixels than a graphics card keeps up with (5 million at High, 3.6 at Medium, 2.4 at Low) and makes the rest from them and
  the frames before: at 5120 x 2160 on an M5 Pro a frame of High takes 11 ms where it took 18, of Medium 5.5 where it took 10.
- `BreakableObject.CutNext()` has an object cut before all others that still wait for it, for what the player comes to next.
- A demo to walk round and shoot in, `Range/Shooting range`: a stand for each material, a small house and three guns.
- Bullet marks: a `RuptureProjectile` no wider than a bullet leaves one by itself on what it does not break, and `RuptureMarks.Leave(hit)` does it for a gun that works with rays. Concrete chips, brick crumbles, timber splinters along its grain, glass gets a hole in a web, steel a clean hole with a bright ring. A mark is pressed onto the surface itself, goes round corners, and stays on its piece when that breaks off, falls and is merged into the rubble. `RuptureMarks` in a scene sets how many (`most`, 500), how large (`size`) and which projectiles; `RuptureProjectile.leavesMarks` turns it off for one.
- Things crack before they break, each material its own way: concrete in a web, brick in steps along its mortar, timber along the grain, glass from edge to edge. In a baked building round what was struck out, where a blow too slow to break it lands, and with Strain on where a part carries close to all it can. The cracks run where the thing will come apart. `BakedBuilding.showCracks` and `BreakableObject.showCracks`, on by default: a look, nothing falls differently.
- `BreakableBuilding.glassPieces`: into how many parts a pane is cut, however light it is, so that a shot takes out part of it and the rest stays in its frame, cracked. 20 for a component you add by hand in the Editor. 0 for buildings already in a scene and those a script makes: they bake, stand and break as before. A building baked with it has glass that carries nothing (`BakedStructure.glassCarriesNothing`).
- `BakedBuilding.largeToSmall`, off by default: what falls breaks in the order it was built in. What touches the ground comes off as whole floors and lengths of outside wall one room wide, those break into single walls and slabs, and those into small pieces, more steps at once the harder it landed; what did not touch it stays together and lands in its turn, and no storey stays standing on the rubble. A tower cut on one side goes over that side, as it does without it. Without it a part cracks right through at random angles, as before. What a ball, a saw or a blast hits still goes straight to pieces. A bake now finds the storeys and rooms (`BakedElement.storey` and `room`, and `BakeOptions.roomSize` for the bays of an open storey): bake a building again before you switch it on, and the scene check says so when that was forgotten.
- Dents in metal, and steel that bends: `DentableObject` (**GameObject > Rupture > Make Dentable**) for metal that nothing breaks, a car or a lamp post, by collisions, blasts and `Dent`. A `BreakableObject` of a Ductile material dents and its pieces stay bent. In a baked building steel columns and beams bow and twist where something heavy strikes near them and, with Strain on, under more than their load. `showDents` on both, on by default: a look, nothing falls or collides differently.
- **GameObject > Rupture > Marks**.
- `BakedBuilding.pieceLife`, off by default: the small loose pieces of a building leave after so many seconds, so that rubble does not pile up. `pieceLifeBelow` (50 kg) is the size limit: heavier pieces stay, and the chunks that crumble off always count as small. `pieceEnd` says how they go (shrink away by default, sink, or be removed), `endTime` how long that takes, and `lifeFromRest` counts from when a piece comes to rest. The names are those of a Breakable Object. What lay on a piece that goes comes down. A replay shows it, and `Restore` brings all of it back. It makes the scene tidier, not faster: settled rubble costs next to nothing already.
- `RuptureField` (**GameObject > Rupture > Field**): a zone that acts on everything in it. It is a ball, a box, a column, all that is in front of it or a path, fades to its edge, can be uneven, and can go through its zone as a wave. It pushes, pulls, spins, lifts or holds what is loose, dust and small debris too, and damages, weakens, loads, heats or shakes buildings and single objects. What it damages and does not break is cracked. Fields in one place add up. What comes down is decided by the building's own loads. A scene without a field plays as before.
- A `RuptureField` may be smaller than what it is on, a corner of a window or one part of a wall: it works on the parts that it touches, and breaks those out. Baked in smaller pieces (`pieceMass`, `glassPieces`) a building gets smaller holes.
- What a wave of a `RuptureField` breaks goes along with it, also when its turn to come loose is only after the wave has passed: a blast in the street drives windows, frames and walls into the building and one inside drives them out. A wall, a pane or a floor goes straight out of its own plane, as pressure does it. The ready-made Shockwave weakens quicker with distance and pushes harder.
- Earthquakes: `RuptureField.shake` and `shakeRate`. Each building answers at its own rate by its height, and with Strain on its loads decide what gives way. Buildings that hold are not seen to sway. `RuptureField.ShakingAt` says how the ground goes at a place, for a camera or a sound.
- Ready-made fields in the menu: Shockwave, Earthquake, Gust, Weak Zone and Hold in Mid-Air. The Inspector says in plain words what a field does as it is set, which materials its damage breaks, and "off" or "no limit" where a number is 0. **Preview field** in the Inspector runs a field with a slider before Play and colours each part of the buildings by what it has got of what it can take. The reach of a selected field and the front of its wave are drawn in thick lines, faint behind what stands before them, and what breaks is drawn over the rest. The scene check finds a field that does nothing, a path without points, and a building that a field loads or shakes while its Strain is off.
- `RuptureField.wakesRubble`, off by default: a field also moves rubble of buildings that has come to rest. As long as rubble lies in its zone it is not merged into the ground.
- `IRuptureFieldTarget`: a game's own things take part in fields.
- Demo: `17 Shockwave` and `18 Earthquake`.
- `BakedBuilding.boxesApart` (24): a loose part of no more whole elements than this collides as each of them. It used to collide as a box round all of them, so what fell on a floor with the foot of its walls came to lie a metre above both, in the air. It costs no more time in the benchmark (even at 40: one tower 2.6 ms a frame, four 6.8, before and after). 0: as before.
- `BakedBuilding.landingCrackReach`: how far from the blow the upright cracks reach in a large part that lands on its foot. At two storeys (6 m) a tower that lost its ground floor crushes its foot and stays one part above it, which lands again storey after storey, or goes over and breaks across its length on the ground. Without it such a tower comes down in upright slices. A few storeys may stay whole on the rubble. 0 by default: as before.
- `RuptureManager.RestoreAll()` puts back everything in one call: breakable and meltable objects, baked buildings, and the rubble and debris they left.
- A help button on every component opens its page of the manual, and **GameObject > Rupture** has a **Projectile** and a **Manager** too. A component that belongs on an object once can no longer be added twice.
- Rupture's parts show under their own names in Unity's Profiler, with a `Rupture.` in front.
- A `RuptureFoundation` box also holds an object that is sliced or cut with a shape: the parts that reach into it stay where they are, and what was cut off falls. Both used to fall.
- `RuptureDust.Clear()` takes all dust and chips out of the air. `RuptureManager.RestoreAll()` does so too: they used to hang about round a building that stood again.
- `RuptureMaterial.sounds`: what is heard when something of that material breaks, so that glass sounds as glass and timber as timber. Without any, the clips of `RuptureSound` are played as before.
- `RuptureSound.output`: the group of the game's audio mixer that the sounds of breaking play through.
- `RuptureBomb.Burning`: whether its fuse burns.
- A projectile's Inspector says in play how fast it goes and whether it counts as a vehicle.
- For a target of a game's own: `RuptureBlast.Share` says how much of the blast under way reaches a point, and `RuptureBlast.ThrowSpeed` how fast a blow throws something. For a mesh cut in code: `MeshSlicer.Part.Outside` and `Inside`, its two lists of triangles by name. For editor tools: `BreakableBuildingBaker.DropCopies` clears up after `Gather`.
- `RuptureManager.freezeBehind`, off by default, for games whose camera does not look back: loose pieces that have been out of view of `behindCamera` (none: the main camera) for `behindTime` (0.7 s) and by `behindDistance` (6 m) are frozen, or removed with `removeBehind`. It works for the parts of baked buildings and for the pieces and falling parts of breakable objects. Pieces that something rests on which stays, and pieces that may yet hit a building in view, are left alone. A piece frozen in mid-fall goes on as it went when the camera comes near again; a part of a building that has been held for 5 s is put down on the ground below it instead and merged into the rubble field. With a low `maxBodies` it frees no time, because pieces in view take the places. `Restore` brings everything back. With the manager selected the Scene view shows the edge past which pieces are left behind; in play the Inspector counts them.
- The limits on the parts of baked buildings are in the Inspector: `RuptureManager.maxBodies`, `maxBodiesWebAndPhones` and `maxSettled`, beside `maxStepsPerFrame`. In play the Inspector shows how many move and lie settled against them. `BakedBuilding.MaxBodies` and `MaxSettled` still set them from code, in every scene, and win from the Inspector; -1 hands them back.
- `RuptureManager.adaptBodies`, off by default: the limit on moving parts follows the frame time. It goes down in steps, no lower than `fewestBodies` (100), while the physics takes more than `physicsShare` (0.4) of a frame at `frameRateToKeep` (60), or while parts are loose and the whole frame is longer than that frame rate allows, and slowly up again. A loose part costs drawing as well as physics. One long frame does nothing: it takes about a second of them, and after going down for the whole frame it waits at least three seconds with frames that fit before it goes up. At its lowest with frames still too long, settled rubble is merged into the ground after 0.3 s (`RuptureManager.MergesSooner`). What moves already stays as it is; only what comes loose from then on goes as visual debris. `RuptureManager.BodyLimit`, `PhysicsMs`, `DrawMs`, `FrameMs` and `LooseDraws` read it, and the Inspector shows them in play. It does nothing in a level with a Rupture World.
- `RuptureImpact.Forecast` says what the limit costs on one thread: `ImpactReport.MostMoving` and `OneThreadStepMs`, a row in the Impact window, and advice with a number that fits when it is too much. `ImpactPlan.maxBodies` tries another limit.
- What a striker breaks can go on with it. `BakedBuilding.strikeCarry` is now only the share of the striker's speed that the pieces get, and the new `strikeCarryCost` (0 to 1, 1 by default: as before) how much of that momentum comes out of the striker, so a light runner can throw a wall ahead of itself without being stopped by it. `strikeLift` (m/s upward) and `strikeSpread` (degrees) are 0 by default; a few m/s of lift keeps the pieces in the air, where they do not rub to a stop.
- Hexagon: `cellSize`, the length of one side of a cell in metres. The middle of a cell then lies on the object's pivot, moved by `offset`, so a honeycomb that was modelled cracks along its own cell walls and a six-sided cutter stamps out one cell. `jitter` says how even the cells are, from 0 (a true honeycomb) to 1. The Inspector says how many cells there will be, **Break preview** shows them, and dragging the blue cell in the Scene view moves them.
- Hexagon: `joinBelow` joins what the edge leaves of a cell to the cell beside it when it is smaller than a tenth of one (0: every sliver stays).
- Heat: `RuptureHeater` (**GameObject > Rupture > Heater**) or `RuptureHeat.At(point, radius, temperature, seconds)` heats what it reaches, as a fire or, with `range`, a hot laser. What gets hot loses strength as its material says: the parts of a baked building carry less, its steel columns and beams bow and glow, and what cannot carry its load gives way; a breakable object breaks more easily, and by itself once nothing of its strength is left. Nothing changes in a scene that heats nothing, and no building has to be baked again.
- `MeltableObject` (**GameObject > Rupture > Make Meltable**): a mesh that sags where it is hot, bends under what lies on it, melts and keeps its shape when it cools. It melts from the side the heat comes from. What melts is a liquid that keeps its weight: it runs down, pools on the floor, gets a dark crust and sets (`drops`, `Melted`), and it lights what is round it (`glowLight`). A column stands until its foot has melted away, and then topples. With a Breakable Object beside it, it breaks in the shape it was bent to.
- `RuptureMaterial.softensAt`, `failsAt`, `meltsAt` and `heatTime`, each 0 for what is usual for how it breaks, with the curve of its strength in the Inspector. They are numbers for a game, not for judging a real building.
- Heat before Play: a heater's Inspector lists what it reaches and after how many seconds each softens and gives way, and **Preview heat** shows it in the Scene view. A heater that is switched off counts while it is selected. The scene check knows of heaters and meltable objects.
- Demo: a `16 Heat` scene. A `rupture-heat` skill for AI coding agents.
- `BakedBuilding.burstAtRest`, off by default: a part that cannot stay as it came to rest comes apart into all its elements at once, as it did before.
- One baked building knocks over the next: a falling part that strikes a standing building, or leans on it, now pushes it as well as weighing on it. The push turns every storey below it over (push times height above that storey), so it tips away from the blow and, with Strain on, the columns at the far side carry more. A light, slow or low blow does not fell a sound building. `BakedBuilding.pushShare` says how much of the push counts: 1 by default, 0 for only the weight, as before.
- `BakedBuilding.Loaded(point, weight, push)` for a push of your own, and `BlowTime`, the time to divide a blow's momentum by.
- Demo: a `15 Dominoes` scene, a row of six towers and one blow of a wrecking ball.
- `BakedBuilding.uneven`: how much stronger or weaker than the next a part is that looks just the same, with Strain on. It was always 0.08 (up to 8% either way) and still is by default; at 0 parts that are alike are equally strong. It may be changed while the game plays, and the loads shown before Play follow it.
- Pieces keep the original surface: with `BreakableObject.keepSurface` or `BreakableBuilding.keepSurface` on, the outside of every piece keeps the mesh's normals, tangents, UVs and vertex colours, so a smooth ball stays smooth and its texture does not jump. On for components added in the Editor, off for those already in a scene and those added by a script in play. The broken faces are as before.
- Several materials, several renderers: a Breakable Object that keeps its surface keeps every material of its mesh, `cutTogether` breaks other renderers along with it as one body (the same cracks, one Rigidbody for each piece), and `insides` gives each material a broken face of its own.
- Breakable Decoration works on a single Breakable Object: each piece takes its share, small parts whole and long runs cut where the crack runs.
- `BreakableObject.openSpeed`: the pieces part from the middle at a speed in m/s, whatever they weigh, so that a clean cut can be seen.
- `BreakableObject.bricks`: a Brick Layout for the Bricks pattern of a single object. Empty: a plain running bond.
- Rupture Recorder shows the fall from the standing building or whole object on, with pieces that were taken away since, and with `recordDust` the dust, chips and small debris again. `keepLast` records without end and keeps only the last `longest` seconds, for a killcam; `Speed` can be changed while it plays; `Forget` drops a recording.
- Dust, chips and small debris go with `RuptureWind` and `RuptureVortex` (`movesDust`, on by default).
- Breakable Decoration: marks meshes that only sit on a baked building (roof tiles, icing, gutters, signs). They add no mass, joint or collider and may have any number of materials. The bake gives each small part whole to the nearest piece and divides long runs where the pieces are, so they break along with the wall, colour some of its chips, stay on settled and merged rubble, and are whole again after Restore. `BakeElement.decorations` does the same for buildings described in code.
- `RuptureWorld` (**GameObject > Rupture > World**): the same blows give the same collapse, round after round. The level's solid things live in a physics world of their own, and `BakedBuilding.RestoreAll` gives them a new one. Rounds are the same at every physics step, whatever was played in between and whatever the frame rate, on one computer. A level without one plays as before.
- Bending, off by default: with `BakedBuilding.bending` on next to `strain`, beams, floors and bridge decks snap when they are bent more than their material and thickness can take. The `Snapped` event says where. What lies on a deck (a road, kerbs, parapets) weighs on it and breaks with it, and a half whose weight is beyond its last pier tips off it and folds down.
- Loads before Play: a selected building with `strain` on is coloured in the Scene view in the Editor too, and **Take parts away** shows what the rest carries, what falls and what gives way first when a part is clicked.
- `BakedBuilding.Slice(from, startDirection, endDirection, reach, width)`: a beam's cut. Called each frame with a laser's last direction and its new one, it cuts loose every piece the beam swept over, through the whole depth of the building and of its falling parts, and what stood on the cut falls.
- Strain, off by default: with `BakedBuilding.strain` on, every column, wall and floor of a baked building carries its own load. Take a column out and those beside it carry more; what carries more than it can cracks, wears down over `strainTime`, gives way and leaves its load to the next, so a building that barely holds goes a few seconds later, towards the side it lost. `StrainAt(point)` and the `Strained` event (for creaks and warnings) read it from code, and in Play the Scene view colours the selected building from green to red.
- Impact forecast: **Window > Rupture > Impact**, an impact line in a building's Inspector and `RuptureImpact.Forecast` say what so many buildings, cut so fine and in such a pattern, would cost the game before anything is baked or changed: frame time, the worst stutter, how many can fall at once, memory, file size and bake time, with what to do about it. `RuptureImpact.MachineFrom` sets the scale from a benchmark on your own target machine. A `rupture-impact` skill has an AI agent say this before it makes the change.
- Storeys give way like a break and not like a switch: `BakedBuilding.giveWayTime` (0.5 s by default) lets a storey that cannot carry its load go from the side it was hurt on to the far one, one storey after another, and `raggedBreak` tears some of the storeys above and below out with it. The underside of a part that lands is crushed the same way, from where it struck. Before, every piece of the storey came loose in the same instant; `giveWayTime` 0 is still that.
- Copies of a building share the memory of their shapes: ten Sample Towers take about 440 MB in place of 1.8 GB.
- Benchmark: `RuptureBenchmark.standBy` stands more copies beside the ones that fall, for a town of which a part comes down.
- `BakedBuilding.mergeOnGpu` (on by default): with `mergeDraws`, the graphics card places the loose pieces in the merged meshes and the processor sends it only where those that moved are. Sample Tower collapse in a release build: 3.66 ms a frame down to 2.58 ms, four at once 9.20 ms down to 7.42 ms, and less work for the graphics card too. With four towers struck in the same frame, the slowest frame was longer until copies shared their shapes (below). The picture and the fall are the same. Without compute shaders (WebGL) the processor places them, and it no longer keeps a copy of the building's meshes for that: it reads them where they are. There it merges the parts with up to 400 corners, and the few larger ones are drawn by themselves. Eight houses falling one after the other in a browser with the processor slowed four times: about 590 draws where every piece by itself takes 1,300, and 55 frames a second where merging everything gave 42 and took 337 MB for it.
- Benchmark of whole buildings: **Window > Rupture > Benchmark Buildings**, `RuptureBenchmark.building` or `RuptureBenchmark.Run(building)` brings baked buildings down and measures one run for each chunk size and amount in `rubble`. All of a tower's rubble costs about 0.4 ms a frame, whatever its size.
- `BakedBuilding.chunkSize` and `chunkAmount`: how big and how many the lumps are that a building crumbles into, from fine rubble to big chunks. They change the picture only, not how the building falls. In the Inspector under Crumbling, with `debrisBelow`.
- Sample Tower: what is cut off comes down as something heavy. It splits wherever it lands and is crushed from below, however far it leans, so no block of storeys rolls away in one piece.
- `BakedBuilding.mergeDraws` (on by default): everything loose or opened up is drawn as one mesh per material, placed by Burst jobs and written only where it moved, instead of one draw per piece. Sample Tower collapse in the Editor: 2,635 draw calls down to 60, 10.3 ms a frame down to 3.6 ms. The picture is the same; see-through materials keep a draw each so they still sort against the dust. Costs memory while much is loose (about 100 MB at the tower's peak).
- `BakedBuilding.mergeDraws` merges buildings with vertex colours too, on the processor (WebGL) and on the graphics card. They used to be drawn piece by piece, without a word. Eight coloured houses falling in a browser: 519 draws, 514 without colours, 1,078 piece by piece; on a Mac's graphics card 40, 40 and 1,656. The picture is the same. The merged meshes carry a colour as four bytes a corner, and only in buildings that have any. Buildings baked before need no new bake.
- The scene check says how many parts of a building with `mergeDraws` on cannot be merged, and why: a second set of texture coordinates, no normals or tangents, a mesh that cannot be read, colours brighter than 1. The Baked Building's Inspector says it below **Merge On Gpu**, with what is see-through and what has too many corners for the web.
- Benchmark: a `RuptureBenchmark` component (**Window > Rupture > Benchmark**, or `RuptureBenchmark.Run()`) stands 1 to 200 objects, breaks them in the same frame, and reports the break time, frame times, frame rate, the graphics card's time, draw calls, triangles and memory, on screen and as a text and a .csv file. A Performance page in the manual shows one machine's numbers and how to stay inside a frame.
- The benchmark is deterministic and comparable: one physics step a frame, a fixed number of frames and seeded cuts, a checksum of where the pieces ended on every line, and a comparison with an earlier run (`compareWith`, `tolerance`, `Comparison`, `IsSlower`).
- `BreakableObject.IsReady`: whether its pieces are cut and their colliders made, so a level can wait for it.
- Licence: free for what earns no money, EUR 15 once for one person who earns money with it, a company licence above EUR 500,000 a year (see `LICENSE.md`).
- Skills for AI coding agents: seven `SKILL.md` files in `Skills~` (where to start, breakable objects, buildings, weapons, the scene, impact, troubleshooting). **Window > Rupture > Install AI Skills** or `RuptureSkills.Install()` copies them to `.claude/skills` in the project.
- Demo: a `Rupture Demos` scene that lists every demo and opens one at a click or a number key, Esc in a demo to come back, H to hide the key box, and the frame time on screen. A `9 Tower` scene: ten storeys, a wrecking ball and a collapse on command. The manual says how to make a build of the demos and what they cost in one.
- Demo: five more scenes. `10 Patterns` (twelve patterns side by side), `11 Wind and vortex`, `12 Damage` (blows that add up, pieces that break again, piece endings), `13 Bridge` (foundations, a break region) and `14 Activator`.
- `SampleBuilding.Create(position, storeys)` makes the sample building as tall as asked.
- A build that takes in a Breakable Building that is not baked says so in the Console.
- Breakable Object: any mesh breaks with one component. Patterns: Voronoi, Splinters, Slabs, Radial, Bricks, Slice, Tets, Thickness, Custom, Hexagon, Voxels, Decompose and Slices.
- Hold Together: an object stays standing and loses only the pieces a blow frees.
- Breakable Building: a building of pieces, cut in the Editor into a baked asset and broken by physics as it loses support.
- Rupture Projectile, Rupture Blast, visual debris and a merged rubble field.
- A break preview in the Scene view, and Save pieces as prefab.
- Save Cut: a Breakable Object's pieces cut in the Editor and saved as a `BakedPieces` asset, so nothing is cut in play. The Inspector says when it is out of date; `BreakableObjectBaker.Bake` does it from code.
- Restore: `BreakableObject.Restore` and `BakedBuilding.Restore` put a broken object or building back whole, `RestoreAll` every one of them; `RubbleField.Clear` and `RuptureDebris.Clear` remove what is left on the ground.
- Damage that adds up: `damageAddsUp`, `ApplyDamage`, `Damage`, `DamageShare` and the `Damaged` event; `brokenBy` picks the layers whose collisions break an object.
- Pieces that break again (`breakAgain`, `againPieces`, `againMinSize`), restored with the object they came from.
- Broken versions: an object breaks into a prepared prefab picked at random from `brokenVersions`.
- How pieces leave: `pieceEnd` (Remove, Sink, Shrink, Freeze), `endTime`, `lifeFromRest`.
- Rupture Manager: `maxLoosePieces` caps loose pieces, `breakBudget` spreads breaks over frames.
- Slicing in play: `BreakableObject.Slice(plane)` and the Rupture Blade component, which also saws baked buildings.
- Blast options (`BlastOptions`: radius, falloff, shielding layers, layer and tag filters, chaos) and the Rupture Bomb component with a delay.
- `BakedBuilding.Collapse` brings a building down over time in a chosen order; `collapseBelow` does it once enough is gone.
- Rupture Foundation: a box that marks building pieces as foundation and says which pieces of an object that holds together are fixed. Show Links draws an object's links and fixed pieces in the Scene view.
- Break only inside a box (`useBreakRegion`, `breakRegion`, `Fracture.Inside`).
- Follow Bones: the pieces of a skinned mesh stay on their bones until struck off.
- Scene components: Rupture Dust, Rupture Sound, Rupture Wind, Rupture Vortex, Rupture Activator, Rupture Recorder.
- Scene Check (Window > Rupture > Scene Check, `RuptureChecker.Check()`) and a troubleshooting guide.
- Inspectors: a problem the scene check finds is shown in the object's own Inspector with its Fix button; Breakable Object's sections fold away; in play, components show their state with buttons to try them (Break, Restore, Collapse, Explode, Record, Rewind).
- Number fields of Rupture's components show their unit (m, s, J, kg) in the field.
- Render pipelines: the Built-in and High Definition pipelines beside the Universal one. The package's materials and the demo's come in a set for each (`Materials/BuiltIn`, `Materials/HDRP`), picked by `RupturePipeline.Current`; Rupture Dust has a shader of its own that draws the same in all three; an imported sample's materials are fitted to the project's pipeline (Window > Rupture > Fit Sample Materials To Render Pipeline does it again).
- Six more demo scenes, one thing each, with a short script to read: Column, Glass, Collapse, Blade, Bomb and Replay. The demo scripts share `DemoStage`.
- A manual in `Documentation~`: getting started, the demo scenes, render pipelines, the calls a game makes, and a page for every component, written from the source by `Documentation~/generate.py`.
- Rupture Projectile and Rupture Manager are under Add Component > Rupture.
- Cutting with a shape: `BreakableObject.Cut(mesh, matrix, ShapeCut)` and `CutSoon` cut with any convex mesh (Carve a hole, Split, or Keep the inside), and the Rupture Cutter component does it for everything its shape reaches. What is left round a hole collides as convex blocks and can be cut or broken again. `MeshSlicer.HullPlanes`, `Carve` and `Contains` are the geometry.
- Animated meshes: a skinned mesh is cut ahead in its rest pose (`skinnedCut`, Ahead by default), and when it breaks each piece is put where its bone is and thrown with the bone's motion, so nothing is cut at the blow. A saved cut works for it too. In Pose keeps the old way, cut at the blow in the exact pose.
- Two more demo scenes: Carve and Animated.

- Restore switches a broken object's pieces off at once, so they cannot strike the object put back before they are destroyed at the end of the frame.
- `BreakableObject.SliceSoon` cuts on another thread, so a moving blade does not hold up the frame; a part made by a slice is sliced again without reading its mesh.
- A sample column or sample glass made while the game runs is cut ahead with its own settings (it was cut with a new component's defaults).
- `Slice` costs a little over half of what it did (4.2 ms for a 2,700 triangle column in the Editor, from 7.5 ms): a mesh is read once for every object that shares it, a part cut from one island along one outline is not searched for islands, and the light hull is picked from arrays.
- GameObject > Rupture creates a blade, bomb, activator, foundation box, wind, vortex, dust, sound or recorder ready to use.

- A sample tower (`SampleTower.Create`, GameObject > Rupture > Sample Tower): a concrete frame, floor plates, wall panels and glass, 4,795 pieces, set to crumble and to come down when a band of its columns is taken out. The `9 Tower` demo stands on it, with a 60 tonne ball. New sample materials: Sample Concrete, Sample Concrete Inside, Sample Tower Glass.
- Rupture Dust also throws chips at every break (`chipsPerCubicMetre`, `mostChipsPerBreak`, `chipColour`, `ChipsThrown`).

### Changed
- A bake and a saved cut write the vertex colours of pieces as four bytes in place of four floats, a quarter of the size for the same picture. Colours brighter than 1 stay floats. A new bake makes a coloured building's asset smaller; an old one works as it is.
- A part of a building with a number of its own in `BreakableElement.pieces` is cut into about that many. They used to be joined up again until each weighed as much as `pieceMass` asks for.
- An object that breaks costs less in the frame it breaks in: the meshes of its pieces go to the graphics card as they are cut, ahead of the break.
- The source of `BakedBuilding` and `BreakableObject` is made of small classes with one job each (see **Reading the source** in the README). Nothing changes for a game that uses them: the same calls, settings and falls.
- The colours of a building's loads in the Scene view start at green for what a part was made to carry, whatever **Safety** is, and go over yellow to red at its limit. A building with little margin was yellow all over before anything had happened to it. In play, a part that is cut through is coloured only where it still stands: a column with its middle blown out was shown as a whole one.
- Settings that a script makes on a class and not on a component (`BakedBuilding.SinkTime` is one), and whoever listens to `RuptureEvents` or to another static event, start afresh at every play, also in a project that does not load its scripts anew. Set them where the game starts.
- A `RuptureBomb` counts its `delay` in physics steps, and an `Explode` while the fuse burns does nothing. Switching it off puts the fuse out.
- With several Rupture Managers loaded one counts, and the next takes over when it goes.
- `IRuptureActivatorTarget` is an `IRuptureBlastTarget`: a class that implements the first has to implement the second as well. It never worked without.
- `MeltableObject` is a `RuptureComponent`. `RuptureStepMeter`, `RuptureWorldStep` and `RuptureBehindStep`, which Rupture puts on objects of its own, are no longer public.
- Dust, chips, sounds, the chaos of a blast and the choice of a broken version draw from random numbers of Rupture's own. The game's `UnityEngine.Random` is never drawn from.
- The package lists Unity's IMGUI, image conversion and JSON modules, which it uses.
- `BakedBuilding`: a batch that holds one thing is drawn with `Graphics.RenderMesh`, no longer instanced, under the Universal and High Definition pipelines. On WebGL2 every instanced call sends its whole block of instance data, about 7.6 KB, whatever the count, and with `mergeDraws` off nearly every loose piece is a batch of one. The picture, the shadows and the number of draw calls stay the same. The Built-in pipeline keeps drawing all of them instanced: it lights instanced draws without the lamps, so a piece would have changed its looks as its batch grew or shrank.
- On WebGL, iOS and Android at most 300 parts of baked buildings move at once by default, in place of 1,200: a web build has one thread for its physics. Collapses look nearly the same, with more of the rubble as visual debris. For the old number set **Max Bodies Web And Phones** on a Rupture Manager to 1200. Other platforms keep 1,200. The Editor uses the number of the build target.
- The limit on moving parts holds. Settled rubble that was knocked awake, and large parts that came apart, could go past it; now the lightest small parts crumble into visual debris until it fits. Only parts of more than six pieces still go past it. A collapse that never reaches the limit is as it was.
- Visual debris and chips that a striker knocks out of a baked building are held to the striker's own speed, no longer to 5 m/s level and 1.5 m/s upward, and the chips go as fast as the pieces (they went at half that). With the default settings nothing else changes than those chips, but for fast strikers: above about 20 m/s small debris may rise a little faster than 1.5 m/s, and above about 40 m/s it goes on faster than 5 m/s. What crumbles, falls or lands by itself keeps the old limits. Measured with a body of 2.5 t at 19 m/s through a brick wall with `strikeCarry` 0.8: half a second later the middle of the debris is 7.5 m beyond the wall (it was 2.6 m), and after two seconds 14.8 m (4.9 m), or 20.7 m with a `strikeLift` of 3. With `strikeCarryCost` 0 the body keeps its 19 m/s, with 1 it is left with 10.5.
- Falling buildings come down lower: large parts no longer stay up on rubble or on stumps of wall (see `rubbleCarries`; 0 for the old fall).
- `BreakableObject.Strike`, and any blow on an object that holds together: the piece that is struck comes loose first when the energy is enough for it, and the cheapest of the others after it. Before, small pieces further off went first. A blow too weak to free anything leaves the object whole.
- Hexagon cuts leave no slivers at the edge (see `joinBelow`); the cells themselves lie where they did. A saved cut with this pattern is out of date and has to be saved again.
- Buildings that fall over break up more as they land. Look again at `toppleLanding`, `toppleTilt`, `toppleTurn`, `proppedAbove` and `freezeAfterStill` where a game changed them.
- Rupture's parts act after a game's own scripts in a physics step (execution orders 100 to 130, they were 0): what a script breaks in `FixedUpdate` falls in the same step. A script that reads a building there sees it as the last step left it.
- What strikes a standing building from the side weighs on it only as far as it bears down on it. What comes straight down on a roof weighs as it did.
- A falling part breaks out of another building only what the energy of its blow can pay for, as a ramming vehicle does, and only out of a building it touches. A tonne of rubble landing beside a house used to take a column of several tonnes with it.
- After a playback that is stopped or runs to its end forwards, a baked building is as it was before the playback. `RuptureRecorder.Record` keeps pieces that would be removed, out of sight, until the next recording or `Forget`.
- The vertex colours of a Breakable Decoration are kept.
- Follow Bones: what a blow cuts off from the bone nearest the skeleton's root now falls, instead of staying on its bone in the air.

### Fixed
- A building that was destroyed while rubble of its was being merged into the ground was taken off `BakedBuilding.FrozenBodies` twice. The count could go below zero, and `maxSettled` let more lie about than it says.
- A blow or a blast on metal whose mesh is gone leaves nothing behind, and one on a mesh without normals dents it as any other.
- With `showDents` off steel that is heated stays straight too. Steel that a blow is too light to bend no longer takes a place among what is bent.
- What a loose piece takes of a blow is never more than all of it.
- `RuptureMarks.most` below 0 counts as 0. It gave an error.
- An error while bent steel is worked out is reported once, not in every frame.
- A bullet (a `RuptureProjectile` no wider than one) that was fired from within a physics step was turned off its way by whatever it passed in that step.
- Steel that is struck again and again is bent in a third to a tenth of the time: only what is near a new dent is made finer.
- Many bullet marks on one spot no longer add up to a white glow.
- Objects are cut a few at a time, and one that is struck before its turn goes first. All that a scene had were cut at once: they held one another up, so
  that of 85 objects none was ready before nearly all were.
- A bullet's hit on a baked building: it was looked for one physics step further on, 8 m at 400 m/s, so a direct hit broke nothing or something behind it, while a round that had bounced off and touched a wall at 5 m/s broke a piece out of it, whatever it weighed. A shot at a window took the brick beside it along. Now a projectile up to 12 cm across breaks only the part it hits and only what its energy pays for, and goes on with what is left. A larger one reaches no further past what it strikes than its blow is wide; at the speed of a wrecking ball nothing changes.
- A projectile left a bullet mark wherever it touched again after it had bounced: up to three holes for one shot. Now one, where it was stopped. Fired again, it leaves another.
- The house of the shooting range stood with most of its front shot away. It has **Strain**, **Bending** and **Large To Small** on now: every post, wall and floor carries its own load, and a storey that has come down does not stay balanced on what is left under it.
- A storey that came loose could stay up in the air on nothing that is seen. A loose part of more than `boxesApart` whole elements collides as a box for each section of the building, and one scrap of wall hanging under a floor drew that box down to the rubble over the whole width of the storey. The boxes now go only as far as the part is filled, and what hangs under it or stands up above it collides by itself.
- The small mesh that `RubbleField.Rehearse` shows for half a second goes at once when the rubble field does.
- A fast body that flew past a `BreakableObject`, a piece of one or a `DentableObject` broke or dented it without touching it, as far away as it goes in one physics step: a slug at 120 m/s from more than two metres. Unity tells of a collision with all that is that near to a body with speculative contacts. Only what really meets counts now, and a `RuptureProjectile` is no longer pushed aside by what it flies past. A pane or another loose part of a `BakedBuilding` that is falling is not struck by one that flies past it either.
- The Bridge demo's wall could not be broken by a shot: it took three times what one brings. One shot knocks its middle out now.
- A `RuptureProjectile` as small as a bullet strikes only the first thing on its way. It used to break what stood metres behind that in the same physics step, and could be turned off its way by what it only passed.
- A part of a building lighter than `BreakableBuilding.pieceMass` is one piece again, as it was before panes could be cut in parts: a pane, a mullion or a board was cut in two or more on the next bake, with `glassPieces` at 0 too. If you baked with the version in between, bake once more.
- The demos' materials fit the project's render pipeline by themselves after the import. In a project without the Universal Render Pipeline they could stay pink until **Window > Rupture > Fit Sample Materials To Render Pipeline**, because compiling the demos' scripts came in between.
- In a narrow Inspector the row of ready-made materials (Concrete, Brick, Glass, Timber, Steel) shows all five. The last ones were cut off. The unit of the first setting under a heading stands in its field, and energy for each cubic metre, temperature and rate have a unit too.
- A baked building that the game moves after the scene has begun (`transform.position`) is met by blasts, activators, heat and the camera limit where it stands then. They still looked for it where it stood as it woke: `BakedBuilding.WorldBounds` did not go along.
- A collapse on command: what gives way after it has already fallen throws its chips and dust where it is by then. They hung in the air where it had stood. `BakedBuilding.Broke` tells that place too.
- `BrickLayout.FromHeight` found no joints between the bricks of a course where the mortar is thin, less than a twentieth of the bricks' length.
- A block of storeys that had come to rest and could not stay as it lay split upright in two, as a beam does. Now its lowest storey is crushed, all of it and not only its low side, and the rest comes down on that. One that still stands as it sat down waits a quarter of a second for it, not more than two seconds.
- A part that stood on a few narrow feet could be taken to rest on nothing, because it was felt for on a grid and its feet stood between two rays. It then stayed up for two seconds on feet that could never carry it. The middle under each of its boxes is felt for as well.
- The chips, the dust and the `Broke` and `Fractured` events of a storey that gives way come from where a piece broke. They came from the middle of all that broke, which is empty air inside the building, so hardly any dust was seen.
- A striker that touched several parts of a `BakedBuilding` in one physics step (the panes, frame and sill of a window) broke loose and paid for the same pieces once for each of them, so that a heavy ball could stop dead at a window. A piece that is loose by itself is only pushed now, not broken again.
- A striker paid for everything it broke out of a `BakedBuilding` as if all of it were the material of the first piece it reached. A ball that met a brick wall by its timber window frame paid the price of timber for five tonnes of brick, and stopped dead. Each piece is paid for at the price of its own material now. In a wall of one material nothing changes.
- A storey of a baked building that gave way, and a deck that snapped, also broke the joints of what had come off already. A column or a window could then ride two falling parts at once: both weighed and drew it, and a piece of it could come loose twice. What has come off keeps its joints now.
- Breaking, blasting or sawing a `BakedBuilding` that does not stand yet (never switched on, or without a bake) threw an error, and so did its `Census`. Nothing happens to it now, and the calls answer 0.
- With **Strain** on, the same blow brought a building down another way in about one Play out of five in the Editor. Unity runs a job in its own, slower code until Burst has it ready, and what the parts were made for came out up to 3% different there, because columns side by side were not all taken to be at one height. Both codes now find the same loads and the same bending, to the last digit.
- A window of a baked building that broke along with a whole storey went to two shards, so that its glass seemed to vanish. It goes to as many now as when it breaks alone (up to 8).
- Debris was invisible in the Built-in Render Pipeline when the URP package was in the project as well.
- Debris fell through the ground where more than 24 colliders lay under it, as in a tall building. Rays and overlaps that find more than there is room for now look again with more room.
- With many materials in one scene, debris could show the texture or the colour of another one. A material of the project had its GPU instancing switched on for good.
- Memory: a baked building's collision meshes, bent beams and columns, the pieces of broken and sliced objects, and what the rubble field remembered of old levels all stayed in memory after their objects were gone. They go with the last object that uses them, and buildings that are alike share one set (a tower of 12 storeys had 3,183 collision meshes, 5.3 MB, for every copy).
- Every copy of a baked building made its own copies of its materials. Buildings that are alike share them now.
- Steel that had bent in a fire was built anew in every frame after it, cold or not (0.18 ms a frame for 8 columns).
- Rubble past `RubbleField.maxTriangles` went out of sight and stayed solid. It now goes as a whole.
- With two Rupture Managers the longest frame time of the project was not put back when both were gone.
- A `MeltableObject` that was removed or switched off while hot left its object without a mesh and frozen in place.
- A part that was sliced off an object lost some of the settings of the whole: clusters, break region, planes, points, islands and what is left out.
- Baking: two walls of the same shape in different colours got the colour of the first one when they broke. Bake again to get this. A cutting pattern given to several parts at once is no longer changed by the bake, and a bake saves its own files only, not everything that is open and unsaved.
- A `RuptureProjectile` on a vehicle threw an error when the vehicle lost a part, and its reach counted triggers and colliders that were switched off.
- `RuptureCutter.Cut` says why when it cuts nothing: no shape, or a mesh that cannot be read.
- Previews in the Scene view turned pink after the render pipeline was changed.
- A model imported with **Keep Quads** could not be broken while it kept its surface (an error, and nothing broke), and a mesh with loose lines in it filled the Console with errors. Both are cut, baked, melted and merged like any other now.
- In a headset that draws both eyes in one go (single-pass instanced), dust and glow would have been seen by one eye only, and of the debris only half. Its shaders now follow Unity's rules for that. Checked on the compiled shaders, not yet in a headset.
- The scene check and every bake left a copy of each stretched mesh in the Editor's memory. The check's **Batching Static** fix can be undone.
- Manual: the pages of the Recorder and the Rubble Field had lost their descriptions, and some defaults were shown as a name in place of a number.
- `RuptureManager.freezeBehind` let `BakedBuilding.ActiveBodies` drift below zero and `FrozenBodies` above what is there, for good, when stopped parts went on again with the limit on moving parts full. A part that is gone or lies frozen already is not counted again.
- Settled rubble that cannot be merged into the rubble field yet, because it lies on something that may still go, no longer keeps the rubble of other ground cells waiting.
- A large falling part no longer comes to rest on what could never carry it. It was borne up in two ways, about as often each: by a few loose pieces (a house of 142 t on 4.4 t of brick, a barn's floor of 66 t on planks of 45 kg), and by a few stumps of wall that still stood (an inn of 161 t on less than 1 m² of wall). Nothing looked at it there: a part was only looked at once it lay still, and on stumps it rocks for seconds; `proppedAbove` asks how a part lies and not on what; and a storey that still stands was only checked for a short while after a landing. Now a part of 2 t or more that something bears is weighed against that, also while it still rocks, through big parts that lie on each other; what carries too much is crushed and the part comes down. The new `BakedBuilding.rubbleCarries` (10 by default) is how many times its own weight a loose piece carries; what still stands carries what its storey was built for (`safety`). At 0 everything is as before. Measured on four small houses that a runner of 60 t goes through, 640 falls each: 21 houses were at 80% of their height or more four seconds later (14 inns, 6 barns, a brick house), and in two rounds with this 1 and 2 are. Those lie on the ground, or were still coming down. With `crushedBelow` 40 and no `collapseBelow` no barn stays up in twenty runs. A weighing costs about 0.3 ms and is done four times a second at most for each such part.
- Same blows, same collapse: with a Rupture World and more settled parts than `BakedBuilding.MaxSettled`, a round could still part from the others by a rounding difference that then grew. The parts that sink away are now moved in the physics engine itself, so nothing hangs on where the frames fall between the steps.
- With Strain on, a blow in the first moments of a level counted one step later when the loads of the whole building were still being worked out, so on a slower computer the first round could go another way. It now waits for them.
- A settled part that was picked to sink away in the step in which something under it went fell through the ground and was never taken away. It stays, loose, and lies down again.
- A part that came back from the pool within one frame could push the building it leans on twice.
- Benchmark: every run gets new physics of its own and its frames fall half way between two steps, so two plays, two benchmarks in one play and the runs of all chunk settings do exactly the same work. Before, the checksums of a building could differ between two plays of the same build.
- `BreakableObject.SliceSoon` and `CutSoon` always say when they are done: `Sliced` is raised with an empty list when the plane or the shape misses, or when the object broke meanwhile.
- An object that was switched off or restored while `SliceSoon` or `CutSoon` was at work could never be cut that way again. The cut is now called off, and the next one works.
- A toughness below 0.01 counted in `BreakEnergy` and not in what it costs to free a piece, so an object could be broken with every piece still in place. Both now count it as it is set.
- A big part of a baked building that had come to rest no longer bursts into all its elements at once. What lies firmly stays, however thick it is. What only stands or leans there (thin for its height, or its middle near the edge of what it rests on) gives way where it carries most, into large parts that come down one after another, without lying still first. `proppedAbove` is still the height from which a part is looked at.
- A big part breaks where it lands. It counts as going over only while it turns about the foot it stood on; once it has snapped, fallen freely or strikes with anything else, the next contact is a landing. One that lands along its length breaks in several places along it, and a part that tips over flat is felt to land by its far end too.
- In a level with a `RuptureWorld`, a round with a `RuptureProjectile` or several buildings is the same as every other in every physics step, the first one after loading too. Rupture's parts now have a fixed turn: wind and vortex, activators, projectiles, buildings, and several of a kind in the order they stand in the scene, also after one was switched off and on.
- With a `RuptureWorld`, the new physics world is made at the start of the next physics step in place of in the middle of `RestoreAll`, so a projectile that is put back or shot just after it, in the same frame, gives the same round too.
- With a `RuptureWorld`, a body with interpolation that a game moved by its `transform` between two physics steps could be back in its old place.
- `BakedBuilding.Restore` also resets a building that was struck or leaned on without losing a piece: its clock ran on into the next round.
- With a `RuptureWorld`, which settled parts go past `BakedBuilding.MaxSettled` no longer depends on where the camera looks, and wind, activators and the cooldown of blades go by the time since the level was put back.
- One push goes on through a whole row of buildings, with `strain` on, and the same push gives the same end. A building that was pushed over lost the columns it turned about one after another, which turned it aside, past the next one; those in line now go together. A blow counts in full however the physics spreads it over its steps, its columns have to stop it in the moment they take to give and not in the time the whole building takes to turn, and what is left of a storey after such a blow either holds the building or lets it go over in one piece. A building twice as deep and heavy still stops the row.
- A building that comes to rest leaning on another goes on pushing it, with the level part of what it really rests with, until one of the two gives way or both have come to rest. It used to come apart after a second, whatever it leaned on. With nothing giving way it still comes down in the end: nothing is left propped.
- A wall that is drilled and then drilled or sliced again keeps a closed surface. A wall of the first hole that lay in the same plane as one of the second (two holes at one height) was thrown away with the faces between, which left a gap. A side of the shape that ran along an edge the last cut had left was skipped without a word, so a hole came out a little too large; about one side in ten was. A blade through such an edge did not cut at all.
- Breaking an object that had been sliced could fill holes it does not have, and so add or lose material (up to 1 m3 on a wall of 4.8 m3): the faces a cut leaves are divided differently along their edges, which was taken for a hole. Close Holes now fills only what is open.
- Scene Check said that Breakable Decoration works only inside a building. It accepts it below a Breakable Object as well, and says so when that object has a skinned mesh, which decoration does not break along with.
- Strain: weight goes straight down through a floor from what stands on it into what stands under it, however the floor is cut. In a floor in flat chunks, one half over the next, the face between two chunks counted as a sideways one, so a post could be passed over: on four posts that should carry a quarter each, one carried a seventh of its share and another two and a half times as much. Now each carries between 0.88 and 1.16 of it. The bake stores the way every shared face looks (`BakedLink.normal`); a building baked before tells it from the boxes of its pieces and need not be baked again, though that is more exact. The piece of floor between two columns is as strong as they are. With Strain on, loads and what gives way first can differ from before.
- A cut saved, or a building baked, while the object or a parent of it is switched off has everything that is switched on below it: its decoration, and for a building its pieces and foundation boxes. Only what is switched off below it is left out. The decoration used to be missing without a word. Save or bake again what was switched off at the time.
- With `separateIslands` on, a piece of a single mesh is always one bit: what a cell holds on both sides of a gap (the ends of a U's arms, a post inside a ring) comes out as pieces of their own, also when a piece breaks again. Clusters may still join bits that lie near each other. Save the cuts of such objects again.
- Two pieces of a hollow or bent shape (a U, a ring) no longer hold the same part of it. A crack that passed between two bits that do not touch was taken for a failed cut, so the cell kept both and its neighbour had one of them too. An outline with a hair's gap in it is closed as well, a cell that still cannot be cut is cut in two halves first, a mesh with a hole in it has its outline closed with a straight line, and what fails after that is said in the Console with the object's name. Existing bakes and saved cuts load as before; cut again those that show the fault.
- Bricks chosen on a single object was cut as Voronoi without a word. It is laid in bricks now.
- A rewind left gaps where pieces had been removed, and a playback forwards began with the pieces and not with the whole object.
- Strain: a group of parts that nothing joins to the ground spoiled the strength worked out for the whole building, so parts gave way that nobody had touched. Such parts are now left out of every load calculation and get only their fair share as strength. Every calculation is checked: at least 99% of the weight must reach the ground, it goes on until it does, and a warning names the building if it never does. A building with nothing floating carries exactly what it did.
- Baking: a window pane in a wall's opening, and anything else that touches its neighbour only along its rim, was joined to nothing. The joint is now looked for along the surface of the smaller part. A post or frame that meets the ground only at its ends is found the same way. Bake again to get it.
- Baking: a cut piece that shares no face with the others of its element is joined to the nearest one, so none is left that nothing holds.
- What still floats after a bake is named with its weight, in the Console and in Scene Check. Before, only a part whose box touched no other was reported.
- A wall panel, slab or roof panel of a baked building that came loose by itself never broke, however hard it landed or was hit: a collapse ended as a heap of whole, flat panels. It counted as one piece although it holds all the pieces it was cut into. It now cracks into a few big parts where it is struck, which can crack again; a soft landing, an element kept whole, a single piece and glass behave as before.
- Settled rubble lying on its edges, with nothing under its middle, was let go again and again, and woke everything lying on it each time: a pile that had come to rest could start moving every few seconds for good. It is let go once for each place it settles in.
- A baked building warmed the graphics card with one invisible speck of debris for each of its shapes, which kept hundreds of places in the scene's debris taken (732 of 8,000 for the Sample Tower). It is one for each kind now.
- Breaking an object took three times as long as it had to: each piece's collider was cooked twice from the mesh the piece is drawn with before it was given the hull cooked ahead. 200 objects of 30 pieces breaking in one frame went from 180 ms to 44 ms in a release build. Found with the benchmark.
- An object standing cut and ready kept every piece's vertex data beside its meshes, and the solid it was cut from: about 600 KB of script memory for a block of 30 pieces, now about 30 KB.
- Skills: what a second trial with a fresh agent got wrong is written in (where the package is, looks against physical materials, input, pictures in a headless run, piece counts, `Strike`, the sample column, and how to bring a small building down).
- A roof or floor resting on walls that stand on the ground was baked as standing on the ground itself, so it stayed hanging in the air when its walls went. Only a flat slab lying on the ground now carries what stands on it into the ground. Bake the building again to get this.
- A collapse asked for (`Collapse`, or `collapseBelow`) stopped at whatever it had cut off: a low building came off its footing in one stiff part and stood on its own stumps. The pieces riding that part now give way in their turn.
- A saved cut made from a mesh that is in no asset (one a script made, such as the sample column) was taken for another mesh's once the scene was opened again, and the object was cut afresh in play. It is now known by its vertex count and bounds. Save the cut again to get this.
- `Broken` on an object that holds together was raised before the pieces its first blow freed were in `Pieces`; a handler now finds them there.
- Manual: the Rupture Material page lists its density, strengths and energies, the Fracture Style page no longer repeats the material's settings, the materials' folder is given by its real path, and animated meshes are said to be cut ahead by default.
- Break preview: on an object of more than 60 pieces whose cut was still to be made, dragging the slider showed nothing in the Scene view until the mouse was let go. The cut is now made when the drag starts and the pieces follow the slider.
- A sliver of a piece could have a normal of no length, which showed as white glare in the break preview and on pieces under bloom. Every normal and tangent is now a unit direction.
