---
name: rupture-unity-impact
description: Say what a destruction change will cost a Unity game before making it, with Rupture's forecast of frame time, stutter, memory, file size and bake time. Use whenever someone asks to add breakable or collapsing buildings (one or many), smaller or more pieces, another fracture pattern, or more things breaking at once, and for questions such as "can my game handle ten of these", "what does this cost", "how many can fall at once" or "will this run at 60 fps". Read it before changing pieceMass, maxPieces, a pattern or the number of buildings.
---

# Say the impact first

A person who asks for "ten buildings with small pieces" is also asking for whatever that costs. Tell them, in
their terms, before you build it. The forecast needs no bake and changes nothing in the scene.

## The order of work

1. **Forecast** the plan as asked, and the scene as it is now if it has buildings already.
2. **Tell the person** what it means: does it keep the frame rate, how big is the worst stutter, how many can
   fall at once, how much memory. Use the words of the verdict, not a table of numbers.
3. If the verdict is `Stutters` or `TooHeavy`, **offer the change that helps most** (`Advice`, best first) and forecast
   that too. Let them choose. Do not quietly build something smaller than they asked for.
4. If it is `Smooth` or `Fits`, say so in a sentence and carry on.
5. After the work, **measure** and say how close the forecast was.

## The call

Editor code only. In an open Editor run it as a script; with no Editor open, in batch mode.

```csharp
using Rupture;
using Rupture.Editor;

var plan = new ImpactPlan
{
    building = building,                  // a BreakableBuilding in the scene, baked or not
    copies = 10,                          // how many stand in the level
    falling = 3,                          // how many come down at the same time
    designs = 1,                          // how many different buildings they are
    pieceMass = 100f,                     // what if: smaller pieces (0: as it is set)
    maxPieces = 150,
    pattern = FracturePattern.Slabs,      // what if: another pattern (null: as it is set)
    targetFps = 60f,
    gameMs = 9f,                          // a frame of the game without breaking, if you know it
};
ImpactReport after = RuptureImpact.Forecast(plan);
ImpactReport before = RuptureImpact.Forecast(building, copies: 1, falling: 1);
Debug.Log(after.Summary);
Debug.Log(RuptureImpact.Compare(before, after));
```

No building yet? Make a stand-in of the right size and forecast that: `SampleTower.Create(position, storeys, baysWide,
baysDeep)` for a frame of concrete, `SampleBuilding.Create(position, storeys)` for a brick house. Delete it after.

`ImpactReport` has `Verdict`, `FrameMs`, `SlowFrameMs`, `WorstFrameMs`, `StandingMs`, `RoomMs`, `MostAtOnce`, `MostMoving`, `OneThreadStepMs`, `MemoryMb`,
`DiskMb`, `BakeSeconds`, `Pieces`, `Advice` and `Summary`. Times are added on top of the game's own frame.

## What to ask, and what to assume

- **How many fall at once** matters more than how many stand there. If the person did not say, forecast one and all of
  them, and say both.
- **The frame rate and the machine.** Assume 60 frames a second. The forecast was measured on a fast desktop (Apple M5 Pro).
  Ask what the game is for; for a slower machine set `machine` (2: half as fast) and say that you did.
- **The game's own frame.** Read it from the Profiler or a build. If you do not know it, leave `gameMs` alone: half the
  frame is then kept for the game.

## What drives the cost

| Change | Frame time | Worst frame | Memory and file |
| --- | --- | --- | --- |
| More buildings that only stand there | almost none | none | almost none for copies of one bake, all of it for each new design |
| More buildings falling at once | the most | the most | little |
| Taller or heavier buildings | a lot | a lot | in proportion |
| Smaller pieces | little | more | a lot |
| Another pattern | some | some | up to double |

**A web build runs its physics on one thread.** `OneThreadStepMs` says what a full limit of moving parts (`MostMoving`) costs in one
physics step there. Say it when the game is for the web. `maxBodies` in the plan tries another limit; it is set for real on
the `RuptureManager`. WebAssembly is slower than the same machine's own code, so set `machine` from a benchmark of the web build.

## Saying it well

> Ten of these towers with 75 kg pieces will run fine while they stand. If three fall together, an average frame grows by
> about 5 ms and the slowest by about 23 ms, so at 60 fps you would see a short stutter. They take about 1.1 GB of memory.
> With the usual 300 kg pieces that is about 460 MB and the slowest frame grows by about 16 ms. One at a time stays
> nearly smooth. Which do you want?

Give the numbers as rough ones ("about"): a forecast is usually within a quarter, now and then half off, and an Editor is slower than a build. Never
present a forecast as something you measured.

If `Beyond` is true the plan is bigger than anything that was measured: say that the numbers only show the direction.

## Measure afterwards

- **Window > Rupture > Impact**, Measure for real, brings that many down in an empty scene. From code in Play mode:
  `RuptureBenchmark.Run(building)` with `buildingCounts`, `standBy` (more that stay up), `marks` (bullet marks on each that
  falls) and `strikes` (heavy balls on the rubble once it lies) set, then read `Results` when `Finished` is raised.
- Before and after a change of yours: measure twice, name the first run's `.csv` in `compareWith`, and look at `IsSlower`. The game must do the same
  work in both (the same `checksum`). Other programs make a run slower and never faster, so take the quickest of three.
- For numbers to rely on, do it in a release build on the machine the game is for (`Documentation~/performance.md`).
- `RuptureImpact.MachineFrom(csv, structure)` reads such a report and says how many times slower that machine is; set
  `RuptureImpact.MachineFactor` to it and every later forecast is for that machine.
