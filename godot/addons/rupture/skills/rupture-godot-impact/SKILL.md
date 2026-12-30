---
name: rupture-godot-impact
description: Say what a destruction change will cost a Godot game before making it, with Rupture's forecast of frame time, stutter, memory, file size and bake time. Use whenever someone asks to add breakable or collapsing buildings (one or many), smaller or more pieces, another fracture pattern, or more things breaking at once, and for questions such as "can my game handle ten of these", "what does this cost", "how many can fall at once" or "will this run at 60 fps". Read it before changing PieceMass, MaxPieces, a pattern or the number of buildings.
---

# Say the impact first

A person who asks for "ten buildings with small pieces" is also asking for whatever that costs. Tell them, in their terms, before you build it. The forecast needs no bake and
changes nothing in the scene.

## The order of work

1. **Forecast** the plan as asked, and the scene as it is now if it has buildings already.
2. **Tell the person** what it means: does it keep the frame rate, how big is the worst stutter, how many can fall at once, how much memory. Use the words of the verdict,
   not a table of numbers.
3. If the verdict is `Stutters` or `TooHeavy`, **offer the change that helps most** (`advice`, best first) and forecast that too. Let them choose. Do not quietly build something
   smaller than they asked for.
4. If it is `Smooth` or `Fits`, say so in a sentence and carry on.
5. After the work, **measure** and say how close the forecast was.

## The call

From the command line, on a building that is in a scene, baked or not:

```bash
godot --headless --path . res://addons/rupture/command/command.tscn -- forecast res://level.tscn House copies=10 falling=3 piece_mass=100 pattern=slabs target_fps=60
```

From GDScript (in the editor or in a run from it):

```gdscript
var cost: Dictionary = house.ForecastImpact({"copies": 10, "falling": 3, "piece_mass": 100.0})
print(cost.summary)
```

| In the plan | What it is |
| --- | --- |
| `copies` | how many stand in the level |
| `falling` | how many come down at the same time |
| `designs` | how many different buildings they are (1) |
| `piece_mass`, `max_pieces`, `pattern` | what if it were cut like that; left out: as it is set |
| `max_bodies` | what if the limit on moving parts were that |
| `target_fps` | the frame rate to keep (60) |
| `game_ms` | what a frame of the game takes without any breaking, if you know it; left out: half the frame is kept for the game |
| `machine` | how many times slower than an Apple M5 Pro the target computer is |

The answer has `summary`, `verdict`, `advice`, `most_at_once`, `frame_ms`, `slow_frame_ms`, `worst_frame_ms`, `standing_ms`, `room_ms`, `memory_mb`, `disk_mb`, `bake_seconds`, `pieces`, `mass` and
`beyond`. Times are added on top of the game's own frame.

No building yet? Make a stand-in of the right size, forecast that and throw it away: `RuptureSamples.Tower(storeys, bays_wide, bays_deep)` in C# for a concrete frame,
`RuptureSamples.Building(storeys)` for a small house.

The person can do the same with the **Rupture Impact** tab beside the Inspector; a building's inspector shows it in a line.

## What to ask, and what to assume

- **How many fall at once** matters more than how many stand there. If the person did not say, forecast one and all of them, and say both.
- **The frame rate and the computer.** Assume 60 frames a second. The forecast was measured on a fast desktop; for a slower one set `machine` (2: half as fast) and say that you did.

## What drives the cost

| Change | Frame time | Worst frame | Memory and file |
| --- | --- | --- | --- |
| More buildings that only stand there | almost none | none | almost none for copies of one bake, all of it for each new design |
| More buildings falling at once | the most | the most | little |
| Taller or heavier buildings | a lot | a lot | in proportion |
| Smaller pieces | little | more | a lot |
| Another pattern | some | some | up to double |

## Saying it well

> Ten of these towers will run fine while they stand. If three fall together, the slowest frames grow by about 20 ms, so at 60 fps you would see a short stutter. One at a
> time stays nearly smooth. With heavier pieces three would fit. Which do you want?

Give the numbers as rough ones ("about"): a forecast can be two to three times off, more often too high than too low. Never present one as something you measured. If `beyond` is true the plan is bigger than anything that was
measured: the numbers then only show the direction.

## Measure afterwards

```bash
godot --path . res://addons/rupture/bench/bench.tscn -- --buildings 1,4 --template res://house.tscn --report trial.txt --quit
```

`--template` is a scene whose root is the RuptureBuilding or RuptureObject; without it a sample tower or a block is used. `--objects 1,10,100` for single objects. It writes a report and a `.csv`,
and compares with the run before it (`--compare other.csv`). `--marks 500` puts bullet marks on what falls, `--strikes 15` lets it lie still first and strikes the rubble with so many balls, `--with strain=true,safety=1.3` gives the buildings settings for this run only, so that you can
measure what a setting costs. Other programs make a run slower and never faster, so take the quickest of three. For the person: **Rupture > Benchmark Selected**. For numbers to rely on, do it in an exported game on the
computer the game is for.
