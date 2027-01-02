# What it costs

What breaking costs depends on the computer and on what you break. Rupture says what a change will cost before you make it, and has a benchmark
that measures it, so you can set your limits from numbers and not from a guess. How the Godot version compares with the Unity version is in
[Measurements](measurements.md).

- [Ask before you build](#ask-before-you-build)
- [The benchmark](#the-benchmark)
- [One computer's numbers](#one-computers-numbers)
- [Staying inside a frame](#staying-inside-a-frame)

## Ask before you build

**Rupture Impact**, a tab beside the Inspector, says what buildings will cost before you put them in, baked or not. Select a building, press **Take
Selected**, say how many the level holds and how many come down at once, try smaller pieces or another pattern, and press **Forecast**. It answers
with a verdict (smooth, fits, stutters, too heavy), what the collapse adds to an average and to the slowest frame, how many can fall at once,
memory, file size and bake time, and what to do about it. Nothing in the scene changes until you press **Apply**. A baked building shows the same in
a line of its inspector.

- **Target frame rate** and **frame time now** decide how much room there is. If you do not know what a frame of your game takes, half of it is
  kept for the game.
- **Machine, times slower**: the forecast was measured on an Apple M5 Pro. Set how much slower the computer is that you make the game for. It is
  kept in the project's settings (`rupture/impact/machine_factor`).
- **Measure for Real** brings that many down in a scene of its own.

### From a script

`ForecastImpact` on a building takes a dictionary and gives one back. In the editor, or in a game that is run from it:

```gdscript
var cost: Dictionary = $House.ForecastImpact({"copies": 10, "falling": 3, "piece_mass": 100.0})
print(cost.summary)
```

| In the plan | What it is |
| --- | --- |
| `copies`, `falling`, `designs` | How many stand in the level (1), how many come down at once (1), how many different buildings they are (1). |
| `piece_mass`, `max_pieces`, `pattern` | What if it were cut like that. Left out: as it is set. `pattern` is a name, such as `"slabs"`. |
| `max_bodies` | What if the limit on moving parts were that. |
| `target_fps`, `game_ms`, `machine` | The frame rate to keep (60), what a frame takes without any breaking, how much slower the computer is. |

| In the answer | What it is |
| --- | --- |
| `verdict` | `Smooth`, `Fits`, `Stutters` or `TooHeavy`. |
| `summary`, `advice` | All of it as text; what would help, the best first. |
| `frame_ms`, `slow_frame_ms`, `worst_frame_ms` | What the collapse adds to the average frame, to the slowest one in a hundred, and to the slowest of all. |
| `standing_ms`, `room_ms` | What they cost while they only stand there; how much a frame may still take. |
| `most_at_once` | How many can fall at once and still fit. |
| `memory_mb`, `disk_mb`, `bake_seconds` | Memory, the size of the baked files, how long baking takes. |
| `pieces`, `mass` | Of one building; mass in kg. |
| `beyond` | True: the plan is bigger than anything that was measured, so the numbers only show the direction. |

From a command line, for a build script or an AI agent:

```bash
godot --headless --path . res://addons/rupture/command/command.tscn -- forecast res://level.tscn House copies=10 falling=3 piece_mass=100
```

### How far to trust it

It is fitted to 60 collapses of 15 buildings, each measured several times. Four other buildings were then forecast and measured:

| Alone in the level | Falling | Average frame: forecast | Measured | Slowest 1 in 100: forecast | Measured |
| --- | ---: | ---: | ---: | ---: | ---: |
| 8 storeys, hexagons of 200 kg | 1 | 2.9 | 1.2 | 14 | 8 |
| | 3 | 5.3 | 1.8 | 26 | 10 |
| | 8 | 9.1 | 3.7 | 45 | 14 |
| 16 storeys, tets of 400 kg | 1 | 2.6 | 6.7 | 11 | 24 |
| | 3 | 4.8 | 6.8 | 21 | 27 |
| | 8 | 8.1 | 7.8 | 36 | 34 |
| 6 storeys, slabs of 120 kg | 1 | 2.6 | 1.0 | 12 | 7 |
| | 3 | 4.8 | 2.2 | 23 | 9 |
| | 8 | 8.1 | 3.8 | 41 | 19 |
| 4 storeys of brick, 150 kg | 1 | 0.7 | 0.7 | 3.4 | 2.4 |
| | 3 | 1.3 | 2.0 | 6.4 | 8.7 |
| | 8 | 2.3 | 4.2 | 11 | 15 |

(ms added to a frame.) So it can be half or three times what you will get. How a building happens to fall decides much of it: one that comes to rest
on its stump keeps breaking for longer. It is good enough to choose between two plans and to see that something will never fit, and no replacement for
measuring. More than eight falling at once was never measured.

## The benchmark

**Rupture > Benchmark Objects** and **Benchmark Buildings** play a scene of their own; **Benchmark Selected** does it with the object or baked
building that is selected. The scene you have open stays as it is. For each number of objects (1, 10, 25, 50, 100 and 200 unless you say otherwise) it
stands that many on a stage of its own, waits until they are cut, breaks them all in the same frame, and measures the frames of the seconds
that follow. The report is shown on screen, printed, and written as a `.txt` with a `.csv` beside it, in the game's `user://` folder.

From a command line, or in a build script:

```bash
godot --path . res://addons/rupture/bench/bench.tscn -- --buildings 1,4 --template res://house.tscn --report trial.txt --quit
```

| Word | What it does |
| --- | --- |
| `--objects 1,10,100` / `--buildings 1,4` | Single objects or baked buildings, and how many at once. |
| `--template scene` | What to break: a scene whose root is a RuptureObject or a baked RuptureBuilding. Without it a block of concrete, or a sample tower. |
| `--pieces 30` | How many pieces the block is cut into. |
| `--stand-by 9` | How many more stand beside those that fall. |
| `--stood 3` | How many seconds all of it stands before it is broken. |
| `--marks 500` | How many bullet marks each building that falls gets first. |
| `--strikes 15` | So many heavy balls strike the rubble once it lies, and those frames are measured in place of the fall. |
| `--with strain=true,safety=1.3` | Settings for the buildings of this run, by their names. The scene they come from stays as it is. |
| `--rubble 1:1,2.5:4` | For buildings: chunk size and chunk amount, one run for each. |
| `--seconds 5`, `--no-shadows` | How long to measure; without shadows. |
| `--report file`, `--compare file` | Where to write the report; the `.csv` of an earlier run to compare with. |
| `--tolerance 0.1` | How much slower is still called the same. |
| `--quit` | Ends the game when it is done. |

In a scene of your own it is a node, `RuptureBench`, with the same settings, and `RuptureBench.Run(node)` in C#.

- **Numbers from a game that is run from the editor only compare settings.** An exported game is faster. For numbers to rely on, make `bench.tscn` the
  first scene of an export and run that on the slowest computer you make the game for.
- **Two runs do the same work.** The game's time moves exactly one physics step each frame, however fast the computer is, and everything is cut from
  the same seed. Each line of the report ends in a checksum of where every piece was at the end; two runs that did the same work share it.
- **The next run is compared with this one.** The report ends with each time now and then, and says whether it became slower. Keep the `.csv` of a run
  to compare with it later.

| Column | What it is |
| --- | --- |
| objects, pieces | How many were broken at once, and the loose pieces that made. |
| ready s | How long cutting them took, in the background. Saved cuts and baked buildings need nothing. |
| standing | A frame with all of them whole, ms. |
| break | The calls that broke them, ms, all in one frame. |
| mean, fps, median | The frames after the break. |
| 1% worst, worst | The frame time 99 in 100 frames stayed under, and the slowest frame. |
| GPU, GPU worst | The graphics card's time for a frame, ms. |
| physics | The physics engine's time in a frame, ms. |
| draws, triangles | In a frame after the break. |
| moving | Pieces not yet at rest when measuring ended. |
| size, amount, debris | For buildings: the chunk settings of the run, and the most chunks in the scene at once. |
| MB whole, MB broken | Memory in use over the empty stage. An exported release does not say. |
| per 1000 | The frame time each thousand loose pieces added, ms. |
| checksum | Where every piece was at the end, as one number. |

Under the table stands what Rupture's own steps took, the largest first.

## One computer's numbers

An exported release, Metal, 1920 x 1080, shadows on, each line a fresh start of the program. An M5 Pro is a fast computer.

<!-- godot -->
Godot 4.8 with Forward+, on an Apple M5 Pro, 30 December 2026, the quickest of 5 runs, in ms:

| What breaks | Pieces | Standing | Average | Slowest 1 in 100 | Slowest | Graphics card |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 10 blocks of concrete | 300 | 0.9 | 1.0 | 1.3 | 2.0 | 0.9 |
| 100 blocks | 3,000 | 0.9 | 6.5 | 11.1 | 15.3 | 3.2 |
| 200 blocks | 6,000 | 0.9 | 14.0 | 26 | 40 | 4.9 |
| A tower of 12 storeys | 4,692 | 0.8 | 2.7 | 6.0 | 6.9 | 1.3 |
| Four towers | 18,768 | 0.9 | 4.0 | 8.7 | 13.9 | 1.9 |
| A tower, 24 more standing by | 4,692 | 1.2 | 3.0 | 6.3 | 7.0 | 1.6 |
| A tower with 500 bullet marks | 4,692 | 1.6 | 3.7 | 8.3 | 9.3 | 1.6 |
| An overloaded tower | 4,692 | 0.8 | 5.5 | 11.3 | 14.0 | 2.3 |
| Four overloaded towers | 18,768 | 0.9 | 6.5 | 15.0 | 18.5 | 2.0 |
| A fallen tower whose rubble breaks again, struck by 15 heavy balls | 4,692 | 1.5 | 5.5 | 11.5 | 13.0 | 2.4 |
<!-- /godot -->

(The blocks are of 30 pieces each and all break in one frame. The overloaded towers have `strain` with a `safety` of 1.5, `bending` and
`large_to_small` on. The program has `TieredPGO` off, as the manual [advises](manual.md#what-it-needs). The tables themselves, with every column of the report, are in `docs/benchmarks`.) Before a change goes into Rupture it is measured
against these numbers, and does not go in when it is slower.

- Loose pieces of single objects cost about 2 to 3 ms a frame for each thousand, most of it physics. The pieces of one object are drawn as one mesh, a draw for each
  material. Pieces that are seen through, wear a shader of your own or are stretched more one way than another are drawn one by one, which costs about twice as much. To keep their number down:
  `pieces`, `piece_life`, `max_loose_pieces`.
- Breaking 200 of them in one frame makes one visible stutter. `break_budget` spreads it over more frames (see [Staying inside a frame](#staying-inside-a-frame)).

**What the small debris costs**, the same tower brought down whole. This was measured earlier, in a game run from the editor with other programs at work,
so read the difference and not the numbers:

| | Mean ms | 1% worst ms | Worst ms | GPU ms |
| --- | ---: | ---: | ---: | ---: |
| One tower, no small debris | 2.6 | 5.3 | 11 | 1.2 |
| One tower | 3.7 | 12 | 32 | 1.6 |
| Four towers, no small debris | 4.0 | 12 | 23 | 1.8 |
| Four towers | 4.6 | 12 | 32 | 2.0 |

- A thousand pieces of a building cost far less than a thousand of single objects: what is loose is drawn merged, most of it lies still or
  is part of the ground, and no more than `max_bodies` parts move at once.
- Chunk settings change the picture and not the collapse: the checksums are the same.
- Letting small rubble leave (`piece_life` on the building) does not make it faster. One tower that lost its front columns, with everything under
  300 kg gone five seconds after it came loose: 0.4 to 0.5 ms a frame once all lay still, against 0.4 to 1.0 with nothing taken away, and the
  collapse itself the same within what two runs differ. What lies still costs next to nothing.

**Marks, cracks and dents.** The sample tower brought down whole, 1280 x 720, the middle of five runs of each in turns, the work of a frame over the 500
frames after the blow, ms, without and with:

| | Mean ms | 1% worst ms | Worst ms |
| --- | ---: | ---: | ---: |
| Cracks | 3.2, 3.4 | 15, 16 | 26, 29 |
| Cracks, with `strain` on | 4.6, 4.9 | 18, 19 | 32, 28 |
| 500 bullet marks on it | 3.5, 3.7 | 17, 14 | 30, 30 |
| Panes in 20 parts | 3.3, 3.8 | 18, 17 | 26, 26 |

- The tower falls the same with and without them, but for the last: panes in more parts are another bake.
- Leaving a mark takes about 0.06 ms. A tower that stands with 500 of them costs what it did without, 0.1 ms, once its cracks are drawn.

**How many parts move**, one physics step with four such towers falling, ms:

| `max_bodies` | One thread | All threads |
| ---: | ---: | ---: |
| 75 | 0.2 | 0.5 |
| 150 | 0.3 | 0.6 |
| 300 | 0.7 | 0.7 |
| 600 | 2.1 | 0.9 |
| 1,200 | 5.0 | 1.5 |

All four came down with every limit.

**Memory**: about 66 bytes for each corner of the pieces, once for all copies of a building (some 120 MB for this tower with what Rupture itself
needs), then 8 MB for each copy, and 35 MB more for one that falls. The baked file is 15 MB.

### From large to small

The sample tower with its ground floor taken away, so that all of it lands, with **Large To Small** off and on. 1280 x 720, the middle of five runs of
each in turns, the work of a frame over the 700 frames after the blow, ms:

| | Mean ms | 1% worst ms | Worst ms | Moving at most |
| --- | ---: | ---: | ---: | ---: |
| The whole floor | 3.3, 5.5 | 17, 21 | 31, 48 | 545, 1,061 |
| Six tenths of the floor, along one side | 3.0, 4.1 | 13, 17 | 25, 35 | 774, 1,133 |

Other programs ran on the machine: read the difference. More of the rubble is real loose parts, and that is what costs. A lower `max_bodies` costs less.

### Rubble that breaks again

The same tower of twelve storeys, brought down and left until all of it lies still. Then 15 balls of two tonnes strike the rubble at 30 m/s, one every 0.4
seconds. An exported release, 1920 x 1080, with **Rubble Breaks** off and on, the quickest of three runs of each in turns, the work of a frame in ms:

| | Lying still | While struck, mean | 1% worst | Worst |
| --- | ---: | ---: | ---: | ---: |
| One tower | 1.5, 1.6 | 2.6, 5.9 | 6.5, 13 | 11, 17 |
| Four towers, 15 balls each | 1.7, 1.7 | 4.4, 7.2 | 9.9, 17 | 15, 22 |
| One tower with Strain, Bending and Large To Small | 1.2, 1.3 | 1.2, 6.9 | 1.5, 17 | 5.8, 22 |
| Four of those | 1.1, 1.1 | 1.2, 6.6 | 2.2, 14 | 17, 20 |

- Rubble that lies still costs the same with it on. What costs is what is struck loose, and with it off nothing comes loose.
- The first blow on a high heap costs most, for all that lies on what it takes away comes loose in that one step.
- With it off, buildings fall and lie the same to the last piece as before there was such a setting.
- The smaller pieces make a bake take longer and its file larger. Turn it on only for buildings whose rubble the player can strike.

## Staying inside a frame

| To lower | Do this |
| --- | --- |
| The stutter when many objects break in one frame | `break_budget` on a `RuptureLimits`, in ms: objects struck after a frame has spent it break in the next one. Begin with 1 ms: the slowest frame of 200 blocks struck at once is then about 31 ms, and 40 without it. A hundred take about 15 without it, and gain nothing. What a script breaks with `Break()` does not wait. |
| The same, where more than 3,000 pieces stand ready to break (100 objects of 30, or 8 walls of 400) | `pieces_ahead` on a `RuptureLimits`: 3,000 pieces are made while the objects stand, a few in each frame. An object beyond that has its pieces made in the blow, which takes about half as long again. Raise it, or give objects fewer pieces. |
| The hitch at the first blow on a wall | Count your pieces: if all in the scene fit under `pieces_ahead` (a brick wall of 4 by 3 m has some 850), they are made before it, and there is nothing to do. For a wall that is struck in the first second of a level, show the loading screen until `PiecesWait` is true, or raise `pieces_ahead_time` until then. |
| The first break of a game, and of each kind of thing | `<TieredPGO>false</TieredPGO>` in your `.csproj` (see [What it needs](manual.md#what-it-needs)). |
| The cost of loose pieces | Fewer `pieces`. `piece_life` with a `piece_end`, so that rubble leaves or stops being simulated. `max_loose_pieces` on the limits. `hold_together`, so that a blow frees only what it reaches. |
| The graphics card's time | Cast Shadow off on small breakable things: their pieces take it over. Fewer pieces in view. |
| The wait as a level starts, and the memory of objects that stand ready | Save the cut of objects with many pieces, or turn `cut_ahead` off where a pause at the first blow is fine. Objects are cut a few at a time, in the order they entered the scene: `CutNext()` puts what the player comes to next in front. |
| A building's collapse | A lower `max_bodies` on the limits, or `adapt_bodies`: it follows the physics and the whole frame by itself. Heavier pieces, and bake again. |
| What the player has passed | `freeze_behind` on the limits, for a camera that does not look back; `remove_behind` too if nobody comes back. |

### A level that is struck in its first seconds

Pieces are made ahead a few in each frame, so right after a level starts they are not there yet. Give that more of each frame while the loading
screen is up, and wait for it:

```gdscript
@onready var limits = $RuptureLimits

func load_walls(walls: Array) -> void:
	limits.pieces_ahead = 11000             # as many as all of them have together
	limits.pieces_ahead_time = 5.0          # ms of each frame, while nobody plays
	var until := Time.get_ticks_msec() + 20000
	while not walls.all(func(w): return w.PiecesWait) and Time.get_ticks_msec() < until:
		await get_tree().process_frame
	limits.pieces_ahead_time = 0.5
```

An object whose pieces do not fit under `pieces_ahead` never says so: wait no longer than some seconds, and raise the limit. That works while the game
runs too. An object that broke makes room for the next. How the objects break is the same either way.

Every setting is in [Settings](settings.md); what to do when it is slow is in [When something is not right](troubleshooting.md).
