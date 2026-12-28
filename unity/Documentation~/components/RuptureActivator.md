# Rupture Activator

A ball that sets off whatever breakable thing it reaches: move it through a scene (by hand, by animation, along a path) and breakable objects in it break, pieces that hold together come loose, and baked buildings lose the pieces inside it. For scripted destruction with no striker: a crack running up a wall, a monster's path, a timed demolition. A game's own breakable is set off through `IRuptureActivatorTarget`.

**Add it:** GameObject > Rupture > Activator. Animate it or move it from a script through the things that
should break as it passes: destruction on a path, with no striker and no force.

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Radius | `1` | How far it reaches, m. |
| Energy | `1e5` | The energy it strikes breakable objects with each time, J. Enough to break them: an object needs its Break Energy. |
| Push |  | What it frees is thrown with this velocity, in the activator's own space (Z is its forward). |
| Delay | `0` | The time before it starts working, seconds. |
| Every | `0.1` | How often it works, seconds. |
| Affects | `Everything` | Only things on these layers are set off. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `Freed` | `float` | The mass it has freed so far, kg. |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `Work()` | `float` | Set off what it reaches, now (it does this by itself every `every` seconds while enabled). Returns: the mass freed, kg. |

[Back to the manual](../index.md)
