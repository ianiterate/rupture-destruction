# Measurements

The Godot version beside the Unity version. What things cost in a game is in [What it costs](performance.md).

## One tower, the same in both

One 12-storey tower (4,796 pieces, 732 elements, 1,361 t) that was baked in Unity is brought down here by taking its front columns
away. The code of the collapse is `../../unity/Runtime/Baked`, linked: the same for both engines. The tower itself
(`demo/tower/tower.bin`, 109 MB) is not in git.

Run it with `../../tools/godot-tower.sh --steps 600 --out times.csv`. `--merge 0` draws every loose part by itself, `--reach 0` lets
the cracks of a landing run up its whole height, `--shots folder` keeps a picture of each step.

### Measured, 2026-12-27

Apple M5 Pro, 1280 x 720 window, one physics step a frame, the 550 steps after the blow, milliseconds. Each cell is the average / what
95% of the frames stay under / the worst frame, over three runs with nothing else running.

| | Godot 4.8, as it is | Godot, loose parts not merged | Unity 6.7, Mono player |
| --- | --- | --- | --- |
| all the work of a frame on the processor | 3.3 to 3.8 / 6.5 to 7.4 / 16 to 20 | 5.3 to 5.9 / 12 to 13 / 20 to 31 | 3.2 / 5.8 / 12.3 |
| of that Rupture's own code | 2.3 to 2.8 / 5.1 to 6.3 / 14 to 19 | 3.1 to 3.5 / 9.3 to 10 / 16 to 30 | |
| of that the physics engine | 0.9 / 1.5 / 2.1 | 0.9 / 1.5 / 2.0 | 0.8 on average |
| of that handing it to the graphics card | 0.1 / 0.2 / 0.4 | 1.4 to 1.6 / 2.0 to 2.3 / 2.5 to 3.3 | |
| the graphics card | 1.4 to 3.1 / 2.4 to 3.5 / 3.0 to 3.6 | 1.9 to 3.6 / 2.8 to 4.2 / 4.2 to 4.3 | |

- For Godot this is the work that was done, not the time between two frames: that is set by the screen. Unity's is the whole frame of a
  player that does not wait for the screen. It was measured before the last faults in the shared code were fixed, on the same day.
- Merged drawing (`MergedDraw.cs`) is what brought Godot level with Unity. Every piece of this tower has its own shape, so without it
  there are thousands of draws.
- The graphics card takes less or more for the same frames as its clock goes up and down.
- The same blow gives the same fall in every run, merged or not: 10 pieces stand, 902 parts lie, 3,768 became debris.

## The benchmark in both

The same benchmark, which breaks the same things in both, each a release program. [What it costs](performance.md#one-computers-numbers) has the rest.

<!-- short -->
A frame while it falls, on an Apple M5 Pro at 1920 x 1080, average and slowest 1 in 100, in ms:

| | Unity | Godot |
| --- | ---: | ---: |
| A tower of 12 storeys, some 4,700 pieces | 2.5 / 5.7 | 2.7 / 6.0 |
| Four such towers at once | 4.5 / 10.2 | 4.0 / 8.7 |
| One tower, with 24 more that stay up | 3.2 / 6.5 | 3.0 / 6.3 |
| 100 blocks of concrete, 3,000 pieces | 4.3 / 5.4 | 6.5 / 11.1 |
<!-- /short -->

The average frame of a collapse is not far apart; the slowest frames are longer in Godot. Loose pieces of single objects cost three to four times as much in Godot: each is a node's worth of drawing and a body that
tells of its contacts, and Godot takes longer for both.

## Not the same as Unity

- The two physics engines answer the tower's stump differently: here it goes over, in Unity it comes down on itself.
- Godot gives no usable impulse for many contacts; `Contacts.cs` works one out.
- Two things that are into each other are pushed apart by Godot at once, as far as it takes. `Rigidbody.Heard.cs` (`PushedOut`) holds
  that to `maxDepenetrationVelocity`, as Unity does.
- The tower sets `landingCrackReach` to 6 m. At 0, the default in both versions, it comes apart in upright slices as it lands.
- There is no Burst: its jobs run as plain C#.
- Three settings of Unity's Rupture Manager are not there: Ready For First Blow (tried: no frame got shorter), Ready To Burst and Merge Loose Pieces. In Godot the pieces made ahead wait switched
  off, and each loose piece is drawn by itself.
- Godot ran as the editor's program, not as an exported game. Export templates were not downloaded.
