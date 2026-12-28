# Blast Options

What a blast may be told beyond where and how strong (see `RuptureBlast.At` and `RuptureBomb`). Every field's default is the plain blast.

Not a component: the options of a [Rupture Bomb](RuptureBomb.md), and the last argument of
`RuptureBlast.At(point, energy, options)`.

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Radius | `0` | How far it reaches, m. 0: worked out from its energy (see `RuptureBlast.RadiusFor`). |
| Falloff | `Quick` | How it weakens with distance. |
| Shielded By | `0` | Things on these layers shield what is behind them: a breakable or a loose body with one of them between it and the centre is left alone. Nothing: the blast goes through walls. |
| Affects | `Everything` | Only things on these layers are broken or thrown. |
| Tag | `""` | Only things with this tag are broken or thrown. Empty: any. |
| Chaos | `0` | How much of its push on loose bodies is random in direction, 0 to 1. |

[Back to the manual](../index.md)
