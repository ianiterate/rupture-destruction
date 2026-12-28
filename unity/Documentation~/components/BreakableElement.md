# Breakable Piece

Optional, on one piece of a `BreakableBuilding`: what it is made of and how the bake treats it. Pieces without one take the building's settings.

**Add it:** Add Component > Rupture > Breakable Piece, on one mesh object inside a
[Breakable Building](BreakableBuilding.md). Only needed where a piece differs from the building's own
settings. Bake the building again after changing it. For what only sits on a piece, use a
[Breakable Decoration](BreakableDecoration.md).

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Material |  | What this piece is made of. Empty: the building's material. |
| Inside |  | Drawn on the faces breaking opens. Empty: the building's inside material. |
| Foundation | `off` | Part of the foundation: it never falls for want of support, only when it is struck. |
| Cut | `Auto` | How the piece is cut. Auto: kept whole if its material bends (ductile), else cut into parts. |
| Pieces | `0` | Parts to cut it into (0: by its weight and the building's part mass). |
| Ignore | `off` | Leave this object out of the building (a light, a trigger): it stays as it is when the building breaks. For tiles or signs that break along, use a Breakable Decoration. |

[Back to the manual](../index.md)
