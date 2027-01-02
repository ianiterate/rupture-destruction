# Troubleshooting

Find what you see in the list, then read what causes it and what to do. Before anything else, run
**Window > Rupture > Scene Check**: it finds most of the set-up mistakes below and fixes the simple ones
with a click.

## Nothing breaks

| What you see | Why | What to do |
| --- | --- | --- |
| A Breakable Object is hit and stays whole. | The blow is too weak. An object that shatters whole needs its full Break Energy in one blow. | Lower **Toughness**, tick **Hold Together** (a blow then only has to free one piece), or tick **Damage Adds Up** so weak blows add up. |
| The Console says its mesh is not readable. | The mesh's data is not kept in memory, so it cannot be cut. | Tick **Read/Write** in the mesh's import settings. |
| It breaks in the Editor but not in a build. | It is marked **Batching Static**, so the build merged its mesh with others. | Untick Static on anything breakable. |
| Things fly through it. | It has no collider, or the striker is so fast it never touches it. | Add a collider. Give fast strikers a **Rupture Projectile**, which breaks what it is about to hit one step before contact. |
| A collision does nothing but `Break` works. | **Break On Collision** is off, or **Broken By** leaves out the striker's layer. | Tick it, and tick the layer. |
| A building is hit and nothing happens. | It was never baked, or the striker is slower than **Min Strike Speed** and too light to count as blunt. | Press **Bake** on the Breakable Building. Raise the striker's speed or mass. |
| A blade passes through and cuts nothing. | The blade has no collider, or it is a trigger and neither it nor its target has a Rigidbody, so Unity sends no trigger event. | Give the blade a collider and a kinematic Rigidbody. |
| A blast leaves something whole. | It is beyond the blast's radius, behind something on a **Shielded By** layer, or left out by the blast's layers or tag. | Select the Rupture Bomb to see its radius. Check the options. |

## It breaks, but wrongly

| What you see | Why | What to do |
| --- | --- | --- |
| A building falls down as the game starts. | None of its pieces stands on the ground, or pieces do not touch each other. | Lower it onto the ground or raise **Ground Height**; raise **Contact Gap**; the Breakable Building inspector lists loose pieces in red. |
| After a bake the Console says that nothing joins some parts to the ground. | They touch neither the ground nor anything that stands on it, so they fall at the first blow and carry nothing. Each is named with its weight. | Move them against what should hold them, or raise **Contact Gap**, and bake again. What is only for show is better a **Breakable Decoration**. |
| A block that falls cracks at odd angles, or lies on the ground as one large part. | Its cracks run at random through whatever is there. | Tick **Large To Small** on the Baked Building: it comes apart into whole floors and walls, then slabs, then pieces. |
| **Large To Small** is on and nothing changes. | The building was baked before a bake found its storeys and rooms. | Press **Bake** again. |
| A building keeps breaking the old way after its pieces were moved. | The bake is older than the change. | Press **Bake** again (the inspector says when a bake is out of date). |
| Bricks hang from those above a hole in a wall. | **Loose Bricks Fall** is off on that Breakable Object (it is in scenes made before it existed, and when a script adds the component), or its material is not Masonry. | Tick **Loose Bricks Fall** and give it the Brick material. |
| Brick hangs under a floor of a baked building, above a hole. | A piece stays while it touches anything that stands. | Tick **Loose Bricks Fall** on the Baked Building. No new bake is needed. |
| Part of a building hangs in the air. | It is still linked to something standing, or it is marked Foundation or lies in a **Rupture Foundation** box. | Look at the joints in the Scene view; remove the foundation mark. |
| A Hexagon cut does not follow the cells of the model. | Without a **Cell Size** the cells are sized by **Pieces** and counted from a corner of the object. | Set **Cell Size** to the length of one side, **Jitter** to 0, and drag the blue cell in the Scene view onto one of the model's. |
| Pieces are hollow, or a piece is missing a side. | The mesh is open: it has holes or is a single sheet. | Tick **Close Holes**; for a sheet set **Sheet Thickness**. |
| The Console says a crack through an object could not be cut cleanly. | The mesh is not closed, has faces inside it, or parts that pass through each other. | Tick **Close Holes** and **Separate Islands**, or clean the mesh. |
| The same blow gives another collapse after a restart. | The physics engine keeps the order the last round left behind. | Add a **Rupture World** (GameObject > Rupture > World) and strike on physics steps. |
| With a Rupture World, the first round still ends differently from the later ones. | Unity may call two scripts with the same execution order in either order, and changes it after a restore. Or something was put back in a later frame than the level. | Give each script that calls `Break`, `Remove` or `RuptureBlast.At` from `FixedUpdate` its own `[DefaultExecutionOrder]`, below 100. Put everything back in the frame of `BakedBuilding.RestoreAll`. |
| With a Rupture World, my rays hit nothing or what I spawn falls through the ground. | The level lives in a physics world of its own. | Use `RuptureWorld.Physics` for rays and overlaps, and hand new objects to `RuptureWorld.Adopt`. |
| A house stays up with most of one side shot away, as if it floated. | By default a storey stands or goes as a whole, by how much of all that holds it up is left. | Tick **Strain** and **Bending** on the Baked Building: every post, wall and floor then carries its own load. **Safety** says how much more than that it can take: lower gives way sooner. If a storey that came loose stays balanced on a post, tick **Large To Small** as well. |
| A bridge deck hangs in the air over a missing pier. | It is still held at its ends, and bending is not checked by default. | Tick **Strain** and **Bending** on the Baked Building. |
| The whole object crumbles when only one end was hit. | **Hold Together** is off, so it always shatters whole. | Tick **Hold Together**. |
| The wrong end of an object stays standing. | With Hold Together, the pieces at its base are the fixed ones. | Put a **Rupture Foundation** box round the pieces that should stay. |
| A few bricks of a wall stay for good, and the rest of it falls off its base. | A **Rupture Foundation** box meant for something else, a door or a shelf, reaches into the wall. It holds every object it reaches into, and one with a piece in a box no longer stands on its base. | Make the box smaller, or put a second one along the wall's base. **Show Links** draws the fixed pieces in orange. |
| Only part of an object should break. | By default all of it is cut. | Tick **Use Break Region** and place the box in the Scene view. |
| Pieces all look the same size. | The pieces are spread evenly. | Raise **Focus Strength** and move the focus, or pick another pattern. |
| The broken faces have the wrong material or a stretched texture. | The **Inside** material or its scale. | Set **Inside**, **Inside Scale**, or an **Inside Region** of an atlas. |
| A sliced or broken piece shows a different texture layout from the whole object. | Pieces get new UVs, laid out by size in metres. | Use a tiling material on anything that breaks. |
| A skinned character freezes when it breaks. | The skinned mesh is no longer drawn, so the Animator stops moving the bones. | Set the Animator's **Culling Mode** to **Always Animate**. |

