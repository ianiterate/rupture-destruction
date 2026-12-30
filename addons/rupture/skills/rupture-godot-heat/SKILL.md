---
name: rupture-godot-heat
description: Heat and melting with Rupture in Godot. Covers RuptureFlame and RuptureFlame.At for flames, furnaces, thermite and hot lasers, RuptureMeltable for a mesh that sags, bends and melts, steel columns and beams of a building that glow, bow and give way when heated, and the temperatures at which a matter softens, fails and melts. Use when asked for fire damage, burning, melting, softening, red-hot metal, bending steel, a heat ray, or a building weakened by fire.
---

# Heat

Heat takes strength away. Rupture does that part: what gets hot weakens by its matter, bends, gives way or melts. Flames, smoke, sound and how a fire spreads are the
game's own.

## Heat something

A `RuptureFlame` (Node3D with the script): `temperature` in degrees C, `radius` in m (full to half way, nothing at the edge), `range` more than 0 makes it a beam along its
forward axis (-Z) that heats what it meets. `Enabled = false` puts it out. A game's own flame or laser calls this every physics step instead:

```gdscript
RuptureFlame.At(hit.position, 0.6, 2500.0, delta)    # m, degrees C, seconds
```

It reaches every building, object and meltable in range by itself. Walls between do not shield.

| Target | Cold to soft | Too hot |
| --- | --- | --- |
| `RuptureBuilding` | The hot parts carry less, and with `strain` on leave load to their neighbours. Steel bows. All glow. | A part gives way when it cannot carry its load, or at the temperature at which its matter fails. |
| `RuptureObject` | `BreakEnergy` drops with `StrengthLeft`. | It breaks by itself. |
| `RuptureMeltable` | It sags and bends under its weight and what lies on it. | It melts from the hot side in, runs down, pools and sets as it cools. |

A building needs no set-up and no new bake. Turn `strain` (and `bending`) on for a collapse that starts at the fire; without it a whole storey goes at once.

## Make a mesh melt

A `RuptureMeltable` over a MeshInstance3D, or under a `RuptureObject` (it then also breaks in the shape it was bent to):

- `Matter`: steel for metal. The mesh must be closed; any triangle count will do.
- `held_by`: 0 what it touches, 1 its base, 2 both ends, 3 one end. With 0 a beam must rest on or in its supports; use 2 or 3 when it touches nothing.
- `detail` (16): how finely it bends. `drops` (2500): how finely what melts runs. `glow`, `glow_light`: 0 for none. `load`: kg it carries besides itself.
- What stands by itself (a column, a ball) does not sag: it stands until its foot has melted away. A beam over a gap or a bracket sags.
- Heat it from one side to see it eaten away and topple towards the heat: a flame beside it that reaches about half way round it, some 800 degrees over the melting point.
  A flame round all of it melts it down where it stands.
- Read `Melted` (the share that has run off), `Hottest`, `Strength`, `IsBent`; signal `Softened`.
- Do not put it on parts of a building: those bow by themselves when they are steel.
- `Restore()` makes it straight and cold. Put the flames out first.

## Temperatures

| Matter | Softens | Fails | Melts | Takes on heat in |
| --- | --- | --- | --- | --- |
| steel | 400 | 900 | 1400 | 4 s |
| concrete | 300 | 1000 | 1500 | 20 s |
| brick | 500 | 1200 | 1600 | 25 s |
| glass | 500 | 700 | 1000 | 5 s |
| timber | 200 | 350 | never | 8 s |

On a `RuptureMatter`: `softens_at`, `fails_at`, `melts_at`, `heat_time`; 0 means the usual for how it breaks. These are round numbers for a game, and heating is many times
quicker than in a real fire: never use them to judge a real building.

What a thing comes to is below the flame's temperature, because it cools meanwhile (`cool_time`). To make a fire bring a building down sooner, raise the flame's `speed` or
`temperature` before touching the matter.

## Cost and limits

- A meltable is worked out beside the main thread while it is warm, a few ms a step. A few melting at once are fine, dozens are not: lower `drops`. Cold ones cost nothing.
- Heat does not go from one thing to another, a character with a skeleton does not melt, and a recording does not show bending or glow.

## Check

Tell the person to select the flame before playing: its inspector lists what it reaches with the seconds until each softens and gives way, and **Preview heat** shows it in the
3D view. In play read `StandingShare` or `Melted` after that time.
