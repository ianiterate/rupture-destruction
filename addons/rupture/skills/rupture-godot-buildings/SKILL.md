---
name: rupture-godot-buildings
description: Make a building destructible with Rupture in Godot so it stands on its supports and collapses by physics. Covers RuptureBuilding over separate meshes, matters per building and per part, foundations, decoration, baking from a command line, the calls (Break, Remove, RemoveBox, Collapse, Restore), signals, loads that move to the neighbours, bending, and the settings that decide how it falls. Use for houses, towers, bridges, walls and any structure made of many meshes that should lose pieces and fall when its support is gone.
---

# A building that comes down

A building is a `RuptureBuilding` with separate MeshInstance3D nodes under it: walls, slabs, columns, panes. Boxes do. A **bake** cuts every part beforehand and
saves a `.res` file; nothing is cut while the game runs. Parts stand until something frees them, are held up by what they rest on down to the ground, and fall as
connected blocks when their support is gone.

## Build it so it bakes well

- Parts that touch face to face are joined (within `ContactGap`, 2 cm). Leave no gap between a wall and the slab it carries, and do not let parts pass
  through each other.
- Parts whose bottom is within `GroundHeight` (5 cm) of the building's lowest point stand on the ground. All others must be held up through joints down to
  those.
- One mesh for each structural part: a wall panel, a column one storey tall, a floor slab. A whole building as one mesh cannot lose its supports.
- Meshes closed and with real thickness. Collision shapes are not needed: leave them and any StaticBody3D out, or they stay
  behind as invisible walls when the part has gone.

## Mark and bake

```
[node name="House" type="Node3D" parent="."]
script = ExtResource("RuptureBuilding.cs")
Matter = ExtResource("brick.tres")
PieceMass = 220.0
MaxPieces = 48
ragged_break = 0.8

[node name="Window1" type="MeshInstance3D" parent="House"]
mesh = SubResource("pane")

[node name="IsGlass" type="Node" parent="House/Window1"]
script = ExtResource("RuptureElement.cs")
Matter = ExtResource("glass.tres")
```

(Write real ids in `ExtResource`: see the `rupture-godot` skill.) A `RuptureElement` directly under a mesh says what differs for that part: `Matter`, `Inside`,
`Pieces`, `Cut` (0 by its matter: steel stays whole; 1 cut; 2 kept whole), `Foundation = true` (never falls for want of support), `Ignore = true` (no part of the building). Then:

```bash
godot --headless --path . res://addons/rupture/command/command.tscn -- bake res://level.tscn House
godot --headless --path . res://addons/rupture/command/command.tscn -- check res://level.tscn
```

The file is written beside the scene (`level_House_baked.res`) and set as `Structure`. Bake again after any part is moved, added, removed or made of something
else. Read what the bake prints: "nothing joins these to the ground" names each part that floats, with its weight. Move it against what should hold it, or make it a
decoration. An exported game bakes nothing by itself; a script can: `building.BakeParts()` before `add_child(building)`, some seconds for a tower.

Copies of a building share one baked file: give them the same `Structure`, or instance the same scene.

A `RuptureFoundationBox` holds up whatever has its middle in it, for good.

**Decoration** (tiles, icing, gutters, signs): a mesh of its own under the building with a `RuptureDecoration` under it, or under a node for all
the meshes below that. It weighs and holds nothing and goes with the part
it lies on. Without it such a mesh is baked as structure; with `Ignore` it stays hanging in the air. Use few materials.

## In play

```gdscript
house.Break(hit.position, 0.6, shot_velocity)      # a shot or blow: frees what it reaches, returns kg
house.Remove(point, 0.5)                           # ground to dust: a column taken out
house.RemoveBox(Transform3D(basis, middle), size)  # a saw's cut
house.Collapse(1.0, 3.0, 1, 0)                     # share, seconds, order (0 weakest first, 1 bottom up, 2 top down, 3 random), seed
house.Restore()                                    # whole again, nothing cut again
```

A body with a `RuptureStriker` breaks it by its own mass and speed with no call; `RuptureBuilding.Blast(point, energy)` and a `RuptureCharge` reach every building and
object near (skill `rupture-godot-weapons`). Fire: skill `rupture-godot-heat`.

- `StandingShare`, 0 to 1: for scores and win conditions. `Broke(count, at)`, `CollapseStarted`, `Restored` are its signals.
- `collapse_below`: once less than this share stands, the rest comes down by itself over `collapse_time`.

## Loads that move to the neighbours

- `strain = true` (off by default): the load is followed through every column, wall and floor. Take a column out and those beside it carry more. `safety` then holds
  for each part: 1.3 to 1.6 for a tower on few columns. `strain_time` (0.4 s) is how long a part lasts under twice its limit.
- `bending = true` beside it: beams, floors and bridge decks snap when what holds them is taken away. Concrete snaps where steel holds. `bending_safety` (2): lower
  snaps sooner. There is no sagging first.
