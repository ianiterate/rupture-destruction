# Rupture Dust

Dust for everything that breaks: put one in the scene and every break Rupture reports puffs dust where it happens, more the more broke, with a shower of chips, and every blast a larger cloud. With no particle system given it makes a pale one of its own; give it yours to set the look. It listens to `RuptureEvents`, so it needs no wiring to the things that break.

**Add it:** GameObject > Rupture > Dust, once in a scene. It listens to Rupture's events and puffs dust at
every break and blast with no further set-up. Its own shader is one plain pass, so it draws the same under
the Built-in, Universal and High Definition pipelines. Give it your own particle system for another look.

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Particles |  | The particle system that is told to emit at each break (its own emission can be off). Empty: a pale dust is made. |
| Colour | `(0.82, 0.79, 0.74, 0.55)` | The dust's colour when it is made here. |
| Per Cubic Metre | `60` | Particles for each cubic metre that breaks. |
| Most Per Break | `60` | The most particles one break gives off. |
| Per Blast | `80` | Particles a blast gives off. |
| None Below | `0.001` | Breaks smaller than this (m3) give off no dust. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `Emitted` | `int` | How many particles it has given off. |

[Back to the manual](../index.md)
