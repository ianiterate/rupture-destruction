---
name: rupture-unity-breakable-object
description: Make one mesh breakable with Rupture's Breakable Object in Unity and set how it breaks. Covers adding the component from code, fracture patterns and piece count, Hold Together, breaking from code, damage that adds up, pieces that break again, saved cuts (Save Cut), animated (skinned) meshes and restoring. Use for a crate, column, pane of glass, statue, rock, prop or character that should shatter, crumble or break apart, for a brick wall whose bricks hang in the air, and for a wall in layers (tiles, plaster, brick).
---

# One object that breaks

`Rupture.BreakableObject` goes on any object with a closed, readable mesh: a Mesh Filter or a Skinned Mesh
Renderer. Nothing is baked. It breaks when a collision or a `RuptureProjectile` brings more energy than its
material takes, when a blast reaches it, or when `Break` is called. Every setting is in
`Documentation~/components/BreakableObject.md`.

## Add it

```csharp
// Set up before it is active: an active Breakable Object starts cutting itself at once.
crate.SetActive(false);
var b = crate.AddComponent<Rupture.BreakableObject>();
b.pieces = 40;                 // default 24, up to 1000
b.holdTogether = true;         // default: a blow frees only what its energy can, the rest stands
b.seed = 3;                    // same seed, same cut
b.keepSurface = true;          // pieces keep the mesh's normals, UVs, colours and materials (off for components added in play)
crate.SetActive(true);
```

The object needs a collider to be hit. A material is optional: empty means concrete. The package's
materials are assets in the package's `Materials` folder: Concrete, Brick, Glass, Timber, Steel
(`AssetDatabase.LoadAssetAtPath<Rupture.RuptureMaterial>("Packages/com.ianiterate.rupture/Materials/Glass.asset")`
in the Editor; in a game, reference the asset from a field).

## How it breaks

The pattern comes from the material unless the object has its own:

```csharp
b.ownStyle = true;
b.style.pattern = Rupture.FracturePattern.Splinters;
```

| Pattern | Looks like | Good for |
| --- | --- | --- |
| Voronoi | even chunks | stone, concrete, anything |
| Splinters | long thin pieces | timber |
| Slabs | flat plates | panels |
| Bricks | bricks in a bond (`bricks`: a Brick Layout; empty: a plain bond) | walls |
| Radial | a spider's web, centred where it is struck | glass |
| Thickness | smaller where the mesh is thin | columns, statues: thin parts crumble first |
| Hexagon | a honeycomb of six-sided columns | honeycomb, basalt, stylised |
| Voxels | cubes | stylised |
| Slices | planes placed by hand (`slices`) | exact cuts |
| Custom | a piece round each point (`points`) | exact pieces |
| Decompose | the mesh's separate parts, no cracks | models already in parts |

`focus`, `focusStrength` and `focusSize` crowd small pieces round a point. `focus` is in the object's own
space, before its scale: `b.focus = b.transform.InverseTransformPoint(worldPoint);`. `unevenness` mixes big and small.
`crackWidth` opens visible cracks. `style` has more per pattern: see
`Documentation~/components/FractureStyle.md`.

**A honeycomb that fits a model.** By default Hexagon cells are sized by `pieces`. To have them lie on cells that are
modelled, set their size, and the middle of a cell lies on the object's pivot:

```csharp
b.style.pattern = Rupture.FracturePattern.Hexagon;
b.style.axisMode = Rupture.AxisMode.Fixed; b.style.axis = Rupture.FractureAxis.Z;   // the way the cells run
b.style.cellSize = 0.36f;                     // metres, one side; `pieces` then does nothing
b.style.offset = new Vector3(0.1f, 0f, 0f);   // metres along the object's axes: moves the whole honeycomb
b.style.jitter = 0f;                          // 0 a true honeycomb, default 0.15
b.style.joinBelow = 0.1f;                     // default: bits at the edge below a tenth of a cell go with the next one
```

Corners point up and down with the axis X or Z, along X with the axis Y. Middles lie 1.732 sides apart in a row, rows 1.5.

**Hold Together** on: stone-like, a blow knocks out the piece it lands on, then those round it, and the rest stands
on its base. Off: the whole object shatters at once, and one blow must then bring its full `BreakEnergy`.
To fix which pieces stay put, place a `RuptureFoundation` box round them. It holds every breakable object it reaches into and not only the one it was put there for, and an object with even one piece in it no longer stands on its base.
So keep a box for a door or a shelf out of the wall beside it, or add one along the wall's base. Being a child of an object does not limit it.

