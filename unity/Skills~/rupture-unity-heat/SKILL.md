---
name: rupture-unity-heat
description: Heat and melting with Rupture in Unity. Covers Rupture Heater and RuptureHeat.At for flames, furnaces, thermite and hot lasers, Meltable Object for a mesh that sags, bends and melts, steel columns and beams of a baked building that glow, bow and give way when heated, the temperatures at which a Rupture Material softens, fails and melts, and the preview before Play. Use when asked for fire damage, burning, melting, softening, red-hot metal, malleable or bending steel, a heat ray, or a building weakened by fire.
---

# Heat

Heat takes strength away. Rupture does that part: what gets hot weakens by its material, bends, gives way or
melts. Flames, smoke, sound and how a fire spreads are the game's own. Nothing changes in a scene that heats
nothing.

## Heat something

```csharp
var heater = new GameObject("Fire").AddComponent<Rupture.RuptureHeater>();
heater.transform.position = column.position;
heater.temperature = 1100f;     // degrees C
heater.radius = 3f;             // m: full to half way, nothing at the edge
heater.range = 0f;              // more than 0: a beam along its forward axis (a laser), heating what it meets
```

Disable the component to put it out. A game's own flame or laser calls this every physics step instead:

```csharp
Rupture.RuptureHeat.At(hit.point, radius: 0.6f, temperature: 2500f, seconds: Time.fixedDeltaTime);
```

It reaches every `BakedBuilding`, `BreakableObject` and `MeltableObject` in range by itself. Walls in between
do not shield.

## What each thing does when it is hot

| Target | Cold to soft | Too hot |
| --- | --- | --- |
| `BakedBuilding` | The hot parts carry less, and with `strain` on leave load to their neighbours. Steel columns and beams bow. All glow. | A part gives way when it cannot carry its load, or at the material's fail temperature. |
| `BreakableObject` | `BreakEnergy` drops with `StrengthLeft`. | It breaks by itself. |
| `MeltableObject` | It sags and bends under its weight and what lies on it. | It melts from the hot side in. The melt runs down, pools on the floor and sets as it cools. |

`BakedBuilding` needs no set-up. Use `strain` (and `bending`) for a collapse that starts at the fire; without
it a whole storey goes at once. Baking again is not needed for heat.

## Make a mesh melt

```csharp
var soft = beam.AddComponent<Rupture.MeltableObject>();
soft.material = steel;                              // empty: the BreakableObject's beside it, or steel
soft.heldBy = Rupture.MeltHold.WhatItTouches;       // or Base, Ends, OneEnd
soft.detail = 16;                                   // cells along its longest side: how finely it bends
soft.drops = 2500;                                  // how finely what melts runs, for the whole of it
soft.glowLight = 1f;                                // the light its glow throws round it, 0 for none
```

- The mesh must be readable, closed and not Batching Static. Any triangle count will do: it is cut finer by itself.
- `heldBy` decides what it hangs from. `WhatItTouches` looks at the static colliders it touches when it first gets
  hot: a beam must rest on or in its supports. Use `Ends` or `OneEnd` when it touches nothing.
- What stands by itself (a column, a ball, a crate) does not sag under its own weight: it stands until its foot has
  melted away. A beam over a gap or a bracket sags from the fail temperature on.
- Heat it from one side to see it eaten away and topple towards the heat: a heater beside it that reaches about half
  way round it, some 800 degrees over the melting point. A heater round all of it melts it down where it stands.
- `Melted` is the share that has run off, 0 to 1. What has set can be stood on.
- `load` adds weight in kg it carries; bodies lying on it press by themselves.
- Put a `BreakableObject` beside it and it breaks in the shape it was bent to.
- Do not put it on pieces of a `BreakableBuilding`: those bow by themselves when they are steel.
- `Restore()` and `MeltableObject.RestoreAll()` make it straight and cold again. `BakedBuilding.RestoreAll()` and
  `BreakableObject.Restore()` cool theirs. They do not switch the heaters off: do that first.

## Temperatures

On the `RuptureMaterial`: `softensAt`, `failsAt`, `meltsAt` (degrees C) and `heatTime` (seconds to take on two
thirds of the heat). 0 means the usual for how it breaks:

| Material | Softens | Fails | Melts | Heat time |
| --- | --- | --- | --- | --- |
| Steel (Ductile) | 400 | 900 | 1400 | 4 s |
| Concrete (Brittle) | 300 | 1000 | 1500 | 20 s |
| Brick (Masonry) | 500 | 1200 | 1600 | 25 s |
| Glass | 500 | 700 | 1000 | 5 s |
| Timber (Fibrous) | 200 | 350 | never | 8 s |

These are round numbers for a game, not a fire code, and heating is many times quicker than in a real fire. Do
not use them to judge a real building.

What a thing comes to is below the heater's temperature, because it cools meanwhile (`coolTime`). Ask for the
real answer before choosing one:

```csharp
var limits = steel.Heat;
float soft = limits.TimeTo(limits.softens, heat: 1100f, coolTime: building.coolTime);   // seconds, or Infinity
float then = limits.After(heat: 1100f, time: 10f, coolTime: building.coolTime);         // degrees after 10 s
```

To make a fire bring a building down sooner, raise `heater.speed` or the temperature before touching the material.

## Read it

`TemperatureAt(point)` and `Hottest` on buildings and meltables, `Temperature` and `StrengthLeft` on a
`BreakableObject`, `Strength`, `IsBent` and `Melted` on a meltable, the `Softened` event, and `BakedBuilding.Strained` for
creaks before a part goes. A game's own things react by implementing `IRuptureHeatTarget` and calling
`RuptureHeat.Register(this)` in `OnEnable`, `Unregister` in `OnDisable`.

## Cost and limits

- A meltable is worked out on a worker thread while it is warm: about 3 ms a physics step, up to 10 ms once a third of
  it has melted (2500 drops), and half a millisecond on the main thread. A few melting at once are fine, dozens are
  not: lower `drops` for small or far ones. Cold ones cost nothing.
- Its colliders are a row of up to 8 convex blocks: a melted ring has no hole to fly through.
- Heat does not go from one object to another, and a skinned mesh does not melt.
- A recording by Rupture Recorder does not show bending or glow.

## Check

Select the heater before Play. Its Inspector lists what it reaches with the seconds until each softens and gives
way, and **Preview heat** shows it in the Scene view. In Play, read `building.StandingShare` or `meltable.IsBent`
after the time it said. The scene `Samples~/Demo/Scenes/16 Heat.unity` has all of it.
