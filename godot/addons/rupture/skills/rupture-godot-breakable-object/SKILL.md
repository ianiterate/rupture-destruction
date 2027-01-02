---
name: rupture-godot-breakable-object
description: Make one mesh breakable with Rupture's RuptureObject in Godot and set how it breaks. Covers adding it in a scene file or from GDScript, fracture patterns and piece count, hold_together, breaking from code, damage that adds up, pieces that break again or vanish, saved cuts, animated meshes with a skeleton, decoration, restoring, brick walls whose loose bricks fall, and walls in layers (tiles on plaster on brick). Use for a crate, column, pane of glass, statue, rock, prop or character that should shatter, crumble or break apart.
---

# One object that breaks

A `RuptureObject` goes **over** a closed mesh: the MeshInstance3D is its child. Several meshes under it break together as one. Nothing is baked. It breaks when
a body with a `RuptureStriker`, or any collision, brings more energy than it takes, when a blast reaches it, or when `Break` is called.

## Add it

In a scene file as the `rupture-godot` skill shows, or in code:

```gdscript
var crate := RuptureObject.new()
crate.Matter = load("res://addons/rupture/matter/timber.tres")   # empty: concrete
crate.Moves = true                     # it can be pushed and can fall; off, it stands fast until it breaks
crate.set("pieces", 40)                # default 24
crate.set("hold_together", false)      # default on: a blow frees only what its energy can, the rest stands
crate.set("seed", 3)                   # same seed, same cut
crate.add_child(mesh_instance)
add_child(crate)                       # last: it starts cutting itself now
```

**`hold_together`** on: stone-like. A blow knocks out the piece it lands on, then those round it, and the rest stands on its base. Off: the whole thing
shatters at once, and one blow must then bring its full `BreakEnergy`. To fix other pieces than its base, put a `RuptureFoundationBox` round them.
It holds every `RuptureObject` it reaches into and not only the one it was put there for, and an object with even one piece in it no longer stands on its base. So keep a box for a door or a shelf
out of the wall beside it, or add one along the wall's base. Being a child of an object does not limit it.

## How it breaks

The pattern comes with the matter, unless the object has its own: `own_style = true` and `pattern`:

| No. | Pattern | Looks like | Good for |
| --- | --- | --- | --- |
| 0 | Voronoi | even chunks | stone, concrete, anything |
| 1 | Splinters | long thin pieces | timber |
| 2 | Slabs | flat plates | panels |
| 3 | Radial | a spider's web, centred where it is struck | glass |
| 4 | Slice | a cut across the axis | logs |
| 5 | Tets | wedges | stylised |
| 6 | Bricks | bricks in a bond | walls; `Bricks` takes a `RuptureBricks`, with a height map it follows the mortar of the texture |
| 7 | Thickness | smaller where the mesh is thin | columns, statues: thin parts crumble first |
| 8 | Custom | a piece round each point | exact pieces: Marker3D nodes under the object |
| 9 | Hexagon | a honeycomb | honeycomb, basalt |
| 10 | Voxels | cubes | stylised |
| 11 | Decompose | the mesh's separate parts, no cracks | models already in parts |
| 12 | Slices | planes placed by hand | exact cuts: Marker3D nodes under the object, each a plane square to its up |

- `focus`, `focus_strength`, `focus_size` crowd small pieces round a point in the object's own space: `crate.set("focus", crate.to_local(world_point))`.
- `unevenness` mixes big and small, `crack_width` opens visible cracks, `clusters` joins pieces into larger lumps.
- **A honeycomb that fits a model**: pattern 9, `axis_mode` 0 (fixed), `axis` the way the cells run, `cell_size` the length of one side in metres (`pieces` then does nothing),
  `offset` moves it, `jitter` 0 is a true honeycomb. The middle of a cell lies on the object's pivot.

## Brick walls and coats

- `loose_bricks_fall` (Masonry matter with `hold_together`, off by default): a brick stands only on what is under it, or up to `bricks_stick_out` (0.25 m) out from one beside
  it, and never hangs from those above. Turn it on for a brick wall. The preset `brick` breaks into plates: for bricks set `own_style` and `pattern` 6 too. Arches and the bricks over openings stay until what they lean on goes.
- `FixedTo`: the RuptureObject a coat hangs on (tiles to plaster, plaster to brick). A piece of the coat falls when too little of what is behind it is left.
- A plain wall into tiles, plaster and brick: put a `RuptureLayers` round its closed mesh (in the editor: select the wall, Rupture > A Wall in Layers) and list `Layers` (`RuptureWallLayer`: `Thickness`, 0 for the one that takes the rest, `Matter`, `Surface`, `Pieces`). It parts the wall as the scene starts; `Parts` are the RuptureObjects.
  Wait for `IsReady` before the first blow. `Toughness` below 1 breaks more easily (tiles 0.5, plaster 0.3). `Joints` (a `RuptureBricks`) gives tiles or bricks of a
  size; empty, brick breaks along joints of 20 x 7 cm and anything else into irregular pieces. The front is the mesh's -Z side when it is thin along Z (else the side
  with the lower numbers of its thinnest axis); `OtherSide` turns it. A blow by code acts on one layer: call it on each of `Parts`. Each layer is one more object to
  draw and break: use it where a player comes close. In a brick layer `loose_bricks_fall` is always on. With `Joints`, `Pieces` does nothing. `Joints` are for standing walls:
  on a floor leave them empty. A RuptureLayers has no saved cut.

