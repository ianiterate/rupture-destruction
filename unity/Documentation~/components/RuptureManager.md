# Rupture Manager

The scene's destruction settings: which physics layers loose rubble goes on (so light rubble can skip colliding with itself, or with vehicles) and how many physics steps a frame may run under load. Made on first use with the defaults; put one in a scene to set its own. The layer switches need layers named "Rubble", "Debris" and "Vehicle" in the project, or layer numbers set here (a project that names its vehicles' layer otherwise sets `VehicleLayerName`); without them every fragment stays on its building's layer and collides with everything.

One counts at a time. With more of them loaded, the next takes over when that one goes.

**Add it:** only to change a default. One is made with defaults the first time anything breaks. Add
Component > Rupture > Rupture Manager on any object of the scene to set the limits yourself.

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| **Under load** |  |  |
| Max Steps Per Frame | `2` | Most physics steps in one frame (0: the project's own setting). When a frame takes longer than this many steps, the game slows down for that moment instead of running more steps to catch up, which is what turns a heavy collapse into a stall. |
| Max Bodies | `1200` | Most parts of baked buildings that may move at once, over all of them. Past it the smallest loose piece goes on as visual debris, which costs no physics; parts of more than six pieces always move. A loose part costs drawing as well as physics, a draw or more for each and again for its shadow, so this is most of what a collapse costs. |
| Max Bodies Web And Phones | `300` | The same on WebGL, iOS and Android, where it counts in place of Max Bodies: a web build has one thread for the physics and for the drawing. In the Editor it counts while one of those is the build target, so that you see what players will. |
| Max Settled | `1500` | Most pieces of settled rubble kept lying about, over all baked buildings. Past it the oldest out of sight goes first; one in view sinks into the ground. |
| Adapt Bodies | `off` | Moves the limit on moving parts with the frame time: down in steps while the physics takes more than its share of a frame, or while parts are loose and whole frames stay longer than Frame Rate To Keep allows, since a loose part costs drawing as well as physics. Slowly up again once there has been time enough for a while. One long frame does nothing. What moves already stays as it is; only what comes loose from then on goes as visual debris. With the limit at its lowest and frames still too long, settled rubble is merged sooner. Off by default. Does nothing in a level with a `RuptureWorld`, whose rounds may not hang on how fast the computer is. |
| Fewest Bodies | `100` | The lowest the moving limit goes (with Adapt Bodies on). Lower it for a web build, where each loose part's draws cost the most. |
| Physics Share | `0.4` | How much of a frame the physics may take before the limit goes down, 0 to 1 (with Adapt Bodies on). |
| Frame Rate To Keep | `60` | The frame rate to keep: a frame is this many to the second, physics, drawing and all (with Adapt Bodies on). A game that is held to fewer, by its target frame rate or by the screen, is measured by that. |
| **Left behind** |  |  |
| Freeze Behind | `off` | Freezes loose pieces that the camera has left behind, those of baked buildings and of breakable objects alike. One that was still falling goes on when the camera comes near again; after 5 seconds a part of a building is put down instead and joins the settled rubble. Left alone is what something rests on that stays, and what may yet hit a building in view. With a low Max Bodies it frees no time: pieces in view take the places of those it stops. Off by default. |
| Behind Camera |  | The camera that does not look back. None: the main camera. |
| Behind Time | `0.7` | How long a piece has been out of view before it is frozen, s. |
| Behind Distance | `6` | How far outside the view it is by then, m. |
| Remove Behind | `off` | Nobody comes back there: such pieces are removed, settled ones too, in place of being frozen. `BakedBuilding.Restore` and `BreakableObject.Restore` still bring everything back. |
| **Rubble against rubble** |  |  |
| Rubble Mass | `0` | Loose fragments lighter than this (kg) do not collide with each other (0: they do). They still land on the ground, on standing structure, on heavy fragments and on vehicles. Contacts between thousands of small pieces are most of a collapse's physics. Needs the rubble layer. |
| Rubble Layer | `-1` | The physics layer such rubble is put on (it is made not to collide with itself). -1: the layer named "Rubble" in the project's Tags and Layers, if there is one; without a layer this switch does nothing. |
| **Rubble against vehicles** |  |  |
| Vehicle Ignores Below | `250` | Loose fragments lighter than this (kg) do not collide with vehicles (0: they do), so small rubble never wedges under a vehicle or stalls it. They still land on the ground, the structure and each other. Separate from rubbleMass. Needs the debris and vehicle layers. |
| Debris Layer | `-1` | The physics layer of fragments that only vehicles ignore. -1: the layer named "Debris", if there is one. |
| Vehicle Layer | `-1` | The physics layer vehicles put their colliders on. -1: the layer named "Vehicle", if there is one. |
| **Breakable objects** |  |  |
| Max Loose Pieces | `0` | Most loose pieces of breakable objects in the scene at once (0: no limit). Past it, the oldest leave early, shrinking away. |
| Break Budget | `0` | The time breaking objects may take in one frame, ms (0: no limit). Once a frame has spent it, objects struck later in that frame break in the next one instead. |
| Pieces Ahead | `3000` | Most pieces of breakable objects that are made before anything strikes them, and wait out of sight (0: none). Making its pieces is most of what the frame costs in which an object breaks. A few are made in each frame while the objects stand, the first to be cut first; an object whose pieces do not fit under the limit any more has them made when it breaks. Each waiting piece takes a few kB of memory. |
| Pieces Ahead Time | `0.5` | The time a frame spends on making pieces ahead, over all objects, ms. More of it has them ready sooner after a level starts, and makes each frame until then that much longer. |
| Ready For First Blow | `on` | The pieces made ahead of an object that stands still and holds together wait complete, with their colliders, out of reach of everything and not drawn, and all come in at the first blow: the frame of that blow is much shorter. What breaks, and how, is the same. Off: that frame has to put each of them up, and they take less memory until then. |
| Ready To Burst | `on` | The same for objects that do not hold together: their pieces wait as sleeping bodies, out of reach of everything and not drawn, and all come in at the blow. The blow itself takes less than half the time, and the longest frame is a fifth shorter. What breaks is the same; where the rubble comes to rest can differ a little. Each frame until then pays for it: about 0.1 ms for 3,000 waiting pieces on a fast computer. Code that looks through all bodies in the scene finds them too, 10 km up: leave out what is above 9 km. Off: they wait switched off, and the blow switches each of them on. Not with a `RuptureWorld`. |
| Merge Loose Pieces | `on` | Draws the pieces of broken objects together, in one mesh for each material, where the graphics card has compute shaders. By themselves each takes a draw or more and again for its shadow, which is most of what many pieces cost the processor. They join a few in a frame, from 150 pieces in the scene on. See-through ones, and those that can break again, go on drawing themselves. What the game changes about a piece's renderer shows after a moment; for at once, see `DrawAlone`. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `SlowedSeconds` | `float` | Game time lost to slow motion under load so far, seconds (for reports). |
| `static Instance` | `RuptureManager` | The scene's manager: the one in the scene, or one made with the defaults on first use. |
| `HeldBehind` | `int` | Pieces stopped behind the camera now, which go on when it comes near again (see `freezeBehind`). |
| `static BodyLimit` | `int` | The limit on moving parts of baked buildings as it is now: `BakedBuilding.MaxBodies`, or less while `adaptBodies` holds it down. |
| `static MergesSooner` | `bool` | Whether settled rubble is merged into the `RubbleField` sooner than each building's Merge Settled After says: with `adaptBodies` on, while the limit is as low as it goes and frames are still too long. |
| `static LooseDraws` | `int` | Draw calls that all baked buildings together made last frame for what is loose or opened up. A shadow draws each again. |
| `PhysicsMs` | `float` | What the physics took in the frames of late that had a step in them, ms. Measured only while `adaptBodies` is on, or the Inspector shows it. |
| `DrawMs` | `float` | What the game's thread took of late to draw a frame, all of the scene, ms. (On the web that is all there is to it but the graphics card's own work; elsewhere another thread may do a part.) Measured only while `adaptBodies` is on, or the Inspector shows it. |
| `FrameMs` | `float` | How long the frames of late were from one to the next, ms. Measured only while `adaptBodies` is on, or the Inspector shows it. |
| `static VehicleLayerName` | `string` | The name the vehicles' layer is looked up by when `vehicleLayer` is -1. "Vehicle" unless a game sets another, once, as it starts. |
| `static RubbleLayer` | `int` | The layer the lightest rubble goes on, or 0 when the project has none. |
| `static DebrisLayer` | `int` | The layer of fragments vehicles pass through, or 0 when the project has none. |
| `static VehicleLayer` | `int` | The layer a vehicle's colliders go on, so light rubble can be made to ignore them, or 0 when the project has none. |
| `static OwnLayersMask` | `int` | Rupture's own layers in use (rubble, debris, vehicles): leave them out of a query that looks for standing structure. |
| `static SolidMask` | `int` | Everything a vehicle stands on and collides with: all layers but the rubble it ignores. |
| `static LoosePieces` | `int` | Loose pieces of breakable objects in the scene now. |
| `static CanBreakNow` | `bool` | Whether this frame still has time to break another object (see `breakBudget`). |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `static RestoreAll()` | `int` | Puts back all that Rupture has broken, cut, heated or melted in the loaded scenes, and clears the rubble and debris it left: a level restarted without reloading it. The same as RestoreAll on `BreakableObject`, `MeltableObject`, `DentableObject` and `BakedBuilding`, one after the other, and Clear on `RuptureMarks` and `RuptureDust`. Returns: how many objects and buildings were put back. |
| `static LayerFor(float mass, bool anchored)` | `int` | The layer a loose fragment of this mass belongs on (0: its own, the default). |
| `static DrawAlone(GameObject piece)` | `void` | Has a piece of a broken object drawn by its own renderer again, at once: call it before you give the piece another material or hide it. Left as it was, it is drawn with the others again after a moment. |

[Back to the manual](../index.md)
