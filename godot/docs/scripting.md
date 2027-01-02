# From a script

Every node is used from GDScript and from C# as any other.

- **Settings** go by the names in [every setting](settings.md): `house.strain = true`. Those a node has only in Godot are written with capitals, as the
  inspector's own names are in C#: `object.Matter`, `charge.Enabled`.
- **Methods and signals** have the names they have in C#: `house.Collapse()`, `house.Broke.connect(...)`.
- **Choices** are numbers in GDScript, counted from 0 in the order the inspector lists them.
- Positions are in the world, metres; energies joules, masses kilograms.

A setting may be changed while the game plays, except those that only the bake reads.

**On this page:** [a building](#a-building), [a single object](#a-single-object), [blasts and heat](#blasts-and-heat), [marks and dents](#marks-and-dents), [putting it back](#putting-it-back),
[listen](#listen), [record](#record-and-replay), [made in code](#made-in-code), [from C#](#from-c), [from a command line](#from-a-command-line).

## A building

```gdscript
@onready var house: Node3D = $House

func _ready() -> void:
	house.ragged_break = 0.8
	house.Broke.connect(func(count, at): print(count, " pieces came loose at ", at))

func saw_through_the_ground_floor() -> void:
	house.RemoveBox(Transform3D(Basis.IDENTITY, Vector3(0, 1.2, 0)), Vector3(14, 0.4, 10))

func bring_it_down() -> void:
	house.Collapse(1.0, 3.0, 1, 0)      # all of it, in 3 seconds, from the bottom up
```

| On a RuptureBuilding | What it does |
| --- | --- |
| `Break(point, radius, velocity)` | Breaks loose what is in reach and throws it that way; without the velocity it just lets go. Returns how many kg. |
| `Remove(point, radius)`, `RemoveBox(box, size)` | Takes away what is in a ball or a box: a missing column, a saw's cut. Returns how many kg. |
| `Collapse()`, `Collapse(share, seconds)`, `Collapse(share, seconds, order, seed)` | Lets go of its pieces over that time. Order: 0 weakest first, 1 from the bottom up, 2 from the top down, 3 at random. `StopCollapse()` leaves the rest standing. |
| `Slice(from, before, now, reach, width)` | What a blade cuts as it moves; a [RuptureSaw](tools.md#a-blade) calls it for you. |
| `Loaded(point, weight, push)` | Something heavy of yours came down on it there: its weight (kg) bears on the storeys below for a second and a half, and its push (N) turns them over. |
| `Restore()` | Puts it back as it stood before the first blow. |
| `StandingShare` | How much of its mass still stands, 0 to 1. |
| `Stress`, `StrainAt(point)` | With Strain on: how hard the part that is pressed hardest is pressed, and the part there. 1 is its limit. |
| `Hottest`, `TemperatureAt(point)` | Degrees C. |
| `WorldBounds`, `BlowTime` | The box that holds it; how long a blow lasts for it, s. |
| `ForecastImpact(plan)` | What it would cost the game: see [what it costs](performance.md#from-a-script). |

| Signal | When |
| --- | --- |
| `Broke(count, at)` | Pieces came loose. |
| `CollapseStarted()` | `Collapse` began. |
| `Strained(at, share)` | A part came close to its limit: creaking, falling dust. |
| `Snapped(at)` | A part snapped because of what it carried. |
| `Restored()` | It stands again. |

## A single object

```gdscript
func _on_bullet_hit(hit: Dictionary, speed: Vector3) -> void:
	var object = RuptureObject.Of(hit.rid)
	if object:
		object.Strike(hit.position, speed, 2000.0)
```

What stands of an object or a building is a body of Rupture's own, without a node: `hit.collider` is empty for it. `RuptureObject.Of` and
`RuptureBuilding.Of` say from `hit.rid` which one it is, and give null for anything else.

| On a RuptureObject | What it does |
| --- | --- |
| `Break(point)`, `Break(point, velocity)` | Breaks it, however little it was struck. |
| `Strike(point, velocity, energy)` | A blow: breaks off what its energy can. Returns whether anything came loose. |
| `ApplyDamage(energy, point, velocity)` | A bullet, a tool, a spell: what it takes adds up until it breaks. Returns whether it broke. |
| `Slice(plane, apart)` | Cuts it along a plane in the world, at once. Returns how many parts there are. `SliceSoon` works it out beside the frame. |
| `Cut(shape, place, mode)` | Cuts a convex mesh out of it. Mode: 0 Split keeps both sides, 1 Carve leaves a hole, 2 Keep leaves what was inside. `CutSoon` beside the frame. |
| `Restore()` | Puts it back whole. |
| `IsReady`, `IsBroken`, `LoosePieces` | Whether it is cut already, whether it broke, how many pieces lie about. |
| `PiecesWait` | Whether its pieces are made too and wait for the first blow. Never for one that does not fit under `pieces_ahead`: see [a level that is struck in its first seconds](performance.md#a-level-that-is-struck-in-its-first-seconds). |
| `CutNext()` | Has it cut before all others that still wait for it, for what the player comes to next. What is struck goes first by itself. |
| `BreakEnergy`, `Mass`, `Volume` | What it takes to break it (J), what it weighs (kg), cubic metres. |
| `Damage`, `DamageShare` | With Damage Adds Up: so far (J), and as a share of what breaks it. |
| `Temperature`, `StrengthLeft` | Degrees C; the share of its strength that heat has left it. |

Signals: `Broken(at)`, `Damaged(damage)`, `Sliced(parts)`, `Restored()`.

A piece or a part that was cut off is a body without a node. To slice what a blade meets, whatever it is, give `RuptureObject.SliceMet` the
`rid` of what your ray or query found:

```gdscript
RuptureObject.SliceMet(hit.rid, Plane(Vector3.UP, hit.position), 0.5)
```

It returns whether there was something of Rupture's to slice.

## Blasts and heat

```gdscript
RuptureBuilding.Blast(point, 6.0e6)                      # joules: a grenade about 0.5 MJ, a rocket 5 MJ
RuptureFlame.At(point, 0.6, 2500.0, delta)               # each physics step: metres, degrees C, seconds
```

One call reaches every building, object and loose body in range. For a blast with a reach, a delay or a shield use a [RuptureCharge](tools.md#a-blast)
and call its `Explode()`.

## Marks and dents

```gdscript
var hit := get_world_3d().direct_space_state.intersect_ray(query)
RuptureBulletMarks.Leave(hit)                            # a bullet hole, as its material has it
$Car/Dentable.Dent(hit.position, direction, 400.0)       # metal that nothing breaks, J
```

See [marks, cracks and dents](marks.md).

## Fields

```gdscript
$Shockwave.Fire()                                        # a RuptureZone that waits: a wave, an earthquake, a gust
$Shockwave.Stop()
$Quake.shake = 0.3                                       # its settings can be changed at any time
var sways: Vector3 = $Quake.ShakingAt(position)          # how the ground speeds up there, m/s2: for a camera, lamps, sounds
var burnt: float = $Shockwave.DamageAt(position)         # J for each cubic metre in this step: for a thing of your own
```

`Acting` says whether it acts now, `Moving` how many loose bodies it moves, and `StrengthAt(point)` how strongly it acts there, 0 to 1. See
[fields](tools.md#fields).

## Putting it back

```gdscript
RuptureLimits.RestoreAll()      # all of it, and the rubble it left
```

Nothing is cut again, so a level starts anew without being loaded. Your own things, a ball or a vehicle, you put back yourself, in the same physics step.

## Listen

A **RuptureWatcher** in the scene hears of everything:

```gdscript
func _ready() -> void:
	$Watcher.Fractured.connect(func(at, energy, matter, volume): score += int(volume * 100.0))
	$Watcher.Exploded.connect(func(at, energy, radius): $Camera.shake(at, energy))
	$Watcher.Struck.connect(func(at, velocity): pass)
```

## Record and replay

```gdscript
$Replay.Record()
# ... the destruction ...
$Replay.Stop()
$Replay.Play(0.25)              # in slow motion
$Replay.PlaySpeed = 1.0         # and at full speed from here
$Replay.Rewind()                # or backwards
$Replay.Moment = 1.5            # or straight to a moment, in seconds
```

`IsRecording`, `IsPlaying`, `Duration` and `Bodies` say how it is going, and the signal `Finished(backwards)` that it is done.

## Made in code

```gdscript
var crate := RuptureObject.new()
crate.Matter = load("res://addons/rupture/matter/timber.tres")
crate.set("pieces", 40)
var mesh := MeshInstance3D.new()
mesh.mesh = BoxMesh.new()
crate.add_child(mesh)
add_child(crate)
```

Give it its settings before it enters the scene: it starts cutting itself then. A building that is made in code has to be baked before it can break:
`building.BakeParts()`, a matter of seconds, so not in the middle of a game.

## From C#

The nodes are in the namespace `Rupture`, with the same names. What C# has besides:

| Call | What it does |
| --- | --- |
| `RuptureSamples.Building()`, `Tower()`, `Column()`, `Glass()` | Something to try it with. Add it to the scene; bake the first two. |
| `RuptureChecker.Check(root)` | What the Rupture Check dock lists. |
| `RuptureImpact.Forecast(plan)` | The forecast, as an object. |
| `RuptureBench.Run(node)` | The benchmark. |

## From a command line

For a build script, and for an AI agent that has no hand to press a button with. Build the project first (`dotnet build`).

```bash
godot --headless --path . res://addons/rupture/command/command.tscn -- bake res://level.tscn
```

| After the `--` | What it does |
| --- | --- |
| `bake SCENE [NODE]` | Bakes the scene's buildings, or only that one, and saves the scene. |
| `cut SCENE [NODE]` | Saves the cut of its RuptureObjects, or only of that one. |
| `check SCENE` | Says what will not break as it is meant to. It ends with 1 if something cannot work. |
| `forecast SCENE NODE copies=10 falling=3` | What that building costs the game. |
| `skills [FOLDER]` | Installs the skills for AI agents. |

Saving a scene this way writes it anew, as the editor does. Do not run it on a scene that is open in the editor: the editor would save its own over it.

[Back to the manual](manual.md)
