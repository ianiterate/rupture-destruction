# Rupture for Godot

Buildings that come down by their own weight, in Godot 4.8 (the .NET edition, Jolt physics). The Unity version is the reference;
both run the same C# code, and this folder holds what is Godot's own.

**In development.** It does what the Unity version does, but for [a few things](docs/measurements.md#not-the-same-as-unity). Buildings are baked in the editor and broken by blows, blasts, cuts, fire and whatever rolls into
them; what is cut off falls as one part and breaks where it lands. Single things (a column, a vase, a character) break without baking. Loads move to
the neighbours, beams snap, steel bows and melts. What does not break yet shows bullet marks, cracks and dents. There is dust, sound, wind, a recording that plays both ways, a forecast of what a change will cost and
a benchmark that measures it.

Open the project and press Play for the testing hall: fourteen chapters with everything Rupture does, and every option to turn while it plays. The [manual](docs/manual.md) says how to use it on a building of your own.

| Folder | What |
| --- | --- |
| `addons/rupture/nodes/` | What a game uses, each a node: `RuptureBuilding` (with `RuptureElement`, `RuptureDecoration`, `RuptureFoundationBox`), `RuptureObject` (with `RuptureBricks`), `RuptureLayers`, `RuptureMeltable`, `RuptureDentable`; what breaks them: `RuptureStriker`, `RuptureCharge`, `RuptureSaw`, `RuptureCarver`, `RuptureTouch`, `RuptureFlame`, `RuptureZone`; round it: `RuptureDustCloud`, `RuptureSounds`, `RuptureSmallDebris`, `RuptureBulletMarks`, `RuptureWatcher`, `RuptureWindBox`, `RuptureTwister`, `RuptureReplay`, `RuptureRepeat`, `RuptureLimits`; and the resources `RuptureMatter`, `RuptureWallLayer`, `RuptureStructure`, `RuptureCut` |
| `addons/rupture/editor/`, `play/` | The menu, the inspector's buttons and previews, the handles, the docks for checking and for the forecast; the buttons that work in play |
| `addons/rupture/impact/`, `bench/` | What a change will cost, and the benchmark that measures it |
| `addons/rupture/command/`, `skills/` | A command line for build scripts and AI agents, and the skills that tell an agent how to use Rupture |
| `addons/rupture/matter/`, `looks/` | Concrete, brick, glass, timber, steel; how dust and hot pieces are drawn |
| `addons/rupture/bake/` | From the nodes under a building to a pre-cut one |
| `addons/rupture/engine/` | What the shared code runs on: `unity/` stands in for the parts of Unity it asks for, the rest does it with Godot's physics and drawing |
| `addons/rupture_check/` | For who works on Rupture: runs the editor's side by itself and keeps pictures |
| `showcase/` | The testing hall: `chapters/`, the `tools/` to break things with, the panel that shows every option (`options/`), and the hall itself |
| `demo/` | 20 small demos and their list (`demos.tscn`). The `.py` files write the scenes. `demo/tower` is the tower that is measured |
| `CHANGELOG.md`, `docs/` | What changed; the manual, every setting, what it costs, and how that compares with the Unity version |
| `tests/`, `analysis/` | The automatic tests (`../tools/godot-tests.sh`); the code analyzers (`../tools/godot-analyze.sh`, always 0 findings) |

The shared code is compiled from the Unity package beside this folder (`../unity`).
A game does not need that folder: `../tools/godot-release.sh <project>` puts the addon with all its code into a project.

## Licence

Free for anything that earns no money. $15 once, for one person and all their projects, in Unity and Godot, when you earn money with what you made:
[buy a licence](https://ianthedev.itch.io/rupture). A company that earned EUR 500,000 or more last year needs a
company licence: $249, once, for everyone in the company.
It is not open source. The terms are one page: [LICENSE.md](LICENSE.md).
