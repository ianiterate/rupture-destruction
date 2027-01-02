"""The hand-written part of each component page: how to add it, a picture, an example.

generate.py puts each part between the class's summary and the tables it takes from the source.
Each entry: (class name, page title, source files, the part in Markdown).
"""

PAGES = [
    ('BreakableObject', 'Breakable Object', ['Runtime/BreakableObject*.cs'], '''
![Three columns breaking](../images/column.jpg)

**Add it:** Add Component > Rupture > Breakable Object, on an object with a closed mesh. Or
GameObject > Rupture > Sample Column for one that is set up. Demo scenes: `1 Column`, `2 Glass`.

Select it and the scene view shows the pieces it will break into before you press Play. **Pieces** sets how
many, **Crack Width** opens the cracks, the orange handle is the point they crowd around.

```csharp
var breakable = crate.AddComponent<Rupture.BreakableObject>();   // concrete unless its material says otherwise
breakable.Break(hit.point, shotVelocity);                        // break it now
breakable.ApplyDamage(2000f, hit.point);                         // or wear it down, with Damage Adds Up
breakable.SliceSoon(new Plane(Vector3.up, hit.point));           // cut it in two
breakable.Broken += (b, point) => PlayCrash(point);              // what a game listens to
Rupture.BreakableObject.RestoreAll();                            // everything back whole
```

It breaks by itself when something strikes it with more energy than its material takes: a collision, a
[Rupture Projectile](RuptureProjectile.md), a [Rupture Bomb](RuptureBomb.md), a [Rupture Blade](RuptureBlade.md).

![A column that holds together](../images/column-held.jpg)

With **Hold Together** on (the default), a blow frees only the pieces round the point struck and the rest
stands, as the middle column does here. Turn it off for an object that shatters whole.

## A wall of brick

A brick wall that holds together has two settings of its own. With **Loose Bricks Fall** (on, on a component added in the
Editor; tick it on those you already have) a brick stands only on what is under it, or leans out a little from one
beside it: **Bricks Stick Out**, about one brick. It never hangs from the bricks above, so what is over a hole comes down
until its edge can carry itself, in steps. An arch, or the bricks over a window, stay as they were built until what
they lean on is gone. What comes down does so in clumps of a few bricks. It needs a material that is Masonry, such as the package's Brick.
A [Baked Building](BakedBuilding.md#brick-that-does-not-hang) has the same two settings.

Tiles or plaster on that wall are Breakable Objects of their own, with **Fixed To** set to what is behind them. A light blow
then takes off tiles and leaves the brick, and where the brick goes, what was fixed to it falls. For a plain wall
[Breakable Layers](BreakableLayers.md) sets all of that up.

```csharp
plaster.fixedTo = brick;      // before they are struck
tiles.fixedTo = plaster;
brick.looseBricksFall = true;      // off on a component that is added while the game plays
```

- A laser or a blade that cuts the wall does not cut its coats: cut each. The same holds for `Strike` and `ApplyDamage`.
- A coat that is sliced itself is two objects from then on, which stand or fall by themselves: they are not fixed to the wall any more.
- Destroying the wall's object or switching it off does not let its coats fall. Break it instead.

## The look of the pieces

![Two broken balls: left with Keep Surface off, right with it on](../images/surface.jpg)

With **Keep Surface** on (it is, on a component added in the Editor) the outside of each piece keeps the
mesh's own normals, UVs, vertex colours and materials: a smooth ball stays smooth. Off, the outside gets flat
faces with the texture laid on in metres, in the first material. A script that adds the component in play
sets `keepSurface` itself.

Several renderers can break as one body: list them in **Cut Together**. A biscuit of two halves with cream
between them breaks with the same cracks through all three, and each piece is one body. **Insides** gives each
material its own broken face, in the order of the materials.

```csharp
biscuit.SetActive(false);                                  // set up before it cuts itself
var b = biscuit.AddComponent<Rupture.BreakableObject>();   // on the lower half
b.keepSurface = true;
b.cutTogether.Add(cream); b.cutTogether.Add(upperHalf);
b.insides.Add(crumb); b.insides.Add(creamInside); b.insides.Add(crumb);
b.openSpeed = 0.6f;                                        // the pieces part, so that the cut shows
biscuit.SetActive(true);
```

What only sits on it (icing, pearls) is a child with a [Breakable Decoration](BreakableDecoration.md): it
weighs nothing, and is cut where the crack runs.

**Open Speed** parts all pieces from the middle, the farthest at that speed and the rest in proportion, light
and heavy alike. With **Bricks** as the pattern, **Bricks** takes a Brick Layout made for the texture; empty, it
is a plain running bond.

## Cracks and dents before it breaks

![Cracks in concrete, brick and timber, a hole in a wall with cracks round it, a cracked pane, and one that a shot took a part of](../images/cracks.jpg)

A blow too weak to break it shows. Concrete cracks in a web round the point, brick along its mortar, timber along the
grain, glass from edge to edge, and the cracks run where it will come apart later. With **Hold Together** they also run on
from the hole a blow left. Steel does not crack: it is dented, a long thin piece bends, and it stays in one piece however
hard it is hit, unless you switch on **Blows Break Steel**; the pieces are then bent too. Blades, lasers, great heat and
`Break` part it either way. Cracks and dents are a look and no more. **Show Cracks** and **Show Dents** turn it off.

- With **Damage Adds Up** the cracks and dents grow with the damage.
- The cracks need the pieces, so the object must be cut ahead (it is, by default). A skinned mesh shows neither.
- For metal that nothing breaks there is the [Dentable Object](DentableObject.md); for bullet marks, [Rupture
  Marks](RuptureMarks.md).

## Animated meshes

![Two swaying masts, one broken whole, one with its pieces on its bones](../images/animated.jpg)

Put it on the object with the Skinned Mesh Renderer. With **Skinned Cut** set to **Ahead** (the default)
the mesh is cut in its rest pose before any blow, in the background or with Save Cut, and the bone that
carries each piece is noted. When it breaks, each piece is put where its bone is at that moment and thrown
with the bone's own motion, so nothing is cut at the blow: the 180 pieces of the two masts in the picture
break in about 20 ms, wherever the sway has them. Demo scene: `8 Animated`.

- Each piece moves with one bone, so at a sharp bend the pieces of two bones meet with a small gap or
  overlap. **In Pose** cuts at the moment of the blow instead, in the exact pose to the vertex, and the blow
  waits for that cut.
- With **Hold Together** and **Follow Bones**, the pieces stay on their bones and go on moving with the
  animation until a blow strikes them off, as the mast on the right does.
- The mesh must be readable, closed, and have a bind pose for each bone (any rigged model has). Blend shapes
  are not part of the rest pose.
- The mesh itself has no collider: give the bones colliders for bodies to hit.

## Cutting with a shape

![A round and a square hole carved through a wall](../images/carve.jpg)

`Cut` cuts with any convex mesh instead of one plane: a box, a cylinder, a wedge. What is left round a hole
collides as convex blocks, so things pass through the hole, and it can be carved, sliced or broken again. A
[Rupture Cutter](RuptureCutter.md) does it as a component. Demo scene: `7 Carve`.

```csharp
breakable.Cut(drill.sharedMesh, drill.transform.localToWorldMatrix, Rupture.ShapeCut.Carve);   // a hole
breakable.CutSoon(shape, matrix, Rupture.ShapeCut.Split);                                      // off the frame, both sides kept
```
'''),
    ('BreakableBuilding', 'Breakable Building', ['Runtime/BreakableBuilding.cs'], '''
![A building coming down](../images/collapse.jpg)

**Add it:** Add Component > Rupture > Breakable Building, on the root object of a building made of mesh
objects (walls, slabs, columns, panes). Or GameObject > Rupture > Sample Building. Demo scenes: `Rupture Demo`,
`3 Collapse`.

Then press **Bake** in its Inspector. The bake cuts every piece into the parts it can break into and saves
the result next to the scene; a [Baked Building](BakedBuilding.md) is added to play it. Bake again after
changing the pieces: the Inspector says when the bake is out of date. A building never baked is baked as
Play starts.

While it is selected the scene view outlines each piece in its material's colour, with the joints between
pieces in green, where it stands on the ground in orange, and any piece nothing holds up in red.

Panes are cut finer than the walls round them: **Glass Pieces** says into how many. A shot then takes out part of a
pane, and the rest stays in its frame, cracked. In a building baked so the glass carries nothing of what is above it.
It is 20 when you add the component by hand. Buildings a script makes, and those from before this setting, have 0 and break
their panes as they did, until you set it and bake again.

To set one piece apart (another material, a foundation, kept whole, left out), put a
[Breakable Piece](BreakableElement.md) on it. What only sits on the building (tiles, icing, a sign) gets a
[Breakable Decoration](BreakableDecoration.md).

```csharp
var baked = Rupture.Editor.BreakableBuildingBaker.Bake(building);   // the Bake button, from an editor script
```
'''),
    ('BreakableElement', 'Breakable Piece', ['Runtime/BreakableElement.cs'], '''
**Add it:** Add Component > Rupture > Breakable Piece, on one mesh object inside a
[Breakable Building](BreakableBuilding.md). Only needed where a piece differs from the building's own
settings. Bake the building again after changing it. For what only sits on a piece, use a
[Breakable Decoration](BreakableDecoration.md).
'''),
    ('BreakableLayers', 'Breakable Layers', ['Runtime/BreakableLayers.cs'], '''
**Add it:** Add Component > Rupture > Breakable Layers, on a wall with a closed mesh, or GameObject > Rupture > Make Layered
with the wall selected. It starts as tiles on plaster on brick. In the scene view an arrow points at the front and names the layer there, and the thin
frames show where each layer ends. **Other Side** turns it round.

![A wall in the scene view, an arrow at its front with the words Front: Tiles](../images/layers-front.jpg)

Give each layer its **Thickness** and its **Surface** (all its settings: [Wall Layer](WallLayer.md)). Leave the thickness of one layer at 0: it takes the rest of the wall
and carries the others. A layer without a surface wears the wall's own look.

| Layer | Thickness | Material | Surface |
| --- | --- | --- | --- |
| Tiles | 0.01 | empty (as concrete) or your own | your tiles |
| Plaster | 0.02 | empty (as concrete) or your own | your plaster |
| Brick | 0 | Brick | your brick |

A layer of brick breaks along the joints of a plain running bond, bricks of 20 x 7 cm. For bricks of another size, or for tiles that come off
whole, give the layer its **Joints**: a Brick Layout. **Assets > Rupture > Brick Layout From Height Map** makes one from the texture's own grout. For plain square tiles make
one with Create > Rupture > Brick Layout: Tile Size is the size of one tile in metres (0.2), and it has one course with Bottom 0, Top 1 and one joint at 0. A layout without
courses counts as none. Without one, tiles break into irregular pieces. With one, **Pieces** does nothing. Joints are for standing walls: on a floor leave them empty.

![The Inspector of Breakable Layers with tiles, plaster and brick](../images/layers-settings.jpg)

```csharp
wall.SetActive(false);                                  // set up before it is parted
var layers = wall.AddComponent<Rupture.BreakableLayers>();
layers.layers[^1].material = brick;                     // a component that is added in play has no materials yet
layers.layers[0].joints = Rupture.BrickLayout.RunningBond(1f, 5, 5, 0f);   // whole square tiles of 20 cm
wall.SetActive(true);
foreach (var part in layers.Parts) part.Broken += (p, point) => PlayCrash(point);
layers.Restore();                                       // every layer back whole
```

- For walls, floors and ceilings that stand still: the layers do not move with the wall.
- The layers are cut when the game starts, a second or two for some hundreds of pieces. There is no saved cut for them yet.
- Each layer is one more object to draw and to break. Use it where a player comes close.
- Doors and windows in the mesh stay open in every layer.
'''),
    ('WallLayer', 'Wall Layer', ['Runtime/WallLayer.cs'], '''
One line in the list of a [Breakable Layers](BreakableLayers.md).
'''),
    ('BreakableDecoration', 'Breakable Decoration', ['Runtime/BreakableDecoration.cs'], '''
**Add it:** Add Component > Rupture > Breakable Decoration, on a mesh object inside a
[Breakable Building](BreakableBuilding.md), or on a parent to mark every mesh below it. Then bake the building.
Or on a child of a [Breakable Object](BreakableObject.md): there is nothing to bake there.

Each decoration must be a mesh object of its own, not extra materials on the wall's mesh: the wall is cut as a
solid, the decoration is only drawn. It goes with the piece it is a child of, or, if it is a child of none,
with the nearest one. So a roof's tiles can sit together in one object beside the roof.

- It may have any number of materials, and need not be a closed mesh. Vertex colours are kept, second
  texture coordinates are not.
- While the building stands whole it is part of the same mesh as the walls. Once a wall cracks, every piece
  draws its own share: standing, falling, settled and merged into the rubble.
- When a piece crumbles to visual debris, a third of its chips take the decoration's material.
- **Pull apart** in the building's Inspector shows which piece each part goes with.

```csharp
var tiles = roofTiles.AddComponent<BreakableDecoration>();
tiles.wholeBelow = 0.5f;                               // shorter parts go whole, longer ones are divided
Rupture.Editor.BreakableBuildingBaker.Bake(building);  // from an editor script
```
'''),
    ('BakedBuilding', 'Baked Building', ['Runtime/Baked/BakedBuilding*.cs'], '''
**Add it:** you do not. The **Bake** button of a [Breakable Building](BreakableBuilding.md) adds it. This is
the component a game talks to while it runs.

```csharp
var building = hit.collider.GetComponentInParent<Rupture.Baked.BakedBuilding>();
building.Break(hit.point, radius: 0.6f, velocity: shotVelocity);   // free what a blow reaches
building.Blast(centre, energy: 5e6f);                              // an explosion, joules
building.Collapse(1f, 3f, Rupture.Baked.CollapseOrder.BottomUp);   // bring it all down over 3 seconds
float standing = building.StandingShare;                           // 0 to 1, for a score
Rupture.Baked.BakedBuilding.RestoreAll();                          // every building back whole
```

Pieces stand as part of the building until something frees them. What loses its support falls as one body
per connected part and breaks up again where it lands. Nothing is cut or cooked while the game runs.
[Decoration](BreakableDecoration.md) goes with the piece it sits on, all the way to the rubble.

What does not break yet shows what it has been through, and that is a look and no more: it stands and falls the same
without. **Show Cracks**: walls, columns and floors crack round what was struck out, where a blow too slow to break them
lands, where a [field](RuptureField.md) damages them and, with **Strain**, where they carry close to all they can. **Show Dents**: steel columns and beams bow and twist
under too much load and where something heavy strikes near them, and what strikes steel dents it. Bent beams stay bent in
the rubble. Bullets leave [marks](RuptureMarks.md).

### Brick that does not hang

With **Loose Bricks Fall**, under **Brick**, what is made of brick (a Masonry material) stands only on what is under it,
or leans out a little from what is beside it: **Bricks Stick Out**. The brick over a hole comes down; the bricks over a window stay until
what they lean on is gone. Without it a piece stays while it touches anything that stands, so brick can hang from the floor above a hole.

![The Inspector of a Baked Building, with Loose Bricks Fall ticked in its group Brick](../images/brick-settings.jpg)

- **On or off.** It is on for a building you bake for the first time in the Editor. A building you had already falls as it did: tick it there, no new bake is
  needed. One that a script bakes has it off (a script can only bake in the Editor): `building.GetComponent<BakedBuilding>().looseBricksFall = true`.
- **What it costs.** More comes down, and it has to be moved and drawn. The testing hall's brick house, on a concrete frame: 4.4 ms a frame without it, 4.6 with it. Four
  mills with walls of 24 x 15 m that come down whole: 3.8 and 4.2 on average, 14 and 19 in the slowest frame. The Inspector
  says how much brick there is and how much of it hangs together: up to 700 pieces were let go at once without a slow frame. With more
  than that, or where many buildings fall together and every millisecond counts, measure it and turn it off if it is too much. See [Performance](../performance.md#brick-that-rests).
- Only brick follows the rule. Floors, beams and lintels span a gap, which bricks cannot do, so they are left out even when they are said to be of
  brick, and the Inspector names them: give them their own material with a [Breakable Element](BreakableElement.md).
- Of many buildings that fall together only one looks at its bricks in a physics step, so another may let go up to four steps later.
- It works on a building that was baked before. Off, a building falls exactly as it did.

### Small rubble that leaves

Rubble stays for ever unless you say otherwise. Set **Piece Life** to a number of seconds, under **Small rubble**, and the
small loose pieces leave after that while the big ones stay:

```csharp
building.pieceLife = 10f;                      // seconds; 0 (the default): everything stays
building.pieceLifeBelow = 50f;                 // only what weighs less than this, kg
building.pieceEnd = PieceEnd.Shrink;           // or Sink, or Remove
building.lifeFromRest = true;                  // count from when a piece comes to rest, not from when it comes loose
```

- The chunks that pieces crumble into always count as small. A piece lighter than **Debris Below** is chunks from the
  start, so with a **Piece Life Below** that is lower than that only chunks leave. The Sample Tower has it at 150 kg.
- What lies on a piece that goes comes down. No more than six pieces begin to go in one physics step.
- A piece that will leave is not merged into the [Rubble Field](RubbleField.md) before it does. What was merged stays.
- The settings can be changed while the game plays. **Restore** brings everything back whole.
- It is there for the look of a scene, or to clear a road. It does not make a game faster: rubble that lies still costs
  next to nothing (see [Performance](../performance.md)).
'''),
    ('RuptureProjectile', 'Rupture Projectile', ['Runtime/RuptureProjectile.cs'], '''
**Add it:** Add Component > Rupture > Rupture Projectile, on anything with a Rigidbody that should break
what it hits by its own mass and speed: a wrecking ball, a vehicle, a slug, a thrown crate.

```csharp
var slug = GameObject.CreatePrimitive(PrimitiveType.Sphere);
var body = slug.AddComponent<Rigidbody>();
body.mass = 60f;
body.linearVelocity = aim * 120f;
slug.AddComponent<Rupture.RuptureProjectile>();
```

It looks one physics step ahead, frees what it is about to reach, and then meets the freed pieces as
ordinary bodies. So a fast striker never passes through a wall, and its momentum goes into the pieces by
contact, not by a made-up push.

What it flies past it leaves alone, however fast it is, and is not pushed aside by it. A body of your own without this component, with
**Collision Detection** on Continuous Speculative, breaks nothing it only passes either. But Unity itself pushes such a body aside.

## Bullets

One up to 12 cm across goes several metres in a physics step. It is swept along its way,
so it never flies through something thin, and it strikes only the first thing it meets: what stands behind that is struck
once the bullet is through. What it does not break stops it and gets its momentum. The physics engine's own Collision
Detection setting is taken over for it, so there is nothing to set. Give the body a real mass and speed:

```csharp
var bullet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
bullet.transform.localScale = Vector3.one * 0.012f;
var body = bullet.AddComponent<Rigidbody>();
body.mass = 0.02f;
body.linearVelocity = aim * 400f;
bullet.AddComponent<Rupture.RuptureProjectile>();
```

In a baked building it breaks only the part it hits, and only what its energy (half its mass times its speed squared) pays for:
a shot takes out part of a window and the wall round it stays, a rifle's round marks a brick wall, a cannon's breaks a hole in it. A
round that has bounced off and drops against a wall breaks nothing. Each shot leaves one mark, where the round is stopped.

The `Range/Shooting range` scene of the [demos](../demos.md) shoots like this, with three guns.
'''),
    ('RuptureBlade', 'Rupture Blade', ['Runtime/RuptureBlade.cs'], '''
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
'''),
    ('RuptureCutter', 'Rupture Cutter', ['Runtime/RuptureCutter.cs'], '''
![A round and a square hole carved through a wall](../images/carve.jpg)

**Add it:** GameObject > Rupture > Cutter makes a cylinder with the cutter on it. Demo scene: `7 Carve`.

The object's own mesh is the shape, placed, turned and scaled as the object is; the orange outline in the
scene view is what will be cut out. Any convex mesh works: scale a cube into a slot, a cylinder into a
drill. Its renderer is switched off in play. Call `Cut` and every [Breakable Object](BreakableObject.md) the
shape reaches is cut with it.

| Mode | Leaves |
| --- | --- |
| Carve | A hole where the shape was. |
| Split | Both: the plug and what was round it, as separate parts. |
| Keep | Only what was inside the shape. |

```csharp
cutter.transform.SetPositionAndRotation(hit.point, Quaternion.FromToRotation(Vector3.up, -hit.normal));
cutter.Cut();                                                      // everything the shape reaches
cutter.Cut(breakable);                                             // or one object
breakable.Cut(mesh, matrix, Rupture.ShapeCut.Carve);               // or with no component at all
```

![The carved wall struck by a slug](../images/carve-struck.jpg)

What is left is a Breakable Object like any other: here a slug has knocked pieces out of the carved wall.

- **How long it takes** goes with the number of faces of the shape, since each face is one slice. In the
  Editor, a box through a wall takes about 5 ms, a 20-sided cylinder 14 ms, and the same cylinder through a
  2,700 triangle column 40 to 65 ms. Tick **Off The Frame** to have it worked out on another thread.
- **A shape that is not convex** cuts as the convex shape wrapped round it. Cut twice for an L or a U.
- **A baked building** loses the pieces in the box round the shape; its pieces are not cut to the shape.
- **Pieces that hold together** (an object already broken) are not cut: use a [Rupture Blade](RuptureBlade.md)
  or a blow.
'''),
    ('RuptureBomb', 'Rupture Bomb', ['Runtime/RuptureBomb.cs'], '''
![A bomb among four columns, one of them behind a wall](../images/bomb.jpg)

**Add it:** GameObject > Rupture > Bomb. Demo scene: `5 Bomb`.

The sphere in the scene view is how far the blast reaches. In the picture the wall is on a layer the bomb
is **Shielded By**, so the column behind it stays whole. Its options are a [Blast Options](BlastOptions.md).

```csharp
bomb.Explode();                                                    // after its Delay
Rupture.RuptureBlast.At(point, 3e6f);                              // the same from code, with no component
Rupture.RuptureBlast.At(point, 3e6f, new Rupture.BlastOptions { radius = 6f, shieldedBy = walls });
```
'''),
    ('BlastOptions', 'Blast Options', ['Runtime/BlastOptions.cs'], '''
Not a component: the options of a [Rupture Bomb](RuptureBomb.md), and the last argument of
`RuptureBlast.At(point, energy, options)`.
'''),
    ('RuptureActivator', 'Rupture Activator', ['Runtime/RuptureActivator.cs'], '''
**Add it:** GameObject > Rupture > Activator. Animate it or move it from a script through the things that
should break as it passes: destruction on a path, with no striker and no force.
'''),
    ('RuptureFoundation', 'Rupture Foundation', ['Runtime/RuptureFoundation.cs'], '''
**Add it:** GameObject > Rupture > Foundation Box, then size the box in the scene view round what must stay
fixed. For a building it is read at bake time (bake again after moving it). For a
[Breakable Object](BreakableObject.md) that holds together it is read when the object is struck.

**Keep it off the neighbours.** A box round the hinges of a door also reaches into the wall beside it. Then the bricks
in the box stay for good, and the wall's own base holds nothing any more: what is cut off from the box falls. Size the
box so that it reaches into the one object it is meant for, or, where the wall must be held as well, put a second box along its
base. **Show Links** on a Breakable Object draws its fixed pieces in orange, and the scene check names a box that reaches
into more than one.
'''),
    ('RuptureDust', 'Rupture Dust', ['Runtime/RuptureDust.cs'], '''
**Add it:** GameObject > Rupture > Dust, once in a scene. It listens to Rupture's events and puffs dust at
every break and blast with no further set-up. Its own shader is one plain pass, so it draws the same under
the Built-in, Universal and High Definition pipelines. Give it your own particle system for another look.
'''),
    ('RuptureSound', 'Rupture Sound', ['Runtime/RuptureSound.cs'], '''
**Add it:** GameObject > Rupture > Sound, once in a scene, and give it your clips. Rupture ships no audio.
'''),
    ('RuptureMarks', 'Rupture Marks', ['Runtime/Marks/RuptureMarks.cs'], '''
![Bullet marks in concrete, the same from nearer by, and in brick, timber, glass and steel](../images/marks.jpg)

**Add it:** only to change a default. One is made when the first mark is left. A [Rupture Projectile](RuptureProjectile.md)
no wider than a bullet leaves marks by itself on everything Rupture can break. A gun that works with rays asks for one:

```csharp
if (Physics.Raycast(ray, out var hit)) RuptureMarks.Leave(hit);                    // looks as what was hit has it
RuptureMarks.Leave(hit, calibre: 0.02f);                                           // a heavier round, a larger mark
RuptureMarks.Leave(hit, look: MarkLook.Pierced);                                   // or say what it looks like
```

- Concrete chips, brick breaks out in crumbs, timber splinters along its grain, glass gets a small hole in
  a web of cracks, steel a clean round hole with a ring of bare metal. That follows from the [Rupture Material](RuptureMaterial.md).
- A mark is pressed onto the surface itself: it goes round a corner and never hangs over an edge.
- A projectile leaves one each time it is fired, where it is stopped, however it bounces after that.
- It stays on its piece when that breaks off, falls and is merged into the rubble, and goes when the building or object is
  put back whole.
- What Rupture does not break can bear marks too, by `Leave`: any object with a readable mesh, animated ones included. Where
  the mesh cannot be read the mark is a flat picture.
- The marks on one building, falling part or object are drawn together in a call or two. Beyond **Most** the oldest goes.
- A pane that a bullet marks also cracks, and so does an object: see **Show Cracks** on a
  [Breakable Object](BreakableObject.md) and a [Baked Building](BakedBuilding.md).

**Marks of your own:** make a material with the shader `Rupture/Marks` and put it in **Sheet**. Its pictures are sheets of
four by four, laid out as Rupture's own (`RuptureMarks_Color.png` and `RuptureMarks_Normal.png` in the package's
`Runtime/Resources`): from the bottom row up three
marks each for chipped, crumbled, splintered and pierced, and in the last column four stars for glass. In the
first, middle grey leaves the surface as it was, darker and lighter change it, and alpha says how much of the mark there
is; the second is a normal map of its hollows.
'''),
    ('DentableObject', 'Dentable Object', ['Runtime/DentableObject.cs'], '''
![A dented box, a dented steel plate, one with a hole struck in it, a column that a ball has bent, and columns that bow under the load of one that is gone](../images/dents.jpg)

**Add it:** select an object with a mesh (its own or its children's), GameObject > Rupture > Make Dentable. It needs a
collider to be struck.

For metal that nothing breaks: a car, a container, a lamp post. Steel that does break needs no component: a
[Breakable Object](BreakableObject.md) and a [Baked Building](BakedBuilding.md) dent and bend theirs by themselves, with
**Show Dents**.

```csharp
car.AddComponent<Rupture.DentableObject>();                     // from here on collisions and blasts dent it
dentable.Dent(hit.point, ray.direction, energy: 400f);          // a hammer, a kick, a ray gun
dentable.Dented += (d, point) => PlayClang(point);
dentable.Restore();                                             // out of the body shop
```

- A dent is as deep as the energy of the blow pushes plate in, and as wide as what struck it is large. A second blow in the
  same place goes deeper. **Softness** exaggerates.
- A long thin mesh, five times as long as it is thick, also bends, and twists when it was struck beside its middle.
- The meshes must be readable. They need no more triangles than they have: the part that is dented is made finer when it is.
- Only the look changes. It weighs and collides as before, so a ball comes to rest where the surface was.
  For a long thing that falls over once it is bent, give a convex Mesh Collider the mesh that is drawn after each **Dented**, as
  `DemoBentCollider.cs` in the Demo sample does, and raise **Least Speed** (12) so that its own fall does not bend it further.
- A skinned mesh does not dent. What is never struck costs nothing.
'''),
    ('RuptureWind', 'Rupture Wind', ['Runtime/RuptureWind.cs'], '''
**Add it:** GameObject > Rupture > Wind. It moves only what is loose (pieces that have broken off, props, dust and small debris), so
it does nothing to a building or object that is still whole.
'''),
    ('RuptureVortex', 'Rupture Vortex', ['Runtime/RuptureVortex.cs'], '''
**Add it:** GameObject > Rupture > Vortex. Like the wind, it moves only what is loose.
'''),
    ('RuptureField', 'Rupture Field', ['Runtime/Fields/RuptureField*.cs'], '''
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
'''),
    ('RuptureHeater', 'Rupture Heater', ['Runtime/RuptureHeater.cs'], '''
**Add it:** GameObject > Rupture > Heater, and put it where it burns. Demo scene: `16 Heat`. With a **Range** it is a
hot laser: it heats the first thing its blue axis meets.

What gets hot loses strength as its [Rupture Material](RuptureMaterial.md) says:

- a [Baked Building](BakedBuilding.md)'s hot parts carry less, steel columns and beams bow and glow, and what cannot
  carry its load any more gives way. No set-up and no new bake;
- a [Breakable Object](BreakableObject.md) breaks more easily, and by itself once none of its strength is left;
- a [Meltable Object](MeltableObject.md) sags, bends and melts.

**Before Play** its Inspector lists what it reaches and after how many seconds each softens and gives way, and
**Preview heat** shows it in the Scene view after as many seconds as you set. (For a building the colours say how much
strength each part has left; which part goes first also depends on its load, which Play shows.)

```csharp
heater.enabled = false;                                                  // put it out
Rupture.RuptureHeat.At(point, 0.6f, 2500f, Time.fixedDeltaTime);         // the same from code, each physics step
```

Flames, smoke and how a fire spreads are your own. Walls do not shield what is behind them.
'''),
    ('MeltableObject', 'Meltable Object', ['Runtime/MeltableObject.cs'], '''
**Add it:** select an object with a mesh, GameObject > Rupture > Make Meltable. Hold a
[Rupture Heater](RuptureHeater.md) to it. Demo scene: `16 Heat`.

It bends where it is hot and stays stiff where it is cold. What stands by itself, as a column does, carries its own
weight until it melts; what lies over a gap or hangs from a wall sags much sooner. Cooled, it keeps the shape it has.
**Held By** says what it hangs on: what it touches, its base, its ends or one end. **Preview heat** in its Inspector
shows it sag and melt in the Scene view, worked out by the code that does it in play.

- The mesh must be readable and closed. It needs no more triangles than it has: a finer copy is made when it first gets hot.
- With a [Breakable Object](BreakableObject.md) beside it, it breaks more easily while hot, in the shape it was bent to.
- With a Rigidbody, the body is kinematic while it is soft and physics' again when it has cooled.
- It melts from the side the heat comes from. What melts is a liquid that weighs what it weighed: it runs down over
  what is still solid, pools on the floor, runs up against walls, gets thicker as it cools and sets where it lies. What
  loses its foot topples, and what comes loose falls. **Drops** says how finely it runs, `Melted` how much of it has.
- What has melted is drawn with the object's first material, glows by its temperature and gets a dark crust as it cools.
  **Glow Light** is the light it throws on what is round it: one point light without shadows.
- What is solid is struck and stood on by a row of up to eight convex blocks that follow its shape. What has melted
  can be stood on once all of it has set.
- Broken half molten, only what is still solid breaks, and what has melted runs on.
- While it is warm it costs up to about 3 ms on a worker thread each physics step, and up to about 10 ms once a third of
  it has melted, with half a millisecond on the main thread (a ball of 1.6 m with 2500 drops on an Apple M-series Mac).
  Cold it costs nothing.
- A skinned mesh does not melt, and a [Rupture Recorder](RuptureRecorder.md) does not show the bending.

```csharp
meltable.Restore();                          // straight and cold again
Rupture.MeltableObject.RestoreAll();         // all of them
```
'''),
    ('RuptureRecorder', 'Rupture Recorder', ['Runtime/RuptureRecorder*.cs'], '''
![Rubble flying back together during a rewind](../images/replay.jpg)

**Add it:** GameObject > Rupture > Recorder, once in a scene. Demo scene: `6 Replay`. In Play mode its
Inspector has Record, Stop, Play and Rewind buttons.

```csharp
recorder.Record();
bomb.Explode();
// ... later
recorder.Stop();
recorder.Rewind();          // runs backwards, then puts everything back whole (Restore After Rewind)
recorder.Play(0.5f);        // or forwards at half speed, from the whole building on
recorder.Speed = 1f;        // full speed from here
```

For a killcam that is always ready, switch on **Record At Start** and **Keep Last**: only the last **Longest**
seconds are kept.

- Playing forwards throws the same dust, chips and small debris again at their moments. Backwards there are none.
- Pieces removed during the recording (Piece Life) are kept out of sight for it, until the next `Record` or
  `Forget`, and take memory until then.
- When a playback has run forwards or a building's is stopped, the game goes on from where it was. Loose bodies
  of other objects stay where a stopped playback showed them.
- It shows what Rupture breaks and what has a rigid body. Your own effects and sounds are not in it:
  `Time` and `Finished` tell you where it is.
'''),
    ('RuptureWorld', 'Rupture World', ['Runtime/RuptureWorld.cs'], '''
**Add it:** GameObject > Rupture > World, once in a scene. It has no settings. Its Inspector lists the objects
that will move into its physics world on Play.

Use it for a puzzle, a replay, a score table or a test: anything where the same plan must give the same result.
These keep a round the same:

- Strike on physics steps, not on frames: count `FixedUpdate`, or wait with `WaitForFixedUpdate`. A charge fired
  by a timer goes off one step sooner or later with the frame rate.
- Ask `RuptureWorld.Physics` for your own rays and overlaps. `UnityEngine.Physics` does not see into it.
- Hand what you make in play to `RuptureWorld.Adopt`, or it falls through the ground.
- Leave **Break Budget** on the Rupture Manager at 0: which objects wait a frame would hang on how fast the computer is. Adapt Bodies and Ready To Burst do nothing in such a level
  by themselves; Pieces Ahead, Ready For First Blow and Merge Loose Pieces may stay on.
- [Breakable Objects](BreakableObject.md) live in that world too, and a blow breaks the same out of them. Where many of their pieces lie in one heap, a few can come to rest in another place: only
  for baked buildings is a round exactly the same.
- Put everything of your own back (a projectile, a vehicle) in the same frame as `RestoreAll`. The new physics world
  is made at the start of the next physics step, of what is where at that moment.
- Give your own scripts a fixed turn. Rupture's parts act in a fixed order in every physics step: wind and vortex (100),
  activators (110), projectiles (120), buildings (130), and several of a kind in the order they stand in the scene.
  A script of yours without an execution order has its turn before all of them. But two scripts of yours that both call
  `Break`, `Remove` or `RuptureBlast.At` from `FixedUpdate` may change places between one round and the next, and so may two
  copies of one script: give each script its own `[DefaultExecutionOrder(...)]` below 100, and let one script go through the copies.

```csharp
var ball = Instantiate(ballPrefab, at, Quaternion.identity);
RuptureWorld.Adopt(ball);
if (RuptureWorld.Physics.Raycast(eye, forward, out var hit, 100f)) Aim(hit.point);

BakedBuilding.RestoreAll();   // everything whole again, and a new physics world
```

The same on one computer, tested. Two kinds of processor may still differ a little, so do not send only the
blows over a network and expect the same ruin.
'''),
    ('RuptureManager', 'Rupture Manager', ['Runtime/RuptureManager*.cs'], '''
**Add it:** only to change a default. One is made with defaults the first time anything breaks. Add
Component > Rupture > Rupture Manager on any object of the scene to set the limits yourself.
'''),
    ('RuptureBenchmark', 'Rupture Benchmark', ['Runtime/Benchmark/RuptureBenchmark.cs', 'Runtime/Benchmark/RuptureBenchmark.Stage.cs'], '''
**Run it:** Window > Rupture > Benchmark, which opens an empty scene and presses Play. Or add Component >
Rupture > Rupture Benchmark to an object in an empty scene, in the Editor or as the first scene of a build.
[Performance](../performance.md) says how to read the report and shows the numbers of one machine.

```csharp
var benchmark = RuptureBenchmark.Run(myCrate);      // or Run() for the concrete block
benchmark.Finished += b => Debug.Log(b.Report);     // b.Results holds the numbers
var collapse = RuptureBenchmark.Run(myTower);       // a Baked Building: whole collapses, one for each chunk setting
```
'''),
    ('RuptureBenchmarkResult', 'Benchmark Result', ['Runtime/Benchmark/RuptureBenchmarkResult.cs'], '''
One of these for each run of the [Rupture Benchmark](RuptureBenchmark.md) (a number of objects, or of buildings with one chunk setting), in its `Results`.
'''),
    ('RuptureDebris', 'Debris', ['Runtime/RuptureDebris*.cs'], '''
**Add it:** only to change a default. One is made the first time something throws debris.

Under the Universal Render Pipeline all debris is drawn in one or two draw calls. Under the Built-in and
High Definition pipelines it is drawn instanced with each material's own shader, one call per kind of
debris. See [Render pipelines](../render-pipelines.md).
'''),
    ('RubbleField', 'Rubble Field', ['Runtime/RubbleField.cs'], '''
**Add it:** only to change a default. One is made the first time rubble settles.
'''),
    ('RuptureMaterial', 'Rupture Material', ['Runtime/RuptureMaterial.cs'], '''
**Make one:** Create > Rupture > Material in the Project window. Ready-made ones are in
`Packages/com.ianiterate.rupture/Materials`: Concrete, Brick, Glass, Timber and Steel. Set it on a
[Breakable Object](BreakableObject.md), a [Breakable Building](BreakableBuilding.md) or a
[Breakable Piece](BreakableElement.md).

This is the physical material (how heavy, how strong, how it breaks), not the Unity material it is drawn
with. Its pattern is a [Fracture Style](FractureStyle.md).
'''),
    ('FractureStyle', 'Fracture Style', ['Runtime/FractureStyle.cs'], '''
Not a component: the pattern settings inside a [Rupture Material](RuptureMaterial.md), and a
[Breakable Object](BreakableObject.md)'s own when **Own Style** is ticked.

![Three panes: a web that holds, a web that falls, plain shards](../images/glass.jpg)

The two panes on the left are the Radial pattern, the one on the right is Voronoi.

## A honeycomb that fits your model

Set the pattern to **Hexagon** and give **Cell Size** the length of one side of a cell. The middle of a cell
then lies on the object's pivot; **Offset** moves the whole honeycomb, and so does the grip on the corner of the
blue cell in the Scene view. **Jitter** 0 makes a true honeycomb. What the edge of the object leaves of a cell stays a piece
of its own unless it is smaller than **Join Below**, a tenth of a cell: then it goes with the cell beside it.

![A slab with a honeycomb of cells of 0.36 m a side, and the settings that make it](../images/honeycomb.jpg)

```csharp
wall.ownStyle = true;
wall.style.pattern = Rupture.FracturePattern.Hexagon;
wall.style.axisMode = Rupture.AxisMode.Fixed;
wall.style.axis = Rupture.FractureAxis.Z;   // the cells run through the wall this way
wall.style.cellSize = 0.36f;                // metres, one side
wall.style.jitter = 0f;                     // every cell alike
```

Two corners of a cell point up and down when the axis is X or Z, and along X when it is Y. Side by side the
middles are 1.732 times the side apart, and the rows 1.5 times.
'''),
]
