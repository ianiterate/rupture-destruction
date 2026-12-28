# Rupture Cutter

A cutter with a shape of its own: put it where the cut should be and call `Cut` (or tick Cut At Start). Every `BreakableObject` its shape reaches is cut with it: a hole carved out, both sides kept as parts, or only the inside kept. The shape is any convex mesh (a box, a cylinder, a wedge), by default the mesh of its own Mesh Filter, placed, turned and scaled as this object is. A baked building loses the pieces in the shape's box. The same as `BreakableObject.Cut`, as a component drawn in the scene view.

![A round and a square hole carved through a wall](../images/carve.jpg)

**Add it:** GameObject > Rupture > Cutter makes a cylinder with the cutter on it. Demo scene: `7 Carve`.

The object's own mesh is the shape, placed, turned and scaled as the object is; the orange outline in the
scene view is what will be cut out. Any convex mesh works: scale a cube into a slot, a cylinder into a
drill. Its renderer is switched off in play. Call `Cut` and every [Breakable Object](BreakableObject.md) the
shape reaches is cut with it.

| Mode | Leaves |
| --- | --- |
| Carve | A hole where the shape was. |
| Split | Both: the plug and what was round it, as separate parts. |
| Keep | Only what was inside the shape. |

```csharp
cutter.transform.SetPositionAndRotation(hit.point, Quaternion.FromToRotation(Vector3.up, -hit.normal));
cutter.Cut();                                                      // everything the shape reaches
cutter.Cut(breakable);                                             // or one object
breakable.Cut(mesh, matrix, Rupture.ShapeCut.Carve);               // or with no component at all
```

![The carved wall struck by a slug](../images/carve-struck.jpg)

What is left is a Breakable Object like any other: here a slug has knocked pieces out of the carved wall.

- **How long it takes** goes with the number of faces of the shape, since each face is one slice. In the
  Editor, a box through a wall takes about 5 ms, a 20-sided cylinder 14 ms, and the same cylinder through a
  2,700 triangle column 40 to 65 ms. Tick **Off The Frame** to have it worked out on another thread.
- **A shape that is not convex** cuts as the convex shape wrapped round it. Cut twice for an L or a U.
- **A baked building** loses the pieces in the box round the shape; its pieces are not cut to the shape.
- **Pieces that hold together** (an object already broken) are not cut: use a [Rupture Blade](RuptureBlade.md)
  or a blow.

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Shape |  | The shape that cuts: a convex, readable mesh. Empty: the mesh of this object's own Mesh Filter. |
| Mode | `Carve` | What the cut leaves: both sides as parts, a hole where the shape was, or only what was inside it. |
| Cut At Start | `off` | Cut as the scene starts. |
| Off The Frame | `off` | Work the cuts out on another thread, so a large one does not hold up the frame: the parts appear a frame or two later. |
| Cut Buildings | `on` | Take the pieces in the shape's box out of baked buildings too (not with Keep). |
| Cut Layers | `Everything` | The cutter cuts only things on these layers. |
| Hide In Play | `on` | Stop drawing this object's own mesh in play: the shape is a tool, not scenery. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `Cuts` | `int` | How many things the cutter has cut. |
| `Shape` | `Mesh` | The mesh that cuts: `shape`, or this object's own. |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `Cut()` | `int` | Cut everything the shape reaches, now, wherever the cutter is. Returns: how many things were cut. |
| `Cut(BreakableObject target)` | `IReadOnlyList<BreakableObject>` | Cut one object with the shape, now, wherever the cutter is. Returns: the parts that stay, or an empty list if nothing was cut. |

## Events

| Event | Type | When it is raised |
| --- | --- | --- |
| `CutMade` | `System.Action<RuptureCutter, int>` | Raised after `Cut`: the cutter, and how many things it cut. |

[Back to the manual](../index.md)
