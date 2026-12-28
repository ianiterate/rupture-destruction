# Rupture Heater

A flame, a furnace or a hot laser: whatever it reaches gets hot, and what gets hot loses strength, bends and in the end melts or gives way. Put it where it burns, or give it a `range` and it heats what stands in front of it. Switch the component off to put it out.

**Add it:** GameObject > Rupture > Heater, and put it where it burns. Demo scene: `16 Heat`. With a **Range** it is a
hot laser: it heats the first thing its blue axis meets.

What gets hot loses strength as its [Rupture Material](RuptureMaterial.md) says:

- a [Baked Building](BakedBuilding.md)'s hot parts carry less, steel columns and beams bow and glow, and what cannot
  carry its load any more gives way. No set-up and no new bake;
- a [Breakable Object](BreakableObject.md) breaks more easily, and by itself once none of its strength is left;
- a [Meltable Object](MeltableObject.md) sags, bends and melts.

**Before Play** its Inspector lists what it reaches and after how many seconds each softens and gives way, and
**Preview heat** shows it in the Scene view after as many seconds as you set. (For a building the colours say how much
strength each part has left; which part goes first also depends on its load, which Play shows.)

```csharp
heater.enabled = false;                                                  // put it out
Rupture.RuptureHeat.At(point, 0.6f, 2500f, Time.fixedDeltaTime);         // the same from code, each physics step
```

Flames, smoke and how a fire spreads are your own. Walls do not shield what is behind them.

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Temperature | `1200` | How hot it is, degrees C. Steel softens from 400, has nothing left at 900 and melts from 1400. |
| Radius | `1.5` | How far it reaches, m: all of its heat to half way, nothing at the edge. |
| Range | `0` | 0: it burns where it is. More: a beam along its forward (blue) axis that heats the first thing it meets within this many metres. |
| Speed | `1` | How many times quicker than usual things get hot in it. |
| Stopped By | `Everything` | With Range: what stops the beam. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `Heating` | `bool` | Whether it reached anything in the last physics step. |
| `Point` | `Vector3` | The middle of its heat, world space: where it is, or where its beam ends. |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `FindPoint(out Vector3 at)` | `bool` | Where its heat is now: where it stands, or what its beam meets. False when the beam meets nothing. Returns: whether it heats anything there. |

[Back to the manual](../index.md)
