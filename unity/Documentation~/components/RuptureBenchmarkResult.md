# Benchmark Result

What one run of the `RuptureBenchmark` measured: a number of objects standing, then all broken in the same frame. Times are in milliseconds; a time or count of 0 was not available where it ran (see the benchmark's page in the manual).

One of these for each run of the [Rupture Benchmark](RuptureBenchmark.md) (a number of objects, or of buildings with one chunk setting), in its `Results`.

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Objects | `0` | How many objects stood and were broken. |
| Pieces | `0` | Loose pieces in the scene after the break; for buildings, the pieces they are made of. |
| Chunk Size | `1` | The size of the chunks the buildings crumbled into (1, the usual one, where objects were broken). |
| Chunk Amount | `1` | The number of those chunks, as a share of the usual (1 where objects were broken). |
| Debris | `0` | The most chunks and other visual debris in the scene at once (buildings only). |
| Ready Seconds | `0` | How long the objects took to be cut and made ready after they were made, seconds. |
| Standing Ms | `0` | Mean frame time while they all stood whole, ms. |
| Break Ms | `0` | The time the calls that broke them took together, ms: the pause in the frame of the break. |
| Mean Ms | `0` | Mean frame time over the seconds after the break, ms. |
| Median Ms | `0` | The frame time half of those frames stayed under, ms. |
| One Percent Ms | `0` | The frame time 99 in 100 of those frames stayed under, ms: what a stutter feels like. |
| Worst Ms | `0` | The slowest of those frames, ms. |
| Gpu Ms | `0` | Mean time the graphics card took to draw a frame after the break, ms. |
| Gpu Worst Ms | `0` | The longest the graphics card took over one of those frames, ms. |
| Main Thread Ms | `0` | Mean time of the main thread in a frame after the break, ms. |
| Render Thread Ms | `0` | Mean time of the render thread in a frame after the break, ms. |
| Physics Ms | `0` | Mean time the physics engine took in a frame after the break, ms (development builds and the Editor). |
| Draw Calls | `0` | Mean number of draw calls in a frame after the break. |
| Batches | `0` | Mean number of batches drawn in a frame after the break (0 under a scriptable render pipeline, which does not count them). |
| Set Pass Calls | `0` | Mean number of shader passes set in a frame after the break. |
| Triangles | `0` | Mean number of triangles drawn in a frame after the break. |
| Shadow Casters | `0` | Mean number of objects drawn into shadow maps in a frame after the break (the Built-in pipeline only). |
| Moving At End | `0` | Pieces still moving when the measuring ended. |
| Standing Mb | `0` | Memory in use over the empty stage while the objects stood whole, cut and ready, MB (development builds and the Editor). |
| Memory Mb | `0` | Memory in use over the empty stage with every piece loose, MB (development builds and the Editor). |
| Checksum |  | A number made from where every piece was when measuring ended. Two runs that did the same work end with the same one, and only such runs compare fairly. |
| Steps | `string.Empty` | Rupture's own steps and the time each took in a mean frame after the break, as text. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `Fps` | `float` | Mean frames a second after the break. |

[Back to the manual](../index.md)
