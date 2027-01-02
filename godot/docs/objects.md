# Single objects

A statue, a column, a vase, a pane, a crate, a character: one thing that breaks. Nothing has to be baked.

1. Add a **RuptureObject** and put the thing's MeshInstance3D under it, closed and with thickness. (Or select the mesh and choose
   **Rupture > A Breakable Object**.) Several meshes under it break together, as one.
2. Choose its **Matter**. It sets how heavy the thing is, what it takes to break it and how the pieces look.
3. Tick **Moves** if it can be pushed or can fall, such as a vase on a table. Off, it stands fast until it breaks.
4. Move the slider **Preview pieces** in the inspector: a little and the cracks open, further and it is torn apart. The faces that breaking
   opens are orange. Change a setting and it is cut anew. **Try Another Pattern** cuts it another way with the same settings.
5. Press Play and hit it with a body that has a RuptureStriker, or drop it.

A CollisionShape3D is not needed: it collides as what is seen of it. One that Moves collides as its outline, without its hollows.

| Setting | What it does |
| --- | --- |
| `pieces` | How many it breaks into. |
| `hold_together` | On, a blow breaks off only what its energy can, and the rest stands while it still rests on its base: columns, statues. Off, all of it breaks at once: a vase, a bottle. |
| `toughness` | How many times its matter's breaking energy it takes. |
| `damage_adds_up` | Blows that are too weak are remembered, and after enough of them it breaks. |
| `focus`, `focus_strength`, `focus_size` | A point the small pieces gather round: where it is to break. Drag the orange point in the 3D view. |
| `use_break_region`, `break_region` | Only what is in the box breaks into pieces. The box has handles in the 3D view. |
| `break_again`, `again_pieces` | Its pieces can break too, so many times. |
| `piece_life`, `piece_end`, `life_from_rest` | How long the pieces stay, and how they go: removed, sinking, shrinking, or frozen where they lie. Set these on what breaks often. |
| `open_speed` | The pieces part from the middle at this speed, so that a clean cut is seen. |

