---
name: rupture-godot
description: Start here for any work with the Rupture destruction addon in Godot 4 (.NET edition, addons/rupture). Says what Rupture does, which node or call fits a task, which other rupture-godot-* skill to read, how to work with it without the editor's buttons, and the rules that apply to all of them. Use when asked to make something breakable, destructible, shatter, collapse, explode, be sliced, cut or melted, to make a wall in layers such as tiles on plaster on brick, or when a scene or script mentions Rupture, RuptureBuilding or RuptureObject.
---

# Rupture for Godot

Rupture breaks things with real physics in Godot 4.8 and later, the **.NET edition**, on Jolt. The addon is `addons/rupture`; it is C#, and a game may be
GDScript. Every setting has its use written over it in the node's source; a setting's tooltip in the inspector says the same. The manual is in
the addon's repository (`docs/`).

## Pick the right thing

| The task | Use | Skill |
| --- | --- | --- |
| One thing breaks: crate, column, pane, statue, rock, character | `RuptureObject` over its mesh | `rupture-godot-breakable-object` |
| A wall of tiles on plaster on brick, each layer breaking by itself | `RuptureLayers` round its mesh | `rupture-godot-breakable-object` |
| Bricks hang in the air above a hole, in a wall or a building | `loose_bricks_fall` on the `RuptureObject` or `RuptureBuilding` | `rupture-godot-troubleshooting` |
| A building of many meshes stands on its supports and collapses | `RuptureBuilding`, baked | `rupture-godot-buildings` |
| A body breaks what it hits (ball, vehicle, thrown thing) | `RuptureStriker` under the RigidBody3D | `rupture-godot-weapons` |
| An explosion | `RuptureCharge`, or `RuptureBuilding.Blast(point, energy)` | `rupture-godot-weapons` |
| A saw, sword or laser cut | `RuptureSaw`, `Slice` | `rupture-godot-weapons` |
| A hole, notch or core | `RuptureCarver`, `Cut`, `RemoveBox` | `rupture-godot-weapons` |
| Fire, melting, red-hot steel, a heat ray | `RuptureFlame`; `RuptureMeltable` round a mesh that sags and melts | `rupture-godot-heat` |
| Bullet holes | `RuptureBulletMarks.Leave(hit)`; by itself for a small `RuptureStriker` | `rupture-godot-weapons` |
| Dents in a car, a container, a lamp post | `RuptureDentable` under its body; steel that breaks dents by itself | `rupture-godot-weapons` |
| Scripted destruction with no striker | `RuptureTouch`, `Collapse` | `rupture-godot-weapons` |
| A shockwave, an earthquake, a zone that weakens or holds | `RuptureZone` | `rupture-godot-scene` |
| Dust, sound, score, wind, replay, restart, limits | one node each in the scene | `rupture-godot-scene` |
| What a change will cost, asked or not: many buildings, smaller pieces, more at once | the forecast, before making it | `rupture-godot-impact` |
| It does not break, breaks late or is slow | the scene check | `rupture-godot-troubleshooting` |

Do not put a `RuptureObject` inside a `RuptureBuilding`: its pieces would break twice.

## Names

- Settings that Rupture has in every engine are snake_case: `house.ragged_break`, `crate.hold_together`.
- Settings that only the Godot nodes have are PascalCase: `Matter`, `Moves`, `Inside`, `Structure`, `PieceMass`, `Enabled`.
- Methods, read-only values and signals are PascalCase, also in GDScript: `house.Collapse()`, `house.StandingShare`, `house.Broke.connect(...)`.
- Choices are numbers in GDScript and in a scene file, from 0 in the order the inspector lists them.
- If you are not sure of a name, look in `addons/rupture/nodes/<Node>*.cs`, or print `get_property_list()`. Do not guess: a wrong one in a scene file is dropped
  without a word.

In a typed GDScript variable (`var c := RuptureObject.new()`) write snake_case settings with `c.set("pieces", 40)`; in an untyped one `c.pieces = 40` works.

## Rules for every task

1. **Energies are joules, masses kilograms, sizes metres.** A hand grenade is about 0.5 MJ, a rocket a few MJ. Model at real scale: weight comes
   from the mesh's volume and its matter's density.
