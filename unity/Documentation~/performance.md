# Performance

What breaking costs depends on the machine, the render pipeline and what you break. Rupture ships a
benchmark that measures it where your game runs, so you can set your limits from numbers and not from a
guess.

## Ask what a change will cost

**Window > Rupture > Impact** says what buildings would cost before you put them in, baked or not. Pick a building,
say how many the level holds and how many come down at once, try smaller pieces or another pattern, and press
**Forecast**. It answers with a verdict (smooth, fits, stutters, too heavy), what the collapse adds to an average and to
the slowest frame, how many can fall at once, memory, file size and bake time, and what to do about it. Nothing in the
scene changes. A baked building shows the same in a line of its Inspector.

![The Impact window: ten towers, three falling at once, as they are and with smaller pieces](images/impact.jpg)

- **Target frame rate** and **Frame time now** decide how much room there is. If you do not know what a frame of your
  game takes, half of it is kept for the game.
- **Machine, times slower:** the forecast was measured on an Apple M5 Pro. Set how much slower the machine is that you
  make the game for. To find it, run the building benchmark there in a release build, and give its `.csv` to
  `RuptureImpact.MachineFrom(csv, bakedStructure)`.
- **Measure for real** brings that many down in an empty scene.
- **From code** (Editor only): `RuptureImpact.Forecast(new ImpactPlan { building = tower, copies = 10, falling = 3,
  pieceMass = 100f })`, then read `Summary`. The `rupture-unity-impact` skill has an AI agent do this, and tell you, before it
  makes such a change.

How far to trust it: it is fitted to 60 runs of 15 buildings. Four other buildings, with 1, 3 and 8 falling at once, were
then forecast and measured:

| 10 in the level | falling | average frame: forecast | measured | slowest 1 in 100: forecast | measured |
| --- | ---: | ---: | ---: | ---: | ---: |
| 8 storeys, hexagons of 200 kg | 1 | 1.7 | 1.2 | 4.3 | 3.4 |
| | 3 | 3.2 | 2.2 | 8.6 | 6.5 |
| | 8 | 5.8 | 4.5 | 16.0 | 14.0 |
| 16 storeys, tets of 400 kg | 1 | 2.2 | 4.1 | 6.0 | 8.5 |
| | 3 | 4.3 | 5.5 | 11.9 | 13.6 |
| | 8 | 7.7 | 7.4 | 22.0 | 22.5 |
| 6 storeys, slabs of 120 kg | 1 | 2.0 | 1.7 | 8.1 | 7.5 |
| | 3 | 3.8 | 3.0 | 16.1 | 17.4 |
| | 8 | 6.9 | 5.9 | 29.8 | 30.6 |
| 4 storeys of brick, 150 kg | 1 | 0.6 | 0.5 | 2.7 | 1.9 |
| | 3 | 1.2 | 1.2 | 5.3 | 4.3 |
| | 8 | 2.2 | 2.7 | 9.8 | 6.8 |

(ms added to a frame, release build.) That is a fifth to a quarter off on average and half off at worst: good enough to
choose a plan by, not a replacement for measuring it. More than ten falling at once was never measured.

## Run the benchmark

**Window > Rupture > Benchmark** opens an empty scene and presses Play. For each number of objects (1, 10,
25, 50, 100 and 200 unless you change **Counts**) the [Rupture Benchmark](components/RuptureBenchmark.md)
stands that many objects on a stage of its own, waits until they are cut, breaks them all in the same
frame, and measures the frames of the five seconds that follow. The report is shown on screen, logged, and
written as `rupture-benchmark.txt` with a `rupture-benchmark.csv` beside it, in the game's data folder
(`Application.persistentDataPath`) unless **Report File** names another.

- **Your own object.** Drag a prefab or a scene object with a Breakable Object into **Template**. Empty,
  it breaks a concrete block of 1 x 2 x 1 m into 30 pieces.
- **In a build.** Numbers from the Editor are higher than a player's and are only good for comparing two
  settings. For numbers to rely on, put a Rupture Benchmark on an object in an empty scene, make that scene
  the first of a build, and run the build on your slowest target machine. Tick **Quit When Done** to run
  it from a script.
- **The graphics card's time:** if its column shows a dash in a release build, tick **Frame Timing Stats**
  in the Player settings. Physics time and memory are read in development builds and the Editor only; a
  release build shows a dash there.
- **From code:** `RuptureBenchmark.Run()` in a scene that is playing, then read `Results` when `Finished`
  is raised.

While it measures, the frame rate is uncapped and the scene's other cameras are switched off; both are
put back when it ends.

