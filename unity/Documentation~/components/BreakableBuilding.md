# Breakable Building

Makes a building breakable. Put it on the root of a building made of solid pieces (every wall panel, column, slab and pane its own closed mesh), press <b>Bake</b> in its inspector, and press Play: the building now stands by its joints, breaks where it is struck and falls where it loses its support.

The bake pre-cuts every piece, finds which pieces touch and which stand on the ground, and adds a `BakedBuilding` that plays the result. In Play mode the pieces it was baked from are hidden and the baked building is drawn in their place; in the Editor you keep editing your own pieces and bake again when you change them.



Everything has a default: pieces are concrete unless they or this component name a `RuptureMaterial`. Put a `BreakableElement` on a piece to give it its own material, make it part of the foundation, keep it whole, or leave it out.

![A building coming down](../images/collapse.jpg)

**Add it:** Add Component > Rupture > Breakable Building, on the root object of a building made of mesh
objects (walls, slabs, columns, panes). Or GameObject > Rupture > Sample Building. Demo scenes: `Rupture Demo`,
`3 Collapse`.

Then press **Bake** in its Inspector. The bake cuts every piece into the parts it can break into and saves
the result next to the scene; a [Baked Building](BakedBuilding.md) is added to play it. Bake again after
changing the pieces: the Inspector says when the bake is out of date. A building never baked is baked as
Play starts.

While it is selected the scene view outlines each piece in its material's colour, with the joints between
pieces in green, where it stands on the ground in orange, and any piece nothing holds up in red.

Panes are cut finer than the walls round them: **Glass Pieces** says into how many. A shot then takes out part of a
pane, and the rest stays in its frame, cracked. In a building baked so the glass carries nothing of what is above it.
It is 20 when you add the component by hand. Buildings a script makes, and those from before this setting, have 0 and break
their panes as they did, until you set it and bake again.

To set one piece apart (another material, a foundation, kept whole, left out), put a
[Breakable Piece](BreakableElement.md) on it. What only sits on the building (tiles, icing, a sign) gets a
[Breakable Decoration](BreakableDecoration.md).

```csharp
var baked = Rupture.Editor.BreakableBuildingBaker.Bake(building);   // the Bake button, from an editor script
```

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Material |  | What the pieces are made of, unless a BreakableElement says otherwise. Empty: concrete. |
| Inside |  | Drawn on the faces breaking opens, unless a BreakableElement says otherwise. Empty: a piece's second material if its mesh has one, else the package's Broken Inside (glass keeps its own). |
| Keep Surface | `off` | The parts' outside keeps the look of its mesh: its normals (a round column stays round), UVs and vertex colours. Off: flat faces with the texture laid on in metres. The broken faces are the same either way. Parts with vertex colours are drawn one by one, not merged. |
| **Bake** |  |  |
| Piece Mass | `220` | Pieces are cut into parts about this heavy, kg. |
| Max Pieces | `48` | The most parts one piece is cut into, however heavy it is. |
| Glass Pieces | `0` | A pane of glass is cut into at least this many parts, however light it is, so that a shot takes out part of it and the rest stays in its frame, cracked. 0: by its weight, as anything else: most windows then go as a whole. |
| Section Height | `9` | Storeys are grouped into sections about this tall, m; a whole section is drawn as one mesh. |
| Contact Gap | `0.02` | Pieces closer than this (m) count as touching, and are joined. |
| Ground Height | `0.05` | Pieces whose bottom is within this height (m) of the building's lowest point stand on the ground. |
| Baked |  | The baked building (made by Bake). Bake again after changing the pieces. |
| Baked From |  | The objects the last bake took its pieces from: hidden in Play mode, where the baked building stands in for them. |
| Baked Fingerprint | `""` | A fingerprint of the pieces and bake settings the last bake was made from, so the Inspector can say when the bake is out of date. Empty: baked before this was kept. |

[Back to the manual](../index.md)
