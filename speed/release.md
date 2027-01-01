Walls in layers, and brick that falls when nothing holds it up.

**What's new**

- **Loose Bricks Fall.** In a wall of brick, a brick now stands only on what is under it, or leans out a little from the one beside it. Before, bricks could hang from the ones above a hole. Arches, and the bricks over a window, stay until what they lean on is gone. Concrete, steel and timber are as they were. In Unity it is on for a wall you add in the Editor. In Godot it is off for a single wall until you turn on `loose_bricks_fall`: what it costs there is not measured yet.
- **The same for whole buildings.** The brick over a hole comes down and the concrete frame stays. It is on for new buildings: those you bake for the first time in Unity, and those made with **Rupture > A Building** in Godot. The ones you have fall exactly as they did until you turn it on, and they need no new bake for it. More falls, so it costs more: most buildings hardly notice, large walls of nothing but brick have slower slowest frames (four mills that come down: 14 to 20 ms), and a brick wall under many heavy balls takes up to half as much again for each frame (all measured in Unity). One tick turns it off.
- **Walls in layers.** Tiles on plaster on brick, each breaking by itself: a light blow takes off tiles, a heavy one goes through, and what loses the wall behind it falls. Put **Breakable Layers** (Unity) or a **RuptureLayers** node (Godot) on a plain wall and list the layers.
- **Fixed in Unity: a heavy ball strikes the nearest thing first.** It could give its full blow to the inner leaf of a wall and what was left to the outer one.
- **Fixed in Godot: a game could close without warning**, once in very many times, while a blade or a sweep asked the physics what it touched.

**How to update**

- Unity: Package Manager, Rupture, **Update**.
- Godot: [download the addon](https://github.com/ianiterate/rupture-destruction/archive/refs/heads/godot-addon.zip), put its `addons/rupture` in the place of yours, and build again.

On a wall or building you already have, and on any single wall in Godot, turn on **Loose Bricks Fall** yourself.

Everything that changed: [Unity](https://github.com/ianiterate/rupture-destruction/blob/main/unity/CHANGELOG.md), [Godot](https://github.com/ianiterate/rupture-destruction/blob/main/godot/CHANGELOG.md).