### Whole buildings, and what their rubble costs

**Window > Rupture > Benchmark Buildings** bakes a Sample Tower, stands copies of it (one, then four, unless
you change **Building Counts**) and brings them down whole. It does that once for each entry of **Rubble**,
a chunk size and a chunk amount as on the [Baked Building](components/BakedBuilding.md), so you can read what
finer, bigger or more rubble costs beside the collapse itself. To measure your own, drag a baked building into
**Building** of a Rupture Benchmark, or call `RuptureBenchmark.Run(building)`. The report is
`rupture-benchmark-buildings.txt`.

**Stand By** puts more copies beside them that stay up, for what a whole street costs while part of it falls. **Marks** gives each one that
falls so many bullet marks first. **Strikes** lets them come down and lie still, and measures the frames while so many heavy balls strike the rubble.

Every run gets new physics with nothing in it but the stage, so the buildings of every chunk setting fall in exactly
the same way (their checksums are the same): what differs between two of them is the rubble alone.

## The same work every time, and a comparison

A benchmark is only worth comparing if two runs do the same work. While it runs, the game's time moves
exactly one physics step each frame and a fixed number of frames is measured, whatever the machine's
speed, and every object is cut from the same seed. Two runs of the same build then break the same pieces,
which fall the same way; only the time it took differs. Each line of the report ends in a **checksum** of
where every piece was at the end, as the proof.

When a report from an earlier run is found, the new report ends with a comparison: each number of objects
with its break, mean, median and graphics card time now and then, and the change.

```
 objects       break      was   change        mean      was   change  ...  same work
     100       22.97    22.01      +4%        4.66     4.68       0%  ...  yes
     200       44.90    44.16      +2%        9.50     9.46      +0%  ...  yes
Result: no slower than the earlier run.
```

- The earlier run is the `.csv` the new report is about to replace, or the file named in **Compare With**.
  Keep a copy of a run's `.csv` as your baseline and name it there.
- A time counts as slower when it is more than **Tolerance** (a tenth unless you change it) and half a
  millisecond above the earlier one. `IsSlower` says so in code, for a build script that must fail when
  breaking got slower. Two runs of the same build on this page's machine stayed within 5 in 100 of each
  other, the graphics card's time within 17.
- **same work** says whether the checksums match. They do between runs of the same build on the same
  machine. They do not after a change to Rupture that moves a piece, with other
  settings, or on another machine or engine version: the times then tell you about different work. A
  second run started in the same Play session ends as the first did. For times to compare, still start Play
  again, so that both begin with the same things in memory.

## Reading the report

| Column | What it is |
| --- | --- |
| objects, pieces | How many objects were broken at once, and the loose pieces that made. |
| ready s | How long cutting the objects took after they were made, in the background. A level with that many Cut Ahead objects needs this long before every one of them breaks with no pause. Saved cuts make it nothing. |
| standing | A frame with all of them whole, ms. |
| break | The calls that broke them, ms, all in one frame. This is the stutter at the moment of the break. |
| mean, fps, median | The frames after the break. |
| 1% worst, worst | The frame time 99 in 100 frames stayed under, and the slowest frame, which is usually the frame of the break. |
| GPU, GPU worst | The graphics card's time for a frame, ms. At very high frame rates it can read above the frame time, since the card then works on several frames at once. |
| physics | The physics engine's time in a frame, ms. |
| draws, triangles | Draw calls and triangles in a frame. (Chunks drawn in one call are not in the triangle count.) |
| moving | Pieces not yet at rest when measuring ended. |
| size, amount, debris | For buildings: the chunk settings of the run, and the most chunks in the scene at once. |
| MB whole, MB broken | Memory in use over the empty stage with the objects standing ready, and with every piece loose. |
| per 1000 | The frame time each thousand loose pieces added over the empty stage, ms. |
| checksum | Where every piece was when measuring ended, as one number: the same for two runs that did the same work. |

## One machine's numbers

A release build of an empty project, Metal, 1920 x 1080, shadows on, each line a fresh start of the program. An M5 Pro is a fast machine.

<!-- unity -->
Unity 6.7 with its Universal Render Pipeline, on an Apple M5 Pro, 30 December 2026, the quickest of 5 runs, in ms:

