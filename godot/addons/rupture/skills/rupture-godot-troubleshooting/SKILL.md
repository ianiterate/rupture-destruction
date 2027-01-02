---
name: rupture-godot-troubleshooting
description: Find out why something set up with the Rupture destruction addon in Godot does not break, breaks wrongly, breaks late, or runs slowly, and fix it. Covers running the scene check from the command line, the usual causes (C# not built, open mesh, no striker, blow too weak, building not baked or baked out of date, parts not joined), late breaks from an unfinished cut, and the performance limits. Use when a RuptureObject or RuptureBuilding stays whole, falls at start, hangs in the air, hitches, or the frame rate drops with rubble.
---

# When it does not work

## First: does it build, and what does the check say

```bash
dotnet build
godot --headless --path . --import
godot --headless --path . res://addons/rupture/command/command.tscn -- check res://level.tscn
```

If the C# project does not build, no node of Rupture works and their settings are not even shown. The check finds most mistakes: a building that is not baked, or baked before its
parts moved, a part nothing holds up, an object without a mesh, a striker that is under no body. Fix what it reports before looking further. Then read what the game prints:
Rupture says once, by name, when something cannot be cut.

## It stays whole

| Check | Fix |
| --- | --- |
| Is the blow strong enough? Compare its energy (½ m v²) with `BreakEnergy`. | Lower `toughness`, turn on `hold_together` (a blow then has to free only one piece) or `damage_adds_up`. |
| Is it a solid block that should be hollow? | Model it with walls: a solid cubic metre of concrete takes a lot. |
| Is there a `RuptureStriker` directly under the RigidBody3D? Has the body a collision shape? | Add them; `continuous_cd` on a fast one that is wider than a bullet. |
| `Break` works but collisions do not? | `break_on_collision` on, and the striker's layer in `broken_by`. |
| A building? | Bake it. A striker slower than `min_strike_speed` (4 m/s) only pushes. |
| A ray meets nothing? | Layer 32 has to be in its `collision_mask`: the bit `1 << 31`. |
| A saw? | Its box must touch, and it must move. |
| A blast? | Read `charge.Radius`: a small energy reaches a metre or two. |
| A character? | The bullet met its capsule first: put that on another layer, or call `Strike` on the RuptureObject. |

## It breaks, but late

The ball lands, lies there, and the object breaks a second or two later: it was still being cut in the background when it was struck. Save its cut, and it breaks in the same frame:

```bash
godot --headless --path . res://addons/rupture/command/command.tscn -- cut res://level.tscn Statue
```

Or lower `pieces`, or do not strike it before `IsReady`. With `cut_ahead` off every first blow waits like this.

## It breaks wrongly

| What you see | Cause and fix |
| --- | --- |
| A building falls as the game starts | Nothing stands on the ground or parts do not touch: lower it, raise `GroundHeight` or `ContactGap`, bake again. |
| It breaks the old way after an edit | The bake or the saved cut is out of date: do it again. |
| Part of a building hangs in the air | It is still joined to something standing, or lies in a `RuptureFoundationBox`. |
| Bricks hang in the air above a hole | `loose_bricks_fall` on, on the RuptureBuilding (group Brick; no new bake) or the RuptureObject (needs `hold_together`). It is off for a building that was there already, one from Add Node and one a script makes. The matter must be Masonry, such as the preset `brick`. It costs more where much brick comes down at once: `rupture-godot-buildings` says how to tell. |
| A bridge deck hangs over a missing pier | `strain` and `bending` on. |
| Hollow pieces, a missing side, a failed cut | The mesh is open or passes through itself: `close_holes`, `sheet_thickness` for a sheet, `separate_islands`, or clean the mesh. |
| All of it crumbles from one hit | `hold_together` is off. |
| The wrong end stays standing | A `RuptureFoundationBox` round the pieces that should stay. |
| A few pieces of a wall stay for good and the rest falls off its base | A `RuptureFoundationBox` meant for something beside it reaches into the wall. Make it smaller, or add one along the wall's base. |
| Broken faces look wrong | `Inside` and `inside_scale`; tiling materials. |
| A broken character freezes | Its animation stops when the mesh is hidden: let it go on processing. |
| The second round ends otherwise | A `RuptureRepeat` in the level, blows in physics steps, balls put back in the step of `RestoreAll()`. |
| Everything happens twice | Two dust or sound nodes, or a RuptureObject inside a RuptureBuilding. |
| It breaks from the editor, not in the exported game | The building was not baked: the editor bakes a missing one, an export does not. |

## It is slow

| What you see | Fix |
| --- | --- |
| A hitch at the first blow | `cut_ahead` on, or save the cut. Then see that its pieces are made before the blow: `pieces_ahead` on the `RuptureLimits` (3000 by default, 0 makes none) has to hold the pieces of all objects that can be struck soon. In the first second after a level starts they may not be there yet: wait for `PiecesWait` with a time limit, or raise `pieces_ahead_time`. |
| A hitch at the first break of the game, and later ones go well | `<TieredPGO>false</TieredPGO>` in the first `<PropertyGroup>` of the `.csproj`: .NET then leaves out learning from new code while it runs. It holds for all C# in the game: say so. |
| A hitch when many objects break at once | `break_budget` on a `RuptureLimits`, 1 ms to begin with. |
| Frame rate drops as rubble piles up | `piece_life` and `piece_end` on objects, `max_loose_pieces` on the limits, fewer `pieces`. |
| Small rubble of a building should disappear, or only its chunks do | `piece_life` (s) on the building; `piece_life_below` (kg) above `debris_below`. |
| A collapse hitches | Larger `PieceMass` and a new bake, `max_bodies` down or `adapt_bodies` on, `debris_below` up, or bring it down over time with `Collapse`. |
| Buildings behind the player still cost time | `freeze_behind` on the limits; `remove_behind` too if nobody comes back. |
| Thousands of draw calls in a collapse | The walls have a ShaderMaterial or a transparent one: use opaque StandardMaterial3D or ORMMaterial3D. Rupture Check says how many parts it is. |
| Slow where dust is thick | `most_in_the_air` on the dust cloud down. |
| Rubble jams a vehicle | `VehicleLayer` on the limits. |
| Slow loading | Many objects cutting at start: save their cuts. |

Measure before and after with the benchmark (`rupture-godot-impact` skill). Numbers from the editor's program only compare settings; budgets come from an exported game.

## Report what you found

Say what the check reported, what you changed, and what you measured afterwards in play (`IsBroken`, `LoosePieces`, `StandingShare`, the frame time). Do not report a fix you
have not seen work.
