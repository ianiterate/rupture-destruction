---
name: rupture-unity-weapons
description: Break things with Rupture in Unity. Covers Rupture Projectile for bodies that break what they hit (wrecking ball, vehicle, thrown object), explosions with RuptureBlast.At, BlastOptions and Rupture Bomb, slicing with Rupture Blade and Slice, cutting holes with Rupture Cutter and Cut, scripted destruction with Rupture Activator, shots from raycasts, and making a game's own objects react through the target interfaces. Use when writing a weapon, tool, vehicle, trap or cutscene that destroys Breakable Objects or baked buildings.
---

# What breaks things

Everything here works on both `BreakableObject` and `BakedBuilding`. Energies are joules.

## A body that breaks what it hits

```csharp
ball.AddComponent<Rupture.RuptureProjectile>();   // needs a Rigidbody and a collider
```

The body's own mass and speed decide what breaks. It frees what it is about to reach one physics step
before contact and then moves the freed pieces by contact alone, so momentum is kept and a fast body does
not tunnel through. One up to 12 cm across, a bullet, strikes only the first thing on its way. For a vehicle, tick `vehicle` (or put its colliders on the Vehicle layer) so it breaks
what its hull is about to occupy. Do not also call `Break` for the same hit.

A plain collision without a projectile still breaks a `BreakableObject` that has `breakOnCollision` on, if
the energy is enough, but only after the bounce. Use a projectile for anything fast or heavy.

To throw what it breaks out of a baked building ahead of it, set on the `BakedBuilding`: `strikeCarry` 0.8 (the share of
its speed the pieces get), `strikeCarryCost` 0 to 1 (how much of that comes out of the striker; 0 lets a light runner keep
its speed), `strikeLift` 2 to 4 m/s so they stay in the air, and `strikeSpread` 10 to 30 degrees so they fan out. What
breaking the wall itself costs is `strikeEnergyCost`.

## A shot (raycast, no body)

```csharp
if (Physics.Raycast(ray, out var hit))
{
    var obj = hit.collider.GetComponentInParent<Rupture.BreakableObject>();
    if (obj) obj.ApplyDamage(energy, hit.point, velocity);        // or obj.Break(hit.point, velocity)
    var building = Rupture.Baked.BakedBuilding.Of(hit.collider);
    if (building) building.Break(hit.point, radius: 0.4f, velocity);
}
```

## Bullet marks and dents

```csharp
RuptureMarks.Leave(hit);                          // calibre: 0.012f (m), look: MarkLook.Usual (as the material has it)
dentable.Dent(hit.point, way, energy, radius);    // J and m; collisions and blasts dent it by themselves
```

- A `RuptureProjectile` no wider than `RuptureMarks.widest` (0.06 m) that strikes at `slowest` (20 m/s) or more leaves its
  mark by itself, so do not call `Leave` for it too. `leavesMarks` on the projectile turns it off.
