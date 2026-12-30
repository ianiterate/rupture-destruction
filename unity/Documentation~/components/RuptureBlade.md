# Rupture Blade

A blade: put it on an object with a collider (a trigger, or a solid one) and whatever breakable thing it passes through is cut along its plane. A `BreakableObject` is sliced in two, the parts sliceable again; pieces that hold together are struck loose along the cut; a baked building is left with a slot; a game's own breakable is cut through `IRuptureBladeTarget`. Move it by hand, by animation or on a vehicle. For one cut from code, call `Cut` or `BreakableObject.Slice`.

![A blade that has passed through three columns](../images/blade.jpg)

**Add it:** GameObject > Rupture > Blade makes one ready to use: a thin trigger box, a kinematic Rigidbody
and the blade. Demo scene: `4 Blade`.

The orange plane in the scene view is where it cuts. Move the object by hand, by animation or on a vehicle.
A trigger needs a Rigidbody on the blade or on what it meets, or Unity sends no trigger event: the menu item
adds a kinematic one.

```csharp
blade.CutMade += (b, target) => sparks.Play();
blade.Cut(breakable);                                              // one cut now, wherever the blade is
breakable.SliceSoon(new Plane(Vector3.up, hit.point), 0.5f);       // or with no blade at all
```

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Plane Axis | `BladeAxis.X` | The axis of the blade's own that its cutting plane is square to: a flat disc lying on the ground has Y. |
| Cut On Leaving | `off` | Cut when the blade has passed right through and leaves the object (on), or as soon as it touches (off). |
| Push Apart | `0.5` | The speed the two sides of a cut are pushed apart with, m/s. |
| Cooldown | `0.3` | The shortest time between two cuts of the same thing, seconds. |
| Cut Layers | `Everything` | The blade cuts only things on these layers. |
| Thinnest Part | `0.05` | Parts thinner than this are not cut again, m: stops a blade resting in a cut from shaving slivers. |
| Kerf Width | `0.1` | How wide a slot the blade takes out of a baked building, m. 0: it leaves buildings alone. |
| Whole Pieces | `off` | Whether the blade takes every piece of a baked building it touches out whole (on), or saws through them and leaves a slot as wide as its kerf (off). On suits a saw on a vehicle that has to drive through the gap. |
| Strike Energy | `2000` | The energy the blade strikes pieces that hold together with, J. 0: it leaves them alone. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `Cuts` | `int` | How many cuts the blade has made. |
| `Plane` | `Plane` | The blade's cutting plane now, world space. |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `Cut(IRuptureBladeTarget target)` | `bool` | Cut one thing along the blade's plane, now, wherever the blade is. Returns: true if it was cut; false if the blade missed it, it cannot be cut, or it was cut within the cooldown. |

## Events

| Event | Type | When it is raised |
| --- | --- | --- |
| `CutMade` | `System.Action<RuptureBlade, IRuptureBladeTarget>` | Raised for each cut the blade makes: the blade, and what it cut (a Breakable Object, a held piece, a building, a game's own). A Breakable Object's own Sliced event gives the parts. |

[Back to the manual](../index.md)
