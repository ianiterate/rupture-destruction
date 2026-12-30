---
name: rupture-godot-weapons
description: Break things with Rupture in Godot. Covers RuptureStriker for bodies that break what they hit (wrecking ball, vehicle, thrown object), explosions with RuptureCharge and Blast, slicing with RuptureSaw and Slice, cutting holes with RuptureCarver and Cut, scripted destruction with RuptureTouch, and shots from raycasts. Use when writing a weapon, tool, vehicle, trap or cutscene that destroys RuptureObjects or RuptureBuildings.
---

# What breaks things

All of it works on both `RuptureObject` and `RuptureBuilding`. Energies are joules.

## A body that breaks what it hits

Put a `RuptureStriker` (a plain Node with the script `addons/rupture/nodes/RuptureStriker.cs`) directly under a RigidBody3D that has a CollisionShape3D. The body's own mass
and speed decide what breaks. It frees what it is about to reach one physics step before contact, so momentum is kept. Tick `continuous_cd` on a fast body; one up to 12 cm across, a bullet, needs nothing: it is swept, and strikes only the first thing on its way. Do not
also call `Break` for the same hit.

- Something that is driven: `Vehicle = true`, with `DrivesOver` and `Headroom`. It then clears the space its hull is about to fill.
- A plain body without a striker still breaks a `RuptureObject` that has `break_on_collision` on, if its energy is enough, but only after the bounce.
- To throw what it breaks out of a building ahead of it, set on the building: `strike_carry` 0.8 (the share of its speed the pieces get), `strike_carry_cost` 0 to 1 (how much
  of that it loses), `strike_lift` 2 to 4 m/s, `strike_spread` 10 to 30 degrees. What breaking the wall costs it is `strike_energy_cost`.

## A shot (a ray, no body)

```gdscript
func shoot(from: Vector3, to: Vector3) -> void:
	var query := PhysicsRayQueryParameters3D.create(from, to)
	query.collision_mask |= 1 << 31                    # what Rupture breaks is on layer 32
	var hit := get_world_3d().direct_space_state.intersect_ray(query)
	if hit.is_empty(): return
	var velocity := (to - from).normalized() * 40.0
	var node: Node = hit.collider
	while node:
		if node is RuptureObject:
			node.ApplyDamage(2000.0, hit.position, velocity)
			return
		if node is RuptureBuilding:
			node.Break(hit.position, 0.4, velocity)
			return
		node = node.get_parent()
```

A loose piece or a part that was sliced off belongs to no node of yours: the loop then finds nothing, which is right for a shot.

## Bullet marks and dents

```gdscript
RuptureBulletMarks.Leave(hit)                      # what intersect_ray gave; a second argument is the calibre, 0.012 m
$Car/Dentable.Dent(hit.position, way, 400.0)       # J; collisions and blasts dent it by themselves
```

- A `RuptureStriker` whose body is no wider than `widest` (0.06 m) and that strikes at `slowest` (20 m/s) or more leaves its mark by itself: do not call
  `Leave` for it too. `LeavesMarks = false` on the striker turns it off.
- Add a `RuptureBulletMarks` to the scene only to change `most` (500), `size`, `widest`, `slowest` or its `Sheet`.
- `RuptureDentable` is for metal that nothing breaks, and goes under a RigidBody3D or StaticBody3D with a MeshInstance3D. A `RuptureObject` of steel and the
  steel in a `RuptureBuilding` dent and bend by themselves (`show_dents`), and everything else cracks before it breaks (`show_cracks`).
- All of this is a look: it changes neither what breaks nor how anything collides.
- No shot, ball or blast breaks a `RuptureObject` of steel; a blade or a laser cuts it. `blows_break_steel` lets blows break it.

## An explosion

`RuptureBuilding.Blast(point, 6.0e6)` from code, or a `RuptureCharge` with `energy`, `delay`, `explode_at_start`, `remove_after`, set off with `Explode()`. Its options: `radius`, `falloff`
(0 quick, 1 even, 2 none), `shielded_by` (what stands on these layers protects what is behind it), `affects`, `tag` (a group), `chaos`. The signal
`Exploded(freed)` says how many kg came loose. While the delay runs `Burning` is true.

**The reach is short unless you set it.** With `radius` 0 it comes from the energy and never exceeds 8 m:

| Energy | Reach |
| --- | --- |
| 0.5 MJ (a grenade) | 1.0 m |
| 2 MJ (the charge's default) | 1.6 m |
| 5 MJ (a rocket) | 2.2 m |
| 50 MJ (a demolition charge) | 4.8 m |

So put it inside or against what it should break, or set `radius`. Read `charge.Radius` and compare it with the distance to the target. A charge with
`explode_at_start` goes off once: after a level is restored call `Explode()` again.

## A cut along a plane

```gdscript
var parts: int = crate.Slice(Plane(normal, point), 0.5)    # at once; how many parts there are
crate.SliceSoon(Plane(normal, point), 0.5)                 # beside the frame; the signal Sliced(parts) says when, with 0 if it cut nothing
RuptureObject.SliceMet(hit.rid, Plane(normal, point), 0.5) # whatever of Rupture's a ray met, also a loose piece
```

A `RuptureSaw` does it for whatever it passes through: make it as large as the blade (Size, thin along `plane_axis`), and move it or put it under what carries the
blade. Through a building it saws a slot `kerf_width` wide; `whole_pieces` takes out every piece it touches (for a saw on a vehicle). Signal `CutMade(cuts)`. A level cut leaves the upper part standing on the lower one: tilt the blade.

## A cut with a shape

`crate.Cut(mesh, transform, mode)`: mode 0 splits, 1 carves a hole, 2 keeps the plug. As a node: a `RuptureCarver` with a MeshInstance3D under it and `mode`; `Cut()` cuts all it
reaches. The shape must be convex, and simple: every face is a slice. `CutSoon` or `off_the_frame` for a big one. For a building `RemoveBox`.

## Heat

A flame or a hot laser weakens and melts instead of breaking at once: see the `rupture-godot-heat` skill.

## Scripted destruction

A `RuptureTouch` is a ball (`radius`, `energy`, `push`) that sets off what it reaches every `every` seconds. Move it with an animation to break a route through a scene with
no striker. To bring a building down on cue use `Collapse`.

## Rules

- A blow in the first second or two can find a `RuptureObject` still being cut, and the break then comes late: save its cut (`rupture-godot-breakable-object`).
- Choose energies from the target: `BreakEnergy` is what one blow needs to shatter it whole. A body's energy is half its mass times its speed squared.
- One weapon, one route: a striker, or a call, not both for the same hit.
- Strike in physics steps (`_physics_process`), not on timers.

## Check

Fire it in play at an object and at a building, then read `IsBroken` and `StandingShare`.
