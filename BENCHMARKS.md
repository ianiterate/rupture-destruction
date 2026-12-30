# Benchmarks

What Rupture costs, how that is measured, and what keeps a new version from being slower than the last.

- [The numbers](#the-numbers)
- [How they are measured](#how-they-are-measured)
- [How a slowdown is stopped](#how-a-slowdown-is-stopped)
- [Measure it yourself](#measure-it-yourself)

## The numbers

<!-- both -->
### Unity

Unity 6.7 with its Universal Render Pipeline, on an Apple M5 Pro, 30 December 2026, the quickest of 5 runs, in ms:

| What breaks | Pieces | Standing | Average | Slowest 1 in 100 | Slowest | Graphics card |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 10 blocks of concrete | 300 | 0.2 | 0.6 | 0.7 | 9.7 | 0.2 |
| 100 blocks | 3,000 | 0.2 | 4.3 | 5.3 | 32 | 1.4 |
| 200 blocks | 6,000 | 0.2 | 8.1 | 9.8 | 63 | 2.6 |
| A tower of 12 storeys | 4,796 | 0.2 | 2.5 | 5.7 | 7.4 | 1.1 |
| Four towers | 19,184 | 0.3 | 4.5 | 10.2 | 12.1 | 1.9 |
| A tower, 24 more standing by | 4,796 | 0.5 | 3.2 | 6.5 | 7.7 | 1.6 |
| A tower with 500 bullet marks | 4,796 | 0.5 | 2.9 | 6.2 | 6.7 | 1.1 |
| An overloaded tower | 4,796 | 0.2 | 4.5 | 8.3 | 9.5 | 1.7 |
| Four overloaded towers | 19,184 | 0.3 | 7.3 | 16.2 | 22 | 2.1 |
| A fallen tower whose rubble breaks again, struck by 15 heavy balls | 4,796 | 0.9 | 3.2 | 12.2 | 13.9 | 1.4 |

### Godot

Godot 4.8 with Forward+, on an Apple M5 Pro, 30 December 2026, the quickest of 5 runs, in ms:

| What breaks | Pieces | Standing | Average | Slowest 1 in 100 | Slowest | Graphics card |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 10 blocks of concrete | 300 | 0.9 | 1.0 | 1.3 | 2.8 | 0.9 |
| 100 blocks | 3,000 | 0.9 | 6.9 | 10.6 | 19.8 | 3.3 |
| 200 blocks | 6,000 | 0.9 | 13.5 | 22 | 45 | 4.8 |
| A tower of 12 storeys | 4,692 | 0.8 | 2.7 | 6.0 | 6.9 | 1.3 |
| Four towers | 18,768 | 0.9 | 4.0 | 8.7 | 13.9 | 1.9 |
| A tower, 24 more standing by | 4,692 | 1.2 | 3.0 | 6.3 | 7.0 | 1.6 |
| A tower with 500 bullet marks | 4,692 | 1.6 | 3.7 | 8.3 | 9.3 | 1.6 |
| An overloaded tower | 4,692 | 0.8 | 5.5 | 11.3 | 14.0 | 2.3 |
| Four overloaded towers | 18,768 | 0.9 | 6.5 | 15.0 | 18.5 | 2.0 |
| A fallen tower whose rubble breaks again, struck by 15 heavy balls | 4,692 | 1.5 | 5.5 | 11.5 | 13.0 | 2.4 |
<!-- /both -->

How to read them:

- **Average** is a frame while things fall: with the drawing, the shadows, the physics and the dust. A game at 60 frames a second has 16.7 ms for
  everything it does.
- **Slowest 1 in 100**: 99 of 100 frames took less than this.
- **Slowest** is the longest frame of all, most often the one in which it breaks. This is what you see as a hitch.
- **Standing** is a frame before anything breaks, with everything already there.
- This is a fast computer. On a slower one all of it takes longer, so measure on the slowest one you make your game for.

More numbers, such as what finer rubble, bending, cracks or a limit on moving parts cost, are in the manuals:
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
| Overloaded towers | Everything on: loads that move from column to column, steel that bends, and floors that come off whole and break as they land. |

## How a slowdown is stopped

The numbers above are kept with the code, for each engine. Before a change goes in, one command builds the benchmark with the change in it, runs all the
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

## Measure it yourself

- **Your own building, in Unity**: **Window > Rupture > Benchmark Buildings**, or a **Rupture Benchmark** in the first scene of a build.
  [How](unity/Documentation~/performance.md#run-the-benchmark).
- **Your own building, in Godot**: select it, then **Rupture > Benchmark Selected**, or run it from a command line.
  [How](godot/docs/performance.md#the-benchmark).
- **Before you build anything**: the Impact window in both says what a building will cost before you make it.
- **Your computer against ours**: `zsh tools/bench.sh unity` or `godot`, on a Mac. If you do this, or run it on Windows, the numbers are welcome in an
  [issue](https://github.com/ianiterate/rupture-destruction/issues).
