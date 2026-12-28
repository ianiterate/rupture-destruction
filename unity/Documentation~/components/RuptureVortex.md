# Rupture Vortex

A whirlwind: loose bodies inside its column are swung round its upright (Y) axis, drawn in towards it and lifted. Put it where a twister should stand, or move it through rubble. Standing structure is not moved: only bodies that are loose, dust and small debris.

**Add it:** GameObject > Rupture > Vortex. Like the wind, it moves only what is loose.

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Radius | `6` | How wide the column is, m (its radius). |
| Height | `12` | How tall the column is from this object upward, m. |
| Swirl | `10` | How fast it swings bodies round, m/s at the edge of the eye. Negative: the other way. |
| Pull | `8` | How hard it draws bodies in towards its axis, m/s2. |
| Lift | `12` | How hard it lifts, m/s2 (gravity is 9.8). |
| Eye | `1` | The calm middle, m (its radius): inside it bodies are not drawn in further. |
| Heaviest | `0` | Bodies heavier than this are left alone, kg. 0: none are. |
| Affects | `Everything` | Only bodies on these layers are moved. |
| Moves Dust | `on` | Whether dust, chips and small debris are moved too (RuptureDust, RuptureDebris). |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `Holding` | `int` | How many bodies it moved in the last physics step. |

[Back to the manual](../index.md)
