# Breakable Decoration

Marks meshes of a `BreakableBuilding`, or below a `BreakableObject`, as decoration: roof tiles, icing, a gutter, a sign. They are drawn and nothing else: no weight, no joints, no collider, so what they sit on stands and falls as it would without them. They are given to the pieces they sit on, and each piece takes its own share with it when it breaks off. Put it on the mesh, or on a parent to mark every mesh below it.

**Add it:** Add Component > Rupture > Breakable Decoration, on a mesh object inside a
[Breakable Building](BreakableBuilding.md), or on a parent to mark every mesh below it. Then bake the building.
Or on a child of a [Breakable Object](BreakableObject.md): there is nothing to bake there.

Each decoration must be a mesh object of its own, not extra materials on the wall's mesh: the wall is cut as a
solid, the decoration is only drawn. It goes with the piece it is a child of, or, if it is a child of none,
with the nearest one. So a roof's tiles can sit together in one object beside the roof.

- It may have any number of materials, and need not be a closed mesh. Vertex colours are kept, second
  texture coordinates are not.
- While the building stands whole it is part of the same mesh as the walls. Once a wall cracks, every piece
  draws its own share: standing, falling, settled and merged into the rubble.
- When a piece crumbles to visual debris, a third of its chips take the decoration's material.
- **Pull apart** in the building's Inspector shows which piece each part goes with.

```csharp
var tiles = roofTiles.AddComponent<BreakableDecoration>();
tiles.wholeBelow = 0.5f;                               // shorter parts go whole, longer ones are divided
Rupture.Editor.BreakableBuildingBaker.Bake(building);  // from an editor script
```

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Whole Below | `0.5` | A part no longer than this (m) goes whole with the piece nearest to it: a tile, a sweet. A longer one (a gutter, a line of icing) is divided where the pieces are. |

[Back to the manual](../index.md)
