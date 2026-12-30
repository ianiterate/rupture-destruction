# Marks, cracks and dents

What does not break yet shows what it has been through. It is a look and no more: with or without it the same blow gives the same collapse.

| What you see | On what | Where from |
| --- | --- | --- |
| [Bullet marks](#bullet-marks) | Everything: buildings, objects, and bodies of your own | A small [striker](tools.md#something-that-hits), or a ray and one call |
| [Cracks](#cracks) | Buildings and objects of concrete, brick, timber or glass | By themselves |
| [Glass that is shot out in parts](#glass) | Buildings with **Glass Pieces** | By itself |
| [Dents and bent steel](#dents) | Steel in buildings, objects of steel, and with a **RuptureDentable** any body of your own | By themselves |

While a tower falls they take about 0.2 ms of a frame, and nothing while it stands: see [what it costs](performance.md#one-computers-numbers).

They work in the Forward+, the Mobile and the Compatibility renderer. In Compatibility a mark only darkens what it is on, so fresh concrete does not
show paler round it.

## Bullet marks

![Bullet marks in concrete, brick, timber, steel and glass, and on a round tank](images/marks.jpg)

A [RuptureStriker](tools.md#something-that-hits) no wider than a bullet leaves a mark by itself on what Rupture knows and it does not break. Untick
**Leaves Marks** on one that should not. A gun that works with rays asks for one:

```gdscript
var hit := get_world_3d().direct_space_state.intersect_ray(query)
RuptureBulletMarks.Leave(hit)                # a rifle bullet; it looks as what was hit has it
RuptureBulletMarks.Leave(hit, 0.02)          # a heavier round, a larger mark
```

It returns whether there was something to leave it on. An empty `hit` is fine. Include layer 32 in the ray's mask, or it goes through what is loose:
see [layers](tools.md#layers).

- Concrete chips, brick breaks out in crumbs, timber splinters along its grain, glass gets a small hole in a web, steel a clean round hole.
- A mark is pressed onto the surface itself. It goes round a corner, stays on its piece when that breaks off and falls, and goes when the building or
  object is put back whole.
- On a body of your own it lies on the MeshInstance3D nearest to the point: under the body, above it or beside it. A mesh of more than 40,000 points
  is not read, and a GridMap, a CSG shape or a terrain has no mesh to read: there the mark is a flat picture.
- `RuptureBulletMarks.Clear()` takes all of them away.

Put a **RuptureBulletMarks** in the scene (**Rupture > Bullet Marks**) only to change something: `most`, how many there may be, after which the oldest goes;
`size`, how large they are; `widest` and `slowest`, which strikers leave them.

**Marks of your own:** give that node a **Sheet** and its **Hollows**. Both are sheets of four by four, laid out as `addons/rupture/looks/marks.png` and
`marks_normal.png`: from the bottom row up three marks each for chipped, crumbled, splintered and pierced, and in the last column four stars for glass. In
the first, middle grey leaves the surface as it was, darker and lighter change it, and alpha says how much of the mark there is. Import it without sRGB.

## Cracks

![Cracks in concrete and brick, a hole in a wall with cracks round it, and a pane that a shot took a part of](images/cracks.jpg)

Concrete cracks in a web, brick in steps along its mortar, timber along the grain, glass from edge to edge. The cracks run where the thing will come apart.

- **A building** cracks round what was struck out, where a blow too weak to break it lands, where a [field](tools.md#fields)
  damages it and, with **Strain**, where a part carries close to all it can.
- **An object** cracks where a blow too weak to break it lands. With **Damage Adds Up** they grow with the damage, and with **Hold Together** they run on
  from the hole a blow left. It must be cut ahead, as it is by default. An animated character shows none.

`show_cracks` turns them off.

## Glass

Set **Glass Pieces** on a RuptureBuilding, 20 is good, and bake again. A shot then takes out part of a pane, and the rest stays in its frame, cracked. The
glass carries nothing of what is above it. A building from the Rupture menu has it from the start. With 0, as in buildings you made before, a small pane
stays whole until it all goes.

## Dents

![A tank before and after a blow, with the bullet marks on it gone in with the metal](images/dents.jpg)

Steel does not crack. In a building, columns and beams of steel bow and twist where something heavy strikes near them and, with **Strain**, under more than
their load. An object of steel dents, bends and
stays in one piece however hard it is hit; `blows_break_steel` on it lets blows break it, and its pieces are then bent too. `show_dents` turns the bending off.

For metal that nothing breaks, a car, a container, a lamp post, put a **RuptureDentable** under its body (**Rupture > Dentable**). Every mesh under that body
then dents where something strikes it, where it strikes something, and where a blast is near.

```gdscript
$Car/Dentable.Dent(hit.position, direction, 400.0)       # joules: a hammer, a kick, a ray gun
$Car/Dentable.Dented.connect(func(at): $Clang.play())
$Car/Dentable.Restore()                                  # out of the body shop
RuptureDentable.RestoreAll()                             # all of them
```

- A dent is as deep as the energy of the blow pushes plate in, and as wide as what struck it is large. `softness` exaggerates.
- A mesh five times as long as it is thick also bends, and twists when it was struck beside its middle.
- Only the look changes: the body weighs and collides as before.
- Your MeshInstance3D shows a dented copy of its mesh, with its own materials, and gets its own mesh back when the dents are taken out. If your game gives
  it another mesh meanwhile, that one is left alone.
- A mesh with a skeleton or blend shapes, or with more than 40,000 points, does not dent. What is never struck costs nothing.

[Back to the manual](manual.md)