## Brick walls and layers

- `looseBricksFall` (Masonry materials with `holdTogether`): a brick stands only on what is under it, or up to `bricksStickOut` (0.25 m)
  out from one beside it, and never hangs from those above. Arches and the bricks over openings stay until what they lean
  on goes. **False on a component that is added while the game plays; true on one that is added in the Editor, by hand or by an editor script. Set it yourself.**
- `fixedTo`: the object a coat hangs on (tiles to plaster, plaster to brick). A piece of the coat falls when too little of what is
  behind it is left. The coat does not stand on its own base.
- A plain wall in layers: `BreakableLayers` (by hand: select the wall, GameObject > Rupture > Make Layered). It parts the mesh in Awake and makes a `BreakableObject` per layer.

```csharp
wall.SetActive(false);
var l = wall.AddComponent<Rupture.BreakableLayers>();   // Tiles 0.01 m, Plaster 0.02 m, Brick: the rest
l.layers[^1].material = brick;                          // while the game plays no material is filled in; without it the wall is concrete
l.layers[0].surface = tilesLook; l.layers[1].surface = plasterLook; l.layers[2].surface = brickLook;
l.layers[0].joints = Rupture.BrickLayout.RunningBond(1f, 5, 5, 0f);   // whole square tiles of 20 cm; a metre holds 5 x 5, 0: no row is moved along
l.otherSide = false;                                    // the front is the local -z side of a wall that is thin along z (the lower side of its thinnest axis); true: the other
wall.SetActive(true);                                   // wait for l.IsReady before a blow that must break at once
```

`joints`: without it tiles break into irregular pieces, and brick along joints of 20 x 7 cm. With it `pieces` does nothing; more than 1,000 tiles come off a few
together. The joints count from the mesh's pivot, a texture of 1 m to a metre. It is for standing walls: on a floor leave `joints` empty. In a brick layer Loose Bricks Fall is always on.

It is for what stands still, and has no saved cut. `Strike`, `ApplyDamage`, `Slice` and `Cut` act on one layer: call them
on each of `l.Parts`. Collisions, projectiles and blasts reach all of them.

## Break it from code

```csharp
b.Break(hit.point, shotVelocity);             // now, whatever its strength
bool broke = b.ApplyDamage(2000f, hit.point); // joules, added to what earlier blows left; true when something broke
b.Broken += (obj, point) => PlayCrash(point);
```

`b.BreakEnergy` says how many joules one blow needs to shatter it whole. With Hold Together a weaker
blow still frees part of it (a blow of about 60% of `BreakEnergy` freed 140 of 200 pieces in a test), and a
body that brings less than it all bounces back. `b.IsBroken` and `b.Pieces` say what happened; `Pieces`
holds the loose pieces, so with Hold Together it grows with each blow.

## When the cut is made, and why it matters

| Setting | The cut is made | A blow in the first seconds |
| --- | --- | --- |
| `cutAhead` on (default) | in the background from the moment it is enabled | waits for the cut, which then goes before all others, so the break comes late |
| `cutAhead` off | when struck, finer round the point struck | always breaks a moment after the blow |
| a saved cut (`baked`) | in the Editor | breaks in the same frame, from the first frame |

A background cut of a few hundred pieces takes a second or two. If something can strike the object right
after the scene starts, or the object has many pieces, save its cut:

```csharp
// Editor script. Saves an asset beside the scene or prefab and sets b.baked.
Rupture.Editor.BreakableObjectBaker.Bake(b);
bool current = Rupture.Editor.BreakableObjectBaker.UpToDate(b);   // false after the mesh, scale or a cut setting changed
```

Save again after changing the mesh, the scale or any cut setting. Objects with the same mesh, scale and
settings can share one saved cut.

- Save the scene to disk before the first `Bake`: the asset is written beside it as
  `<Scene>_<Object>_Pieces.asset`. Give `Bake` a path as its second argument to put it elsewhere.
- `b.baked.Count` is the number of pieces in the saved cut: use it to confirm the piece count.
- A saved cut stores every piece's mesh: about 7 MB for 200 pieces of a simple shape. Save cuts for objects
  that need them, not for every small prop.
