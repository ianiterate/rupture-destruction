# Breakable Layers

A wall in layers: tiles on plaster on brick, or any others. Put it on a wall with a closed mesh, and list its layers from the front to the back. When the game starts the wall is parted into them, each a `BreakableObject` of its own: a light blow takes off tiles and shows the plaster, a harder one goes through to the brick, and where the brick is gone what was fixed to it falls (see `BreakableObject.fixedTo`). The layer without a thickness of its own carries the others.

For walls, floors and ceilings that stand still. The wall is parted through its thinnest side.

**Add it:** Add Component > Rupture > Breakable Layers, on a wall with a closed mesh, or GameObject > Rupture > Make Layered
with the wall selected. It starts as tiles on plaster on brick. In the scene view an arrow points at the front and names the layer there, and the thin
frames show where each layer ends. **Other Side** turns it round.

![A wall in the scene view, an arrow at its front with the words Front: Tiles](../images/layers-front.jpg)

Give each layer its **Thickness** and its **Surface** (all its settings: [Wall Layer](WallLayer.md)). Leave the thickness of one layer at 0: it takes the rest of the wall
and carries the others. A layer without a surface wears the wall's own look.

| Layer | Thickness | Material | Surface |
| --- | --- | --- | --- |
| Tiles | 0.01 | empty (as concrete) or your own | your tiles |
| Plaster | 0.02 | empty (as concrete) or your own | your plaster |
| Brick | 0 | Brick | your brick |

A layer of brick breaks along the joints of a plain running bond, bricks of 20 x 7 cm. For bricks of another size, or for tiles that come off
whole, give the layer its **Joints**: a Brick Layout. **Assets > Rupture > Brick Layout From Height Map** makes one from the texture's own grout. For plain square tiles make
one with Create > Rupture > Brick Layout: Tile Size is the size of one tile in metres (0.2), and it has one course with Bottom 0, Top 1 and one joint at 0. A layout without
courses counts as none. Without one, tiles break into irregular pieces. With one, **Pieces** does nothing. Joints are for standing walls: on a floor leave them empty.

![The Inspector of Breakable Layers with tiles, plaster and brick](../images/layers-settings.jpg)

```csharp
wall.SetActive(false);                                  // set up before it is parted
var layers = wall.AddComponent<Rupture.BreakableLayers>();
layers.layers[^1].material = brick;                     // a component that is added in play has no materials yet
layers.layers[0].joints = Rupture.BrickLayout.RunningBond(1f, 5, 5, 0f);   // whole square tiles of 20 cm
wall.SetActive(true);
foreach (var part in layers.Parts) part.Broken += (p, point) => PlayCrash(point);
layers.Restore();                                       // every layer back whole
```

- For walls, floors and ceilings that stand still: the layers do not move with the wall.
- The layers are cut when the game starts, a second or two for some hundreds of pieces. There is no saved cut for them yet.
- Each layer is one more object to draw and to break. Use it where a player comes close.
- Doors and windows in the mesh stay open in every layer.

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Layers | `tiles, plaster, brick` | Its layers, from the front to the back. |
| Other Side | `off` | The front is the other side of the wall: the first layer goes there. (The arrow in the scene view stands on the front.) |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `Parts` | `IReadOnlyList<BreakableObject>` | Its layers as they stand in the scene, from the front to the back. Empty until the game starts. |
| `IsReady` | `bool` | Whether every layer is cut, so that a blow breaks it with no pause. |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `Restore()` | `void` | Puts every layer back whole. |

[Back to the manual](../index.md)
