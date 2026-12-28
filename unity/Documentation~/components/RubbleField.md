# Rubble Field

Where settled rubble ends up. Loose parts that have come to rest are merged, a batch at a time, into the mesh of the ground cell they lie in: one renderer and one static collider per cell instead of a body, a handful of colliders and a draw call per piece. Merged rubble stays for good and costs next to nothing, so a heap can stay a heap. Its collision mesh is cooked off the main thread; the parts it replaces stay until it is in place, so nothing resting on them falls through.

One per scene, made on first use. `Rupture.Baked.BakedBuilding` feeds it by itself (see its `mergeSettledAfter`); other code can merge its own rubble with `Begin`.

**Add it:** only to change a default. One is made the first time rubble settles.

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Cell Size | `16` | Side of a ground cell, m: rubble lying in one cell shares one mesh. |
| Max Triangles | `2000000` | Most triangles of merged rubble kept in the scene. Past it, the oldest batches go, seen and solid alike. |
| Join Above | `4` | A cell with more separate batches than this, left alone for a couple of seconds, has its smallest batches joined. |
| Join Triangles | `40000` | Most triangles joined into one mesh in one go (joining copies them on the main thread). |
| Shadows | `On` | Whether merged rubble casts shadows. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `static Instance` | `RubbleField` | The scene's rubble field (made on first use). |
| `static Triangles` | `int` | Triangles of merged rubble in the scene. |
| `static Renderers` | `int` | Renderers the merged rubble is drawn with (one per cell once a cell has been joined). |
| `static InFlight` | `int` | Batches being merged right now (their collision meshes are still being cooked). |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `static Rehearse(Material material, Vector3 at)` | `void` | Realtime global illumination (measured with URP's Surface Cache GI) takes one long frame, a fifth of a second on the graphics card, the first time a mesh it has not seen enters a scene after loading. Merged rubble is such a mesh. This shows it one ahead of time: a speck of the given material at a point (under a building, say), there for half a second. Call it shortly after a level has loaded; once per scene is enough. |
| `static Preload(Mesh mesh)` | `void` | Read a mesh's vertices ahead of time (as a level loads), so merging rubble drawn with it never has to in the middle of play. The mesh must be readable. Rubble of a mesh that was not read here is read on first use. |
| `Begin(Vector3 at)` | `Batch` | Start a batch for the cell a point lies in. Add what is drawn and what is solid, then `Commit`. |
| `CellOf(Vector3 at)` | `long` | The cell a point lies in, as a key (parts with the same key can share a batch). |
| `Commit(Batch b, Action inPlace)` | `void` | Build the batch's meshes and have its collision cooked off the main thread. `inPlace` is called in the frame the merged rubble is in the scene: remove the parts it replaces then, not before. |
| `static Clear()` | `void` | Remove all the merged rubble in the scene, and drop what is on its way in: for a level put back as it started (see `BakedBuilding.RestoreAll`). |

[Back to the manual](../index.md)
