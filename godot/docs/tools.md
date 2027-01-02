# What breaks things, and what goes with it

| Node | What it is |
| --- | --- |
| [RuptureStriker](#something-that-hits) | Under a RigidBody3D: that body breaks what it runs into. |
| [RuptureCharge](#a-blast) | A blast, where it stands. |
| [RuptureSaw](#a-blade) | A blade: cuts along a plane. |
| [RuptureCarver](#a-cut-with-a-shape) | Cuts a shape out of an object: a hole, a notch, a core. |
| [RuptureTouch](#destruction-along-a-path) | A ball that breaks what it reaches while it is moved. |
| [RuptureFlame](#fire) | A fire or a hot beam. |
| [RuptureWindBox, RuptureTwister](#wind) | Move what is loose. |
| [RuptureZone](#fields) | A field: a shockwave, an earthquake, a gust, a zone in which everything gets weak or is held in the air. |
| [RuptureFoundationBox](#held-up-for-good) | What is in it is held up for good. |
| [RuptureBulletMarks](marks.md#bullet-marks) | How many bullet marks there are, how large, and your own look for them. They come without it too. |
| [RuptureDentable](marks.md#dents) | Under a body of your own: its metal dents. |
| [RuptureDustCloud, RuptureSmallDebris](#dust-and-small-debris) | Dust and chips; the small bits that lie about. |
| [RuptureSounds](#sounds) | Your sounds at every break. |
| [RuptureWatcher](scripting.md#listen) | Signals for every break, strike and blast in the scene. |
| [RuptureReplay](#record-and-play-back) | Records a collapse and plays it, forwards or backwards. |
| [RuptureLimits](#limits) | How much may go on at once. |
| [RuptureRepeat](#the-same-collapse-every-time) | The same blows, the same collapse. |

All are in the **Rupture** menu above the 3D view. The 3D view shows what each of them reaches; click the lines to select the node. While the game
runs from the editor, the inspector says what a node is doing, with a button to try it at once.

Energies are joules, masses kilograms, sizes metres.

## Something that hits

Put a **RuptureStriker** under a RigidBody3D. The body then breaks what it runs into, the more the heavier and the faster it is, and loses the speed
it gives away. Tick Continuous Cd on a fast one. One up to 12 cm across, a bullet, needs that not: it strikes the first thing on its way, however fast it is, and only that.
Of a building it breaks only the part it hits, and only what its energy pays for: a shot takes glass out of a window and leaves the wall round it, a rifle's round marks brick and a cannon's breaks a hole in it. A body without a striker lies on a building and on its rubble, and breaks nothing. One as small as a bullet leaves a
[mark](marks.md#bullet-marks) on what it does not break.

For something that is driven, tick **Vehicle**: it also clears the space its hull is about to fill. **Drives Over** is how high the rubble may be that
goes under it, **Headroom** the space cleared over it.

What a wall costs the body, and how what it breaks flies on ahead of it, is set on the building, under Struck: `strike_energy_cost`, `strike_carry`,
`strike_lift`, `strike_spread`.

## A blast

A **RuptureCharge** goes off when `Explode()` is called, after its `delay`, or by itself with `explode_at_start`. It breaks what is in reach and throws
what is loose.

**The reach is short unless you set it.** With `radius` at 0 it follows from the energy and is never more than 8 m; the inspector says it, and the 3D view
shows it (the fainter ball is how far it throws).

| Energy | Reach |
| --- | --- |
| 0.5 MJ, a grenade | 1.0 m |
| 2 MJ, the default | 1.6 m |
| 5 MJ, a rocket | 2.2 m |
| 50 MJ, a demolition charge | 4.8 m |

So put it inside or against what it should break. Under Options: `falloff`, `shielded_by` (what stands on these layers protects what is behind it), `affects`
(only these layers), `tag` (only nodes in this group), `chaos`.

## A blade

A **RuptureSaw** cuts whatever breakable thing it passes through along its plane. Put it where the blade is and make it as large as the blade (Size, thin
along its Plane Axis); the 3D view shows its plane. Then move it, or put it under the machine that carries it.

- An **object** is sliced in two at the exact place, and each part can be sliced and broken again.
- A **building** gets a slot as wide as Kerf Width, straight through its pieces, and what no longer stands on anything comes down. With Whole Pieces on it loses every piece the blade touches, for a saw on a vehicle that has to drive through the gap.

`CutMade` tells of every cut. A cut that is level leaves the upper part standing on the lower one, as it would in reality. Tilt the blade, or set
Push Apart, and it slides off.

## A cut with a shape

A **RuptureCarver** cuts the shape of the mesh under it out of every RuptureObject it reaches, when `Cut()` is called or with `cut_at_start`. Without a mesh it
is a cube. The shape has to be convex, and simple: every face is a slice. `mode` says what stays: **Carve** makes a hole, **Split** keeps both the hole's
rest and the plug, **Keep** only the plug. Out of a baked building it takes the pieces that
lie in the shape's box (`cut_buildings`). From a script, `RemoveBox` and `Remove` on a building do the same without a node.

## Destruction along a path

A **RuptureTouch** is a ball (`radius`) that sets off whatever it reaches every `every` seconds, with its `energy` and `push`. Move it with an animation or a
script: a crack that runs up a wall, the path of a creature, a demolition on time.

To bring a whole building down on cue, call its `Collapse()`.

## Fire

A **RuptureFlame** heats what is within its radius, or with a Range what a beam along its forward axis meets. What gets hot loses its strength by its matter.

| What | Hot | Too hot |
| --- | --- | --- |
| A building | The hot parts carry less, and with Strain on they leave their load to their neighbours. Steel bows, all of it glows. | A part gives way. |
| A RuptureObject | It takes less to break it. | It breaks by itself. |
| A [RuptureMeltable](objects.md#something-that-melts) | It sags and bends. | It melts, runs and sets. |

| Matter | Softens | Fails | Melts | Takes on heat in |
| --- | --- | --- | --- | --- |
| Steel | 400 °C | 900 °C | 1400 °C | 4 s |
| Concrete | 300 | 1000 | 1500 | 20 s |
| Brick | 500 | 1200 | 1600 | 25 s |
| Glass | 500 | 700 | 1000 | 5 s |
| Timber | 200 | 350 | never | 8 s |

These are round numbers for a game, and heating goes many times quicker than in a real fire: do not judge a real building by them. They are settings of
the [matter](settings.md#rupturematter), and its inspector draws them as a curve.

The flame's inspector lists what it reaches, with the seconds until each softens and gives way. **Preview heat** shows it in the 3D view without running
the game. Walls between do not shield. Flames, smoke and how a fire spreads are your game's own.

## Wind

A **RuptureWindBox** blows along the arrow in its box, with gusts. A **RuptureTwister** swings things round a column of air, draws them in and lifts them. Both move
what is loose, and dust and small debris too. What stands stays, and so does rubble that has become part of the ground.

## Fields

A **RuptureZone** is a field: it acts on everything inside it. The Rupture menu over the 3D view has five ready-made ones: **Shockwave**, **Earthquake**,
**Gust**, **Weak Zone** and **Hold in Mid-Air**. They wait until `Fire()` is called; tick From Start and it begins by itself.

The inspector says on top, in plain words, what the zone does as it is set, and which materials its damage breaks.

Pick its **Shape** (a ball, a box, an upright column, all that is in front of it, or a path along the nodes under it) and how it fades
to its edge. With a **Wave Speed** it goes through its zone as a front. Then say what it does. Each effect is a number, 0 is off, and
zones in one place add up:

| Setting | What it does |
| --- | --- |
| Outward, Forward, Spin, Lift | Moves what is loose, dust and small debris too, and drives what its damage breaks. |
| Hold | Stops what is loose in mid-air, and lets it go on when it ends. |
| Damage | Breaks parts, in kJ for each cubic metre: glass at 2, brick at 40, concrete at 150, timber at 200, steel at 2000. At half of that they let go of each other. |
| Weaken | Takes this share of their strength from the parts it reaches, until they are restored. |
| Load | Makes what stands weigh more while it acts. |
| Temperature | Heats, as a flame does. |
| Shake, Shake Rate | An earthquake: how hard, as a share of gravity, and how many shakes a second. |

A zone never makes a building fall by itself. It breaks, weakens or loads parts, and the building's own loads decide what comes down.
What it damages and does not break shows [cracks](marks.md#cracks).
For Load and Shake switch **Strain** on: without it a load does nothing, and an earthquake only brings down what tips over.

What a wave breaks goes along with it: a blast in the street drives windows and walls into the rooms behind them, and one inside a room drives them
out. A wall, a pane or a floor goes straight out of its own plane, because pressure works square on a surface. With Outward, Forward, Spin
and Lift at 0 what breaks drops where it stood. For a blast that looks real set **Falloff** to Quick, so that the near corner is hit much harder than the
far one. **Shielded By** gives cover behind other things; a building's own walls and floors do not shield the rooms behind them.

A zone may be as small as you like. One that is smaller than a part of a building works wherever it touches that part, and does to all of it
what it does there: a ball of 10 cm on a wall breaks out the pieces it touches and leaves the rest standing, and a thin box goes through
a wall like a blade. How small the hole can be is decided by the bake: **Piece Mass** on the RuptureBuilding, and **Glass Pieces** for
windows. At 0 most windows go as a whole when a corner is touched; at 20 a part goes and the rest stays in its frame, cracked. An object
with **Hold Together** loses the pieces there, one that breaks whole breaks whole.

**Preview field** in the inspector runs the zone without the game. Move the slider: the 3D view shows how far its wave has come, and
colours each part of the buildings by what it has got of what it can take. Red breaks or gives way.

Every building answers an earthquake at its own rate: about 3.5 shakes a second for one of 10 m, 1.3 for one of 40 m. So a slow earthquake brings
down the tall ones and a quick one the low ones. Those that hold are not seen to sway.

```gdscript
$Shockwave.Fire()
$Earthquake.shake = 0.3
$Earthquake.Fire()
var ground: Vector3 = $Earthquake.ShakingAt($Camera.global_position)   # m/s2, for the camera
```

Rubble that has come to rest stays where it is, unless **Moves Settled** is on. That costs the most of all a zone can do.

`demo/shockwave.tscn` and `demo/earthquake.tscn` show it, and [every setting](settings.md#rupturezone) is listed with its default.

## Held up for good

What lies in a **RuptureFoundationBox** never falls for want of support: the end of a bridge, a sign on a wall. Bake a building again after moving the box.

It holds every RuptureObject it reaches into, wherever the box is in the tree, and an object with even one piece in it no longer stands on its base. So a box round
the hinges of a door that also reaches into the wall keeps those bricks for good, and the rest of the wall falls once it is cut off from them. Keep the box out of the
wall, or put a second one along the wall's base. **Show Links** draws the fixed pieces, and the scene check names a box that reaches into more than one object.

## Dust and small debris

- **RuptureDustCloud**: one anywhere in the scene gives off dust and chips for every break and blast. Most In The Air bounds what the graphics card has to do:
  dust close to the camera fills the screen many times over.
- **Small debris** is not bodies. It is drawn, falls, bounces and lies still, and nothing collides with it. How light a piece of a building has to be for that
  is up to the building's `debris_below`. A **RuptureSmallDebris** in the scene says how many bits there may be (`capacity`), on which layers they land
  (`ground`), and how they go. `RuptureSmallDebris.Throw(point, velocity, count, material)` throws a handful for a blow of your own.
- **Settled rubble** is frozen where it lies and after a while becomes part of the ground: it costs no physics, and other things still lie on it. A blow frees
  what is only frozen. To have the small pieces and the chunks disappear after a while instead, set
  [Piece Life](manual.md#small-rubble-that-disappears) on the building.

## Sounds

A **RuptureSounds** plays one of your sounds at every break, strike and blast, louder the more broke, on the audio bus you choose. One in a scene is enough.

A [matter](settings.md#rupturematter) can have `Sounds` of its own, so that glass sounds as glass and timber as timber. They come before those in Breaking.

## Record and play back

Add a **RuptureReplay**. `Record()` starts, `Stop()` ends, `Play()` shows it again, `Play(0.25)` at quarter speed, and `Rewind()` runs it backwards. When a rewind
reaches the start, every building stands again. A playback only shows: the game goes on from where it was. With `keep_last` on it always holds the last
seconds, ready for a killcam. What a recording needs is kept out of sight: call `Forget()` when you are done with it.

## Limits

A **RuptureLimits** bounds what may go on at once, for the whole scene. Without the node the usual limits hold.

| Setting | What it does |
| --- | --- |
| `max_bodies` | How many parts of buildings move at once (1200). Past it the smallest become small debris. On phones `max_bodies_web_and_phones` counts (300). |
| `max_settled` | How much settled rubble is kept (1500). |
| `adapt_bodies` | Lowers that limit while the physics takes more than `physics_share` of a frame at `frame_rate_to_keep`, or while parts are loose and whole frames are longer than that; at its lowest, settled rubble is merged sooner. For machines you do not know. |
| `max_loose_pieces` | How many loose pieces of single objects there may be; the oldest go first. 0, the default: no limit. |
| `break_budget` | How long breaking may take in one frame, ms; what does not fit breaks in the next one. 0, the default: no limit. |
| `pieces_ahead` | How many pieces of single objects are made while they still stand (3000), so that the frame of a break is shorter. Each takes a few kB. 0: they are made in the blow. |
| `pieces_ahead_time` | How long a frame works on making them, ms (0.5). |
| `max_steps_per_frame` | Under load the game slows down for a moment instead of falling behind. |
| `freeze_behind`, `remove_behind` | For a camera that does not look back (a runner, a flight): what is out of view and behind it is stopped, or taken away. |
| `vehicle_ignores_below` | Rubble lighter than this does not stop what is on the Vehicle Layer. |

`RuptureLimits.RestoreAll()` puts back everything that broke, and clears the rubble: a level begins again without being loaded.

## The same collapse every time

The same blows give the same collapse, on one computer. But a physics engine keeps the order in which the last round left things, and a second round can end
otherwise. For a puzzle, a score or a test put one **RuptureRepeat** in the level: every `RestoreAll()` then begins in a physics world that is new.

- Put your own things back, the ball and the vehicle, in the same step as `RestoreAll()`, and strike in physics steps, not on timers.
- `RoundBegan` tells you when the new world is there. Ask `get_world_3d()` again for what you keep of it, its space or its direct state.
- Give a RigidBody3D its speed with `linear_velocity` or `apply_impulse`, not with a force that was added earlier.

On another kind of processor, or after an update of the engine, the physics may round differently.

## Layers

- A building, an object and their large pieces are on physics layer **32**. For a ray of your own, include it in the mask.
- Light rubble is on layers **29** and **30**: it does not collide with itself, nor with what is on the Vehicle Layer.
- Rigid and character bodies that enter the scene are made to meet these layers by themselves.
- Choose from layers 1 to 28 for your own. The masks on nodes (`affects`, `shielded_by`, `broken_by`, `cut_layers`, `records`) are ordinary Godot layer masks.

[Back to the manual](manual.md)