| What breaks | Pieces | Standing | Average | Slowest 1 in 100 | Slowest | Graphics card |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 10 blocks of concrete | 300 | 0.2 | 0.6 | 0.8 | 6.6 | 0.2 |
| 100 blocks | 3,000 | 0.2 | 4.3 | 5.4 | 24 | 1.3 |
| 200 blocks | 6,000 | 0.3 | 8.1 | 9.7 | 56 | 2.2 |
| A tower of 12 storeys | 4,796 | 0.2 | 2.5 | 5.7 | 7.4 | 1.1 |
| Four towers | 19,184 | 0.3 | 4.5 | 10.2 | 12.1 | 1.9 |
| A tower, 24 more standing by | 4,796 | 0.5 | 3.2 | 6.5 | 7.7 | 1.6 |
| A tower with 500 bullet marks | 4,796 | 0.5 | 2.9 | 6.2 | 6.7 | 1.1 |
| An overloaded tower | 4,796 | 0.2 | 4.5 | 8.3 | 9.5 | 1.7 |
| Four overloaded towers | 19,184 | 0.3 | 7.3 | 16.2 | 22 | 2.1 |
| A fallen tower whose rubble breaks again, struck by 15 heavy balls | 4,796 | 0.9 | 3.2 | 12.2 | 13.9 | 1.4 |
<!-- /unity -->

(The blocks are of 30 pieces each and all break in one frame. The overloaded towers have **Strain** with Safety 1.5, **Bending** and **Large To Small**
on. The tables themselves, with every column of the report, are in `Documentation~/benchmarks`.) Before a change goes into Rupture it is measured
against these numbers, and does not go in when it is slower.

What these say, on this machine:

- **Loose pieces** cost about 1.2 to 1.5 ms a frame for each thousand, with one physics step in every
  frame, shared between the main thread, the render thread and the graphics card.
- **The break itself** costs about 0.2 ms for a 30-piece object, 7 microseconds a piece, all in one frame.
  200 objects at once make a frame of about 65 ms: one visible stutter.
- **Cutting ahead** takes about 15 ms an object, on worker threads, as the scene starts.
- **Draw calls:** a piece is drawn with up to two materials (its surface and its inside) in every pass,
  so 6,000 pieces made 11,600 draw calls.
- **Shadows** were about a third of the graphics card's time at 6,000 pieces.
- **Memory** (read in a development build): about 0.7 MB for each 30-piece block standing ready and 1 MB
  once it is broken, most of it the pieces' meshes.

### A tower coming down

The Sample Tower, 12 storeys and 4,795 pieces, brought down whole; the same machine, a release build, the
middle one of three runs, each run a fresh start of the game. The checksum was the same for every setting:
chunk settings change the picture and not the collapse.

| chunk size | chunk amount | 1 tower: mean ms | GPU ms | worst ms | 4 towers: mean ms | GPU ms | worst ms |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| any | 0 (none) | 2.52 | 1.10 | 8.5 | 6.40 | 2.19 | 25.6 |
| 0.5 | 1 | 2.97 | 1.24 | 8.9 | 6.88 | 2.43 | 26.1 |
| 1 | 1 | 2.96 | 1.26 | 9.2 | 6.89 | 2.54 | 26.2 |
| 2.5 | 1 | 2.88 | 1.21 | 8.4 | 6.97 | 2.61 | 25.6 |
| 4 | 1 | 2.79 | 1.18 | 8.8 | 6.93 | 2.45 | 25.8 |
| 1 | 2 | 3.02 | 1.26 | 8.5 | 6.91 | 2.46 | 26.7 |
| 1 | 4 | 2.98 | 1.25 | 9.0 | 7.01 | 2.55 | 28.3 |

- **All the rubble together** costs about 0.4 ms a frame. Its size makes no difference worth planning for.
- **More chunks cost nothing extra here because there is no room for them**: the scene's
  [debris](components/RuptureDebris.md) holds 8,000 (**Capacity**), one tower at the usual amount already
  fills that, and past it the oldest chunks go to make room. To see more rubble stay, raise Capacity as well:

| one tower | chunks at once | mean ms | GPU ms |
| --- | ---: | ---: | ---: |
| amount 1, capacity 8,000 | 7,998 | 2.97 | 1.23 |
| amount 1, capacity 40,000 | 28,769 | 3.85 | 1.73 |
| size 2.5, amount 4, capacity 40,000 | 31,126 | 3.92 | 1.78 |
| amount 4, capacity 40,000 | 39,998 | 4.32 | 1.96 |

That is about 0.04 ms a frame for each thousand chunks.

**Rubble that leaves.** With **Piece Life** on a [Baked Building](components/BakedBuilding.md) its small pieces and its chunks
go after a while. Use it for the look, or to keep a road clear, and not for speed: what lies still costs so little that a
game does not get faster without it. All 8,000 chunks of a full scene come to about 0.3 ms a frame, and that is what you get back.

