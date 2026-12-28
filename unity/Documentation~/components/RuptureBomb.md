# Rupture Bomb

A bomb: put it where the blast should be and call `Explode` (or tick Explode At Start). It goes off after its delay, breaking every breakable its blast reaches and throwing loose bodies outward, with the options chosen here: shielding walls, falloff, layers and tag. The same as `RuptureBlast.At`, as a component with a gizmo.

![A bomb among four columns, one of them behind a wall](../images/bomb.jpg)

**Add it:** GameObject > Rupture > Bomb. Demo scene: `5 Bomb`.

The sphere in the scene view is how far the blast reaches. In the picture the wall is on a layer the bomb
is **Shielded By**, so the column behind it stays whole. Its options are a [Blast Options](BlastOptions.md).

```csharp
bomb.Explode();                                                    // after its Delay
Rupture.RuptureBlast.At(point, 3e6f);                              // the same from code, with no component
Rupture.RuptureBlast.At(point, 3e6f, new Rupture.BlastOptions { radius = 6f, shieldedBy = walls });
```

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Energy | `2e6` | The blast's energy, J: a hand grenade is about 0.5 MJ, a rocket a few MJ, a demolition charge tens of MJ. |
| Delay | `0` | The time between Explode and the blast, seconds. It is counted in physics steps, so the blast comes in the same step whatever the frame rate. |
| Explode At Start | `off` | Explode as the scene starts (after the delay). |
| Remove After | `off` | Remove this object once it has gone off. |
| Options |  | Radius, falloff, shielding and filters. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `Radius` | `float` | How far its blast reaches, m. |
| `Burning` | `bool` | Whether its fuse burns: it has been set off, and its `delay` is not over yet. |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `Explode()` | `void` | Set it off: the blast comes after `delay`. While its fuse burns already, nothing happens. Switching the component off puts the fuse out; one that is lit while the component is off burns from when it is switched on. |

## Events

| Event | Type | When it is raised |
| --- | --- | --- |
| `Exploded` | `System.Action<RuptureBomb, float>` | Raised when it goes off: the bomb, and the mass it broke free, kg. |

[Back to the manual](../index.md)
