---
name: rupture-godot-breakable-object
description: Make one mesh breakable with Rupture's RuptureObject in Godot and set how it breaks. Covers adding it in a scene file or from GDScript, fracture patterns and piece count, hold_together, breaking from code, damage that adds up, pieces that break again or vanish, saved cuts, animated meshes with a skeleton, decoration and restoring. Use for a crate, column, pane of glass, statue, rock, prop or character that should shatter, crumble or break apart.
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
