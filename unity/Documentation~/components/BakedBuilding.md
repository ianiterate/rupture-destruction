# Baked Building

A destructible building played from a `BakedStructure`. Add it to an empty object, give it the baked asset, and it stands: each section one mesh and no bodies. Weapons act through `Break` (free what a blow reaches, at once) and `Remove` (take it away); a `RuptureProjectile` on a wrecking ball or a hull does that by itself. What loses its support falls as one body per connected part and breaks up again where it lands. Nothing is cut or cooked while it plays: pieces, hulls and links all come from the asset, and bodies from a fixed pool.

**Add it:** you do not. The **Bake** button of a [Breakable Building](BreakableBuilding.md) adds it. This is
the component a game talks to while it runs.

```csharp
var building = hit.collider.GetComponentInParent<Rupture.Baked.BakedBuilding>();
building.Break(hit.point, radius: 0.6f, velocity: shotVelocity);   // free what a blow reaches
building.Blast(centre, energy: 5e6f);                              // an explosion, joules
building.Collapse(1f, 3f, Rupture.Baked.CollapseOrder.BottomUp);   // bring it all down over 3 seconds
float standing = building.StandingShare;                           // 0 to 1, for a score
Rupture.Baked.BakedBuilding.RestoreAll();                          // every building back whole
```

Pieces stand as part of the building until something frees them. What loses its support falls as one body
per connected part and breaks up again where it lands. Nothing is cut or cooked while the game runs.
[Decoration](BreakableDecoration.md) goes with the piece it sits on, all the way to the rubble.

What does not break yet shows what it has been through, and that is a look and no more: it stands and falls the same
without. **Show Cracks**: walls, columns and floors crack round what was struck out, where a blow too slow to break them
lands, where a [field](RuptureField.md) damages them and, with **Strain**, where they carry close to all they can. **Show Dents**: steel columns and beams bow and twist
under too much load and where something heavy strikes near them, and what strikes steel dents it. Bent beams stay bent in
the rubble. Bullets leave [marks](RuptureMarks.md).

### Brick that does not hang

With **Loose Bricks Fall**, under **Brick**, what is made of brick (a Masonry material) stands only on what is under it,
or leans out a little from what is beside it: **Bricks Stick Out**. The brick over a hole comes down; the bricks over a window stay until
what they lean on is gone. Without it a piece stays while it touches anything that stands, so brick can hang from the floor above a hole.

![The Inspector of a Baked Building, with Loose Bricks Fall ticked in its group Brick](../images/brick-settings.jpg)

- **On or off.** It is on for a building you bake for the first time in the Editor. A building you had already falls as it did: tick it there, no new bake is
  needed. One that a script bakes has it off (a script can only bake in the Editor): `building.GetComponent<BakedBuilding>().looseBricksFall = true`.
