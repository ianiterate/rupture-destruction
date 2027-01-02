# Benchmarks

What Rupture costs, how that is measured, and what keeps a new version from being slower than the last.

- [The numbers](#the-numbers)
- [How they are measured](#how-they-are-measured)
- [How a slowdown is stopped](#how-a-slowdown-is-stopped)
- [Measure it yourself](#measure-it-yourself)

## The numbers

<!-- speed-both -->
### Unity

Unity 6.7 with its Universal Render Pipeline, on an Apple M5 Pro, 2 January 2027, the quickest of 5 runs, in ms:

| What breaks | Pieces | Standing | Average | Slowest 1 in 100 | Slowest |
| --- | ---: | ---: | ---: | ---: | ---: |
| 10 blocks of concrete | 300 | 0.2 | 0.6 | 1.8 | 6.7 |
| 100 blocks | 3,000 | 0.2 | 3.2 | 5.7 | 24 |
| 200 blocks | 6,000 | 0.3 | 6.3 | 10.3 | 55 |
| A tower of 12 storeys | 4,796 | 0.2 | 2.6 | 5.7 | 6.1 |
| Four towers | 19,184 | 0.3 | 4.5 | 10.3 | 12.0 |
| A tower, 24 more standing by | 4,796 | 0.6 | 3.3 | 6.5 | 7.1 |
| A tower with 500 bullet marks | 4,796 | 0.5 | 3.0 | 6.2 | 7.0 |
| An overloaded tower | 4,796 | 0.2 | 4.6 | 8.4 | 9.5 |
| Four overloaded towers | 19,184 | 0.3 | 7.4 | 16.0 | 22 |
| A fallen tower whose rubble breaks again, struck by 15 heavy balls | 4,796 | 0.9 | 3.1 | 6.6 | 8.1 |
| A brick house | 360 | 0.2 | 0.6 | 1.5 | 2.5 |
| A brick wall, its first hit | 184 | 0.2 | 0.8 | 3.8 | 9.9 |
| Four brick walls, hit in one frame | 732 | 0.2 | 2.9 | 14.2 | 25 |

### Godot

Godot 4.8 with Forward+, on an Apple M5 Pro, 2 January 2027, the quickest of 5 runs, in ms:

| What breaks | Pieces | Standing | Average | Slowest 1 in 100 | Slowest |
| --- | ---: | ---: | ---: | ---: | ---: |
| 10 blocks of concrete | 300 | 0.8 | 1.0 | 1.4 | 2.0 |
| 100 blocks | 3,000 | 0.8 | 6.6 | 12.2 | 17.4 |
| 200 blocks | 6,000 | 0.8 | 14.1 | 27 | 43 |
| A tower of 12 storeys | 4,692 | 0.8 | 2.7 | 6.2 | 7.1 |
| Four towers | 18,768 | 0.8 | 4.0 | 8.1 | 14.3 |
| A tower, 24 more standing by | 4,692 | 1.0 | 3.0 | 6.3 | 7.2 |
| A tower with 500 bullet marks | 4,692 | 1.5 | 3.6 | 8.4 | 9.0 |
| An overloaded tower | 4,692 | 0.8 | 5.5 | 11.1 | 14.2 |
| Four overloaded towers | 18,768 | 0.8 | 6.6 | 15.0 | 20.0 |
| A fallen tower whose rubble breaks again, struck by 15 heavy balls | 4,692 | 1.4 | 5.6 | 11.5 | 13.0 |
| A brick house | 688 | 0.7 | 1.6 | 3.6 | 4.6 |
| A brick wall, its first hit | 392 | 0.8 | 1.9 | 5.7 | 7.0 |
| Four brick walls, hit in one frame | 1,568 | 0.8 | 4.7 | 11.2 | 27 |
<!-- /speed-both -->

How to read them:

- **Average** is a frame while things fall: with the drawing, the shadows, the physics and the dust. A game at 60 frames a second has 16.7 ms for
  everything it does.
- **Slowest 1 in 100**: 99 of 100 frames took less than this.
- **Slowest** is the longest frame of all, most often the one in which it breaks. This is what you see as a hitch.
- **Standing** is a frame before anything breaks, with everything already there.
- This is a fast computer. On a slower one all of it takes longer, so measure on the slowest one you make your game for.

What the graphics card takes, and more numbers, such as what finer rubble, bending, cracks or a limit on moving parts cost, are in the manuals:
[Unity](unity/Documentation~/performance.md), [Godot](godot/docs/performance.md).

## How they are measured

Rupture has a benchmark in it, the same for both engines. It stands things on an empty stage, waits until they are ready, breaks them all in one frame,
and measures every frame of the five to eight seconds that follow.

- **It is a release program**, started afresh for each line, at 1920 x 1080, with nothing holding the frame rate down.
- **Every run does the same work.** The game's time moves one physics step each frame, however fast the computer is, and everything is cut from the
  same seed. At the end the places of all pieces are added up to one number, which is the same for two runs in which every piece came to lie in the
  same place. If two runs of one program differ in it, the check fails.
- **The quickest of several runs counts.** The work is the same each time, so what makes one run slower than another is some other program on the
  computer. The measuring also waits while other programs are busy.

| Case | What it is for |
| --- | --- |
| Blocks | Single things that all break in one frame: the cost of the break and of thousands of loose pieces. |
| Towers | Whole buildings that come down: how it goes when one falls, and when four do. |
| A tower in a street | What buildings cost that only stand there. |
| A tower with bullet marks | What marks cost. It has to fall exactly as the tower without them does. |
| A brick house, and brick walls | Brick, where what nothing holds up falls. The walls have stood for three seconds when they are hit, as in a game. |
| Overloaded towers | Everything on: loads that move from column to column, steel that bends, and floors that come off whole and break as they land. |

## How a slowdown is stopped

Numbers of an earlier day are kept with the code, for each engine. Before a change goes in, one command builds the benchmark with the change in it, runs all the
cases several times and compares:

```bash
zsh tools/bench.sh unity
zsh tools/bench.sh godot
```

It fails when one of these is worse than the numbers that are kept:

| What | May grow by |
| --- | --- |
| Average frame, middle frame, a frame while all stands | 10% |
| Slowest 1 in 100 | 15% |
| The break itself | 20% |
| The time to get ready | 25% |
| Graphics card, which turns its own speed up and down | 35% |
| Draw calls, triangles, chunks of rubble | 5% |
| Number of pieces | nothing |

(Very small differences in ms don't count, because two runs of the same program differ that much too.)

- What looks slower is run again, in turns with the program the kept numbers came from. Only what is slower then too counts.
- Draw calls, triangles and pieces don't depend on the computer, so they are checked on any computer. Times are compared only on the computer that
  the kept numbers came from.
- It also says when the pieces came to lie somewhere else than before, because then something about the breaking has changed.
- New numbers are kept only on purpose, and the changelog says why.

Every release is also measured against the version before it, in turns on the same Mac. Those are the numbers at the top of this page. What got slower is shown, with both numbers, before
the release is approved: [how that works](speed/README.md).

## Measure it yourself

- **Your own building, in Unity**: **Window > Rupture > Benchmark Buildings**, or a **Rupture Benchmark** in the first scene of a build.
  [How](unity/Documentation~/performance.md#run-the-benchmark).
- **Your own building, in Godot**: select it, then **Rupture > Benchmark Selected**, or run it from a command line.
  [How](godot/docs/performance.md#the-benchmark).
- **Before you build anything**: the Impact window in both says what a building will cost before you make it.
- **Your computer against ours**: `zsh tools/bench.sh unity` or `godot`, on a Mac. If you do this, or run it on Windows, the numbers are welcome in an
  [issue](https://github.com/ianiterate/rupture-destruction/issues).