**Who does the work.** The graphics card puts the loose pieces in their places (**Merge On Gpu** on the
[Baked Building](components/BakedBuilding.md)). Against the version before it, in turns on the same machine (measured
before storeys gave way bit by bit and before copies shared their shapes, so read the difference and not the numbers):

| | mean ms | median ms | 1% worst ms | worst ms | GPU ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1 tower, processor | 3.66 | 3.71 | 8.1 | 10.3 | 1.59 |
| 1 tower, graphics card | 2.58 | 2.02 | 6.2 | 11.1 | 1.18 |
| 4 towers, processor | 9.20 | 6.49 | 22.5 | 28.7 | 3.00 |
| 4 towers, graphics card | 7.42 | 3.62 | 22.1 | 38.9 | 2.28 |

The slowest single frame was longer then; since copies share their shapes it is 26 ms with four towers. What decides
the collapse (which pieces hold, the physics, where a chunk meets the ground) stays on the processor. So does
moving the chunks, which takes 0.03 ms a frame.

A weaker machine multiplies all of it. Run the benchmark there before you settle on how much may break.

### Strain

The same Sample Tower and the same ball in a release build, 8 seconds, the middle of three runs, ms a frame:

| | Average | Slowest frame |
| --- | --- | --- |
| One tower, Strain off | 2.85 | 7.8 |
| One tower, Strain on (Safety 1.3) | 2.86 | 10.5 |
| Four towers, Strain off | 6.61 | 24.9 |
| Four towers, Strain on | 6.56 | 19.0 |

The loads are worked out beside the main thread, only while something changes. The two collapses are not the same one,
so part of the difference is what falls and when.

### Bending and Rupture World

The same tower with Strain on (Safety 1.5), with and without Bending, the average of three runs each, ms a frame:

| | Strain only | Strain and Bending |
| --- | --- | --- |
| One tower | 2.89 | 2.93 |
| Four towers | 6.84 | 6.94 |

A [Rupture World](components/RuptureWorld.md) adds nothing to a frame that could be measured (1.86 ms with it, 1.85 ms
without, in a small game that brings an office building down). A new physics world takes about 0.4 ms at each restart.

### Marks, cracks and dents

A look only: with **Show Cracks** and **Show Dents** on or off the collapse was the same to the last piece. A tower brought
down whole in a release build, 1280 x 720, the middle of four runs of each in turns, ms a frame over the 500 frames after the
blow, off and on:

| | mean | 1% worst | worst |
| --- | --- | --- | --- |
| Tower of concrete, cracks | 2.42, 2.50 | 7.3, 7.2 | 9.2, 13.6 |
| The same with Strain on | 3.61, 3.88 | 8.6, 8.4 | 17.7, 22.9 |
| Steel frame with Strain on, cracks and bending steel | 3.83, 4.57 | 8.8, 10.6 | 20.6, 27.5 |
| Tower with 500 bullet marks on it | 2.62, 2.83 | 7.9, 7.8 | 14.0, 9.8 |
| Tower with panes of 20 pieces | 2.63, 2.77 | 7.8, 8.4 | 13.7, 13.6 |

(Other programs ran on the machine: read the difference. The slowest single frame differs that much between two runs of the
same.) A building that stands and that nothing touches costs the same with them, 0.11 ms. Leaving a mark takes about 0.055 ms.
At most two shapes' cracks are looked for at a time, beside the main thread, and at most one beam a frame gets a mesh of its
own to bend: in a fast collapse some show their cracks or their bend a few frames late, and no frame waits for it.

### From large to small

The Sample Tower with its ground floor taken away, so that all of it lands, in a release build, 1280 x 720, with **Large To Small** off and
on. The middle of five runs of each in turns, over the 700 frames after the blow, ms a frame:

| | mean | 1% worst | worst | moving at most |
| --- | --- | --- | --- | --- |
| One tower, the whole floor | 2.6, 4.1 | 6.1, 8.1 | 17, 18 | 788, 1,062 |
| One tower, six tenths of the floor, along one side | 2.1, 3.0 | 6.7, 8.9 | 18, 19 | 794, 1,101 |
| Four towers, the whole floor | 5.8, 9.0 | 13, 22 | 26, 34 | 787, 1,200 |
| Four towers, six tenths of the floor | 6.7, 10.5 | 17, 26 | 37, 54 | 772, 1,200 |