- A saved or ahead cut is fixed before any blow, so it cannot be finer where it happens to be struck. For
  small pieces at the hit **and** an instant break, set `focus`, `focusStrength` and `focusSize` to where
  the hit will land and then save. Finer wherever it is struck needs `cutAhead` off, and then it breaks a
  moment late.

## More, all off until set

- `damageAddsUp`: collisions too weak to break it are remembered and add up (`ApplyDamage` always adds
  up); `Damage`, `DamageShare`, the `Damaged` event.
- `breakAgain` (depth), `againPieces`, `againMinSize`: pieces break again when struck.
- `brokenVersions`: break into a prefab made by hand instead of a cut.
- `pieceLife`, `pieceEnd` (Remove, Sink, Shrink, Freeze), `lifeFromRest`: how pieces leave. Set these on
  anything that breaks often, or rubble piles up. A `BakedBuilding` has the same settings, with a size limit (`rupture-unity-buildings`).
- `openSpeed`: the pieces part from the middle at this speed (m/s), so a clean cut shows.
- `cutTogether`: other renderers (each a closed mesh, best a child) that break with it as one body; `insides`: the
  broken faces' material for each material in order.
- `BreakableDecoration` on a child: icing, pearls, stickers that go with the piece under them.
- `useBreakRegion`, `breakRegion`: only a box of the object breaks.
- `inside`, `insideScale`: the material and texture size of the broken faces.
- Open meshes: `closeHoles` (default on), `sheetThickness` for a flat sheet, `shell` for a bowl.

## Animated meshes

Put it on the object with the Skinned Mesh Renderer. `skinnedCut = Ahead` (default) cuts the rest pose
beforehand and places each piece on its bone at the blow. `InPose` cuts at the blow in the exact pose and
the break waits for it. With `holdTogether` and `followBones` the pieces ride the animation until struck
off. Set the Animator's Culling Mode to Always Animate. The skinned mesh has no collider: put colliders on
the bones.

## Put it back

```csharp
b.Restore();
Rupture.BreakableObject.RestoreAll();   // returns how many
```

## Check

After Play and a blow: `b.IsBroken` is true. With Hold Together off, `b.Pieces.Count` is close to
`pieces`. With it on, only the freed pieces are in `Pieces`, so check that the count is above zero and that
the pieces lie round the point struck; to confirm the cut itself, read `b.baked.Count` or break a copy with
Hold Together off. If it stays whole, read the `rupture-unity-troubleshooting` skill.

## Notes from trials

- `pieces` is a target. The saved cut can hold about a tenth fewer (200 asked gave 182 with a focus set): read
  `baked.Count` and raise `pieces` if the number matters.
- Saving a cut again for an object you have rebuilt writes a second asset beside the first (`... 1.asset`). Pass
  the same `assetPath` to `BreakableObjectBaker.Bake(target, assetPath)` each time, or delete the old asset first.
- `Strike(point, velocity, energy)` is a blow from code on an object that holds together: it frees the pieces the
  blow can reach and returns whether any came loose. The piece struck comes first: to knock out exactly that one, bring
  `material.shatterEnergy * toughness` times its volume in m3. Too little for any piece leaves the object whole. Use it for a second blow on what is left standing.
- `SampleColumn.Create(position)` (editor only) returns the `BreakableObject` of a fluted column 1.16 m wide and
  3.85 m tall, set to 150 pieces, the Thickness pattern and Hold Together. Its shaft tapers a little towards the top
  and has no thin neck.
- A projectile breaks what it is about to hit one or two physics steps before it touches, so at 25 m/s its surface
  can still be up to a metre away at the moment of the break.

## Cracks and dents before it breaks

A blow too weak to break it leaves cracks, by material and along the lines it will break on (`showCracks`), or in steel a
dent (`showDents`). Steel (a Ductile material) stays in one piece however hard it is hit; `blowsBreakSteel` lets blows
break it. A saw, a laser, great heat and `Break` part it either way. Cracks and dents are on by default and only a look. The cracks need the object to be cut ahead (`cutAhead`, the
default) and a mesh that is not skinned.

## Bending and melting

A `MeltableObject` beside it lets heat bend and melt the mesh, and it then breaks in that shape: see the
`rupture-unity-heat` skill.