```gdscript
var wall := RuptureLayers.new()
var list := RuptureLayers.Usual()          # tiles 0.01 m, plaster 0.02 m, brick: the rest
list[0].Surface = tiles_look; list[1].Surface = plaster_look; list[2].Surface = brick_look
var joints := RuptureBricks.new()          # whole square tiles of 20 cm:
joints.TileSize = 1.0                      # this is how large the texture is on the wall, m, not one tile
joints.Rows = 5; joints.BricksInARow = 5; joints.RowOffset = 0.0; joints.Variation = 0.0
list[0].Joints = joints
wall.Layers = list
wall.add_child(wall_mesh)                  # a closed MeshInstance3D with thickness, without a parent yet
add_child(wall)                            # last: it is parted now
while not wall.IsReady: await get_tree().physics_frame
```

## Break it from code

```gdscript
crate.Break(hit.position, shot_velocity)                    # now, whatever its strength
crate.Strike(hit.position, shot_velocity, 2000.0)           # a blow of so many joules: frees what that can; true when something came loose
crate.ApplyDamage(2000.0, hit.position, shot_velocity)      # adds to what earlier blows left; true when it broke
crate.Broken.connect(func(at): crash.play())
```

`BreakEnergy` says how many joules one blow needs to shatter it whole. With `hold_together` a weaker one still frees part of it, and a body that brings
less than it all bounces back. `IsBroken` and `LoosePieces` say what happened.

## When the cut is made, and why it matters

| Setting | The cut is made | A blow in the first seconds |
| --- | --- | --- |
| `cut_ahead` on (default) | in the background from the moment it enters the scene | waits for the cut, so the break comes late |
| `cut_ahead` off | when struck, finer round the point struck | always breaks a moment after the blow |
| a saved cut (`SavedCut`) | beforehand | breaks in the same frame, from the first frame |

A cut of a few hundred pieces takes a second or two. If something can strike it right after the scene starts, or it has many pieces, save its cut:

```bash
godot --headless --path . res://addons/rupture/command/command.tscn -- cut res://level.tscn Crate
```

The file is written beside the scene (`level_Crate_cut.res`). Save again after changing the mesh, the size or any setting of the cut: `check` says when it is
stale. About 1.5 MB for 150 pieces, so only for those that need it. A saved cut is fixed before any blow: for small pieces where it is hit **and** an instant
break, set `focus` to where the hit will land and then save.

## More, all off until set

- `damage_adds_up`: collisions too weak to break it are remembered (`ApplyDamage` always adds up). Read `Damage`, `DamageShare`; signal `Damaged(damage)`.
- `break_again` (how many times), `again_pieces`, `again_min_size`: its pieces break again when struck.
- `piece_life` (s), `piece_end` (0 removed, 1 sinks, 2 shrinks, 3 freezes where it lies), `end_time`, `life_from_rest`: how pieces leave. Set these on anything
  that breaks often, or rubble piles up.
- `use_break_region`, `break_region` (an AABB in its own space): only that part breaks.
- `BrokenVersions`: scenes made by hand, one of which takes its place instead of a cut.
- `open_speed`: the pieces part from the middle at this speed, so that a clean cut shows.
- `Inside`, `inside_scale`: the look of the broken faces. Open meshes: `close_holes` (on), `sheet_thickness` for a flat sheet, `shell` for a bowl.
- A `RuptureDecoration` under a mesh of it (icing, stickers): that mesh goes with the pieces under it and is not cut as a solid.
- A blow too weak to break it leaves cracks, by its matter and along the lines it will break on (`show_cracks`), or in steel a dent (`show_dents`). Steel stays in one piece however hard it is hit, unless `blows_break_steel` is on; a saw, a laser, great heat and `Break` part it. Cracks and dents are on, and
  only a look. The cracks need `cut_ahead`, and an animated mesh shows neither.
- A `RuptureMeltable` under it lets heat bend it; it then breaks in that shape (skill `rupture-godot-heat`).

## Animated meshes

Put the RuptureObject over the Skeleton3D with its mesh. `skinned_cut` 0 (Ahead) cuts the rest pose beforehand and puts each piece on its bone at the blow, with
the bone's motion; 1 (In Pose) cuts at the blow in the exact pose, and the break waits for it. With `hold_together` and `follow_bones` the pieces ride the
animation until struck off. Let the animation go on processing while the mesh is hidden. The character's own capsule is hit before its bones are: put it on a layer
the bullets do not meet, or call `Strike` yourself.

## Put it back

`crate.Restore()`, or everything at once with `RuptureLimits.RestoreAll()`.

## Check

Wait for `IsReady`, strike it, and read `IsBroken`. With `hold_together` off `LoosePieces` is close to `pieces`; with it on only what was freed counts. If it stays
whole, read the `rupture-godot-troubleshooting` skill. `RuptureSamples.Column()` (C#), or **Rupture > Sample Column** in the editor, is a fluted column to compare with.