(Other programs ran on the machine, more of them while the four towers fell: read the difference.) More of the rubble is real loose parts, up
to the limit on how many may move (1,200 here), and that is what costs: a lower limit costs less. With it off, a collapse is the same to the
last piece as before there was such a setting.

### Brick that rests

Release builds, 1920 x 1080, with **Loose Bricks Fall** off and on, in turns, the middle of the three quickest of five runs, ms a frame. The house has brick walls round a concrete frame; the tower of twelve
storeys is all of brick; the mill has four walls of brick, 24 x 14 m and 15 m high, round concrete floors on columns; the brick wall is a **Breakable Object** of about 200 pieces, which break further under the balls.

| | mean | 1% worst | worst |
| --- | --- | --- | --- |
| Four houses come down | 1.2, 1.5 | 4.7, 4.7 | 6.3, 7.8 |
| Four towers come down | 4.4, 4.7 | 9.6, 9.6 | 10.6, 10.7 |
| One mill comes down | 2.7, 3.2 | 4.7, 10.2 | 5.5, 11.7 |
| Four mills come down | 3.8, 4.2 | 11.0, 15.1 | 14.1, 19.6 |
| One mill loses the foot of a wall | 0.3, 0.5 | 1.7, 3.8 | 2.5, 5.3 |
| Four mills lose the foot of a wall | 0.5, 1.1 | 6.7, 8.3 | 7.9, 9.0 |
| One brick wall, one blow | 1.5, 1.7 | 9.1, 10.1 | 14.9, 15.7 |
| Four brick walls, one blow each | 7.5, 8.3 | 48, 45 | 53, 59 |
| One brick wall, 15 heavy balls | 3.3, 4.7 | 13.8, 21 | 30, 26 |
| Four brick walls, 15 heavy balls each | 12.0, 18.4 | 63, 69 | 72, 74 |

What it costs is the brick that then falls and lies about. For most buildings that is little. It is most for a **brick wall that is struck again and again**, up to half as much again for each frame, and for large walls
of nothing but brick, whose slowest frames take up to twice as long. Turn it off there if every millisecond counts. The moment it lets go is felt when very much lets go at once: 1,844 pieces in one step took 27 ms, half of it
to find and free them and half to draw them anew. The Inspector says how many can, under **Brick**.

The brick house of the testing hall, with a concrete frame, struck by four rockets and then brought down: 4.4 and 4.6 in the middle, 1% worst 5.8 and
7.1. Its slowest frames come with the first rocket and are the same with it off and on. With it off, a collapse is the same to the last piece as before
there was such a setting.

### Rubble that breaks again

The same tower of twelve storeys, brought down and left until all of it lies still. Then 15 balls of two tonnes strike the rubble at 30 m/s, one
every 0.4 seconds. In a release build, 1920 x 1080, with **Rubble Breaks** off and on, the quickest of three runs of each in turns, ms a frame:

| | lying still | while struck, mean | 1% worst | worst |
| --- | --- | --- | --- | --- |
| One tower | 1.0, 0.9 | 2.0, 3.4 | 5.3, 12.4 | 5.9, 16.4 |
| Four towers, 15 balls each | 1.4, 1.3 | 3.8, 5.8 | 9.2, 16.3 | 15.1, 21.7 |
| One tower with Strain, Bending and Large To Small | 0.7, 0.7 | 0.8, 3.8 | 1.0, 8.3 | 6.5, 16.5 |
| Four of those | 0.8, 0.8 | 1.0, 5.3 | 1.4, 14.6 | 1.9, 18.8 |

- Rubble that lies still costs the same with it on. What costs is what is struck loose, and with it off nothing comes loose.
- The first blow on a high heap costs most, for all that lies on what it takes away comes loose in that one step.
- With it off, buildings fall and lie the same to the last piece as before there was such a setting.
- The smaller pieces make the bake of this tower take 13.5 seconds in place of 9.4, and its asset 254 MB in place of 153. Tick it only for buildings
  whose rubble the player can strike.

### The limit on moving parts

At most so many parts of baked buildings move at once: **Max Bodies** on the
[Rupture Manager](components/RuptureManager.md), and **Max Bodies Web And Phones** on WebGL, iOS and Android. Past it the
smallest go on as visual debris, which costs no physics. Four Sample Towers of twelve storeys falling together on an Apple
M5 Pro, one physics step while the limit was full, ms (measured in the Editor):

| Limit | One thread | 14 worker threads |
| ---: | ---: | ---: |
| 75 | 0.20 | 0.27 |
| 150 | 0.32 | 0.37 |
| 300 | 0.63 | 0.56 |
| 600 | 1.31 | 0.91 |
| 1,200 | 2.98 | 1.58 |

