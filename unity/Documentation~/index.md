# Rupture manual

Rupture breaks things in Unity with real physics. A building is cut in the Editor into every piece it can
break into and then stands on its own supports until something takes them away. A single object (a column,
a pane, a crate, a character) breaks with one component and no bake.

![A building coming down](images/collapse.jpg)

## Start here

| Page | What is in it |
| --- | --- |
| [Getting started](getting-started.md) | Your first breakable object and your first building, step by step. |
| [The demos](demos.md) | The testing hall, with everything Rupture does and every option to turn while it plays, and eighteen small scenes to read and copy from. |
| [Render pipelines](render-pipelines.md) | Built-in, Universal and High Definition: what works where. |
| [From code](scripting.md) | The calls a game makes, by task. |
| [Performance](performance.md) | What breaking costs, measured: the benchmark, one machine's numbers, and how to stay inside a frame. |
| [Troubleshooting](Troubleshooting.md) | What you may see when something is wrong, why, and what to do. |
| [Skills for AI agents](../Skills~/README.md) | Seven skills that tell an AI coding agent how to work with Rupture. **Window > Rupture > Install AI Skills** copies them into the project. |

## Components

Things that break:

| Component | Use it for |
| --- | --- |
| [Breakable Object](components/BreakableObject.md) | One mesh that breaks while the game runs, with no bake. Animated meshes too. |
| [Breakable Building](components/BreakableBuilding.md) | A building made of many meshes, cut ahead in the Editor. |
| [Breakable Piece](components/BreakableElement.md) | One piece of a building that differs from the rest. |
| [Breakable Layers](components/BreakableLayers.md) | A wall in layers, such as tiles on plaster on brick: each breaks by itself, and falls when what it is fixed to is gone. |
| [Breakable Decoration](components/BreakableDecoration.md) | Tiles, icing, signs on a building or an object: drawn only, and they break along with the piece they sit on. |
| [Baked Building](components/BakedBuilding.md) | The baked building in play: what a game calls. |

Things that break them:

| Component | Use it for |
| --- | --- |
| [Rupture Projectile](components/RuptureProjectile.md) | A body that breaks what it hits by its mass and speed. |
| [Rupture Blade](components/RuptureBlade.md) | Cutting along a plane. |
| [Rupture Cutter](components/RuptureCutter.md) | Cutting with a shape: a hole, a notch, a core. |
| [Rupture Bomb](components/RuptureBomb.md) | An explosion, with [Blast Options](components/BlastOptions.md). |
| [Rupture Activator](components/RuptureActivator.md) | Breaking along a path, with no striker. |

In the scene:

| Component | Use it for |
| --- | --- |
| [Rupture Foundation](components/RuptureFoundation.md) | A box that marks what stays fixed. |
| [Rupture Dust](components/RuptureDust.md) | Dust at every break and blast. |
| [Rupture Marks](components/RuptureMarks.md) | Bullet marks, a look for each material, that go with their piece when it falls. |
| [Dentable Object](components/DentableObject.md) | Metal that blows dent and nothing breaks: a car, a container, a lamp post. |
| [Rupture Sound](components/RuptureSound.md) | Your clips at every break, strike and blast. |
| [Rupture Wind](components/RuptureWind.md) | Blowing loose pieces, dust and small debris along. |
| [Rupture Vortex](components/RuptureVortex.md) | Swinging loose pieces round and up. |
| [Rupture Field](components/RuptureField.md) | A zone or a wave that pushes, holds, damages, weakens, loads, heats or shakes all that is in it: a shockwave, an earthquake, a gust. |
| [Rupture Heater](components/RuptureHeater.md) | Fire or a hot laser: what it reaches softens, bows and gives way. |
| [Meltable Object](components/MeltableObject.md) | A mesh that sags and bends when it is hot, and melts into a liquid that runs, pools and sets. |
| [Rupture Recorder](components/RuptureRecorder.md) | Recording a break and playing it back from the whole building on, or backwards. |
| [Rupture World](components/RuptureWorld.md) | The same blows, the same collapse, every round. |

Settings, made for you with defaults:

| Component or asset | Use it for |
| --- | --- |
| [Rupture Manager](components/RuptureManager.md) | Layers, limits and the time breaking may take in a frame. |
| [Rupture Benchmark](components/RuptureBenchmark.md) | Measuring what breaking costs on a machine, with its [results](components/RuptureBenchmarkResult.md). |
| [Debris](components/RuptureDebris.md) | The small visual rubble. |
| [Rubble Field](components/RubbleField.md) | Settled rubble merged into the ground. |
| [Rupture Material](components/RuptureMaterial.md) | What a thing is made of, with its [Fracture Style](components/FractureStyle.md). |

The component pages are written from the source by `Documentation~/generate.py`, so their tables match the
code.

## Requirements

Unity 6.5 (6000.5) or later. The Built-in, Universal and High Definition render pipelines. Tested in the
Editor on macOS with Unity 6.5 and 6.7.
