# Rupture Benchmark

Measures what breaking costs on the machine it runs on. For each number in `counts` it stands that many objects on a stage of its own, breaks them all in the same frame, and records the frame time, the frame rate, the graphics card's time and what the renderer drew over the seconds that follow. The report is shown on screen, logged and written to `ReportPath`, with a .csv beside it.

Every run does the same work: the game's time moves one physics step each frame, a fixed number of frames is measured, and the objects are cut from the same seed, so two runs differ only in how long the work took. Each result carries a `RuptureBenchmarkResult.checksum` of where the pieces ended to prove it. Set `compareWith` to see each number against an earlier run.



Put it in an empty scene and press Play, choose Window > Rupture > Benchmark, or call `Run`. Measure in a built game for numbers to rely on: the Editor adds its own work to every frame. While it runs the frame rate is uncapped and other cameras are switched off; both are put back.

**Run it:** Window > Rupture > Benchmark, which opens an empty scene and presses Play. Or add Component >
Rupture > Rupture Benchmark to an object in an empty scene, in the Editor or as the first scene of a build.
[Performance](../performance.md) says how to read the report and shows the numbers of one machine.

```csharp
var benchmark = RuptureBenchmark.Run(myCrate);      // or Run() for the concrete block
benchmark.Finished += b => Debug.Log(b.Report);     // b.Results holds the numbers
var collapse = RuptureBenchmark.Run(myTower);       // a Baked Building: whole collapses, one for each chunk setting
```

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Template |  | The object that is stood up and broken: a prefab or an object in the scene. Empty: a concrete block of 1 x 2 x 1 m. |
| Counts | `{ 1, 10, 25, 50, 100, 200 }` | How many objects are broken at once, one run for each number, in this order. |
| Pieces | `30` | How many pieces the block breaks into (a template keeps its own number). |
| **Buildings** |  |  |
| Building |  | A baked building to bring down instead of breaking objects: a prefab or one in the scene. Each number in Building Counts is then run once for each entry of Rubble. |
| Building Counts | `{ 1, 4 }` | How many buildings are brought down at once, in this order. |
| Stand By | `0` | How many more copies of the building stand beside them and stay up: what a street of buildings costs while only some of them fall. |
| Marks | `0` | How many bullet marks each building that falls gets before it is measured, spread over its sides: what marks cost. A scene keeps 500 at most, unless a `RuptureMarks` in it says more. |
| Strikes | `0` | How many balls of two tonnes strike the rubble of each building that fell, one every 0.4 s: what it costs to break it again (with `BakedBuilding.rubbleBreaks` on). The rubble is then measured in place of the collapse: standing, it lies still, and after the break the balls come. 0: the collapse is measured. |
| Rubble | `{ new(1, 0), new(1, 1), new(0.5, 1), new(2.5, 1), new(4, 1), new(1, 2), new(1, 4) }` | The chunk sizes and amounts the buildings crumble into, one run for each: how the rubble's look changes what a collapse costs. |
| **Measuring** |  |  |
| Seconds | `5` | How long the frames are measured after each break, seconds of the game's time: one frame for each physics step in it. |
| Spacing | `3` | The distance between two objects on the stage, m. |
| Stop Above | `200` | The larger numbers are skipped once a run's mean frame takes longer than this, ms (0: every number is run). |
| Shadows | `on` | Whether the stage's light casts shadows: every loose piece is then drawn a second time, into the shadow map. |
| Start On Play | `on` | Start measuring as soon as the scene plays. Off: call `Begin`. |
| Quit When Done | `off` | Close the game (or stop Play mode) when the report is written: for a run from a script. |
| Report File | `""` | The file the report is written to. Empty: rupture-benchmark.txt in the game's own data folder, or rupture-benchmark-buildings.txt for buildings. |
| Compare With | `""` | The .csv of an earlier run to compare with. Empty: the one this run is about to replace, if there is one. |
| Tolerance | `0.1` | A time counts as slower or faster than the earlier run's when it differs by more than this share of it. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `Results` | `IReadOnlyList<RuptureBenchmarkResult>` | What each run measured, in the order they ran. |
| `Report` | `string` | The report as text (empty until the runs are done). |
| `Comparison` | `string` | The comparison with the earlier run as text (empty when there was none to compare with). |
| `IsSlower` | `bool` | Whether any time of this run was slower than the earlier run's by more than `tolerance`: for a script that must fail when breaking got slower. |
| `IsRunning` | `bool` | Whether it is measuring now. |
| `ReportPath` | `string` | The file the report is written to. |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `static Run(BreakableObject template = null)` | `RuptureBenchmark` | Measure now, in a scene that is playing: makes a benchmark with the default settings and starts it. Returns: the benchmark, whose `Finished` tells when its `Report` is ready. |
| `static Run(Baked.BakedBuilding building)` | `RuptureBenchmark` | Measure whole collapses now, in a scene that is playing: brings copies of a baked building down, once for each entry of `rubble`. Returns: the benchmark, whose `Finished` tells when its `Report` is ready. |
| `Begin()` | `void` | Start measuring. Does nothing while a measurement is under way. |

## Events

| Event | Type | When it is raised |
| --- | --- | --- |
| `Finished` | `System.Action<RuptureBenchmark>` | Raised when every run is done and the report is written. |

[Back to the manual](../index.md)