All four came down with every limit. A web build has one thread, and WebAssembly is slower than native code on top of that,
so there the limit is 300 unless you change it. The Impact window has a row for it, **On one thread**.

Do not know the machine? Tick **Adapt Bodies**: the limit then goes down in steps while the physics takes more than
**Physics Share** of a frame, or while parts are loose and the whole frame is longer than **Frame Rate To Keep** allows. A loose
part costs drawing as well as physics, and on the web drawing is often the larger half. The limit goes no lower than
**Fewest Bodies**. It takes about a second of long frames before it moves, so one hitch does nothing, and it waits at least three
seconds with frames that fit before it goes up, longer each time that was too soon. When it is at its lowest and
frames are still too long, settled rubble is merged into the ground after 0.3 seconds in place of **Merge Settled After**,
because each settled piece is drawn by itself until then. In play the Inspector shows both costs: the physics and the drawing in a
frame, and how many draws the loose parts take. What moves already is left alone. In a
level with a [Rupture World](components/RuptureWorld.md) it does nothing, because its rounds have to be the same.

### In a browser: your own shader can place the pieces

A browser (WebGL) has no compute shaders, so there the graphics card cannot merge loose pieces by itself. With a shader as it is, the processor places every
piece that moves and sends its shape in every frame. With a few lines in the shader the shapes stay on the graphics card, and in a frame Rupture sends only where
the pieces are. It looks the same. In a web game with a street of houses a frame sent 3.2 MB to the graphics card on average, in place of 8.4.

In a shader you write for the Universal Render Pipeline:

```hlsl
Properties
{
    // ... your own, and:
    [HideInInspector] [NoScaleOffset] _RupturePlaces ("", 2D) = "black" {}
}

// In every pass, after the pipeline's Core.hlsl:
#include "Packages/com.ianiterate.rupture/Shaders/RupturePlaced.hlsl"

struct In
{
    float3 at : POSITION;
    half3 normal : NORMAL;
    half4 tangent : TANGENT;
    // ... your own, and last:
    RUPTURE_PIECE
};

Varyings Vert (In i)
{
    RUPTURE_PLACE(i, i.at, i.normal, i.tangent)     // before anything reads those three
    // ... as before
}
```

- Do it in **every pass** the shader has, those for shadows and for depth too, or its pieces cast their shadow somewhere else. A pass without a tangent takes
  `RUPTURE_PLACE_NORMAL(i, i.at, i.normal)`, and one without a normal `RUPTURE_PLACE_POSITION(i, i.at)`.
- It uses the eighth set of texture coordinates (`TEXCOORD7`), which has to be free.
- Nothing else has to be set. Rupture sees by the property that a material can do it. Everything else drawn with the shader stays as it is, and on a
  desktop, where a compute shader merges the pieces, the lines do nothing.
- With the build set to Web, the Inspector of a [Baked Building](components/BakedBuilding.md) says under **Merge On Gpu** which of its materials can.

### A camera that does not look back

In a runner, a flight or a side-scroller what the player has passed need not be simulated. Tick **Freeze Behind** on the
[Rupture Manager](components/RuptureManager.md) and give it the camera. Loose pieces that have been out of its view for
**Behind Time** (0.7 s), and are **Behind Distance** (6 m) outside it, stop where they are. If the camera does come near again
they go on as they went. With **Remove Behind** they are taken away instead, settled ones too. `Restore` brings everything back
either way.

- Left alone are pieces that something rests on which stays (a vehicle, a crate), and pieces whose fall may bring them to a
  building in view.
- A wall between the camera and a piece does not count: out of view is outside what the camera covers.
- Parts of buildings do not stay bodies for ever. What lay still is merged into the rubble field like other settled rubble.
  What hung in mid-fall for 5 s is put down on the ground below it and merged too, and does not fall on after that.
- Three kinds do stay bodies, up to **Max Settled**: parts above something that can still go (often their own building's ground
  floor, which is still standing), parts heavier than **Merge Below Mass**, and everything while **Merge Settled After** is 0.
  Stopped pieces of breakable objects stay objects as well.
- With a low **Max Bodies** it frees no time: the places of what is stopped are taken by pieces in view, which would have been
  visual debris otherwise. You see more of the collapse for the same cost.
- Rubble that was already merged into the [Rubble Field](components/RubbleField.md) stays. It has no bodies.
- In a level with a [Rupture World](components/RuptureWorld.md), move the camera in `FixedUpdate` and the same way every
  round. What is stopped depends on where it looks.

