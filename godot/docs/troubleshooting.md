# When something is not right

First press **Check Scene** in the **Rupture Check** dock at the bottom of the editor: it finds most of what is below and puts the simple things
right with a click. The yellow triangles in the scene tree say the same.

## Nothing breaks

| You see | Why | What to do |
| --- | --- | --- |
| An object is hit and stays whole | The blow is too weak. One that shatters whole needs all of its `BreakEnergy` in one blow. | Lower `toughness`; or tick `hold_together`: a blow then only has to free one piece; or tick `damage_adds_up`. |
| It never breaks, with anything | Its mesh is open or is a single sheet, or it is a solid block where a hollow thing was meant: a solid cubic metre takes a lot. | Tick `close_holes`, set `sheet_thickness`, or model it hollow. |
| A building is hit and nothing happens | It was never baked; or there is no RuptureStriker under the body; or the body is slower than `min_strike_speed` and too light to count. | Bake it. Put the striker directly under the RigidBody3D. 200 kg at walking pace does nothing to a brick wall. |
| It breaks in the editor and not in the exported game | The building was not baked: the editor bakes it for you, an exported game does not. | Read what the export says, open that scene, press Bake, save. |
| A ball flies through | It is too fast to be seen touching. | Tick Continuous Cd on the RigidBody3D. |
| A bullet flies through | It has no RuptureStriker. | Put one under it: then it strikes the first thing on its way, however fast it is. |
| A blast leaves something whole | It is beyond the radius, which is short for a small energy; or behind something on a `shielded_by` layer; or left out by `affects` or `tag`. | Select the RuptureCharge: the ball in the 3D view is its reach. |
| A saw cuts nothing | Its box does not touch, or it does not move. | Make its Size as large as the blade, thin along its Plane Axis, and move the node. |
| My ray hits nothing | What Rupture breaks is on layer 32. | Include it in the ray's mask. See [layers](tools.md#layers). |
| My character is shot and does not break | The bullet met the character's own capsule before a bone. | Put the capsule on a layer the bullets do not meet, or call `Strike` on the RuptureObject. |
| The editor shows none of Rupture's nodes | The C# project was not built. | Press the hammer at the top right, and read what it says. |

## It breaks, but wrongly

| You see | Why | What to do |
| --- | --- | --- |
| A house stays up with most of one side shot away, as if it floated | By default a storey stands or goes as a whole, by how much of all that holds it up is left. | Tick `strain` and `bending` on the RuptureBuilding: every post, wall and floor then carries its own load. `safety` says how much more than that it can take: lower gives way sooner. If a storey that came loose stays balanced on a post, tick `large_to_small` as well. |
| A building falls as soon as the game starts | Nothing of it stands on the ground, or its parts do not touch. | Lower it, raise `GroundHeight`, raise `ContactGap`, or mark the foundation with a RuptureElement. |
| After a bake, a warning names parts that nothing joins to the ground | They touch neither the ground nor what stands on it. | Move them against what should hold them and bake again. What is only for show is better a RuptureDecoration. |
| It breaks as it was before I changed it | The bake is older than the change. | Press Bake again. |
| Part of a building hangs in the air | It is still joined to something that stands, or it lies in a RuptureFoundationBox. | Look at it with Preview Loads; move the box. |
| A bridge deck hangs over a missing pier | It is held at its ends, and bending is not looked at unless you ask. | Tick `strain` and `bending`. |
| Brick hangs above a hole | It stays while it touches anything that stands. | Tick `loose_bricks_fall` on the RuptureBuilding, or on the RuptureObject with `hold_together`. |
| A house still stands on its own rubble | What lies at its foot holds it up. | `rubble_carries` down, `crush_depth` up. |
| All of an object crumbles where only its top was hit | `hold_together` is off. | Tick it. |
| The wrong end of an object stays | With `hold_together` its base is what is fixed. | Put a RuptureFoundationBox round what should stay. |
| A few bricks of a wall stay for good, and the rest of it falls off its base | A RuptureFoundationBox meant for something else, a door or a shelf, reaches into the wall. It holds every object it reaches into, and one with a piece in a box no longer stands on its base. | Make the box smaller, or put a second one along the wall's base. Show Links draws the fixed pieces. |
| Pieces all have the same size | They are spread evenly. | Raise `focus_strength`, or pick another pattern. |
| A honeycomb does not follow the model's own cells | Without `cell_size` the cells follow from `pieces`. | Set `cell_size` to one side of a cell, `jitter` to 0, and drag the cell in the 3D view onto one of the model's. |
| Broken faces have the wrong look | They have the matter's own. | Set `Inside`, or `inside_scale`. |
| A character freezes as it breaks | Its animation stops when the mesh is not drawn. | Let the AnimationPlayer or AnimationTree go on processing. |
| The same blow gives another collapse in the second round | The physics engine keeps the order the first round left. | Add a RuptureRepeat, and strike in physics steps. |
| C#: "Handle is not initialized" or "gchandle.is_released()" | Godot 4.8 trips over a resource whose class is written in C# that is loaded anew just as .NET clears away the one before. Rupture keeps hold of its own (a RuptureStructure, a RuptureMatter), so this is about one of yours. | Load it once and keep it in a field, in place of `GD.Load` at each use. |
| With a RuptureRepeat my rays hit nothing after a restart | Each round has a new physics world. | Ask `get_world_3d()` again when `RoundBegan` is raised. |

