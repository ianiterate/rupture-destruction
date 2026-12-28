# Rupture Projectile

A physical projectile (a ball, a slug, a wrecking ball, a vehicle's hull): a real rigid body whose own mass and velocity break what it strikes. Each physics step it asks every `IRuptureTarget` it will reach to break first, so that it meets the freed fragments and the physics engine hands its momentum to them by contact. One as small as a bullet strikes only the first thing on its way.

**Add it:** Add Component > Rupture > Rupture Projectile, on anything with a Rigidbody that should break
what it hits by its own mass and speed: a wrecking ball, a vehicle, a slug, a thrown crate.

```csharp
var slug = GameObject.CreatePrimitive(PrimitiveType.Sphere);
var body = slug.AddComponent<Rigidbody>();
body.mass = 60f;
body.linearVelocity = aim * 120f;
slug.AddComponent<Rupture.RuptureProjectile>();
```

It looks one physics step ahead, frees what it is about to reach, and then meets the freed pieces as
ordinary bodies. So a fast striker never passes through a wall, and its momentum goes into the pieces by
contact, not by a made-up push.

What it flies past it leaves alone, however fast it is, and is not pushed aside by it. A body of your own without this component, with
**Collision Detection** on Continuous Speculative, breaks nothing it only passes either. But Unity itself pushes such a body aside.

## Bullets

One up to 12 cm across goes several metres in a physics step. It is swept along its way,
so it never flies through something thin, and it strikes only the first thing it meets: what stands behind that is struck
once the bullet is through. What it does not break stops it and gets its momentum. The physics engine's own Collision
Detection setting is taken over for it, so there is nothing to set. Give the body a real mass and speed:

```csharp
var bullet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
bullet.transform.localScale = Vector3.one * 0.012f;
var body = bullet.AddComponent<Rigidbody>();
body.mass = 0.02f;
body.linearVelocity = aim * 400f;
bullet.AddComponent<Rupture.RuptureProjectile>();
```

In a baked building it breaks only the part it hits, and only what its energy (half its mass times its speed squared) pays for:
a shot takes out part of a window and the wall round it stays, a rifle's round marks a brick wall, a cannon's breaks a hole in it. A
round that has bounced off and drops against a wall breaks nothing. Each shot leaves one mark, where the round is stopped.

The `Range/Shooting range` scene of the [demos](../demos.md) shoots like this, with three guns.

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Leaves Marks | `on` | One as small as a bullet leaves a mark on what it strikes and does not break. How small and how fast: see `RuptureMarks`. |
| **Vehicles** |  |  |
| Vehicle | `off` | Treat it as a vehicle (true) even when its colliders are not on the vehicles' layer. A vehicle also breaks what overlaps the space its hull is about to occupy, and what its jointed parts sweep into. |
| Drives Over | `0.25` | Vehicles: height above the bottom of the hull that is driven over, not rammed, m. |
| Headroom | `0.4` | Vehicles: space cleared above the hull, m. |

[Back to the manual](../index.md)