The rest is in [every setting](settings.md#ruptureobject). A setting that does nothing as the others are is not shown.

An object stands on its base. To hold it up elsewhere, a sign on its wall or a lamp on its ceiling, put a **RuptureFoundationBox** over
the part that is fixed. **Show Links** in the inspector shows which pieces touch, and which are fixed.
Keep the box out of the objects beside it: it [holds those too](tools.md#held-up-for-good).

## Patterns

The pattern comes with the matter. Tick `own_style` to choose another for this object.

| Pattern | Looks like | Good for |
| --- | --- | --- |
| Voronoi | even chunks | stone, concrete, anything |
| Splinters | long thin pieces | timber |
| Slabs | flat plates | panels |
| Bricks | bricks in a bond | walls; see below |
| Radial | a spider's web round where it is struck | glass |
| Thickness | smaller where the mesh is thin | columns, statues: the thin parts crumble first |
| Hexagon | a honeycomb of six-sided columns | honeycomb, basalt; `cell_size` and `offset` fit it to a model, with a handle in the 3D view |
| Voxels, Tets | cubes; wedges | stylised things |
| Slice, Slices | cuts right through; along planes you place | exact cuts |
| Custom | one piece round each point you place | exact pieces |
| Decompose | the mesh's own separate parts | models that are already in parts |

For **Custom** and **Slices** put **Marker3D** nodes under it: each is a point the pieces gather round, or a plane to cut along, square to
the marker's up. **Add Point** and **Add Slice** in the inspector do it for you.

`demo/patterns.tscn` has twelve slabs side by side, each cut another way.

### Bricks that follow the texture

Give the object a **RuptureBricks** resource (Bricks, under Ready-made) and the pattern Bricks. With the **Height Map** of the wall's texture in it,
the wall breaks along the mortar you see; **Tile Size** is how large one tile of the texture is on the wall. Without a height map it is a
plain bond: rows, bricks in a row, and how far every other row is moved along.

## A wall of brick

A wall whose matter is Masonry (the preset Brick), with `hold_together`, has two settings of its own. With `loose_bricks_fall` a brick stands only on what is under it,
or leans out a little from one beside it (`bricks_stick_out`, 0.25 m, about one brick). It never hangs from the bricks above, so what is over a hole comes down until
its edge can carry itself. An arch, or the bricks over a window, stay as they were built until what they lean on is gone. It is **off for every RuptureObject until you turn it on**, where the
Unity version has it on for a wall added in the Editor. What it costs on a single wall is not measured in Godot yet: in Unity a wall under many heavy balls takes up to
half as much again for each frame. (A brick layer of a RuptureLayers node always has it on.) Off, a brick stays while it touches any other that stands.

Tiles or plaster on that wall are RuptureObjects of their own, with **Fixed To** set to the one behind them. A light blow then takes off tiles and leaves the brick,
and where the brick goes, what was fixed to it falls. Freeing the wall's node does not let its coat fall: break it instead.

### A wall in layers

**RuptureLayers** sets all of that up. Select a plain wall and choose **Rupture > A Wall in Layers**: it puts the node round the wall and starts as tiles on plaster
on brick. As the game starts the wall is parted into its layers, each a RuptureObject of its own.

- `Layers` lists them from the front to the back, each a **RuptureWallLayer** with a `Thickness`, a `Matter`, a `Surface`, and how it breaks. Leave the thickness of
  one at 0: it takes the rest of the wall and carries the others. A layer without a surface wears the wall's own look. Its resource name is its name in the scene.
- A layer of brick breaks along the joints of a plain bond, bricks of 20 x 7 cm. For another size, or for tiles that come off whole, give the layer its `Joints`
  (a RuptureBricks). Without one, tiles break into irregular pieces. A layer without a `Matter` breaks like concrete.
- The wall is parted through its thinnest side, and the front is the side towards the lower numbers of that axis. `OtherSide` turns it round.
- In code: `Parts` are the layers as they stand, `IsReady` says when all are cut, `Restore()` puts every one back whole.
- The wall's mesh must be closed. Doors and windows in it stay open in every layer. It is for walls, floors and ceilings that stand still.
- The layers are cut when the game starts, a second or two for some hundreds of pieces; there is no saved cut for them yet. In the editor you see the plain wall:
  the lines that show where each layer ends are only in the Unity version.

## When it is cut

An object is cut in the background as the scene starts: about a second for 150 pieces. A blow that comes sooner waits for it, and the break comes
late. For what can be struck at once, or has many pieces, press **Save Cut**: the pieces are kept in a file beside the scene and nothing is cut
in play. Save it again after changing the mesh, its size or how it is cut; the yellow triangle says when. A saved cut of 150 pieces takes about
1.5 MB.

`cut_ahead` off cuts it only when it is struck, finer round that very point, and a moment late.

### A broken version of your own

Put one or more scenes under **Broken Versions**: it then breaks into one of them, picked at random, instead of being cut. Each mesh in the scene is
a piece, and it stands where the object did. **Save Pieces as Scene** gives you a start: the pieces as they are cut now, each with its mesh
and something solid.

## Characters and other animated meshes

Put the RuptureObject over the Skeleton3D with its MeshInstance3D, at the place in the scene where the animated node was.

- `skinned_cut` **Ahead** (the default) cuts the rest pose beforehand, and each piece appears where its bone is, with the bone's motion. **In Pose** cuts it
  in the exact pose at the blow, and the break waits for that.
- With `hold_together` and `follow_bones` the pieces go on with the animation until they are struck off.
- The animation has to go on while the mesh is not drawn.
- The body a character walks with (a CharacterBody3D and its capsule) is hit before its bones are. Put it on a layer your bullets do not meet, or
  call `Strike` on the object yourself.

`demo/animated.tscn` breaks two swaying masts.

## Decoration on an object

Icing, stickers, snow: put a **RuptureDecoration** under that mesh. It goes with the pieces under it, weighs nothing and holds nothing. See
[decoration](manual.md#decoration).

## Something that melts

Put a **RuptureMeltable** round a mesh (**Rupture > Meltable**), or under a RuptureObject. In the heat of a [RuptureFlame](tools.md#fire) it sags and
bends under its own weight and what lies on it; hotter, it melts from the hot side in. What melts runs down, makes a pool, and sets as it cools.
Under a RuptureObject it then also breaks in the shape it was bent to.

- `held_by` says what it hangs from: what it touches when it gets hot, its base, both ends, or one end.
- `detail` is how finely it bends, `drops` how finely what melts runs. The mesh may have as few triangles as you like: it is cut finer by itself.
- What stands by itself (a column, a ball) does not sag; it stands until its foot has melted away. A beam over a gap or a bracket sags.
- Heat it from one side to see it eaten away and topple towards the heat.
- **Preview heat** in the inspector shows it as it will be after so many seconds, without running the game.

A few melting at once are fine, dozens are not: lower `drops` for small ones and those far away. A cold one costs nothing. `demo/heat.tscn` has a beam, a
bracket, a column and a ball.

[Back to the manual](manual.md)
