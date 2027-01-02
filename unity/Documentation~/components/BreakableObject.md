# Breakable Object

One object that breaks into pieces while the game runs, with nothing baked: a crate, a pane, a statue, a column, a rock. Put it on any object with a closed mesh. It breaks when something strikes it with more energy than its `RuptureMaterial` can take (a collision, a `RuptureProjectile`), or when `Break` is called; the pieces are rigid bodies that fly on with real physics.

With `holdTogether` on, a blow breaks off only the pieces around the point struck, as many as its energy can free; the rest holds together, stands while it still rests on its base, and falls as one when it no longer does. Every later blow breaks off more.



By default the object is cut ahead, in the background, as soon as it is enabled, so it breaks with no pause. Turn `cutAhead` off to cut at the moment of the blow instead, finer around the point struck (a short pause for a big object). For whole buildings that stand on their supports, use `BreakableBuilding`.



On a `SkinnedMeshRenderer` (a character, a creature) it is cut ahead in its rest pose and each piece is put where its bone is at the moment of the blow (see `skinnedCut`). The mesh must be closed, as with any other.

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

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Break Again | `0` | How many more times its pieces can break: 0 never, 1 the pieces break once more, and so on. A piece is cut when it is struck, round the point struck. |
| Again Pieces | `0.4` | Each time a piece breaks again it breaks into this share of the pieces its parent did. |
| Again Min Size | `0.25` | Pieces smaller across than this never break again, m. |
| Broken Versions |  | Break into one of these instead of being cut: prefabs (or objects in the scene, kept inactive) made by hand or in another tool, picked at random. Each child with a mesh becomes a loose piece; one that has no collider or body is given them. Empty: it is cut. |
| Baked |  | Its pieces cut in the Editor and saved (the Save Cut button). With one, nothing is cut when the scene starts or when it is struck; without, it is cut in play (see Cut Ahead). It must be saved again after the mesh, the scale or a cut setting changes: the Inspector says when. A skinned mesh never uses one. |
| Skinned Cut | `Ahead` | For a skinned (animated) mesh: cut ahead in its rest pose, so it breaks with no pause wherever the animation has it, or cut at the moment of the blow in the exact pose it holds. |
| Follow Bones | `off` | For a skinned mesh with `holdTogether`: each piece stays on the bone it belongs to and goes on moving with the animation until a blow frees it or cuts it off from the bone nearest the skeleton's root. Set the Animator's Culling Mode to Always Animate, or the bones stop when the mesh is no longer drawn. |
| Damage Adds Up | `off` | Blows too weak to break anything are remembered, and their energy is added to the next: it takes several hits and then breaks. Off: each blow breaks it or leaves it as it was. |
| Ignore Below | `0.05` | With `damageAddsUp`, blows weaker than this share of what breaks it leave no mark, so resting and rolling never wear it down. |
| Show Cracks | `on` | Whether it cracks before it breaks: where a bullet or a blow too weak to break it lands, where a `RuptureField` damages it, and, with `holdTogether`, round what was struck out of it. Concrete cracks in a web, brick along its mortar, timber along the grain, a pane from edge to edge; steel does not. Only how it looks. The cracks run where it will come apart, so it has to be cut ahead; a skinned mesh shows none. |
| Show Dents | `on` | With a material that is Ductile (steel): whether blows dent it, bend it when it is long and thin, and leave its pieces bent. Only how it looks: it breaks, weighs and collides as before. A skinned mesh does not. For metal that nothing breaks there is `DentableObject`. |
| Blows Break Steel | `off` | With a material that is Ductile (steel): whether a blow, a bullet or a blast can break it into pieces. Off: it is dented and bent, and stays in one piece, however hard it is hit. Blades and lasers cut it, great heat and `Break` part it, and a broken version of your own is shown, either way. |
| Broken By | `Everything` | Only collisions with these layers break it (Break, Apply Damage and blasts always can). |
| Inside Scale | `1` | How large the inside's texture is drawn on the broken faces: 1 one texture to a metre, 2 twice as fine. |
| Use Inside Region | `off` | Draw each piece's broken faces from only one part of the texture (`insideRegion`), for a texture that holds several looks. |
| Inside Region | `(0, 0, 1, 1)` | The part of the texture the broken faces are drawn from, in UV (0 to 1). |
| Smooth Inside | `off` | Shade the broken faces smooth across their edges, for rounded, worn-looking breaks. Off: sharp, freshly broken edges. |
| Separate Islands | `on` | Break each separate island of the mesh (its parts that do not touch) on its own, and part what a piece holds on both sides of a gap, so every piece is one bit. |
| Island Size | `0.05` | Islands smaller than this share of the object's size stay whole. |
| Combine Islands | `off` | The small islands that stay whole are joined into one piece. |
| Close Holes | `on` | Fill the holes of an open mesh before breaking it (a cup's rim, a missing face), so its pieces are solid. A sheet such as a Plane is given `sheetThickness` instead. |
| Clusters | `0` | Join the pieces into this many larger chunks of irregular outline, each made of the small pieces round it. 0: off. |
| Drop Inside | `off` | Leave out the pieces deep inside, those with no part of the outer surface, so the object breaks hollow. |
| Drop Smaller Than | `0` | Leave out pieces smaller across than this, m. 0: keep all. |
| Sheet Thickness | `0.02` | How thick an open sheet (a Plane) is made when it breaks, m. |
| Shell | `off` | Make any open mesh a shell `sheetThickness` thick, never filling its holes: a bowl breaks as a bowl, not as a solid lump. |
| Use Break Region | `off` | Break only inside `breakRegion`: the rest of the object stays in a few large pieces. |
| Break Region | `(Vector3.zero, Vector3.one)` | The box that breaks, in the object's own space. |
| Open Speed | `0` | The speed its pieces part from the middle with as they come loose, m/s, whatever they weigh: the farthest piece at this speed, one half as far out at half of it, so every crack opens alike. 0: only what struck it moves them. |
| Bricks |  | With the Bricks pattern: where the joints are, along the object's longer level side and up. Empty: a plain running bond of bricks 20 cm long and 7 cm high. |
| Keep Surface | `off` | The pieces' outside keeps the look of the mesh: its normals (a smooth ball stays smooth), UVs, vertex colours and every one of its materials. Off: flat faces with the texture laid on in metres, in the first material only, and the mesh's other sub-meshes drawn as inside. The broken faces are the same either way. |
| Cut Together |  | Other mesh renderers that break with this one as one body: the cream and the second half of a biscuit. The same cracks run through all of them, and what one crack closes in is one piece with one body. Each is a closed mesh of its own. They keep their surface, and are best children of this object. |
| Insides |  | The broken faces' material for each material, in order: this renderer's, then those of `cutTogether`. One that is empty or missing: `inside`. Materials that close a solid only together share the first one's. |
| Material |  | What it is made of: its weight, how much energy breaks it, and how it breaks. Empty: concrete. |
| Inside |  | Drawn on the faces breaking opens (set to the package's Broken Inside when the component is added). Empty: the renderer's own material. |
| Pieces | `24` | How many pieces it breaks into. |
| Cut Ahead | `on` | Cut it in the background as soon as it is enabled, so it breaks the moment it is struck; glass then webs round Focus. Off: cut when struck, finer around the point struck and glass webbing there; a blow in play then breaks it a moment later, when the cut is done, and never holds the game up. |
| Toughness | `1` | How many times the material's own breaking energy it takes. Below 1 it breaks more easily, whole or piece by piece; at 0 any touch breaks it. |
| Break On Collision | `on` | Break when a collision brings enough energy (otherwise only Break and Rupture Projectiles break it). |
| Piece Life | `0` | The pieces are removed after this many seconds (0: they stay). |
| Piece End | `Remove` | How a piece leaves when its life is over: removed, sinking into the ground, shrinking away, or staying as scenery that is no longer simulated. |
| End Time | `1.5` | How long sinking or shrinking takes, seconds. |
| Life From Rest | `off` | Count a piece's life from when it comes to rest, not from when it breaks off. |
| Seed | `1` | A seed for the pattern: the same seed cuts the same object the same way. |
| Hold Together | `on` | A blow breaks off only what its energy can free around the point struck; the rest holds together, and stands while it still rests on its base. Off: the whole object breaks at once. |
| Fixed To |  | What this one is fixed to, as tiles are to plaster and plaster is to a wall. A piece of it holds on while there is enough of that behind it, and falls when that is gone; it does not stand on its own base. Each breaks by itself, as tough as its own material. Whatever strikes hard makes a hole here about as large as in what is behind it. With `holdTogether`. Set it before the object is struck. |
| Loose Bricks Fall | `off` | Of brick (a material that is Masonry), with `holdTogether`: a brick stands only while it rests on what is under it, or leans out a little from one beside it (see `bricksStickOut`). It never hangs from those above. An arch, or the bricks over a window, stay as they were built until what they lean on is gone. Concrete, steel and timber are not touched by this. On for one added in the Editor. Off: a brick stays while it touches one that stands, on any side. |
| Bricks Stick Out | `0.25` | With `looseBricksFall`: how far bricks may stick out over nothing, m, from the middle of the last that rests on something. About one brick: 0.25. More for large stones. |
| Own Style | `off` | Use the pattern set here instead of its material's. |
| Style |  | The pattern it is cut in when `ownStyle` is on: chunks, splinters, slabs, rings and rays, or sized by its thickness. |
| Focus |  | The point the cracks gather around, in the object's own space (drag its handle in the scene view). Used when it is cut ahead. |
| Points |  | The Custom pattern's points, in the object's own space: one piece round each (place them with the handles in the scene view). |
| Slices |  | The Slices pattern's cutting planes, in the object's own space: each a position and a turn, the plane facing the turn's up (place them with the handles in the scene view). |
| Focus Strength | `0` | How strongly the pieces crowd around `focus`: 0 even all over, 1 nearly all of them small and close to it. |
| Focus Size | `0.3` | How far round `focus` the crowding reaches, as a share of the object's size. |
| Unevenness | `0` | How uneven the pieces are: 0 all of a size, higher a mix of big chunks and small bits around them. |
| Crack Width | `0` | The width of the cracks between pieces, m: each piece is pulled in by about this much from its neighbours. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `IsBroken` | `bool` | Whether it has broken. |
| `IsReady` | `bool` | Whether its pieces are cut and their colliders made, so a blow breaks it with no pause. False in its first moments while it is cut ahead in the background, and until it is struck when `cutAhead` is off. A level can wait for it before play starts. |
| `PiecesWait` | `bool` | Whether its pieces are made as well, and wait for the first blow (see `RuptureManager.piecesAhead`). That comes a moment after `IsReady`, and never for an object whose pieces do not fit under that limit. |
| `UsesBaked` | `bool` | Whether it breaks into pieces saved ahead (see `baked`) rather than ones cut in play. |
| `CutInRestPose` | `bool` | Whether it is a skinned mesh cut ahead in its rest pose (see `skinnedCut`): it then breaks with no pause. |
| `Pieces` | `IReadOnlyList<Rigidbody>` | The pieces it broke into (empty until it breaks). |
| `Mass` | `float` | Its weight, kg, from its mesh's volume, its scale and its material's density. |
| `Volume` | `float` | Its volume, m3. |
| `BreakEnergy` | `float` | The energy a blow must bring to break it, J. |
| `Damage` | `float` | The energy of the blows it has taken without breaking, J (see `damageAddsUp`). Back to zero when it breaks or is restored. |
| `DamageShare` | `float` | The damage it has taken as a share of what breaks it: 0 untouched, 1 about to break. |
| `Temperature` | `float` | How hot it is, degrees C: with a `MeltableObject` beside it, at its hottest point. |
| `StrengthLeft` | `float` | The share of its strength that heat has left it: 1 cold, 0 once it gives way. |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `CutNext()` | `void` | Has it cut before all others that still wait for it, for what the player comes to next. Objects are cut a few at a time, in the order they were switched on; one that is struck goes first by itself. Nothing happens if it is cut already. |
| `Break(Vector3 point, Vector3 velocity, float energy = 0f)` | `void` | Break it now. `point` is where it was struck (world space), `velocity` the velocity of what struck it, which the pieces near the point are thrown with (zero when a real body strikes them by contact), and `energy` the blow's energy, J, for events. Called on an object that is not cut yet (Cut Ahead off, a skinned mesh cut In Pose, or in its first moments) it cuts at once and returns when that is done; collisions and Rupture Projectiles never wait, they break it when the cut ends. |
| `Strike(Vector3 point, Vector3 velocity, float energy)` | `bool` | A blow on the pieces that still hold together (after the first break, with `holdTogether` on): frees the piece it lands on, if its energy is enough for that one, then the others it can around the point, and lets whatever no longer rests on the base fall. A piece costs its share of `BreakEnergy`, more the further from the blow it lies. An object still whole that the blow is too weak for stays whole. `energy` is the blow's energy, J; `velocity` what the freed pieces near the point are thrown with (zero when a real body strikes them by contact). Returns: true if any piece came loose. |
| `ApplyDamage(float energy, Vector3 point, Vector3 velocity = default)` | `bool` | Hurt it by `energy` joules at a point, from a game's own weapon: a bullet, a tool, a spell. The energy is added to what earlier blows left; when the total is enough it breaks (or, holding together, loses the pieces that much energy frees) and the damage starts again from zero. Works whether or not `damageAddsUp` is on, which only decides what collisions do. Returns: true if anything broke. |
| `static RestoreAll()` | `int` | Put every broken Breakable Object in the loaded scenes back whole (see `Restore`): a level restarted without reloading it. Returns: how many were put back. |
| `Restore()` | `void` | Put it back whole: its pieces are removed, and it stands again where it stood when the scene started, at rest, drawn and solid, ready to break again. Its cut is kept, so the next break costs no new cut (a skinned mesh cut In Pose is cut afresh, in the pose it then holds). A cut that `SliceSoon` or `CutSoon` started and that has not landed yet is called off. Does nothing else to an object that has not broken. |
| `Slice(Plane plane, float apart = 0f)` | `IReadOnlyList<BreakableObject>` | Cut it along a plane, now: the parts either side take its place, each a body and a Breakable Object of its own with this one's settings, so a part can be sliced or broken again. The cut faces are drawn with `inside`. A `RuptureBlade` does this for whatever it passes through. Does nothing to an object already broken, or when the plane misses it. Returns: the parts, or an empty list if nothing was cut. |
| `SliceSoon(Plane plane, float apart = 0f)` | `bool` | Cut it along a plane without holding up the frame: the cut is worked out on another thread and the parts take its place a frame or two later (`Sliced` is raised then). What a `RuptureBlade` does as it moves. When it cuts nothing (the plane misses it, or it broke meanwhile) `Sliced` is raised with an empty list, so whoever waits for the cut always hears of it. Switched off or restored before that, the cut is called off, unheard, and it can be sliced anew. Does nothing to an object already broken or being sliced. Returns: true if the cut was started. |
| `Cut(Mesh shape, Matrix4x4 shapeToWorld, ShapeCut mode = ShapeCut.Split)` | `IReadOnlyList<BreakableObject>` | Cut it with a shape, now: a box, a cylinder, a wedge, any convex mesh, placed anywhere. What lay inside the shape and what lay outside become parts (or one of the two is removed, see `mode`), each a body and a Breakable Object of its own with this one's settings, so a part can be cut or broken again. The faces the shape leaves are drawn with `inside`. A shape that is not convex cuts as the convex shape wrapped round it. The cost grows with the number of the shape's faces: a box or a cylinder of twenty sides is quick, a fine sphere is not. `Sliced` is raised with the parts. Does nothing to an object already broken, or when the shape misses it. Returns: the parts that stay, or an empty list if nothing was cut. |
| `CutSoon(Mesh shape, Matrix4x4 shapeToWorld, ShapeCut mode = ShapeCut.Split)` | `bool` | Cut it with a shape without holding up the frame: the cut is worked out on another thread and the parts take its place a frame or two later (`Sliced` is raised then, with an empty list when nothing was cut, as after `SliceSoon`). See `Cut`. Returns: true if the cut was started. |

## Events

| Event | Type | When it is raised |
| --- | --- | --- |
| `Broken` | `System.Action<BreakableObject, Vector3>` | Raised once, when it breaks: the point struck. |
| `Damaged` | `System.Action<BreakableObject, float>` | Raised when a blow left damage without breaking anything: the object and its damage so far, J. |
| `Restored` | `System.Action<BreakableObject>` | Raised when it has been put back whole by `Restore`. |
| `Sliced` | `System.Action<BreakableObject, IReadOnlyList<BreakableObject>>` | Raised when it was sliced, or cut with a shape: the object and the parts it was cut into, each a Breakable Object of its own. A cut started with `SliceSoon` or `CutSoon` raises it once it is over whatever came of it: with no parts when it missed, or when the object broke meanwhile. |

[Back to the manual](../index.md)
