# Rupture Field

A zone that acts on everything inside it. Pick its shape, how it fades to its edge, when it acts, and what it does: each effect is a number, and 0 is off. With a wave speed it goes through its zone as a front, as a shockwave does. Several fields in one place add up.

![A shockwave going down a street](../images/shockwave.jpg)

**Add it:** GameObject > Rupture > Field, and pick a ready-made one: **Shockwave**, **Earthquake**, **Gust**, **Weak Zone**
or **Hold in Mid-Air**. They wait to be set off: by the **Fire** button in Play mode, or by `Fire()` from a script or an event. Demo scenes: `17 Shockwave`, `18 Earthquake`.

The Inspector says on top, in plain words, what the field does as it is set, and what its damage breaks. Its effects stand in two
groups: what it does to loose things, and what it does to buildings and objects. Each is a number, and at 0 it says "off". Turn on
as many as you like; several fields in one place add up.

| | Loose things | Buildings and objects |
| --- | --- | --- |
| **Outward**, **Forward**, **Spin**, **Lift** | moves, as do dust and small debris | drives what its damage breaks |
| **Hold** | stops in mid-air, and goes on when it ends | nothing |
| **Damage** | nothing | parts let go of each other at half of what their material takes, and break at all of it. What holds is cracked |
| **Weaken** | nothing | parts lose this share of their strength until they are restored |
| **Load** | nothing | parts weigh more while it acts |
| **Temperature** | nothing | parts get hot, as in the heat of a [Rupture Heater](RuptureHeater.md) |
| **Shake** | slides and tumbles | every storey is pushed sideways, the higher ones more |

A field never makes a building fall by itself. It breaks, weakens or loads parts, and the building's own loads decide
what comes down. For **Load** and **Shake** turn on **Strain** on the [Baked Building](BakedBuilding.md): without it a load does
nothing, and an earthquake only brings down what tips over. The scene check says so.

```csharp
shockwave.Fire();                                      // it begins at its middle and goes out
quake.shake = 0.3f; quake.lasts = 10f; quake.Fire();   // ten seconds of a strong earthquake
quake.Stop();                                          // or until you say so
Vector3 ground = RuptureField.ShakingAt(camera.position);   // m/s2: for the camera, lamps, sound
float here = gust.StrengthAt(flag.position);                // 1 is full strength: for a flag, a tree
```

## On part of a window, or one part of a wall

A field may be as small as you like, from a **Radius** of 1 cm. One that is smaller than a part of a building works wherever it touches that
part, and does to all of it what it does there. So a ball of 10 cm on a wall breaks out the pieces it touches and leaves the rest
standing, and a thin box, column or path goes through a wall like a blade. A Breakable Object with **Hold Together** loses the pieces there; one
that breaks whole breaks whole.

How small the hole can be is decided by the pieces the building was baked in: **Piece Mass** on the Breakable Building, and
**Glass Pieces** for windows. At 0 most windows are one piece, and go as a whole when a corner is touched; at 20 a part goes and
the rest stays in its frame, cracked. What is loose already is reached by its middle, however small the field.

## Before Play

Its outline shows in the Scene view, thick while it is selected and faint where something stands before it. The Inspector shows the settings that do something as the others are: **Wave Length** once there is
a **Wave Speed**, **Size** for a box. **Preview field** in its Inspector runs it without the game: move the slider, and
you see how far its wave has come and what each part of the baked buildings has got of what it can take, from green to
red. Red breaks or gives way. A building that is not baked yet is named, with a button that bakes it. It is worked out by the code that runs in play, for the building as it stands: what falls after
the first parts are gone is what Play is for. Cover (**Shielded By**) is not counted.

## Waves

With a **Wave Speed** the field goes through its zone as a front: from the middle outward, or along a box, a plane or a
path. **Wave Length** is how much of it there is behind the front. Each part gets the whole of the damage once, however fast the
wave is and whatever the frame rate.

What a wave breaks goes along with it, by its **Outward**, **Forward**, **Spin** and **Lift**: a blast in the street drives windows and walls into the rooms
behind them, and one inside a room drives them out. A wall, a pane or a floor goes straight out of its own plane, because pressure works square on a
surface. The harder the wave is than what the part can take, the more of its push is left for that. With all four at 0 what breaks drops where it stood.

For a blast that looks real, set **Falloff** to Quick, so that the near corner is hit much harder than the far one, and place the field where the charge would
be. **Shielded By** gives cover behind other things; a building's own walls and floors do not shield the rooms behind them.

## Earthquakes

**Shake** is how hard, **Shake Rate** how quick. Every building answers at its own rate: about 3.5 a second for one of 10 m and 1.3 for
one of 40 m. So a slow earthquake brings down the tall ones and a quick one the low ones. Buildings that hold are not seen to
sway. The shaking follows a fixed pattern: the same earthquake brings the same down every time.

## What it costs

A field that touches nothing costs one search each physics step. **Wakes Rubble** costs the most, because rubble in the
zone then stays loose parts instead of being merged into the ground. All fields together break no more than 48 parts in a step,
the nearest to their middle first.

## Your own objects