Four collapsing Sample Towers with about 950 moving pieces, left behind all at once, on an Apple M5 Pro in the Editor: the
step in which they all go takes about 4 ms, once. Watching takes 0.3 ms a step, and nothing moves after it.

### Many pieces in few draws

Each piece of a broken Breakable Object is a mesh of its own, so by itself it takes a draw for its outside, one for its inside, and both again for its
shadow. Unity can batch none of that. With **Merge Loose Pieces**, on the [Rupture Manager](components/RuptureManager.md), the graphics card puts
all of them into shared meshes, as it does for a baked building. It is on by default, also in a scene without a Rupture Manager. What they collide with, and where they fall, is the same.

Measured in a macOS player on an M5 Pro, Universal Render Pipeline with Forward+, objects of 30 pieces all struck in one frame, the middle of five runs, in ms:

| Pieces | Average while they fall | Average at rest | Slowest frame | 1% slowest frames |
| --- | --- | --- | --- | --- |
| 300 | 0.62 to 0.57 | 0.44 to 0.31 | 3.4 to 3.3 | 1.3 to 1.8 |
| 900 | 1.44 to 1.09 | 1.12 to 0.36 | 8.1 to 8.1 | 2.0 to 2.8 |
| 3,000 | 4.9 to 3.3 | 4.3 to 0.6 | 25.7 to 25.9 | 6.2 to 6.6 |
| 12,000 | 18.5 to 14.8 | 16.2 to 2.1 | 99.6 to 99.6 | 22.8 to 22.8 |

The last column is the price: the frames just after the blow also take the pieces in. For ten walls that hold together, 2,590 pieces, it went from 10.5 to 12.0 ms (average 5.4 to 4.4).
Only this computer was timed: not Windows, a phone or a browser with WebGPU, nor HDRP or the Built-in pipeline.

Untick it if those frames count more for your game than the average, or if one of the points below is in your way.

Unity's own GPU Resident Drawer does not do this job: it draws many copies of the same mesh at once, and no two pieces are the same. With it on, the same rubble took 20 to 30% longer.

- It needs compute shaders, which WebGL does not have: in such a browser build the pieces go on drawing themselves. (The section above is about the loose pieces of baked buildings.)
- It begins at 150 pieces. A frame takes in as many as fit in 0.3 ms, so in the first moments after a blow some still draw themselves.
- These always draw themselves: see-through pieces, those with a Material Property Block, pieces that can break again, and those of a prepared version.
- A merged piece keeps its renderer, with its materials and bounds. If your game changes one, call `RuptureManager.DrawAlone(piece)` to see it at once.
  Without that it shows within a second or two. Your change stays: a tint by Material Property Block has that piece draw itself from then on, and a piece with another
  material is drawn with those that share it. So tint with a few shared materials, not one for each piece.
- Merged pieces share their lights: where a pipeline allows a few lights for each object (Built-in, and Universal with the Forward path), many small
  lights on one heap can look different. They leave no motion vectors of their own, which shows in motion blur and temporal anti-aliasing.

## Ready to burst

Left to itself, a piece made ahead (**Pieces Ahead**) of an object that does not hold together waits switched off, and the blow switches each of them on: most of what that blow costs. With
**Ready To Burst**, on the [Rupture Manager](components/RuptureManager.md), they wait as sleeping bodies instead, 10 km up and not drawn, and the blow only moves them in.
It is on by default, also in a scene without a Rupture Manager.
Measured in a macOS player on an M5 Pro, objects of 30 pieces all struck in one frame, the middle of five runs:

| Pieces at once (off to on) | The blow | Slowest frame | Each frame before the blow |
| --- | --- | --- | --- |
| 300 | 1.8 to 1.1 ms | 3.3 to 2.7 ms | 0.21 to 0.25 ms |
| 3,000 | 15.1 to 6.1 ms | 24.9 to 18.8 ms | 0.22 to 0.33 ms |
| 12,000 | 58 to 23 ms | 97 to 73 ms | 0.31 to 0.63 ms |

The average frame after the blow is the same. The last column is the price: about 0.1 ms in every frame with 3,000 pieces waiting, which is the most that wait unless you raise **Pieces
Ahead**. Those for 12,000 were measured with it raised. Only this computer was timed, and a slower one pays more. Untick it if your objects burst a few at a time, so that no frame is
long anyway, or if you raise **Pieces Ahead** far and every frame counts.
Where it does no harm that some of them burst a frame or two later, **Break Budget** does more for the slowest frame, and costs nothing before the blow.