- `RuptureMaterial.Of(hit)` is what the ray hit is made of (null: not Rupture's), for your own sparks, dust or sound.
- Add a `RuptureMarks` to the scene only to change `most` (500), `size` or `sheet`.
- `DentableObject` is for metal that nothing breaks. A `BreakableObject` of a Ductile material and the steel in a
  `BakedBuilding` dent and bend by themselves (`showDents`), and everything else cracks before it breaks (`showCracks`).
- All of this is a look: it changes neither what breaks nor how anything collides.
- No shot, ball or blast breaks a `BreakableObject` of steel; a blade or a laser cuts it. `blowsBreakSteel` lets blows break it.

## An explosion

```csharp
Rupture.RuptureBlast.At(point, energy: 6e6f);
Rupture.RuptureBlast.At(point, 6e6f, new Rupture.BlastOptions
{
    radius = 8f,                            // 0: worked out from the energy
    falloff = Rupture.BlastFalloff.Even,    // Quick (default), Even or None
    shieldedBy = wallLayers,                // what is behind these layers is left alone
    affects = breakableLayers, tag = "",
});
```

One call breaks every building and object in reach and throws loose bodies. As a component: `RuptureBomb`
(`energy`, `delay`, `explodeAtStart`, `removeAfter`, `options`), set off with `Explode()`. The delay is counted in physics
steps; while it runs `Burning` is true and another `Explode()` does nothing.

**The reach is short unless you set it.** With `radius` 0 it comes from the energy,
`RuptureBlast.RadiusFor(energy)`, and never exceeds 8 m:

| Energy | Reach |
| --- | --- |
| 0.5 MJ (a grenade) | 1.0 m |
| 2 MJ (the bomb's default) | 1.6 m |
| 5 MJ (a rocket) | 2.2 m |
| 50 MJ (a demolition charge) | 4.8 m |

So put the blast inside or against what it should break, or set `options.radius`. Log
`RuptureBlast.RadiusFor(energy)` or `bomb.Radius` and compare it with the distance to the target.

A bomb with `explodeAtStart` goes off once, when it is first enabled. After a level is restored, call
`Explode()` again yourself.

## A cut along a plane

```csharp
obj.SliceSoon(new Plane(normal, point), apart: 0.5f);   // off the main thread, parts a frame or two later
var parts = obj.Slice(new Plane(normal, point));        // at once, returns the parts
```

`SliceSoon` and `CutSoon` raise `Sliced(object, parts)` once when they are done, with an empty list when they cut
nothing, so wait for the event and look at `parts.Count`. Switched off or restored before that, the cut is called off
and `Sliced` does not come.

Each part is a `BreakableObject` of its own. A `RuptureBlade` does it for whatever its collider passes
through: give the blade a collider and a kinematic Rigidbody, and set `planeAxis` to the blade's axis that
the cut is square to. On a baked building it saws a slot `kerfWidth` wide through the pieces; `wholePieces` takes out every piece it touches (for a saw on a vehicle).

## A cut with a shape

```csharp
obj.Cut(shapeMesh, shapeTransform.localToWorldMatrix, Rupture.ShapeCut.Carve);   // Carve a hole, Split both, Keep the plug
cutter.Cut();                                                                    // a RuptureCutter: all its shape reaches
```

The shape must be convex and readable. Every face costs a slice, so keep shapes simple; use `CutSoon` or
the cutter's `offTheFrame` for big ones.

## Heat

A flame or a hot laser weakens and melts instead of breaking at once: `RuptureHeat.At` or a `RuptureHeater`. See the
`rupture-unity-heat` skill.

## Scripted destruction

A `RuptureActivator` is a ball (`radius`, `energy`, `push`) that sets off whatever it reaches every `every`
seconds. Move it along a path with an animation or script to break a route through a scene with no striker.
To bring a whole building down on cue, use `BakedBuilding.Collapse` instead.

## A game's own destructibles

Implement an interface on a component to make a game object react like Rupture's own:

| Interface | Reacts to |
| --- | --- |
| `IRuptureTarget` | a Rupture Projectile |
| `IRuptureBlastTarget` | blasts and bombs; register with `RuptureBlast.Register(this)`, unregister on disable |
| `IRuptureBladeTarget` | a Rupture Blade |
| `IRuptureActivatorTarget` | a Rupture Activator; it is an `IRuptureBlastTarget` too, registered the same way |
| `IRuptureHeatTarget` | heat; register with `RuptureHeat.Register(this)` |

## Rules

- A blow that comes in the first second or two after a scene starts can find a `BreakableObject` still
  being cut, and the break then comes late. Save the cut of anything that can be struck that early (see
  the `rupture-unity-breakable-object` skill).
- Choose energies from the target: `BreakableObject.BreakEnergy` is what one blow needs to shatter it
  whole. A body's energy is half its mass times its speed squared. One that brings less frees only part of
  an object that holds together, and bounces back.
- One weapon, one route: a projectile, or a call, not both for the same hit.

## Check

Fire the weapon in Play at a `SampleColumn` and a `SampleBuilding`, then read `IsBroken` and
`StandingShare`. The demo scenes in `Samples~/Demo/Scenes` (Blade, Bomb, Carve, Activator) each have a
short script to copy from.

## A ball that waits, then flies

To send a projectile at a set time, leave its Rigidbody non-kinematic in the scene (Scene Check flags a
`RuptureProjectile` on a kinematic body, which breaks nothing) and hold it still yourself: set
`isKinematic = true` in `Awake`, then at the time set it back to false and give it its velocity.
