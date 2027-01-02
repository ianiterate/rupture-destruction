# Rupture World

The same blows, the same collapse, round after round, for baked buildings. Put one in a level: its solid things then live in a physics world of their own, and `BakedBuilding.RestoreAll` gives them a new one. Without it every round inherits the order in which the last one left the physics engine's lists, and that alone lets a building come down another way. Repeats are exact on one computer; between kinds of processor small differences remain. A game with this in its level asks `Physics` for its own rays and overlaps, and hands what it makes in play to `Adopt`.

**Add it:** GameObject > Rupture > World, once in a scene. It has no settings. Its Inspector lists the objects
that will move into its physics world on Play.

Use it for a puzzle, a replay, a score table or a test: anything where the same plan must give the same result.
These keep a round the same:

- Strike on physics steps, not on frames: count `FixedUpdate`, or wait with `WaitForFixedUpdate`. A charge fired
  by a timer goes off one step sooner or later with the frame rate.
- Ask `RuptureWorld.Physics` for your own rays and overlaps. `UnityEngine.Physics` does not see into it.
- Hand what you make in play to `RuptureWorld.Adopt`, or it falls through the ground.
- Leave **Break Budget** on the Rupture Manager at 0: which objects wait a frame would hang on how fast the computer is. Adapt Bodies and Ready To Burst do nothing in such a level
  by themselves; Pieces Ahead, Ready For First Blow and Merge Loose Pieces may stay on.
- [Breakable Objects](BreakableObject.md) live in that world too, and a blow breaks the same out of them. Where many of their pieces lie in one heap, a few can come to rest in another place: only
  for baked buildings is a round exactly the same.
- Put everything of your own back (a projectile, a vehicle) in the same frame as `RestoreAll`. The new physics world
  is made at the start of the next physics step, of what is where at that moment.
- Give your own scripts a fixed turn. Rupture's parts act in a fixed order in every physics step: wind and vortex (100),
  activators (110), projectiles (120), buildings (130), and several of a kind in the order they stand in the scene.
  A script of yours without an execution order has its turn before all of them. But two scripts of yours that both call
  `Break`, `Remove` or `RuptureBlast.At` from `FixedUpdate` may change places between one round and the next, and so may two
  copies of one script: give each script its own `[DefaultExecutionOrder(...)]` below 100, and let one script go through the copies.

```csharp
var ball = Instantiate(ballPrefab, at, Quaternion.identity);
RuptureWorld.Adopt(ball);
if (RuptureWorld.Physics.Raycast(eye, forward, out var hit, 100f)) Aim(hit.point);

BakedBuilding.RestoreAll();   // everything whole again, and a new physics world
```

The same on one computer, tested. Two kinds of processor may still differ a little, so do not send only the
blows over a network and expect the same ruin.

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `static Physics` | `PhysicsScene` | The physics world the level lives in: this component's, or Unity's own when there is none. Use it for rays and overlaps in place of UnityEngine.Physics. |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `static Adopt(GameObject made)` | `void` | Puts something made in play into the level's physics world. Does nothing when there is no Rupture World, or when the object hangs under another. |
| `static Renew()` | `void` | Gives the level a new physics world, as if it had just been loaded, at the start of the next physics step. `BakedBuilding.RestoreAll` does it; call it yourself when a game puts its level back some other way. Put everything else back (a projectile, a vehicle) before that step, in the same frame: the new world is made of what is where at that moment, and a round is the same as the last one only if that is. |

[Back to the manual](../index.md)
