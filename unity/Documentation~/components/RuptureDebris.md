# Debris

Thousands of small pieces of rubble that cost almost nothing: they have no object and no physics body and never touch each other. They fly, fall, bounce and slide on the ground they were thrown over, and are drawn in one or two calls. For everything too small to matter to play but that makes a blow look heavy: <code>RuptureDebris.Burst(point, velocity, 30, material);</code> One is made by itself the first time debris is thrown. When the scene is full the oldest pieces out of sight go first, and a piece in view sinks into the ground rather than vanishing.

**Add it:** only to change a default. One is made the first time something throws debris.

Under the Universal Render Pipeline all debris is drawn in one or two draw calls. Under the Built-in and
High Definition pipelines it is drawn instanced with each material's own shader, one call per kind of
debris. See [Render pipelines](../render-pipelines.md).

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Capacity | `8000` | Most pieces alive at once. |
| Reserve | `400` | Pieces kept free for the next blow: past capacity less this, the oldest pieces start to go. |
| Sink Time | `1.5` | Seconds a piece in view takes to sink into the ground when it has to go. |
| Bounce | `0.25` | How much of its falling speed a piece keeps when it bounces. |
| Friction | `6` | How quickly a piece sliding on the ground slows, per second. |
| Shadow Distance | `38` | Pieces nearer the camera than this (m) cast shadows; the rest do not. |
| One Call | `on` | Draw all debris in one or two calls (near pieces with shadows, far ones without), from an atlas of the materials it is thrown in. Needs the Universal Render Pipeline; without it, or switched off, debris is drawn in runs per material and shape. |
| Ground | `Everything` | Layers that count as ground for where pieces land. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `static Instance` | `RuptureDebris` | The scene's debris (made on first use). |
| `static Active` | `int` | Pieces alive right now. |
| `static DrawCalls` | `int` | Batched draw calls the debris made last frame. |
| `static InOneCall` | `bool` | Whether all debris is being drawn in one or two calls (see `oneCall`). |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `static Burst(Vector3 point, Vector3 velocity, int count, Material material, DebrisShape shape = DebrisShape.Chunk, float spread = 3f, Vector2? size = null, float scatter = 0.4f, float ground = float.NaN)` | `void` | Throw a handful of pieces from a point: sizes and directions scattered round the velocity given. |
| `static Emit(Vector3 position, Quaternion rotation, Vector3 size, Vector3 velocity, Vector3 spin, Material material, DebrisShape shape = DebrisShape.Chunk, float ground = float.NaN)` | `void` | Throw one piece of a given size (m, along its own axes). |
| `static GroundAt(Vector3 point)` | `float` | The height debris thrown over a point will land at: the highest thing under it that stays put (not a rigid body, nothing that can break). |
| `static Clear()` | `void` | Remove every piece of visual debris at once. |
| `static Warm(Material material, DebrisShape shape = DebrisShape.Chunk)` | `void` | Have the graphics card prepare the draws of one kind of debris ahead of time (a material and a shape), so the first blow that throws it does not hitch. Call it as a level loads, once per kind. |

[Back to the manual](../index.md)
