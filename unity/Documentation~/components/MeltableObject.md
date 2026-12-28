# Meltable Object

A mesh that heat makes soft: it sags where it is hot, bends under what lies on it, and in the end melts. It melts from the side the heat comes from, and what has melted is a liquid: it runs down, pools on the floor and sets there as it cools. What is still cold stays stiff, and all of it keeps the shape it has when it cools. Put it on any object with a closed, readable mesh and hold a `RuptureHeater` to it. With a `BreakableObject` on the same object it also breaks more easily while it is hot, and breaks in the shape it was bent to.

**Add it:** select an object with a mesh, GameObject > Rupture > Make Meltable. Hold a
[Rupture Heater](RuptureHeater.md) to it. Demo scene: `16 Heat`.

It bends where it is hot and stays stiff where it is cold. What stands by itself, as a column does, carries its own
weight until it melts; what lies over a gap or hangs from a wall sags much sooner. Cooled, it keeps the shape it has.
**Held By** says what it hangs on: what it touches, its base, its ends or one end. **Preview heat** in its Inspector
shows it sag and melt in the Scene view, worked out by the code that does it in play.

- The mesh must be readable and closed. It needs no more triangles than it has: a finer copy is made when it first gets hot.
- With a [Breakable Object](BreakableObject.md) beside it, it breaks more easily while hot, in the shape it was bent to.
- With a Rigidbody, the body is kinematic while it is soft and physics' again when it has cooled.
- It melts from the side the heat comes from. What melts is a liquid that weighs what it weighed: it runs down over
  what is still solid, pools on the floor, runs up against walls, gets thicker as it cools and sets where it lies. What
  loses its foot topples, and what comes loose falls. **Drops** says how finely it runs, `Melted` how much of it has.
- What has melted is drawn with the object's first material, glows by its temperature and gets a dark crust as it cools.
  **Glow Light** is the light it throws on what is round it: one point light without shadows.
- What is solid is struck and stood on by a row of up to eight convex blocks that follow its shape. What has melted
  can be stood on once all of it has set.
- Broken half molten, only what is still solid breaks, and what has melted runs on.
- While it is warm it costs up to about 3 ms on a worker thread each physics step, and up to about 10 ms once a third of
  it has melted, with half a millisecond on the main thread (a ball of 1.6 m with 2500 drops on an Apple M-series Mac).
  Cold it costs nothing.
- A skinned mesh does not melt, and a [Rupture Recorder](RuptureRecorder.md) does not show the bending.

```csharp
meltable.Restore();                          // straight and cold again
Rupture.MeltableObject.RestoreAll();         // all of them
```

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Material |  | What it is made of: its weight, and the temperatures at which it softens and melts. Empty: that of the Breakable Object beside it, or else steel. |
| Held By | `WhatItTouches` | What it hangs on while it is soft. |
| Detail | `16` | How finely it bends: cells along its longest side. More: finer, and dearer. |
| Flow | `1` | How readily it runs when it is hot: 1 as usual, less a stiffer dough, more a thinner one. |
| Load | `0` | What it carries besides itself, kg: it is pressed down by that much more. What lies on it in play presses by itself. |
| Cool Time | `12` | How long it takes to lose two thirds of its heat once nothing heats it, seconds. |
| Drops | `2500` | How finely what melts runs: about how many drops the whole of it makes. More: finer, and dearer. |
| Glow | `1` | How brightly it glows when it is hot. 0: not at all. |
| Glow Light | `1` | How strongly its glow lights what is round it, with one point light without shadows. 0: not at all. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `Hottest` | `float` | Its hottest point, degrees C. |
| `Strength` | `float` | The share of its strength it has left, over all of it: 1 cold. |
| `IsBent` | `bool` | Whether heat has changed its shape. |
| `Matter` | `RuptureMaterial` | What it is made of, whether set here, on its Breakable Object, or nowhere (steel). |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `Restore()` | `void` | Put it back as it was: straight, cold and stiff. |
| `static RestoreAll()` | `int` | Put every enabled Meltable Object in the loaded scenes back as it was (see `Restore`). Returns: how many had been hot. |

## Events

| Event | Type | When it is raised |
| --- | --- | --- |
| `Softened` | `System.Action<MeltableObject>` | Raised when it first gives way to its weight: the object. |

[Back to the manual](../index.md)