## It is slow

Measure first: **Rupture > Benchmark Selected** says what breaking it costs on your computer, and the **Rupture Impact** dock what it will cost in
your level. See [what it costs](performance.md).

| You see | Why | What to do |
| --- | --- | --- |
| A stutter at the first blow | The object is cut at that moment. | `cut_ahead` on, or Save Cut. |
| The same, and `cut_ahead` is on. | Its pieces are not made yet, or do not fit under `pieces_ahead`: 3000 pieces over the whole scene. | Add a RuptureLimits and raise `pieces_ahead` to what all your objects have together (a brick wall of 4 by 3 m has some 850, one for each brick, whatever Pieces says: so 12 of them want 11000). For what is struck in the first seconds of a level, see [the script that waits for it](performance.md#a-level-that-is-struck-in-its-first-seconds). |
| A stutter at the first break of the game, and later ones go well | .NET runs new code slowly at first. | `<TieredPGO>false</TieredPGO>` in your `.csproj`: see [What it needs](manual.md#what-it-needs). |
| A stutter when many objects break at once | All their pieces come into the physics in one frame. | `break_budget` on a RuptureLimits, 1 ms: the rest breaks in the next frames. |
| It gets slower as pieces pile up | Every loose piece is a body. | Give the objects a `piece_life` and a `piece_end`; `max_loose_pieces` on RuptureLimits; fewer `pieces`. |
| Rubble that lies on the ground cannot be broken any more | It has become part of the ground. | `rubble_breaks` on, and bake again. |
| The small rubble of a building stays for ever, or is in the way | It stays unless you say otherwise. | Set `piece_life` on the building, in seconds. Pieces lighter than `piece_life_below` then leave, and the small chunks. |
| `piece_life` is set on a building and only the small chunks leave | Its pieces are heavier than `piece_life_below`. | Raise that. What is lighter than `debris_below` is chunks from the start. |
| A collapse stutters | Many parts come loose at once. | Larger `PieceMass` and bake again; `max_bodies` down; `debris_below` up; or tick `adapt_bodies`. |
| Buildings the player has passed go on costing | Their parts fall out of view. | `freeze_behind` on RuptureLimits, and `remove_behind` if nobody comes back. |
| The walls of a collapse are drawn slowly | Their material is a ShaderMaterial or transparent, so each piece is a draw of its own. | Use StandardMaterial3D or ORMMaterial3D, opaque, on walls. |
| The game slows down where dust is thick | It fills the screen many times over. | Fewer `most_in_the_air` on RuptureDustCloud. |
| Rubble jams a vehicle | Light rubble collides with it. | Put the vehicle on a layer of its own and name that in `VehicleLayer` of RuptureLimits. |
| Baked files or saved cuts are large | They hold the mesh of every piece. | Save them as `.res`, not `.tres`; copies of a building share one file; Git LFS for the large ones. |

## Other

| You see | Why | What to do |
| --- | --- | --- |
| Dust or sound comes twice | There are two RuptureDustClouds or RuptureSounds. | Keep one of each. |
| A shot leaves no mark | The striker is wider than `widest` or slower than `slowest` on RuptureBulletMarks; or what it hit is no part of Rupture. | On a wall of your own, call `RuptureBulletMarks.Leave` with a ray's hit. |
| A pane goes whole when it is shot | The building was baked with Glass Pieces 0. | Set [Glass Pieces](marks.md#glass) to 20 and bake again. |
| My car does not dent | The RuptureDentable is not under the body; or its mesh has a skeleton, or more than 40,000 points; or the blow is slower than `least_speed`. | Put it under the RigidBody3D. The yellow triangle says what it lacks. |
| A replay has no dust | It runs backwards, or was moved to a moment. | Dust is thrown anew only as it plays forwards. |
| Wind does not move rubble | It lies still and has become part of the ground. | Wind moves only what is loose, dust and small debris. |
| An earthquake or a zone with Load does nothing to a building | Its Strain is off, so it does not weigh what its parts carry. Rupture Check says so. | Switch `strain` on. |
| An earthquake with a Wave Speed is over at once | Its Wave Length is short: the wave has passed before the ground has gone to and fro once. | Wave Length 0, and Lasts for how long it shakes. |
| A zone does not move the rubble that lies there | What has come to rest stays, unless the zone may wake it. | `wakes_rubble` on. It costs the most of all a zone can do. |
| `RestoreAll` left my ball where it was | It puts back what Rupture broke, and nothing of yours. | Put your own things back in the same physics step. |

[Back to the manual](manual.md)