- `uneven = 0` when a player has to reason about which column goes; cut the floor on them in even pieces too (pattern Voxels).
- `Strained(at, share)` for creaks, `Snapped(at)` for the crack, `StrainAt(point)` for a warning.
- To see the loads without playing, tell the person to select the building: **Preview loads** colours it, and with **Take parts away** a click on a column shows
  what the others then carry. In play `ShowLoads = true` does.
- Buildings knock each other over like dominoes by default: stand them no further apart than about half their height, and turn `strain` on for a long row.
  `push_share` (1) on the one that is hit: lower makes it harder to knock over.

## How it falls

Leave the settings alone unless the task is about the look, and change one at a time.

| You see | Change |
| --- | --- |
| It stands although half its ground floor is gone | `safety` down: 1.15 to 1.4 for a tower on columns |
| A whole floor goes in one instant | `give_way_time` (0.5) up, 0.8 to 1.2 is slower and heavier |
| It breaks along a level line | `ragged_break` up |
| A block that is cut off rolls away whole, like a box | `topple_landing` 0, `break_speed` 1, `break_reach` 0.6, `split_above` 1.5, `crush_above` 2.5, `crush_depth` 1 |
| A tall part splits upright over its whole height as it lands | `landing_crack_reach` 4 to 6: only that much of it cracks |
| A block that falls cracks at odd angles, is ground to crumbs, or lies on the ground as one large part | `large_to_small` on: whole floors and lengths of wall come off, then single walls and slabs, then small pieces. Bake a building from before this version again. It makes more loose bodies |
| Bricks hang in the air above a hole | `loose_bricks_fall` on (`bricks_stick_out` 0.25 m): brick stands only on what is under it. No new bake. It is on for a building made with Rupture > A Building, and **off for one that was there already, one from Add Node and one a script makes**. Floors and lintels are left out. It costs more, for more falls; the inspector says how many bricks are joined: up to 700 is fine, above that measure |
| A house still stands on its own rubble | `rubble_carries` (10) down, `crush_depth` up |
| Something hangs in the air above the rubble | `boxes_apart` (24) up |
| Too much fine stuff, or too little | `chunk_size`, `chunk_amount`, `debris_below`: the picture, never how it falls (`debris_below` does) |
| Pieces are too large or too small | `PieceMass` and bake again; forecast it first |
| A shot takes a whole pane | `GlassPieces` 20 and bake again: it takes out part, and the rest stays in its frame, cracked |

Cracks and bent steel show what is about to give way: `show_cracks` and `show_dents`, both on, both only a look. With `strain` on they warn the player before a
column goes.

To bring a tower down with a ball: about 60 t, radius 1.4 m, through the middle at 30 m/s, a `RuptureStriker` under it. Keep its radius under `blunt_above` (1.5 m): a wider
one counts as a vehicle's hull and only dents. A one-storey house that loses a corner stays up at the usual `safety`: take out a whole wall and set `collapse_below`
to 0.9, or call `Collapse`.

A ready tower to try it with is `RuptureSamples.Tower(storeys, bays_wide, bays_deep)` in C#, or **Rupture > Sample Tower**: 4,795 pieces, with the settings for a quick,
dusty fall (`debris_below` 150, `safety` 1.15).

## Keeping it fast

- A building that stands costs next to nothing. What costs is how many parts move at once: `max_bodies` on a `RuptureLimits`, and heavier pieces.
- Walls opaque and with StandardMaterial3D or ORMMaterial3D.
- Settled rubble is frozen and becomes part of the ground by itself (`merge_settled_after`), and stays: nothing breaks it any more.
- "Let me keep smashing the rubble": `rubble_breaks = true` on the building, then bake again (the bake cuts the smaller pieces). Struck rubble is
  loose parts again where it is hit, and breaks a size smaller each time: pieces, smaller pieces, crumbs. What lay on top falls. It costs time only
  while rubble is struck. Leave it off when nothing strikes the rubble.

## Small rubble that disappears

For "clean up the debris after ten seconds" or "keep the road clear":

```gdscript
house.piece_life = 10.0          # seconds; 0, the default: everything stays
house.piece_life_below = 50.0    # only pieces lighter than this (kg) leave, and all small chunks. Heavier ones stay
house.piece_end = 2              # 0 removed, 1 sinks, 2 shrinks away (default), 3 none leaves
house.life_from_rest = true      # count from when a piece comes to rest, not from when it comes loose
```

- Pieces under `debris_below` are chunks from the start. To clear more than chunks set `piece_life_below` well above it (the sample tower has
  `debris_below` 150: use 300 or more).
- What lay on a piece comes down when it goes. `Restore` brings all of it back. The settings can be changed in play.
- Do not write a script that frees the pieces, and do not offer it to make a game faster: settled rubble costs next to nothing.

## Check

1. `check` finds a building that is not baked, was baked before its parts moved, or has a part nothing holds up. Fix all of it first.
2. In play, before any blow, `StandingShare` stays 1 for a few seconds. If it drops, parts are not joined or nothing stands on the ground.
3. After `Collapse(1.0, 3.0)` it falls towards 0 within a few seconds.