2. **Meshes must be closed and have thickness.** A crate is a hollow box with walls, not a solid cube, or it weighs tonnes.
3. **Give a node its settings before it enters the scene.** A `RuptureObject` starts cutting itself then.
4. **No CollisionShape3D is needed** on what breaks: it collides as what is seen of it. It is on physics layer 32: put that in the mask of your rays.
5. **Nothing in the addon may be edited to fit a game.** Put game choices in the game's own scripts.
6. **Say what it will cost before you add or recut buildings.** Forecast it and tell the person first (the `rupture-godot-impact` skill).
7. **Use opaque StandardMaterial3D or ORMMaterial3D on walls**, tiling: what comes loose is then drawn merged. A ShaderMaterial or a transparent one is
   drawn piece by piece: fine for windows.
8. **Know what should break, and what should break it.** If the person did not say, and the project does not show it, ask that first. Start with one thing,
   and test it before you do the rest.

## Working without the editor

An agent cannot click. Build first, then use the addon's command scene; everything the buttons do is there:

```bash
dotnet build                                     # after any change to C# code, and once for a new project
godot --headless --path . --import               # after adding files: Godot then knows the new classes and resources
godot --headless --path . res://addons/rupture/command/command.tscn -- check res://level.tscn
godot --headless --path . res://addons/rupture/command/command.tscn -- bake res://level.tscn House
godot --headless --path . res://addons/rupture/command/command.tscn -- cut res://level.tscn Crate
godot --headless --path . res://addons/rupture/command/command.tscn -- forecast res://level.tscn House copies=10 falling=3
```

`godot` is the .NET edition's program; on macOS often `/Applications/Godot_mono.app/Contents/MacOS/Godot`. `bake` and `cut` save the scene anew, so the
person must not have it open in the editor, or must reload it. Without a node's name they do all of the scene.

### In a scene file

A node of Rupture is a `Node3D` with a script:

```
[ext_resource type="Script" path="res://addons/rupture/nodes/RuptureObject.cs" id="1"]
[ext_resource type="Resource" path="res://addons/rupture/matter/timber.tres" id="2"]

[node name="Crate" type="Node3D" parent="."]
script = ExtResource("1")
Matter = ExtResource("2")
Moves = true
pieces = 40
hold_together = false

[node name="Mesh" type="MeshInstance3D" parent="Crate"]
mesh = SubResource("crate_mesh")
```

The matters are `concrete`, `brick`, `glass`, `timber` and `steel` in `addons/rupture/matter/`. They set weight and strength, not looks: the look is the
mesh's own material, and `Inside` that of the broken faces. Copy one to make your own.

`RuptureCharge`, `RuptureFlame`, `RuptureSaw` and the other tools are Node3D with a script in the same way; `RuptureStriker`, `RuptureWatcher` and
`RuptureRepeat` are plain `Node`.

## Always check the result

1. Run `check` on the scene and deal with every line, not only those that say ERROR: a stale bake and a part that will fall at the start are notes.
2. Play the scene and break the thing for real: a call to `Break`, a blast, a thrown body. Read `IsBroken` and `LoosePieces` on an object, `StandingShare`
   on a building, and say what you measured.
3. Look at it. A picture shows a wrong inside material, a piece hanging in the air or a building that never moved, which no number will.

For a run by itself, write a small scene whose script breaks the thing, prints and quits, and play it at one physics step a frame, so that it goes as
fast as the computer can and the same way each time:

```bash
godot --headless --path . --fixed-fps 50 --quit-after 2000 res://trial.tscn
```

```gdscript
extends Node3D

func _ready() -> void:
	var house = $House
	while not house.IsReady:
		await get_tree().physics_frame
	house.Remove(Vector3(2, 1, 3), 0.8)
	for i in 300:
		await get_tree().physics_frame
	print("standing: ", house.StandingShare)
	get_tree().quit()
```

(`--fixed-fps` is the physics rate of the project: 60 unless it was changed.) For pictures leave `--headless` out and save
`get_viewport().get_texture().get_image()` after `await RenderingServer.frame_post_draw`.

## Things a first run gets wrong

- **The first blow comes too soon.** An object is cut in the background as the scene starts: wait for `IsReady`, or save its cut.
- **The building was never baked.** The editor bakes one that is missing when the person presses Play; a run from the command line and an exported game do
  not.
- **Neighbours.** Pieces thrown from one thing strike what stands near it. Leave room, or check what stands before the next event.
- **C# did not build.** Then every Rupture node is a plain Node3D and its settings are lost when the scene is saved. Build before you open or save.