- Only pieces that fit under **Pieces Ahead** wait.
- Objects at the top of the Hierarchy gain most: under another object each piece has to be hung there in the blow.
- What breaks is the same with it on or off. Where the rubble comes to rest can differ a little between on and off.
- The pieces of one object at a time are put to sleep up there, in a physics step of its own, so a hundred objects take two seconds. `PiecesWait` says when those of an object are. One that is struck sooner breaks as with the setting off.
- Physics queries in your level (rays, overlaps, triggers) do not reach the waiting pieces. Your own code that goes through every Rigidbody in the scene finds them, so leave them out:

  ```csharp
  foreach (var body in FindObjectsByType<Rigidbody>())
  {
      if (body.position.y > 9000f) continue;   // a piece that waits for its blow
      // ...
  }
  ```

  Pushing one wakes it, and it falls until its object breaks; destroying one has the pieces of its object made anew in the blow.
- It does nothing with a [Rupture World](components/RuptureWorld.md), where every round has to be the same, nor for skinned meshes.

## Staying inside a frame

| To lower | Do this |
| --- | --- |
| The stutter when many objects break in one frame | Set **Break Budget** on the [Rupture Manager](components/RuptureManager.md), in ms: objects struck after a frame has spent it break in the next frame. With 4 ms the slowest frame of 100 blocks struck at once is about 14 ms, and of 200 about 15; without it they take 24 and 56. What a script breaks with `Break()` does not wait. |
| The same, where more than 3,000 pieces stand ready to break (100 objects of 30, or 8 walls of 400) | **Pieces Ahead** on the Rupture Manager: 3,000 pieces are made while the objects stand, a few in each frame. An object beyond that has its pieces made in the blow, which takes about half as long again. Raise it, or give objects fewer pieces. |
| The hitch at the first blow on a wall | Count your pieces: if all in the scene fit under **Pieces Ahead** (a brick wall of 4 by 3 m has some 850), there is nothing to do. With **Ready For First Blow** on they wait complete, 10 km up and not drawn, and all come in at that blow. For a wall that is struck in the first second of a level, show the loading screen until `PiecesWait` is true, or raise **Pieces Ahead Time** until then. |
| The frame in which objects that do not hold together burst | Keep **Ready To Burst** on, on the Rupture Manager, and **Pieces Ahead** large enough for all of them. See [Ready to burst](#ready-to-burst) for what it gains and costs. |
| The cost of loose pieces | Fewer **Pieces**. A **Piece Life** with a **Piece End**, so rubble leaves or stops being simulated. **Max Loose Pieces** on the Rupture Manager. **Hold Together**, so a blow frees only what it reaches. |
| The drawing of many loose pieces | Keep **Merge Loose Pieces** on, on the Rupture Manager: pieces of broken objects are drawn in one mesh for each material. See [Many pieces in few draws](#many-pieces-in-few-draws). |
| The graphics card's time | Turn **Cast Shadows** off on small breakable things: their pieces take the setting over. Fewer pieces in view: see the row above. |
| The wait as a level starts, and the memory of objects that stand ready | Press **Save Cut** on objects with many pieces, or untick **Cut Ahead** where a pause at the first blow is fine. Objects are cut a few at a time, in the order they were switched on: `CutNext()` puts what the player comes to next in front. |
| A building's collapse | A lower **Max Bodies** on the Rupture Manager, or **Adapt Bodies**. See *A collapse hitches* in [Troubleshooting](Troubleshooting.md). |

### A level that is struck in its first seconds

Pieces are made ahead a few in each frame, so right after a level starts they are not there yet. Give that more of each frame while the loading
screen is up, and wait for it:

```csharp
using System.Collections;
using System.Linq;
using Rupture;
using UnityEngine;

IEnumerator Load(BreakableObject[] walls)
{
    var manager = RuptureManager.Instance;
    manager.piecesAhead = 11000;            // as many as all of them have together
    manager.piecesAheadTime = 5f;           // ms of each frame, while nobody plays
    float until = Time.realtimeSinceStartup + 20f;
    yield return new WaitUntil(() => walls.All(w => w.PiecesWait) || Time.realtimeSinceStartup > until);
    manager.piecesAheadTime = 0.5f;
}
```

An object whose pieces do not fit under **Pieces Ahead** never says so: wait no longer than some seconds, and raise the limit. That works while the game
runs too. An object that broke makes room for the next. How the objects break is the same either way.

`Rupture.RupturePerf` says where a slow frame's destruction time went, step by step; the report lists
those steps under its table.

[Back to the manual](index.md)