```csharp
sealed class Lamp : MonoBehaviour, IRuptureFieldTarget
{
    public Bounds WorldBounds => new(transform.position, Vector3.one);
    void OnEnable() => RuptureField.Register(this);
    void OnDisable() => RuptureField.Unregister(this);
    public void InField(RuptureField field) => broken |= field.DamageAt(transform.position) > 5000f;   // J for each m3, this step
}
```

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| **Where** |  |  |
| Shape | `Ball` | The zone it works in: a ball, a box, an upright column, all that is in front of it, or a path along its children. |
| Radius | `10` | How far it reaches, m: from the middle of a ball, the axis of a column or the line of a path, or forward from a plane. It may be much smaller than what it is on, a corner of a window or one part of a wall: it breaks the parts that it touches. The object's scale does not count. |
| Size | `(10, 10, 10)` | With Box: its size, m. |
| Height | `10` | With Column: how tall it is from this object upward, m. |
| Falloff | `Even` | How it weakens from its middle to its edge. |
| Core | `0` | How far from the middle it stays at full strength before it begins to weaken, as a share of the way to the edge, 0 to 1. |
| Noise | `0` | How uneven it is, 0 to 1. At 1 some patches get nothing and others up to twice as much. |
| Noise Size | `5` | How large those patches are, m. |
| Noise Speed | `1` | How fast those patches move, m/s. |
| **What it does to loose things** |  |  |
| Outward | `20` | How hard it pushes loose things away from its middle, m/s2. Negative: it pulls them in. Light and heavy ones speed up alike. |
| Forward | `0` | How hard it pushes loose things forward, m/s2: the way it faces (Z), or along its path. Negative: backward. |
| Spin | `0` | How hard it swings loose things round its upright axis (Y), or round its path, m/s2. Negative: the other way. |
| Lift | `0` | How hard it lifts loose things, m/s2. Above 9.8 they rise: that is what gravity pulls them down with. Negative: it presses them down. |
| Hold | `off` | It stops loose things where they are, in mid-air too, and lets them go on as they went once it ends or they are out of it. |
| **What it does to buildings and objects** |  |  |
| Damage | `0` | How much it damages what stands, kJ/m3 (for each cubic metre of it). What has taken half of what breaks its material lets go of the parts beside it, and at all of it goes to pieces: glass at 2, brick at 40, concrete at 150, timber at 200, steel at 2000. A field that ends, or passes as a wave, gives this once; one that stays gives it every second, and it adds up. |
| Weaken | `0` | The share of its strength that it takes from every part it reaches, 0 to 1, until the building or object is restored. What cannot carry its load any more gives way: with Strain on a building part by part, without it a storey at a time. |
| Load | `0` | How much more all that stands in it weighs on what carries it, times its own weight, as long as it acts: 1 makes it twice as heavy. |
| Temperature | `0` | How hot it is in the middle, degrees C: what it reaches gets hot as in the heat of a Rupture Heater. 0: it heats nothing. |
| Shake | `0` | How hard it shakes the ground, as a share of gravity: 0.1 is a light earthquake, 0.3 a strong one, and at 0.6 little stays up. It pushes every storey of a building sideways, the higher ones more, and what cannot carry that gives way: with Strain on part by part, without it only what tips over. Loose things slide and tumble. |
| Shake Rate | `2` | How quickly it shakes to and fro, times a second. It shakes hardest the way it faces (Z). A building suffers most from a rate near its own: about 3.5 for one of 10 m, 1.3 for one of 40 m. |
| **When** |  |  |
| From Start | `on` | It acts from the start of the scene, or whenever it is switched on. Off: it waits until Fire() is called. |
| Delay | `0` | The time before it begins, seconds. It is counted in physics steps, so it begins in the same step whatever the frame rate. |
| Lasts | `0` | How long it acts, seconds. 0: until it is stopped or switched off, or its wave has passed. |
| Wave Speed | `0` | It goes through its zone as a wave of this speed, m/s. 0: it acts everywhere at once. |
| Wave Length | `5` | How long that wave is, m: it acts on what is this far behind its front. 0: on all that is behind it. |
| **Which things it touches** |  |  |
| Affects | `Everything` | Only things on these layers are touched. |
| Only Tag | `""` | Only things with this tag are touched. Empty: any. |
| Heaviest | `0` | Loose bodies heavier than this are left alone, kg. 0: none are. |
| Shielded By |  | Things on these layers give cover to what is behind them. Nothing: the field goes through walls. |
| Moves Dust | `on` | Whether dust, chips and small debris are moved too (RuptureDust, RuptureDebris). |
| Wakes Rubble | `off` | Whether it also moves rubble of buildings that has come to rest, where it pushes harder than the rubble's weight holds it. That costs the most of all it can do: such rubble stays loose parts, and is not merged as long as it lies in this zone. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `Acting` | `bool` | Whether it acts now. |
| `Waiting` | `bool` | Whether it was fired, and its `delay` is not over yet. |
| `Moving` | `int` | How many loose bodies it moved, or held, in the last physics step. |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `Fire()` | `void` | Has it act, after its `delay`: for as long as it `lasts`, or until its wave has gone through its zone. One that acts already begins anew. |
| `Stop()` | `void` | Has it stop. `Fire` has it act again. |
| `StrengthAt(Vector3 at)` | `float` | How strongly it acts on a place in this physics step: 1 is all of what it is set to, 0 nothing. For a game's own things. |
| `static Register(IRuptureFieldTarget target)` | `void` | Make a target known to fields (call it in the target's OnEnable). Registering twice does nothing. |
| `static Unregister(IRuptureFieldTarget target)` | `void` | Forget a target (call it in the target's OnDisable). |
| `DamageAt(Vector3 at)` | `float` | The damage it does at a place, J for every cubic metre there: for a game's own `IRuptureFieldTarget`, which adds it up each time it is asked and breaks when that is more than it can take. Returns: j/m3, 0 where it does none. |
| `static ShakingAt(Vector3 at)` | `Vector3` | How the ground speeds up at a place in this physics step, m/s2, with all fields that `shake` there: for a game's own camera, lamps or sounds. Returns: level, and zero where nothing shakes. |

[Back to the manual](../index.md)