## It is slow

Measure first: **Window > Rupture > Benchmark** says what breaking costs on your machine (see [Performance](performance.md)).

| What you see | Why | What to do |
| --- | --- | --- |
| A hitch at the first blow. | The object is cut at that moment (**Cut Ahead** is off, or it is a skinned mesh). | Tick **Cut Ahead**, or press **Save Cut** so it is cut in the Editor. |
| The same, and **Cut Ahead** is on. | Its pieces are not made yet, or do not fit under **Pieces Ahead**: 3000 pieces over the whole scene. | Add a Rupture Manager and raise **Pieces Ahead** to what all your objects have together (a brick wall of 4 by 3 m has some 850, one for each brick, whatever Pieces says: so 12 of them want 11000); keep **Ready For First Blow** on. For what is struck in the first seconds of a level, see [the script that waits for it](performance.md#a-level-that-is-struck-in-its-first-seconds). |
| A hitch when objects that do not hold together burst, though their pieces are made ahead. | **Ready To Burst** is off, or a [Rupture World](components/RuptureWorld.md) is in the scene: the blow switches every piece on. Or they are simply many. | Tick **Ready To Burst** on the Rupture Manager, or set **Break Budget** (not with a Rupture World). See [Ready to burst](performance.md#ready-to-burst). |
| Your code finds Rigidbodies 10 km up, or counts more of them than it did before 0.5.0. | The pieces of objects that do not hold together wait there, asleep and not drawn, for the blow. | Nothing is wrong. Leave them out in code that goes through every body (`body.position.y > 9000f`), or untick **Ready To Burst** on the Rupture Manager. See [Ready to burst](performance.md#ready-to-burst). |
| Thousands of draws after objects broke. | **Merge Loose Pieces** is off, or cannot work here: it needs compute shaders, which WebGL does not have. Each piece is then a mesh of its own, drawn twice and again for its shadow. | Tick it on the Rupture Manager. In WebGL: fewer **Pieces**, or a **Piece Life**. |
| The same with **Merge Loose Pieces** on: the Inspector says **Pieces drawn together**: none. | There are fewer than 150, they are see-through, or their mesh has more than one set of texture coordinates and the material a shader of your own, which could be reading them. | Take the further sets off the model (Generate Lightmap UVs makes one), or untick **Keep Surface** where the pieces can do without. |
| A piece that your code gives another material, or hides, shows it a second or two late, since 0.5.0. | It is drawn with others (**Merge Loose Pieces**). | Call `RuptureManager.DrawAlone(piece)` just before you change it. |
| Rubble has no motion blur, or smears with temporal anti-aliasing, since 0.5.0. | Pieces that are drawn together leave no motion vectors. | Untick **Merge Loose Pieces** on the Rupture Manager. |
| A hitch when many objects break in one frame. | Each break makes its pieces at once. | Set **Break Budget** on the Rupture Manager, 4 ms to begin with: breaks past the budget wait for the next frame. |
| The frame rate drops as rubble piles up. | Every loose piece is a body. | Give objects a **Piece Life** and a **Piece End**, set **Max Loose Pieces** on the Rupture Manager, and use fewer **Pieces**. |
| Rubble that lies on the ground cannot be broken any more. | It is merged into the ground once it lies still. | Tick **Rubble Breaks** on its [Baked Building](components/BakedBuilding.md) and bake it again. |
| The small rubble of a building stays for ever, or is in the way. | It stays unless you say otherwise. | Set **Piece Life** on its [Baked Building](components/BakedBuilding.md), in seconds. Pieces lighter than **Piece Life Below** then leave, and the chunks. |
| **Piece Life** is set on a building and only the fine chunks leave. | Its pieces are heavier than **Piece Life Below**. | Raise that. Look at **Debris Below** too: what is lighter than that is chunks already. |
| A collapse hitches. | Many bodies come loose at once. | Lower **Max Bodies** on the Rupture Manager (**Max Bodies Web And Phones** there), or tick **Adapt Bodies**; raise **Debris Below** so small parts become visual debris, or bring it down over time with `Collapse`. |
| Buildings the player has passed still cost time. | Their pieces go on falling out of view. | Tick **Freeze Behind** on the Rupture Manager, and **Remove Behind** if nobody comes back there. |
| A web build is slow in a collapse although the physics is quick. | Each loose piece is a draw as well as a body, and drawing takes most of the frame there. | Leave **Merge Draws** on for the building and tick **Adapt Bodies** on the Rupture Manager, with **Fewest Bodies** at 60. Its Inspector shows in play what the physics and the drawing take. |
| A web build stutters on Windows, on strong computers too, and runs well on a Mac. | Rupture up to 0.4.1: when a house broke, the browser built shader programs, and it waited for the graphics card whenever pieces moved. | Update Rupture. For less work in every frame as well, let your own shader place the pieces: [In a browser](performance.md#in-a-browser-your-own-shader-can-place-the-pieces). |
| **Merge Draws** is on and a building still takes hundreds of draws. | Some of its meshes cannot be merged: they carry a second set of texture coordinates, or no normals or tangents, or cannot be read. See-through materials never are. | Run the Scene Check: it says how many of its parts, and why. Below **Merge On Gpu** in the building's Inspector stands the same, with what is see-through. |
| Rubble jams under a vehicle. | Light rubble collides with the vehicle. | Add layers named Rubble, Debris and Vehicle and set **Vehicle Ignores Below** on the Rupture Manager. |
| Saved cuts make the project large. | A saved cut stores every piece's mesh. | Save cuts only for objects with many pieces; leave small ones to Cut Ahead. |
| Loading is slow. | Many objects with **Cut Ahead** cut in the background as the scene starts. | Save their cuts, or untick Cut Ahead where a first-blow cut is fine. |

## Other

| What you see | Why | What to do |
| --- | --- | --- |
| Things break twice, dust puffs twice, sounds double. | Two Rupture Dust or Rupture Sound components, or a Breakable Object inside a Breakable Building. | Keep one of each. |
| No dust in a build. | The dust made by Rupture Dust needs a particle shader that the build left out. | Give Rupture Dust a particle system of your own. |
| An earthquake sent as a wave hardly shakes anything. | The wave passes each place in **Wave Length** divided by **Wave Speed** seconds: 5 m at 60 m/s is a tenth of a second. | Set **Wave Length** to 0 and **Lasts** to how long it is to shake. **Window > Rupture > Scene Check** finds this and puts it right. |
| A field with **Load** does nothing to a building. | Its **Strain** is off, so what its parts carry is not worked out. | Tick **Strain** on the Baked Building. |
| Restore does nothing. | The object was not broken, or its pieces were struck from a prefab that was destroyed. | `Restore` puts back only what Rupture broke in this scene. |
| A replay has no dust. | It runs backwards, or was jumped to with `Seek`, or Record Dust is off. | Dust is thrown again only as the recording plays forwards. |
| Broken pieces look faceted, or their texture jumps. | Keep Surface is off: it is off on components that were in the scene before it existed, and on those a script adds in play. | Switch it on, and bake or save the cut again. |
| Wind or a vortex does not move a building's rubble. | Settled rubble is frozen into the rubble field and is no longer a body. | They move loose bodies, dust and small debris only. |
