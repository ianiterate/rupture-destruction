# Rupture Foundation

A box that marks what is fixed. Pieces of a `BreakableObject` that holds together whose middle lies inside it stay put while the rest can fall (without one, the pieces at the object's base are the fixed ones): a sign fixed at its top, a beam built into a wall. Elements of a `BreakableBuilding` whose middle lies inside it are baked as foundation. Move, turn and scale it like any object; it is drawn in the Scene view. Sliced or cut with a shape, the parts of an object that reach into it stay put as well.

**Add it:** GameObject > Rupture > Foundation Box, then size the box in the scene view round what must stay
fixed. For a building it is read at bake time (bake again after moving it). For a
[Breakable Object](BreakableObject.md) that holds together it is read when the object is struck.

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Centre |  | The box's middle, in this object's own space. |
| Size | `Vector3.one` | The box's size, in this object's own space. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `static All` | `IReadOnlyList<RuptureFoundation>` | Every enabled foundation box in the scene. |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `Contains(Vector3 point)` | `bool` | Whether a point lies inside this box. |
| `static Holds(Vector3 point)` | `bool` | Whether a point lies inside any enabled foundation box. |

[Back to the manual](../index.md)