- **What it costs.** More comes down, and it has to be moved and drawn. The testing hall's brick house, on a concrete frame: 4.4 ms a frame without it, 4.6 with it. Four
  mills with walls of 24 x 15 m that come down whole: 3.8 and 4.2 on average, 14 and 19 in the slowest frame. The Inspector
  says how much brick there is and how much of it hangs together: up to 700 pieces were let go at once without a slow frame. With more
  than that, or where many buildings fall together and every millisecond counts, measure it and turn it off if it is too much. See [Performance](../performance.md#brick-that-rests).
- Only brick follows the rule. Floors, beams and lintels span a gap, which bricks cannot do, so they are left out even when they are said to be of
  brick, and the Inspector names them: give them their own material with a [Breakable Element](BreakableElement.md).
- Of many buildings that fall together only one looks at its bricks in a physics step, so another may let go up to four steps later.
- It works on a building that was baked before. Off, a building falls exactly as it did.

### Small rubble that leaves

Rubble stays for ever unless you say otherwise. Set **Piece Life** to a number of seconds, under **Small rubble**, and the
small loose pieces leave after that while the big ones stay:

```csharp
building.pieceLife = 10f;                      // seconds; 0 (the default): everything stays
building.pieceLifeBelow = 50f;                 // only what weighs less than this, kg
building.pieceEnd = PieceEnd.Shrink;           // or Sink, or Remove
building.lifeFromRest = true;                  // count from when a piece comes to rest, not from when it comes loose
```

- The chunks that pieces crumble into always count as small. A piece lighter than **Debris Below** is chunks from the
  start, so with a **Piece Life Below** that is lower than that only chunks leave. The Sample Tower has it at 150 kg.
- What lies on a piece that goes comes down. No more than six pieces begin to go in one physics step.
- A piece that will leave is not merged into the [Rubble Field](RubbleField.md) before it does. What was merged stays.
- The settings can be changed while the game plays. **Restore** brings everything back whole.
- It is there for the look of a scene, or to clear a road. It does not make a game faster: rubble that lies still costs
  next to nothing (see [Performance](../performance.md)).

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Bending | `off` | With Strain: beams, floors and bridge decks (anything at least four times as long as it is thick) are bent by what lies on them, and snap where they are bent more than they can bear. How much that is follows from how thick they are and what they are made of: steel and timber bear far more than concrete. Off: they only fall when what they stand on is gone. |
| Bending Safety | `2` | With Bending: how many times the bending in the whole building, or what its material bears by itself if that is more, a beam or floor takes before it snaps. Lower: spans snap sooner after they lose a support. |
| Rubble Carries | `10` | A loose piece under a big part that comes to rest carries at most this many times its own weight; what still stands there carries what its storey was built for (see `safety`). What carries more is crushed, and the part falls on. Lying within half a metre of the ground, it is ground. 0: anything carries any weight. |
| **Collapse** |  |  |
| Collapse Below | `0` | Once less than this share of the building still stands, the rest is brought down by itself (see `Collapse`). 0: never. |
| Collapse Time | `3` | How long that collapse takes, seconds. |
| Collapse Order | `BottomUp` | Which pieces give way first in that collapse. |
| Give Way Time | `0.5` | How long a storey that cannot carry its load takes to give way, seconds: from the side it was hurt on to the far one. The underside of a part that lands goes in the same way, from where it struck, in half this time. 0: the whole storey in one instant. |
| Ragged Break | `0.6` | How much of the storeys just above and below goes with one that gives way: most on the side it was hurt, next to nothing on the far side, so the break is a ragged wedge and not a level cut one storey high. 0: only the storey itself. |
| Split Above | `1.5` | A falling part bigger than this (m, its radius) cracks into a few parts when it lands; smaller ones only chip. |
| Large To Small | `off` | A falling part breaks in the order it was built in, from large to small. It stays whole until it lands; what touches the ground then comes off as whole floors and lengths of outside wall one room wide, those break into single walls and slabs, and those into small pieces, more steps at once the harder it lands. What did not touch the ground lands in its turn, and no storey stays standing on the rubble. What a ball, a saw or a blast hits still goes straight to pieces. Makes more and larger loose parts. Only for a building baked with its storeys and rooms: bake an older one again. Off: a part cracks right through at random angles, and its underside is crushed. |
| Loose Bricks Fall | `off` | What is made of brick (a Masonry material) stands only on what is under it, or leans out a little from what is beside it: none hangs from what is above a hole. Arches, and the bricks over a window, stay as they were built until what they lean on is gone. Concrete, steel and timber are as they were, and so are floors and lintels, whatever they are made of. More comes down, so a collapse costs more. On for a new building, off for one you had already and for one that a script makes. Off: brick stays while it touches anything that stands. |
| Bricks Stick Out | `0.25` | With Loose Bricks Fall: how far brickwork may stick out over nothing, m, from the middle of the last piece that rests on something. More leaves more standing round a hole. |
| Crush Above | `5` | A falling part larger than this (m, radius) has its bottom crushed where it lands instead of landing whole. (A single panel or slab cracks instead.) |
| Crush Depth | `0.35` | How deep the bottom of a landing part is crushed, m per m/s of landing speed. |
| Landing Crack Reach | `0` | How far from the blow the upright cracks reach in a large part that lands on its foot (a tower or a block of storeys that lost its ground floor), m. Two storeys is about right: its foot breaks up and the rest stays one part, to go over or to land in turn, and it only comes apart along its height when it lies on the ground. 0: over its whole height, so that it comes down in upright slices. |
| Shatter Reach | `1.2` | How far from a blow the glass of a falling part shatters, m per m/s of the blow. |
| Crushed Below | `500` | In the crushed bottom of a landing part, pieces lighter than this (kg) are ground to visual debris: they would only be squeezed out from under it. |
| Debris Per Break | `160` | When more pieces than this come loose in one break (a crushed storey), each goes on as one or two lumps of visual debris instead of several... |
| Debris Most | `2500` | ...and past this many, every so-many-th piece is left out (the debris ring holds only so much). |
| Bodies Per Break | `48` | ...and at most this many of them get a body. |
| Propped Above | `3` | A loose part of several elements that comes to rest standing taller than this (m) comes down when nothing holds it firmly: it stands or leans there, thin for its height, or its middle hangs over the edge of what it rests on. It gives way where it carries most, and its parts after it. A part that lies firmly stays, however thick it is. |
| Burst At Rest | `off` | A part that cannot stay as it came to rest (see Propped Above) comes apart into all its elements at once, though nothing strikes it, instead of giving way in one place after another. |
| Shed Above | `3` | A falling part larger than this (m, radius) trails rubble from its broken underside. |
| Shed Rate | `8` | Handfuls of rubble a falling part sheds per second (0: none)... |
| Shed For | `2.5` | ...for this long after it comes loose, s. |
| Snap Above | `0` | A falling part longer than this (m, radius) snaps across when it turns fast enough as it falls (0: never). |
| Snap Tip Speed | `12` | How fast its ends must be swinging round, m/s, for it to snap. |
| Topple Tilt | `8` | A falling part leaning further than this off upright (degrees) is going over while it turns about the foot it stood on: it is not crushed or cracked there on the way... |
| Topple Turn | `0.1` | ...or turning faster than this (rad/s): it has started to go over, however little it leans yet... |
| Topple Landing | `10` | ...unless it strikes harder than this (m/s): then it has landed. |
| Snap Every | `1.2` | Seconds between snaps of one part. |
| Merge Settled After | `1.5` | Rubble that has lain frozen this long (s) is merged into the scene's rubble field: one mesh and one collider per ground cell, and its bodies are free again. 0: never. |
| Merge Batch | `12` | Settled parts in one ground cell before they are merged as a batch (fewer wait a few seconds, then go anyway). |
| Merge Below Mass | `1500` | Only settled parts lighter than this (kg) are merged; heavier ones stay bodies, which a hard enough knock sets moving again. |
| Rubble Breaks | `off` | Rubble breaks again, as often as it is hit: merged rubble is loose parts again where something strikes it, and what lies on what is struck away falls. A loose piece that is struck breaks into a few smaller ones, and those into crumbs (for the smaller ones the building has to be baked with this on). Off: merged rubble stays as it lies for good, and a loose piece is only pushed. |
| Impacts Per Step | `3` | Landings broken up per physics step; the rest wait their turn (the blow of a weapon never waits). |
| Piece Life | `0` | Its small loose pieces leave after this many seconds, so that rubble does not pile up: those lighter than Piece Life Below, and the chunks that crumble off. 0: they stay, and are merged into the ground once they lie still. |
| Piece Life Below | `50` | With Piece Life: only loose pieces lighter than this (kg) leave. Heavier ones stay. |
| Life From Rest | `off` | With Piece Life: count it from when a piece first comes to rest, not from when it comes loose. |
| Piece End | `Shrink` | How a small piece leaves when its life is over: removed, sinking into the ground or shrinking away. Freeze: none leaves. |
| End Time | `1.5` | How long sinking or shrinking takes, seconds. |
| Push Share | `1` | How much of the push counts that a falling part of another building gives when it strikes this one or leans on it: 1 all of it, so that a tall building felled against the next can knock it over, away from the blow. 0: only its weight counts, on the side where it struck. |
| Strain | `off` | Follows the load through every column, wall and floor instead of one sum for each storey. Take a column out and those beside it carry more; one that carries more than it can (Safety times what it was made for) cracks, gives way after a moment and leaves its load to the next. Off: a storey stands or goes as a whole. For floors the pattern Voxels is the most even; Voronoi, Slabs, Splinters, Hexagon, Bricks, Radial and Thickness suit them too, Tets does not. |
| Strain Time | `0.4` | With Strain: how long a part lasts under twice the load it can carry, seconds. With less over its limit it lasts longer (a tenth over: ten times as long), with more it goes sooner. |
| Uneven | `0.08` | With Strain: how much stronger or weaker than the next a part is that looks just the same, as a share: at 0.08 up to 8% either way, by its place in the bake. 0: parts that are alike are equally strong, for a game in which the player has to reason about which column goes. It may be changed while the game plays. |
| Min Strike Speed | `4` | A striker slower than this (m/s) breaks nothing: it pushes like any other body. |
| Strike Carry | `0.12` | Share of a striker's speed the pieces it frees are given. Low: it ploughs through and shoves rubble aside; high: it throws rubble ahead of itself, and stops sooner unless `strikeCarryCost` is lowered. |
| Strike Carry Cost | `1` | How much of the momentum the freed pieces are given comes out of the striker. 1: all of it; 0: none, so a light striker can throw rubble far ahead of itself and keep its speed. What breaking them costs is `strikeEnergyCost`. |
| Strike Lift | `0` | Speed upward (m/s) that the pieces a striker frees are given on top. What sets off level is soon on the ground, where it rubs to a stop; a few m/s keeps it in the air. |
| Strike Spread | `0` | How far (degrees) the pieces a striker frees may turn away from its direction, each its own way. 0: all go the same way. |
| Max Strike Reach | `1.6` | The most one blow of a striker opens, m (radius), however big or fast the striker is. |
| Strike Energy Cost | `1` | How much of the energy it takes to break pieces out (their volume times the material's shatter energy) comes out of the striker's speed. 1: all of it; 0: none, a striker is only slowed by the momentum it hands on. |
| Blunt Above | `1.5` | A striker wider than this (m, radius) is blunt: a vehicle's hull, not a ball or a round. |
| Blunt Reach | `1` | What one blow of a blunt striker opens, m (radius). |
| Blunt Min Speed | `1` | A blunt striker slower than this (m/s) only pushes. Lower than for a ball: a heavy vehicle leaning on a wall grinds its way in, paying for every bite. |
| Blunt Energy Cost | `4` | How many times the breaking energy a blunt striker pays: ramming is a costly way through a wall. |
| Structure |  | The building as baked in the Editor: by the Bake button of a Breakable Building, or by StructureBaker.Bake. |
| Break Speed | `3` | A falling part that lands harder than this change of speed (m/s) breaks up where it struck. |
| Break Reach | `0.25` | How far round a landing a falling part breaks up, m per m/s of the blow. |
| Debris Below | `5` | Pieces lighter than this (kg) come loose as visual debris (RuptureDebris): no body, no collisions with anything but the ground. |
| Chunk Size | `1` | How big the rough lumps are that such pieces crumble into, as a share of the usual size: 0.5 is fine rubble, 2 big chunks. Big lumps are fewer, so the heap stays about as full; none is longer than the piece it came from. Bricks and glass keep their own size. |
| Chunk Amount | `1` | How many lumps, bricks and shards they crumble into, as a share of the usual number: 0 none, 2 twice as many. More costs more to draw, and the scene's debris (RuptureDebris) holds only so many. |
| Crunch | `30` | Small pieces of visual debris thrown from the point of every blow, whatever else it frees. |
| Layer | `0` | Layer of the standing building and of its falling parts. |
| Boxes Apart | `24` | A loose part of no more whole elements than this collides as each of them, so that what falls on it lies on what is seen. One of more collides as a few boxes round them, which costs less. 0: always those boxes. |
| Freeze After Life | `2.1` | Rubble is frozen where it lies only after it has been loose this long, s. |
| Freeze After Still | `0.8` | ...and has lain still this long, s. (Frozen rubble costs no physics; a blow or a landing on it frees it again.) |
| Still Speed | `0.15` | Still means slower than this, m/s (and turning slower than this many radians a second). |
| Merge Draws | `on` | Draws everything loose or opened up as one mesh per material instead of one draw per piece. Far fewer draw calls in a collapse; the picture is the same, vertex colours included. What is see-through is still drawn by itself, and so is a mesh that carries more than the baker writes; below Merge On Gpu the Inspector says how much of this building that is, and why. Where the processor places the pieces (WebGL, or Merge On Gpu off) it does so for the small ones, and the few with many corners are drawn by themselves. |
| Merge On Gpu | `on` | With Merge Draws: the graphics card puts the loose pieces in their places, and the processor sends it only where those that moved are. Where there are no compute shaders (WebGL), or switched off, the processor does it, or a shader of your own that can (the manual, Performance, In a browser). Read when the building first comes apart. |
| Shadows | `On` | Whether what has come loose or been opened up casts shadows. |
| Piece Shadow Distance | `38` | Loose pieces farther from the camera than this (m) cast no shadow. Whole elements and standing structure always do. |
| Piece Shadow Mass | `50` | Loose pieces lighter than this (kg) cast no shadow at any distance. |
| Safety | `3` | How many times its own load each storey of the intact building can carry (with Strain on: each column, wall and floor of it). At 3 (walled buildings) a storey stands until about two thirds of what joins it to the storey below is gone; at 1.4 (a tower on a few columns) it gives way once about three tenths is. |
| Tipping Margin | `0.5` | A part of the building whose centre of mass comes within this distance (m) of the edge of what still holds it up, or beyond it, tips over that edge. |
| Cool Time | `25` | How long a part that was heated takes to lose two thirds of its heat, s. What gets hot loses strength as its material says (see `RuptureHeater`); a building that nothing heats is not touched by this. |
| Heat Glow | `1` | How brightly its hot parts glow. 0: not at all. |
| Show Cracks | `on` | Whether it cracks before it breaks: round what is struck out of it, where a bullet or a light blow lands, in what a Rupture Field damages and, with Strain, in the parts that carry more than they were made for. Concrete cracks in a web, brick along its mortar, timber along the grain, a pane from edge to edge; steel does not. Only how it looks: a cracked part is as strong as before. |
| Show Dents | `on` | Whether its steel (a material that is Ductile) bends: columns and beams bow and twist where a heavy blow lands near them and, with Strain, under more than their load, and what strikes steel dents it. Only how it looks: a bent beam carries, weighs and collides as before. |
| Level Height | `1.5` | Height between the levels at which the building is checked, m. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `static All` | `IReadOnlyList<BakedBuilding>` | Every baked building in the scene that is enabled, in the order in which they have their turn in a physics step: as they stand in the scene, later ones after them. |
| `StandingPieces` | `int` | Pieces still standing with the building. |
| `PieceCount` | `int` | Pieces in the building as baked. |
| `StandingShare` | `float` | Share of the building's mass still standing, 0 to 1. |
| `WorldBounds` | `Bounds` | The building's bounds in the world (as baked; it does not shrink as it breaks, and goes along when the game moves the building). |
| `DrawCalls` | `int` | Draw calls this building made last frame for what is loose or opened up (its whole sections are drawn by their own renderers). |
| `Collapsing` | `bool` | Whether a collapse asked for is under way. |
| `static MaxBodies` | `int` | Most bodies all baked buildings together may have loose at once. Past it, the smallest loose piece goes on as visual debris; parts of more than six pieces always get a body. The `RuptureManager` says how many (`RuptureManager.maxBodies`, and `RuptureManager.maxBodiesWebAndPhones` on WebGL, iOS and Android) until a number is set here, which then counts in every scene. Set -1 to leave it to the manager again. |
| `static ActiveBodies` | `int` | Bodies moving right now, over all baked buildings (rubble that has settled and been frozen is not counted). |
| `static MaxSettled` | `int` | Most pieces of settled rubble kept lying about, over all baked buildings. Past it the oldest out of sight goes first; one in view sinks into the ground. `RuptureManager.maxSettled` until a number is set here, which then counts in every scene. Set -1 to leave it to the manager again. |
| `static FrozenBodies` | `int` | Settled (frozen) rubble bodies right now, over all baked buildings. |
| `static SinkTime` | `float` | Seconds a settled piece in view takes to sink into the ground when it has to go. |
| `static CoarseAbove` | `int` | A loose part carrying more single pieces than this collides as a few boxes, not as a collider per piece. |
| `static MaxThrow` | `float` | The fastest a loose part may travel sideways, m/s (upward: 0.6 of it). Falling is not limited. |
| `static MaxThrowMass` | `float` | Parts heavier than this (kg) are not held to `MaxThrow`: the top of a toppling tower really is that fast. |
| `static Tamed` | `int` | How many times a part was held to `MaxThrow` since play began (a measure of how violent the rubble is). |
| `Stress` | `float` | How near the building's most loaded storey is to giving way: 0 untouched, 1 and it goes. (As of the last blow.) |
| `StressHeight` | `float` | The height of that storey in the world, m. |
| `BlowTime` | `float` | The time over which a blow counts, s: about as long as a building this tall takes to start going over, 0.8 s for 18 m. A blow is over long before that; what counts is the momentum it leaves. So one that takes so much momentum (kg m/s) pushes like that momentum divided by this time: hand that to `Loaded`. |
| `Hottest` | `float` | The hottest part of it, degrees C. |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `Census()` | `string` | A line of counts for diagnosis: pieces standing, riding bodies and gone, and the bodies' sizes. |
| `static Of(Collider c)` | `BakedBuilding` | The baked building a collider belongs to (its standing structure or one of its falling parts), or null. |
| `Collapse(float share = 1f, float seconds = 3f, CollapseOrder order = CollapseOrder.BottomUp, int seed = 0)` | `int` | Bring it down: over `seconds`, this `share` of the pieces that still stand give way, in the order chosen, and whatever they leave unsupported falls by physics. The pieces give way and do not merely let go: a storey left in place would only be sat upon by the one above. Pieces standing on the ground stay. Calling it again starts afresh with what still stands. Returns: the number of pieces that will give way. |
| `StopCollapse()` | `void` | Stop a collapse asked for: the pieces that have not yet given way keep standing, if they are still held up. |
| `static WakeAbove(Vector3 point, float radius)` | `void` | Settled rubble is frozen where it lies, so it has to be told when what it lies on goes: every frozen part (of any baked building) over the place given starts to move again. Called by the library itself whenever pieces come loose, a part is taken away or a settled part is knocked. Call it yourself after removing something rubble may be resting on that the library does not know about. |
| `Loaded(Vector3 point, float weight)` | `void` | Something heavy has come down on the building at a point (another building's falling part does this by itself): its weight bears on the storeys under that point for the next second and a half, as the building's own falling parts do. A storey that cannot take it gives way. |
| `Loaded(Vector3 point, float weight, Vector3 push)` | `void` | Something heavy has come against the building and pushes it as well: for the next second and a half the push turns every storey below the point over, away from the blow, the more the higher it is above that storey. A storey tips when the middle of its load leaves what holds it up. `pushShare` says how much of the push counts. |
| `StrainAt(Vector3 point)` | `float` | How much the standing part nearest to a point carries, as a share of the most it can: over 1 it is wearing down. 0 while `strain` is off, and in the first moments of the scene. Returns: the share. |
| `TemperatureAt(Vector3 point)` | `float` | How hot the standing part nearest to a point is, degrees C. Returns: 20 where nothing has warmed it. |
| `static RestoreAll()` | `int` | Put every baked building in the loaded scenes back whole, and clear the rubble they left: what was merged into the `RubbleField` and the visual debris. A level restarted without reloading it. Returns: how many buildings were put back. |
| `Restore()` | `bool` | Put this building back whole: its falling and settled parts are removed, every piece stands again and every link holds, as when the scene started. Nothing is cut or cooked again, so it is quick. Rubble of its that was already merged into the scene's `RubbleField` is not this building's any more and stays; `RestoreAll` clears that too. Returns: false if it was whole and straight already and nothing had pushed it (nothing was done). |
| `StruckBy(Rigidbody striker, Vector3 point, Vector3 normal, float closingSpeed, float strikerRadius)` | `bool` | A body is about to strike (called by `RuptureProjectile`): what it reaches comes loose in this call, takes most of its speed, and that momentum comes out of the striker. |
| `Break(Vector3 point, float radius, Vector3 velocity, Rigidbody striker = null)` | `float` | A blow at a point: every piece within its reach comes loose at once, in this call, and takes the velocity given (a striker passes its own). Returns the mass freed, kg, so the caller can take the momentum it gave out of the striker. |
| `Remove(Vector3 point, float radius)` | `float` | Take away every piece within a radius of a point (ground to dust, disintegrated). Returns the mass removed, kg. |
| `RemoveBox(Vector3 centre, Quaternion rotation, Vector3 halfExtents)` | `float` | Take away everything inside a box (a saw's kerf, a cutter bar's slot). Returns the mass removed, kg. |
| `Slice(Vector3 from, Vector3 startDirection, Vector3 endDirection, float reach, float width = 0.1f)` | `float` | Cut with a beam (a laser, a wire, a very long blade): every piece the beam passes through on its way from one direction to another comes loose as rubble, through the whole depth of the building and of its falling parts. Call it each frame with the beam's last direction and its new one, so a fast sweep leaves nothing uncut in between; with the same direction twice it cuts along the still beam. What stood on the cut falls by physics. Returns: the mass cut loose, kg. |
| `Blast(Vector3 point, float energy)` | `float` | An explosion at a point: it frees what its energy (J) reaches and throws it outward. A rocket's warhead is a few megajoules. Returns the mass freed, kg. |

## Events

| Event | Type | When it is raised |
| --- | --- | --- |
| `Broke` | `System.Action<int, Vector3>` | Called when pieces come loose: how many and where. |
| `CollapseStarted` | `System.Action<BakedBuilding>` | Raised when a collapse asked for starts. |
| `LoadedBy` | `System.Action<Vector3, float>` | Called when something heavy comes down on the building (see `Loaded`): the point and the weight, kg. |
| `Strained` | `System.Action<BakedBuilding, Vector3, float>` | Raised when a part starts to crack under more than it can carry: the building, where, and how much it carries as a share of what it can. For creaks and warnings; it gives way soon after unless the load goes. |
| `Snapped` | `System.Action<BakedBuilding, Vector3>` | Raised when a beam, a floor or a deck snaps: the building, and where. |
| `Restored` | `System.Action<BakedBuilding>` | Raised when the building has been put back whole by `Restore`. |

[Back to the manual](../index.md)
