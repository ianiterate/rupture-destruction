# Rupture Foundation

A box that marks what is fixed. Pieces of a `BreakableObject` that holds together whose middle lies inside it stay put while the rest can fall (without one, the pieces at the object's base are the fixed ones): a sign fixed at its top, a beam built into a wall. It does so for every such object in the scene that it reaches into, wherever the box hangs in the hierarchy, and an object with even one piece in it no longer stands on its base. Elements of a `BreakableBuilding` whose middle lies inside it are baked as foundation. Move, turn and scale it like any object; it is drawn in the Scene view. Sliced or cut with a shape, the parts of an object that reach into it stay put as well.

**Add it:** GameObject > Rupture > Foundation Box, then size the box in the scene view round what must stay
fixed. For a building it is read at bake time (bake again after moving it). For a
[Breakable Object](BreakableObject.md) that holds together it is read when the object is struck.

**Keep it off the neighbours.** A box round the hinges of a door also reaches into the wall beside it. Then the bricks
in the box stay for good, and the wall's own base holds nothing any more: what is cut off from the box falls. Size the
box so that it reaches into the one object it is meant for, or, where the wall must be held as well, put a second box along its
base. **Show Links** on a Breakable Object draws its fixed pieces in orange, and the scene check names a box that reaches
into more than one.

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
