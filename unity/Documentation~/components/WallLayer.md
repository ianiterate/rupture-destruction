# Wall Layer

One layer of a wall with `BreakableLayers`: tiles, plaster, brick.

One line in the list of a [Breakable Layers](BreakableLayers.md).

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Name | `"Layer"` | What it is called, in the scene and here. |
| Material |  | What it is made of: how heavy and tough it is, and how it breaks. Empty: as concrete. |
| Thickness | `0.02` | How thick it is, m. 0: all that the other layers leave of the wall. One layer is that: the one that carries the others. |
| Surface |  | What it is drawn in, its texture laid in metres. Empty: the wall's own look, as the wall wears it. |
| Inside |  | What its broken faces are drawn in. Empty: as its surface. |
| Pieces | `200` | How many pieces it breaks into. |
| Toughness | `1` | How many times its material's own breaking energy it takes. Below 1 it breaks more easily. |
| Joints |  | Where its joints are: how large its bricks or tiles are and how they are laid. Empty: a layer of brick breaks along the joints of a plain running bond, bricks of 20 x 7 cm, and any other in the pattern of its material. |

[Back to the manual](../index.md)
