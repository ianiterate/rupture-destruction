# Rupture Wind

Wind in a box: loose bodies inside it are pushed along the box's forward (Z) axis, with gusts. Put it over a place where rubble should drift, scale it to size and turn it to face where the wind blows. Dust and small debris go with it. Standing structure is not moved: only bodies that are loose.

**Add it:** GameObject > Rupture > Wind. It moves only what is loose (pieces that have broken off, props, dust and small debris), so
it does nothing to a building or object that is still whole.

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Size | `(10, 6, 10)` | The box's size, in this object's own space. |
| Strength | `6` | How hard it pushes: the speed it would give a body in one second, m/s2. Light and heavy bodies speed up alike. |
| Gusts | `0.5` | How much the push varies from place to place and moment to moment, 0 to 1. |
| Gust Size | `4` | How large a gust is, m. |
| Gust Speed | `0.6` | How fast the gusts change. |
| Heaviest | `0` | Bodies heavier than this are left alone, kg. 0: none are. |
| Affects | `Everything` | Only bodies on these layers are pushed. |
| Moves Dust | `on` | Whether dust, chips and small debris are moved too (RuptureDust, RuptureDebris). |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `Pushing` | `int` | How many bodies it pushed in the last physics step. |

[Back to the manual](../index.md)
