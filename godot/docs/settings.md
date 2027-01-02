# Settings

Written by `tests/settings_page.tscn` from the nodes themselves. In the inspector each says the same as its tooltip.
In GDScript they are properties by these names: `$House.ragged_break = 0.4`, `$House.PieceMass = 120.0`.

# Things that break

## RuptureBuilding

| Setting | Default | What it does |
| --- | --- | --- |
| `Structure` | empty | The pre-cut building. Bake makes it. |

### Bake

| Setting | Default | What it does |
| --- | --- | --- |
| `Matter` | empty | What its parts are made of, but for those with a RuptureElement that says otherwise. Empty: concrete. |
| `Inside` | empty | Drawn on the faces that breaking opens. Empty: a part's second material if it has one, else a rough grey. |
| `PieceMass` | 220 | Parts are cut into pieces about this heavy, kg. |
| `MaxPieces` | 48 | The most pieces one part is cut into, however heavy it is. |
| `GlassPieces` | 0 | Into how many parts a pane of glass is cut, however light it is, so that a shot takes out part of it and the rest stays in its frame, cracked. 20 is good. The glass then carries nothing of the building's weight. 0: a pane is cut by its weight like anything else, which leaves a small one whole until it all goes. |
| `SectionHeight` | 9 | Storeys are grouped into sections about this tall, m; a whole section is drawn as one mesh. |
| `ContactGap` | 0.02 | Parts closer than this count as touching, and are joined, m. |
| `GroundHeight` | 0.05 | Parts whose bottom is within this height of the building's lowest point stand on the ground, m. |

### Loads

| Setting | Default | What it does |
| --- | --- | --- |
| `ShowLoads` | off | In play: covers each part in the colour of what it carries. Green: no more than it was made for; yellow: half way to its limit; red: at its limit or over it, and it gives way. For it Strain has to be on. It takes some time: for trying out, and for games that are about it. |

### Carrying its load

| Setting | Default | What it does |
| --- | --- | --- |
| `strain` | off | Follows the load through every column, wall and floor instead of one sum for each storey. Take a column out and those beside it carry more; one that carries more than it can (Safety times what it was made for) cracks, gives way after a moment and leaves its load to the next. Off: a storey stands or goes as a whole. For floors the pattern Voxels is the most even; Voronoi, Slabs, Splinters, Hexagon, Bricks, Radial and Thickness suit them too, Tets does not. |
| `strain_time` | 0.4 | With Strain: how long a part lasts under twice the load it can carry, seconds. With less over its limit it lasts longer (a tenth over: ten times as long), with more it goes sooner. |
| `uneven` | 0.08 | With Strain: how much stronger or weaker than the next a part is that looks just the same, as a share: at 0.08 up to 8% either way, by its place in the bake. 0: parts that are alike are equally strong, for a game in which the player has to reason about which column goes. It may be changed while the game plays. |
| `bending` | off | With Strain: beams, floors and bridge decks (anything at least four times as long as it is thick) are bent by what lies on them, and snap where they are bent more than they can bear. How much that is follows from how thick they are and what they are made of: steel and timber bear far more than concrete. Off: they only fall when what they stand on is gone. |
| `bending_safety` | 2 | With Bending: how many times the bending in the whole building, or what its material bears by itself if that is more, a beam or floor takes before it snaps. Lower: spans snap sooner after they lose a support. |
| `safety` | 3 | How many times its own load each storey of the intact building can carry (with Strain on: each column, wall and floor of it). At 3 (walled buildings) a storey stands until about two thirds of what joins it to the storey below is gone; at 1.4 (a tower on a few columns) it gives way once about three tenths is. |
| `rubble_carries` | 10 | A loose piece under a big part that comes to rest carries at most this many times its own weight; what still stands there carries what its storey was built for (see Safety). What carries more is crushed, and the part falls on. Lying within half a metre of the ground, it is ground. 0: anything carries any weight. |
| `tipping_margin` | 0.5 | A part of the building whose centre of mass comes within this distance (m) of the edge of what still holds it up, or beyond it, tips over that edge. |
| `level_height` | 1.5 | Height between the levels at which the building is checked, m. |
| `push_share` | 1 | How much of the push counts that a falling part of another building gives when it strikes this one or leans on it: 1 all of it, so that a tall building felled against the next can knock it over, away from the blow. 0: only its weight counts, on the side where it struck. |

### Giving way and crumbling

| Setting | Default | What it does |
| --- | --- | --- |
| `give_way_time` | 0.5 | How long a storey that cannot carry its load takes to give way, seconds: from the side it was hurt on to the far one. The underside of a part that lands goes in the same way, from where it struck, in half this time. 0: the whole storey in one instant. |
| `ragged_break` | 0.6 | How much of the storeys just above and below goes with one that gives way: most on the side it was hurt, next to nothing on the far side, so the break is a ragged wedge and not a level cut one storey high. 0: only the storey itself. |
| `chunk_size` | 1 | How big the rough lumps are that such pieces crumble into, as a share of the usual size: 0.5 is fine rubble, 2 big chunks. Big lumps are fewer, so the heap stays about as full; none is longer than the piece it came from. Bricks and glass keep their own size. |
| `chunk_amount` | 1 | How many lumps, bricks and shards they crumble into, as a share of the usual number: 0 none, 2 twice as many. More costs more to draw, and the scene's debris (RuptureSmallDebris) holds only so many. |
| `crunch` | 30 | Small pieces of visual debris thrown from the point of every blow, whatever else it frees. |
| `debris_below` | 5 | Pieces lighter than this (kg) come loose as visual debris (RuptureSmallDebris): no body, no collisions with anything but the ground. |
| `debris_per_break` | 160 | When more pieces than this come loose in one break (a crushed storey), each goes on as one or two lumps of visual debris instead of several... |
| `debris_most` | 2500 | ...and past this many, every so-many-th piece is left out (the debris ring holds only so much). |
| `bodies_per_break` | 48 | ...and at most this many of them get a body. |
| `collapse_below` | 0 | Once less than this share of the building still stands, the rest is brought down by itself. 0: never. |
| `collapse_time` | 3 | How long that collapse takes, seconds. |
| `collapse_order` | Bottom Up | Which pieces give way first in that collapse. |

### Struck

| Setting | Default | What it does |
| --- | --- | --- |
| `min_strike_speed` | 4 | A striker slower than this (m/s) breaks nothing: it pushes like any other body. |
| `max_strike_reach` | 1.6 | The most one blow of a striker opens, m (radius), however big or fast the striker is. |
| `strike_carry` | 0.12 | Share of a striker's speed the pieces it frees are given. Low: it ploughs through and shoves rubble aside; high: it throws rubble ahead of itself, and stops sooner unless Strike Carry Cost is lowered. |
| `strike_carry_cost` | 1 | How much of the momentum the freed pieces are given comes out of the striker. 1: all of it; 0: none, so a light striker can throw rubble far ahead of itself and keep its speed. What breaking them costs is Strike Energy Cost. |
| `strike_energy_cost` | 1 | How much of the energy it takes to break pieces out (their volume times the material's shatter energy) comes out of the striker's speed. 1: all of it; 0: none, a striker is only slowed by the momentum it hands on. |
| `strike_lift` | 0 | Speed upward (m/s) that the pieces a striker frees are given on top. What sets off level is soon on the ground, where it rubs to a stop; a few m/s keeps it in the air. |
| `strike_spread` | 0 | How far (degrees) the pieces a striker frees may turn away from its direction, each its own way. 0: all go the same way. |
| `blunt_above` | 1.5 | A striker wider than this (m, radius) is blunt: a vehicle's hull, not a ball or a round. |
| `blunt_reach` | 1 | What one blow of a blunt striker opens, m (radius). |
| `blunt_min_speed` | 1 | A blunt striker slower than this (m/s) only pushes. Lower than for a ball: a heavy vehicle leaning on a wall grinds its way in, paying for every bite. |
| `blunt_energy_cost` | 4 | How many times the breaking energy a blunt striker pays: ramming is a costly way through a wall. |

### Falling and landing

| Setting | Default | What it does |
| --- | --- | --- |
| `break_speed` | 3 | A falling part that lands harder than this change of speed (m/s) breaks up where it struck. |
| `break_reach` | 0.25 | How far round a landing a falling part breaks up, m per m/s of the blow. |
| `split_above` | 1.5 | A falling part bigger than this (m, its radius) cracks into a few parts when it lands; smaller ones only chip. |
| `crush_above` | 5 | A falling part larger than this (m, radius) has its bottom crushed where it lands instead of landing whole. (A single panel or slab cracks instead.) |
| `crush_depth` | 0.35 | How deep the bottom of a landing part is crushed, m per m/s of landing speed. |
| `crushed_below` | 500 | In the crushed bottom of a landing part, pieces lighter than this (kg) are ground to visual debris: they would only be squeezed out from under it. |
| `large_to_small` | off | A falling part breaks in the order it was built in, from large to small. It stays whole until it lands; what touches the ground then comes off as whole floors and lengths of outside wall one room wide, those break into single walls and slabs, and those into small pieces, more steps at once the harder it lands. What did not touch the ground lands in its turn, and no storey stays standing on the rubble. What a ball, a saw or a blast hits still goes straight to pieces. Makes more and larger loose parts. Only for a building baked with its storeys and rooms: bake an older one again. Off: a part cracks right through at random angles, and its underside is crushed. |
| `landing_crack_reach` | 0 | How far from the blow the upright cracks reach in a large part that lands on its foot (a tower or a block of storeys that lost its ground floor), m. Two storeys is about right: its foot breaks up and the rest stays one part, to go over or to land in turn, and it only comes apart along its height when it lies on the ground. 0: over its whole height, so that it comes down in upright slices. |
| `boxes_apart` | 24 | A loose part of no more whole elements than this collides as each of them, so that what falls on it lies on what is seen. One of more collides as a few boxes round them, which costs less. 0: always those boxes. |
| `shatter_reach` | 1.2 | How far from a blow the glass of a falling part shatters, m per m/s of the blow. |
| `shed_above` | 3 | A falling part larger than this (m, radius) trails rubble from its broken underside. |
| `shed_rate` | 8 | Handfuls of rubble a falling part sheds per second (0: none)... |
| `shed_for` | 2.5 | ...for this long after it comes loose, s. |
| `snap_above` | 0 | A falling part longer than this (m, radius) snaps across when it turns fast enough as it falls (0: never). |
| `snap_tip_speed` | 12 | How fast its ends must be swinging round, m/s, for it to snap. |
| `snap_every` | 1.2 | Seconds between snaps of one part. |
| `topple_tilt` | 8 | A falling part leaning further than this off upright (degrees) is going over while it turns about the foot it stood on: it is not crushed or cracked there on the way... |
| `topple_turn` | 0.1 | ...or turning faster than this (rad/s): it has started to go over, however little it leans yet... |
| `topple_landing` | 10 | ...unless it strikes harder than this (m/s): then it has landed. |
| `propped_above` | 3 | A loose part of several elements that comes to rest standing taller than this (m) comes down when nothing holds it firmly: it stands or leans there, thin for its height, or its middle hangs over the edge of what it rests on. It gives way where it carries most, and its parts after it. A part that lies firmly stays, however thick it is. |
| `burst_at_rest` | off | A part that cannot stay as it came to rest (see Propped Above) comes apart into all its elements at once, though nothing strikes it, instead of giving way in one place after another. |
| `impacts_per_step` | 3 | Landings broken up per physics step; the rest wait their turn (the blow of a weapon never waits). |

### Brick

| Setting | Default | What it does |
| --- | --- | --- |
| `loose_bricks_fall` | off | What is made of brick (a Masonry material) stands only on what is under it, or leans out a little from what is beside it: none hangs from what is above a hole. Arches, and the bricks over a window, stay as they were built until what they lean on is gone. Concrete, steel and timber are as they were, and so are floors and lintels, whatever they are made of. More comes down, so a collapse costs more. On for a building made with Rupture > A Building, off for one you had already, one from Add Node and one that a script makes. Off: brick stays while it touches anything that stands. |
| `bricks_stick_out` | 0.25 | With Loose Bricks Fall: how far brickwork may stick out over nothing, m, from the middle of the last piece that rests on something. More leaves more standing round a hole. |

### Settling

| Setting | Default | What it does |
| --- | --- | --- |
| `freeze_after_life` | 2.1 | Rubble is frozen where it lies only after it has been loose this long, s. |
| `freeze_after_still` | 0.8 | ...and has lain still this long, s. (Frozen rubble costs no physics; a blow or a landing on it frees it again.) |
| `still_speed` | 0.15 | Still means slower than this, m/s (and turning slower than this many radians a second). |
| `merge_settled_after` | 1.5 | Rubble that has lain frozen this long (s) is merged into the scene's rubble field: one mesh and one solid shape for each cell of the ground, and its bodies are free again. 0: never. |
| `merge_batch` | 12 | Settled parts in one ground cell before they are merged as a batch (fewer wait a few seconds, then go anyway). |
| `merge_below_mass` | 1500 | Only settled parts lighter than this (kg) are merged; heavier ones stay bodies, which a hard enough knock sets moving again. |
| `rubble_breaks` | off | Rubble breaks again, as often as it is hit: merged rubble is loose parts again where something strikes it, and what lies on what is struck away falls. A loose piece that is struck breaks into a few smaller ones, and those into crumbs (for the smaller ones the building has to be baked with this on). Off: merged rubble stays as it lies for good, and a loose piece is only pushed. |

### Marks of damage

| Setting | Default | What it does |
| --- | --- | --- |
| `show_cracks` | on | Whether it cracks before it breaks: round what is struck out of it, where a bullet or a light blow lands, in what a Rupture Field damages and, with Strain, in the parts that carry more than they were made for. Concrete cracks in a web, brick along its mortar, timber along the grain, a pane from edge to edge; steel does not. Only how it looks: a cracked part is as strong as before. |
| `show_dents` | on | Whether its steel (a material that is Ductile) bends: columns and beams bow and twist where a heavy blow lands near them and, with Strain, under more than their load, and what strikes steel dents it. Only how it looks: a bent beam carries, weighs and collides as before. |

### Small rubble

| Setting | Default | What it does |
| --- | --- | --- |
| `piece_life` | 0 | Its small loose pieces leave after this many seconds, so that rubble does not pile up: those lighter than Piece Life Below, and the chunks that crumble off. 0: they stay, and are merged into the ground once they lie still. |
| `piece_life_below` | 50 | With Piece Life: only loose pieces lighter than this (kg) leave. Heavier ones stay. |
| `life_from_rest` | off | With Piece Life: count it from when a piece first comes to rest, not from when it comes loose. |
| `piece_end` | Shrink | How a small piece leaves when its life is over: removed, sinking into the ground or shrinking away. Freeze: none leaves. |
| `end_time` | 1.5 | How long sinking or shrinking takes, seconds. |

### Heat

| Setting | Default | What it does |
| --- | --- | --- |
| `cool_time` | 25 | How long a part that was heated takes to lose two thirds of its heat, s. What gets hot loses strength as its material says (see RuptureFlame); a building that nothing heats is not touched by this. |
| `heat_glow` | 1 | How brightly its hot parts glow. 0: not at all. |

### Drawing

| Setting | Default | What it does |
| --- | --- | --- |
| `merge_draws` | on | Draws everything loose or opened up as one mesh per material instead of one draw per piece. Far fewer draw calls in a collapse; the picture is the same, vertex colours included. What is see-through is still drawn by itself, and so is what has a shader of your own; below this setting the inspector says how much of this building that is, and why. |
| `shadows` | On | Whether what has come loose or been opened up casts shadows. |
| `piece_shadow_distance` | 38 | Loose pieces farther from the camera than this (m) cast no shadow. Whole elements and standing structure always do. |
| `piece_shadow_mass` | 50 | Loose pieces lighter than this (kg) cast no shadow at any distance. |

## RuptureElement

| Setting | Default | What it does |
| --- | --- | --- |
| `Matter` | empty | What it is made of. Empty: what the building is made of. |
| `Inside` | empty | Drawn on the faces that breaking opens. Empty: the building's own. |
| `Foundation` | off | It is part of the foundation: it never falls for want of support. |
| `Cut` | Auto | How it is cut. |
| `Pieces` | 0 | How many pieces it is cut into. 0: by its weight. |
| `Ignore` | off | It is no part of the building: it is not baked and does not break. |

## RuptureObject

| Setting | Default | What it does |
| --- | --- | --- |
| `Inside` | empty | Drawn on the faces that breaking opens. Empty: a rough grey, and for glass its own surface. |
| `FixedTo` | empty | What this one is fixed to, as tiles are to plaster and plaster is to a wall. A piece of it holds on while there is enough of that behind it, and falls when that is gone; it does not stand on its own base. Each breaks by itself, as tough as its own material. With Hold Together. |
| `Matter` | empty | What it is made of: how heavy it is, and what a blow or heat does to it. |
| `Moves` | off | It can be pushed, dropped and knocked over: a vase on a table. It weighs what its size and Matter make it weigh. Off: it stands fast. |

### Ready-made

| Setting | Default | What it does |
| --- | --- | --- |
| `SavedCut` | empty | Its pieces, cut beforehand: then nothing is cut when the scene starts. Save Cut makes it. It has to be saved again when its mesh, its size or how it is cut changes. Empty: it is cut in play. |
| `BrokenVersions` | none | It breaks into one of these scenes instead of being cut, picked at random: a broken version made by hand or in another program. Each mesh in one is a piece, and it stands where this node does. |

### Breaking

| Setting | Default | What it does |
| --- | --- | --- |
| `pieces` | 24 | How many pieces it breaks into. More pieces take longer to cut, in the background as it loads: about a second for 150, more for many hundreds. |
| `hold_together` | on | A blow breaks off only what its energy can free around the point struck; the rest holds together, and stands while it still rests on its base. Off: the whole object breaks at once. |
| `toughness` | 1 | How many times the material's own breaking energy it takes. Below 1 it breaks more easily, whole or piece by piece; at 0 any touch breaks it. |
| `break_on_collision` | on | Break when a collision brings enough energy (otherwise only Break and bodies with a RuptureStriker break it). |
| `broken_by` | all layers | Only collisions with these layers break it (Break, Apply Damage and blasts always can). |
| `damage_adds_up` | off | Blows too weak to break anything are remembered, and their energy is added to the next: it takes several hits and then breaks. Off: each blow breaks it or leaves it as it was. |
| `ignore_below` | 0.05 | With Damage Adds Up, blows weaker than this share of what breaks it leave no mark, so resting and rolling never wear it down. |
| `open_speed` | 0 | The speed its pieces part from the middle with as they come loose, m/s, whatever they weigh: the farthest piece at this speed, one half as far out at half of it, so every crack opens alike. 0: only what struck it moves them. |
| `break_again` | 0 | How many more times its pieces can break: 0 never, 1 the pieces break once more, and so on. A piece is cut when it is struck, round the point struck. |
| `again_pieces` | 0.4 | Each time a piece breaks again it breaks into this share of the pieces its parent did. |
| `again_min_size` | 0.25 | Pieces smaller across than this never break again, m. |

### Brick

| Setting | Default | What it does |
| --- | --- | --- |
| `loose_bricks_fall` | off | Of brick (a material that is Masonry), with Hold Together: a brick stands only while it rests on what is under it, or leans out a little from one beside it (see Bricks Stick Out). It never hangs from those above. An arch, or the bricks over a window, stay as they were built until what they lean on is gone. Concrete, steel and timber are not touched by this. Off until you turn it on. Without it: a brick stays while it touches one that stands, on any side. |
| `bricks_stick_out` | 0.25 | With Loose Bricks Fall: how far bricks may stick out over nothing, m, from the middle of the last that rests on something. About one brick: 0.25. More for large stones. |

### The cut

| Setting | Default | What it does |
| --- | --- | --- |
| `cut_ahead` | on | Cut it in the background as soon as it is enabled, so it breaks the moment it is struck; glass then webs round Focus. Off: cut when struck, finer around the point struck and glass webbing there; a blow in play then breaks it a moment later, when the cut is done, and never holds the game up. |
| `seed` | 1 | A seed for the pattern: the same seed cuts the same object the same way. |
| `focus` | (0, 0, 0) | The point the cracks gather around, in the object's own space (drag its handle in the 3D view). Used when it is cut ahead. |
| `focus_strength` | 0 | How strongly the pieces crowd around Focus: 0 even all over, 1 nearly all of them small and close to it. |
| `focus_size` | 0.3 | How far round Focus the crowding reaches, as a share of the object's size. |
| `unevenness` | 0 | How uneven the pieces are: 0 all of a size, higher a mix of big chunks and small bits around them. |
| `crack_width` | 0 | The width of the cracks between pieces, m: each piece is pulled in by about this much from its neighbours. |
| `clusters` | 0 | Join the pieces into this many larger chunks of irregular outline, each made of the small pieces round it. 0: off. |
| `use_break_region` | off | Break only inside Break Region: the rest of the object stays in a few large pieces. |
| `break_region` | [P: (-0.5, -0.5, -0.5), S: (1.0, 1.0, 1.0)] | The box that breaks, in the object's own space. |
| `drop_inside` | off | Leave out the pieces deep inside, those with no part of the outer surface, so the object breaks hollow. |
| `drop_smaller_than` | 0 | Leave out pieces smaller across than this, m. 0: keep all. |

### Pattern

| Setting | Default | What it does |
| --- | --- | --- |
| `own_style` | off | Use the pattern set here instead of its material's. |
| `pattern` | Voronoi | How its pieces are cut: Voronoi chunks, Splinters (timber), Slabs (brick, stone), Radial (glass), and more. |
| `axis_mode` | Fixed | Fixed: use Axis. Thinnest or Longest: the piece's own thinnest or longest side, so a pane rings across its face whatever way it stands. |
| `axis` | Y | The axis a Fixed pattern follows, in the piece's own space. |
| `strength` | 0.25 | Splinters and Slabs: how strongly cells are stretched or flattened. |
| `thin_bias` | 1 | Thickness: how much smaller the pieces get where the mesh is thin. 0 the same everywhere, 1 sized to the thickness. |
| `rings` | 4 | Radial: rings around the point of impact. |
| `rays` | 10 | Radial: rays out from the point of impact. |
| `web_radius` | 1 | Radial: how far out the rings reach, as a share of the object's size. Beyond them the shards run to the edge. |
| `random_rings` | 0.5 | Radial: how much each ring wanders in and out from one shard to the next. 0 neat circles. |
| `ring_focus` | 0.4 | Radial: how tightly the rings crowd round the centre. 0 evenly spaced. |
| `random_rays` | 0.5 | Radial: how unevenly the rays are spread round the centre. 0 evenly. |
| `cluster_amount` | 0 | Custom: how many more pieces crowd round each point, small ones within Cluster Radius. 0 one piece for each point. |
| `cluster_radius` | 0.15 | Custom: how far round each point its small pieces reach, m. |
| `cell_size` | 0 | Hexagon: the length of one side of a cell, m. The middle of a cell then lies on the object's pivot (see Offset), whatever its size and Pieces are. 0: sized to give about as many cells as Pieces. At most 1000 cells, of 1 cm or more. |
| `offset` | (0, 0, 0) | Hexagon: moves the whole honeycomb, m, along the object's own axes. Along the axis the cells run it does nothing. |
| `jitter` | 0.15 | Hexagon: how far each cell is moved out of its place at random. 0 a true honeycomb, 1 by up to half a cell. |
| `join_below` | 0.1 | Hexagon: a piece at the edge smaller than this share of a whole cell is joined to the cell beside it, so no slivers are left. 0: they stay. |

### The mesh

| Setting | Default | What it does |
| --- | --- | --- |
| `separate_islands` | on | Break each separate island of the mesh (its parts that do not touch) on its own, and part what a piece holds on both sides of a gap, so every piece is one bit. |
| `island_size` | 0.05 | Islands smaller than this share of the object's size stay whole. |
| `combine_islands` | off | The small islands that stay whole are joined into one piece. |
| `close_holes` | on | Fill the holes of an open mesh before breaking it (a cup's rim, a missing face), so its pieces are solid. A sheet such as a Plane is given Sheet Thickness instead. |
| `sheet_thickness` | 0.02 | How thick an open sheet (a Plane) is made when it breaks, m. |
| `shell` | off | Make any open mesh a shell Sheet Thickness thick, never filling its holes: a bowl breaks as a bowl, not as a solid lump. |

### With a skeleton

| Setting | Default | What it does |
| --- | --- | --- |
| `skinned_cut` | Ahead | For a skinned (animated) mesh. Ahead: cut in its rest pose before any blow, each piece put where its bone is when it breaks, with no pause. In Pose: cut at the moment of the blow in the exact pose, and the blow waits for the cut. |
| `follow_bones` | off | For a skinned mesh with Hold Together: each piece stays on the bone it belongs to and goes on moving with the animation until a blow frees it or cuts it off from the bone nearest the skeleton's root. The animation has to go on while the mesh is not drawn. |

### Broken faces

| Setting | Default | What it does |
| --- | --- | --- |
| `keep_surface` | on | The pieces' outside keeps the look of the mesh: its normals (a smooth ball stays smooth), UVs, vertex colours and every one of its materials. Off: flat faces with the texture laid on in metres, in the first material only, and the mesh's other sub-meshes drawn as inside. The broken faces are the same either way. |
| `inside_scale` | 1 | How large the inside's texture is drawn on the broken faces: 1 one texture to a metre, 2 twice as fine. |
| `use_inside_region` | off | Draw each piece's broken faces from only one part of the texture (Inside Region), for a texture that holds several looks. |
| `inside_region` | [P: (0.0, 0.0), S: (1.0, 1.0)] | The part of the texture the broken faces are drawn from, in UV (0 to 1). |
| `smooth_inside` | off | Shade the broken faces smooth across their edges, for rounded, worn-looking breaks. Off: sharp, freshly broken edges. |

### Marks of damage

| Setting | Default | What it does |
| --- | --- | --- |
| `show_cracks` | on | Whether it cracks before it breaks: where a bullet or a blow too weak to break it lands, where a Rupture Field damages it, and, with Hold Together, round what was struck out of it. Concrete cracks in a web, brick along its mortar, timber along the grain, a pane from edge to edge; steel does not. Only how it looks. The cracks run where it will come apart, so it has to be cut ahead; a skinned mesh shows none. |
| `show_dents` | on | With a material that is Ductile (steel): whether blows dent it, bend it when it is long and thin, and leave its pieces bent. Only how it looks: it breaks, weighs and collides as before. A skinned mesh does not. For metal that nothing breaks there is Dentable Object. |
| `blows_break_steel` | off | With a material that is Ductile (steel): whether a blow, a bullet or a blast can break it into pieces. Off: it is dented and bent, and stays in one piece, however hard it is hit. Blades and lasers cut it, great heat and Break part it, and a broken version of your own is shown, either way. |

### Its pieces after

| Setting | Default | What it does |
| --- | --- | --- |
| `piece_life` | 0 | The pieces are removed after this many seconds (0: they stay). |
| `life_from_rest` | off | Count a piece's life from when it comes to rest, not from when it breaks off. |
| `piece_end` | Remove | How a piece leaves when its life is over: removed, sinking into the ground, shrinking away, or staying as scenery that is no longer simulated. |
| `end_time` | 1.5 | How long sinking or shrinking takes, seconds. |

## RuptureLayers

| Setting | Default | What it does |
| --- | --- | --- |
| `Layers` | none | Its layers, from the front to the back. Empty: tiles, plaster and brick. |
| `OtherSide` | off | The front is the side of the wall's mesh that faces the lower numbers of its thinnest axis: for a wall that is thin along Z, its -Z side. On: the other side, so the first layer goes there. |

## RuptureMeltable

| Setting | Default | What it does |
| --- | --- | --- |
| `Matter` | empty | What it is made of: how heavy it is, and what a blow or heat does to it. |
| `Moves` | off | It can be pushed, dropped and knocked over: a vase on a table. It weighs what its size and Matter make it weigh. Off: it stands fast. |

### Softness

| Setting | Default | What it does |
| --- | --- | --- |
| `held_by` | What It Touches | What it hangs on while it is soft. |
| `flow` | 1 | How readily it runs when it is hot: 1 as usual, less a stiffer dough, more a thinner one. |
| `load` | 0 | What it carries besides itself, kg: it is pressed down by that much more. What lies on it in play presses by itself. |
| `cool_time` | 12 | How long it takes to lose two thirds of its heat once nothing heats it, seconds. |

### Glow

| Setting | Default | What it does |
| --- | --- | --- |
| `glow` | 1 | How brightly it glows when it is hot. 0: not at all. |
| `glow_light` | 1 | How strongly its glow lights what is round it, with one point light without shadows. 0: not at all. |

### Fineness

| Setting | Default | What it does |
| --- | --- | --- |
| `detail` | 16 | How finely it bends: cells along its longest side. More: finer, and dearer. |
| `drops` | 2500 | How finely what melts runs: about how many drops the whole of it makes. More: finer, and dearer. |

## RuptureDentable

| Setting | Default | What it does |
| --- | --- | --- |
| `Matter` | empty | What it is made of: the stronger it is (Tensile), the less it dents. Empty: steel. |
| `softness` | 1 | How deep blows dent it: 1 as steel plate would, 2 twice as deep. |
| `least_speed` | 2 | A blow slower than this leaves nothing, m/s. |
| `most_dents` | 24 | How many dents each of its meshes may have. Past that a blow only deepens those near it. |
| `dented_by` | all layers | What may dent it, by layer. |

## RuptureDecoration

| Setting | Default | What it does |
| --- | --- | --- |
| `WholeBelow` | 0.5 | What hangs together and is no longer than this goes whole with the piece nearest to it, m: a tile, a sweet. What is longer (a gutter, a line of icing) is divided where the pieces are. |

# What breaks them

## RuptureStriker

| Setting | Default | What it does |
| --- | --- | --- |
| `Vehicle` | off | It is driven into buildings: it also clears the space its hull is about to fill. |
| `DrivesOver` | 0.25 | Vehicles: what is lower than this over the bottom of the hull is driven over, m. |
| `Headroom` | 0.4 | Vehicles: the space cleared over the hull, m. |
| `LeavesMarks` | on | It leaves a bullet mark on what it strikes and does not break. (Only one no wider than a bullet: see RuptureBulletMarks.) |

## RuptureCharge

| Setting | Default | What it does |
| --- | --- | --- |
| `energy` | 2000000 | The blast's energy, J: a hand grenade is about 0.5 MJ, a rocket a few MJ, a demolition charge tens of MJ. |
| `delay` | 0 | The time between Explode and the blast, seconds. It is counted in physics steps, so the blast comes in the same step whatever the frame rate. |
| `explode_at_start` | off | Explode as the scene starts (after the delay). |
| `remove_after` | off | Remove this object once it has gone off. |
| `Enabled` | on | Whether it works. Switched off, it does nothing until it is switched on again. |

### Options

| Setting | Default | What it does |
| --- | --- | --- |
| `radius` | 0 | How far it reaches, m. 0: worked out from its energy. |
| `falloff` | Quick | How it weakens with distance. |
| `shielded_by` | no layer | Things on these layers shield what is behind them: a breakable or a loose body with one of them between it and the centre is left alone. Nothing: the blast goes through walls. |
| `affects` | all layers | Only things on these layers are broken or thrown. |
| `tag` |  | Only nodes in this group are broken or thrown. Empty: any. |
| `chaos` | 0 | How much of its push on loose bodies is random in direction, 0 to 1. |

## RuptureSaw

| Setting | Default | What it does |
| --- | --- | --- |
| `Size` | (0.05, 1, 1) | How large the blade is, m: thin along the axis its plane is square to (Plane Axis). |
| `plane_axis` | X | The axis of the blade's own that its cutting plane is square to: a flat disc lying on the ground has Y. |
| `cut_on_leaving` | off | Cut when the blade has passed right through and leaves the object (on), or as soon as it touches (off). |
| `push_apart` | 0.5 | The speed the two sides of a cut are pushed apart with, m/s. |
| `cooldown` | 0.3 | The shortest time between two cuts of the same thing, seconds. |
| `cut_layers` | all layers | The blade cuts only things on these layers. |
| `thinnest_part` | 0.05 | Parts thinner than this are not cut again, m: stops a blade resting in a cut from shaving slivers. |
| `kerf_width` | 0.1 | How wide a slot the blade takes out of a baked building, m. 0: it leaves buildings alone. |
| `whole_pieces` | off | Whether the blade takes every piece of a baked building it touches out whole (on), or saws through them and leaves a slot as wide as its kerf (off). On suits a saw on a vehicle that has to drive through the gap. |
| `strike_energy` | 2000 | The energy the blade strikes pieces that hold together with, J. 0: it leaves them alone. |
| `Enabled` | on | Whether it works. Switched off, it does nothing until it is switched on again. |

## RuptureCarver

| Setting | Default | What it does |
| --- | --- | --- |
| `mode` | Carve | What the cut leaves. Split: both sides as parts. Carve: a hole where the shape was. Keep: only what was inside it. |
| `cut_at_start` | off | Cut as the scene starts. |
| `off_the_frame` | off | Work the cuts out on another thread, so a large one does not hold up the frame: the parts appear a frame or two later. |
| `cut_buildings` | on | Take the pieces in the shape's box out of baked buildings too (not with Keep). |
| `cut_layers` | all layers | The cutter cuts only things on these layers. |
| `hide_in_play` | on | Stop drawing this object's own mesh in play: the shape is a tool, not scenery. |
| `Enabled` | on | Whether it works. Switched off, it does nothing until it is switched on again. |

## RuptureTouch

| Setting | Default | What it does |
| --- | --- | --- |
| `radius` | 1 | How far it reaches, m. |
| `energy` | 100000 | The energy it strikes breakable objects with each time, J. Enough to break them: an object needs its Break Energy. |
| `push` | (0, 0, 0) | What it frees is thrown with this velocity, as the node is turned: its forward is -Z. |
| `delay` | 0 | The time before it starts working, seconds. |
| `every` | 0.1 | How often it works, seconds. |
| `affects` | all layers | Only things on these layers are set off. |
| `Enabled` | on | Whether it works. Switched off, it does nothing until it is switched on again. |

## RuptureFlame

| Setting | Default | What it does |
| --- | --- | --- |
| `temperature` | 1200 | How hot it is, degrees C. Steel softens from 400, has nothing left at 900 and melts from 1400. |
| `radius` | 1.5 | How far it reaches, m: all of its heat to half way, nothing at the edge. |
| `range` | 0 | 0: it burns where it is. More: a beam along its forward (-Z) axis that heats the first thing it meets within this many metres. |
| `speed` | 1 | How many times quicker than usual things get hot in it. |
| `stopped_by` | all layers | With Range: what stops the beam. |
| `Enabled` | on | Whether it works. Switched off, it does nothing until it is switched on again. |

## RuptureWindBox

| Setting | Default | What it does |
| --- | --- | --- |
| `size` | (10, 6, 10) | The box's size, in this object's own space. |
| `strength` | 6 | How hard it pushes: the speed it would give a body in one second, m/s2. Light and heavy bodies speed up alike. |
| `gusts` | 0.5 | How much the push varies from place to place and moment to moment, 0 to 1. |
| `gust_size` | 4 | How large a gust is, m. |
| `gust_speed` | 0.6 | How fast the gusts change. |
| `heaviest` | 0 | Bodies heavier than this are left alone, kg. 0: none are. |
| `affects` | all layers | Only bodies on these layers are pushed. |
| `moves_dust` | on | Whether dust, chips and small debris are moved too (RuptureDustCloud, RuptureSmallDebris). |
| `Enabled` | on | Whether it works. Switched off, it does nothing until it is switched on again. |

## RuptureTwister

| Setting | Default | What it does |
| --- | --- | --- |
| `radius` | 6 | How wide the column is, m (its radius). |
| `height` | 12 | How tall the column is from this object upward, m. |
| `swirl` | 10 | How fast it swings bodies round, m/s at the edge of the eye. Negative: the other way. |
| `pull` | 8 | How hard it draws bodies in towards its axis, m/s2. |
| `lift` | 12 | How hard it lifts, m/s2 (gravity is 9.8). |
| `eye` | 1 | The calm middle, m (its radius): inside it bodies are not drawn in further. |
| `heaviest` | 0 | Bodies heavier than this are left alone, kg. 0: none are. |
| `affects` | all layers | Only bodies on these layers are moved. |
| `moves_dust` | on | Whether dust, chips and small debris are moved too (RuptureDustCloud, RuptureSmallDebris). |
| `Enabled` | on | Whether it works. Switched off, it does nothing until it is switched on again. |

## RuptureZone

| Setting | Default | What it does |
| --- | --- | --- |
| `Enabled` | on | Whether it works. Switched off, it does nothing until it is switched on again. |

### Where

| Setting | Default | What it does |
| --- | --- | --- |
| `shape` | Ball | The zone it works in: a ball, a box, an upright column, all that is in front of it, or a path along its children. |
| `radius` | 10 | How far it reaches, m: from the middle of a ball, the axis of a column or the line of a path, or forward from a plane. It may be much smaller than what it is on, a corner of a window or one part of a wall: it breaks the parts that it touches. The object's scale does not count. |
| `size` | (10, 10, 10) | With Box: its size, m. |
| `height` | 10 | With Column: how tall it is from this object upward, m. |
| `falloff` | Even | How it weakens from its middle to its edge. |
| `core` | 0 | How far from the middle it stays at full strength before it begins to weaken, as a share of the way to the edge, 0 to 1. |
| `noise` | 0 | How uneven it is, 0 to 1. At 1 some patches get nothing and others up to twice as much. |
| `noise_size` | 5 | How large those patches are, m. |
| `noise_speed` | 1 | How fast those patches move, m/s. |

### What it does to loose things

| Setting | Default | What it does |
| --- | --- | --- |
| `outward` | 20 | How hard it pushes loose things away from its middle, m/s2. Negative: it pulls them in. Light and heavy ones speed up alike. |
| `forward` | 0 | How hard it pushes loose things forward, m/s2: the way it faces (Z), or along its path. Negative: backward. |
| `spin` | 0 | How hard it swings loose things round its upright axis (Y), or round its path, m/s2. Negative: the other way. |
| `lift` | 0 | How hard it lifts loose things, m/s2. Above 9.8 they rise: that is what gravity pulls them down with. Negative: it presses them down. |
| `hold` | off | It stops loose things where they are, in mid-air too, and lets them go on as they went once it ends or they are out of it. |

### What it does to buildings and objects

| Setting | Default | What it does |
| --- | --- | --- |
| `damage` | 0 | How much it damages what stands, kJ/m3 (for each cubic metre of it). What has taken half of what breaks its material lets go of the parts beside it, and at all of it goes to pieces: glass at 2, brick at 40, concrete at 150, timber at 200, steel at 2000. A field that ends, or passes as a wave, gives this once; one that stays gives it every second, and it adds up. |
| `weaken` | 0 | The share of its strength that it takes from every part it reaches, 0 to 1, until the building or object is restored. What cannot carry its load any more gives way: with Strain on a building part by part, without it a storey at a time. |
| `load` | 0 | How much more all that stands in it weighs on what carries it, times its own weight, as long as it acts: 1 makes it twice as heavy. |
| `temperature` | 0 | How hot it is in the middle, degrees C: what it reaches gets hot as in the heat of a RuptureFlame. 0: it heats nothing. |
| `shake` | 0 | How hard it shakes the ground, as a share of gravity: 0.1 is a light earthquake, 0.3 a strong one, and at 0.6 little stays up. It pushes every storey of a building sideways, the higher ones more, and what cannot carry that gives way: with Strain on part by part, without it only what tips over. Loose things slide and tumble. |
| `shake_rate` | 2 | How quickly it shakes to and fro, times a second. It shakes hardest the way it faces (Z). A building suffers most from a rate near its own: about 3.5 for one of 10 m, 1.3 for one of 40 m. |

### When

| Setting | Default | What it does |
| --- | --- | --- |
| `from_start` | on | It acts from the start of the scene, or whenever it is switched on. Off: it waits until Fire() is called. |
| `delay` | 0 | The time before it begins, seconds. It is counted in physics steps, so it begins in the same step whatever the frame rate. |
| `lasts` | 0 | How long it acts, seconds. 0: until it is stopped or switched off, or its wave has passed. |
| `wave_speed` | 0 | It goes through its zone as a wave of this speed, m/s. 0: it acts everywhere at once. |
| `wave_length` | 5 | How long that wave is, m: it acts on what is this far behind its front. 0: on all that is behind it. |

### Which things it touches

| Setting | Default | What it does |
| --- | --- | --- |
| `affects` | all layers | Only things on these layers are touched. |
| `only_tag` |  | Only nodes in this group are touched. Empty: any. |
| `heaviest` | 0 | Loose bodies heavier than this are left alone, kg. 0: none are. |
| `shielded_by` | no layer | Things on these layers give cover to what is behind them. Nothing: the field goes through walls. |
| `moves_dust` | on | Whether dust, chips and small debris are moved too (RuptureDustCloud, RuptureSmallDebris). |
| `wakes_rubble` | off | Whether it also moves rubble of buildings that has come to rest, where it pushes harder than the rubble's weight holds it. That costs the most of all it can do: such rubble stays loose parts, and is not merged as long as it lies in this zone. |

# For the scene

## RuptureFoundationBox

| Setting | Default | What it does |
| --- | --- | --- |
| `centre` | (0, 0, 0) | The box's middle, in this object's own space. |
| `size` | (1, 1, 1) | The box's size, in this object's own space. |
| `Enabled` | on | Whether it works. Switched off, it does nothing until it is switched on again. |

## RuptureDustCloud

| Setting | Default | What it does |
| --- | --- | --- |
| `colour` | (0.82, 0.79, 0.74, 0.55) | The dust's colour, and how thick it is (its alpha). |
| `per_cubic_metre` | 60 | Puffs for each cubic metre that breaks. |
| `most_per_break` | 60 | The most puffs one break gives off. |
| `per_blast` | 80 | Puffs a blast gives off. |
| `none_below` | 0.001 | Breaks smaller than this (m3) give off no dust. |
| `most_in_the_air` | 1500 | The most puffs in the air at once. Past it a new one takes the place of the oldest. Fewer cost the graphics card less: a cloud close to the camera fills the screen many times over. |
| `Enabled` | on | Whether it works. Switched off, it does nothing until it is switched on again. |

### Chips

| Setting | Default | What it does |
| --- | --- | --- |
| `chips_per_cubic_metre` | 40 | Chips thrown for each cubic metre that breaks (0: none). |
| `most_chips_per_break` | 30 | The most chips one break throws. |
| `chip_colour` | (0.62, 0.6, 0.57, 1.0) | The chips' colour; each is drawn a little lighter or darker. |

## RuptureSounds

| Setting | Default | What it does |
| --- | --- | --- |
| `Enabled` | on | Whether it works. Switched off, it does nothing until it is switched on again. |

### Sounds

| Setting | Default | What it does |
| --- | --- | --- |
| `Breaking` | none | Played when something breaks, one picked at random. What a matter has for sounds of its own comes first. |
| `Striking` | none | Played when a striker breaks into something, one picked at random. |
| `Blasting` | none | Played when a blast goes off, one picked at random. |
| `Bus` | Master | The audio bus they play on, so that your volume for effects holds for them too. |
| `volume` | 1 | How loud, 0 to 1. |
| `full_at` | 0.5 | A break of this volume of material (m3) or more plays at full volume; smaller ones are quieter. |
| `silent_below` | 0.0005 | Breaks smaller than this (m3) make no sound. |
| `pitch_spread` | 0.12 | How much the pitch varies from one sound to the next, 0 to 0.5. |
| `voices` | 8 | The most sounds at once; when all are busy the next is dropped. |
| `gap` | 0.05 | The shortest time between two sounds of the same kind, seconds. |
| `range` | 80 | How far away the sounds can be heard, m. |

## RuptureSmallDebris

| Setting | Default | What it does |
| --- | --- | --- |
| `capacity` | 8000 | Most pieces alive at once. |
| `reserve` | 400 | Pieces kept free for the next blow: past capacity less this, the oldest pieces start to go. |
| `sink_time` | 1.5 | Seconds a piece in view takes to sink into the ground when it has to go. |
| `bounce` | 0.25 | How much of its falling speed a piece keeps when it bounces. |
| `friction` | 6 | How quickly a piece sliding on the ground slows, per second. |
| `shadow_distance` | 38 | Pieces nearer the camera than this (m) cast shadows; the rest do not. |
| `ground` | all layers | Layers that count as ground for where pieces land. |
| `Enabled` | on | Whether it works. Switched off, it does nothing until it is switched on again. |

## RuptureBulletMarks

| Setting | Default | What it does |
| --- | --- | --- |
| `Enabled` | on | Whether it works. Switched off, it does nothing until it is switched on again. |

### Marks

| Setting | Default | What it does |
| --- | --- | --- |
| `Sheet` | empty | A sheet of marks of your own, laid out as Rupture's (addons/rupture/looks/marks.png): its colour, in which half grey changes nothing. Import it without sRGB. Empty: Rupture's. |
| `Hollows` | empty | The normal map of that sheet: the hollows in it. Empty: Rupture's. |
| `Depth` | 1 | How deep its hollows look. |
| `most` | 500 | Most marks in the scene. When there is one more, the oldest goes. |
| `size` | 1 | How large marks are: 1 as in life, 2 twice as wide. |
| `widest` | 0.06 | A projectile wider than this leaves no mark, m (its radius): a ball or a vehicle is no bullet. |
| `slowest` | 20 | A projectile that strikes slower than this leaves no mark, m/s. |

## RuptureReplay

| Setting | Default | What it does |
| --- | --- | --- |
| `rate` | 30 | Samples a second. |
| `longest` | 20 | The longest recording, seconds: recording stops by itself then, or with Keep Last on goes on and drops what is older. |
| `keep_last` | off | Go on recording past Longest and keep only that many of the last seconds: always ready for a killcam. |
| `records` | all layers | Only bodies and pieces on these layers are recorded. |
| `record_dust` | on | Record the dust and the small debris too (RuptureDustCloud, RuptureSmallDebris). They are thrown again as the recording plays forwards; backwards there are none. |
| `record_at_start` | off | Start recording as the scene starts. |
| `restore_after_rewind` | on | When a rewind reaches the start, put every broken object and building back whole. |
| `ignore_time_scale` | off | Play back in real time even when the game is paused or slowed (Time Scale): for a replay shown while the game stands still. |
| `Enabled` | on | Whether it works. Switched off, it does nothing until it is switched on again. |

## RuptureLimits

| Setting | Default | What it does |
| --- | --- | --- |
| `VehicleLayer` | 0 | The physics layer (1 to 28) that your vehicles are on. Rubble lighter than Vehicle Ignores Below does not stop what is on it. 0: the layer the project calls Vehicle, if there is one. |
| `BehindCamera` | empty | With Freeze Behind: the camera that does not look back. Empty: the one the game is seen through. |
| `Enabled` | on | Whether it works. Switched off, it does nothing until it is switched on again. |

### Left behind

| Setting | Default | What it does |
| --- | --- | --- |
| `freeze_behind` | off | Freezes loose pieces that the camera has left behind, those of baked buildings and of breakable objects alike. One that was still falling goes on when the camera comes near again; after 5 seconds a part of a building is put down instead and joins the settled rubble. Left alone is what something rests on that stays, and what may yet hit a building in view. With a low Max Bodies it frees no time: pieces in view take the places of those it stops. Off by default. |
| `behind_time` | 0.7 | How long a piece has been out of view before it is frozen, s. |
| `behind_distance` | 6 | How far outside the view it is by then, m. |
| `remove_behind` | off | Nobody comes back there: such pieces are removed, settled ones too, in place of being frozen. Restore still brings everything back. |

### Under load

| Setting | Default | What it does |
| --- | --- | --- |
| `max_steps_per_frame` | 2 | Most physics steps in one frame (0: the project's own setting). When a frame takes longer than this many steps, the game slows down for that moment instead of running more steps to catch up, which is what turns a heavy collapse into a stall. |
| `max_bodies` | 1200 | Most parts of baked buildings that may move at once, over all of them. Past it the smallest loose piece goes on as visual debris, which costs no physics; parts of more than six pieces always move. A loose part costs drawing as well as physics, a draw or more for each and again for its shadow, so this is most of what a collapse costs. |
| `max_bodies_web_and_phones` | 300 | The same on iOS and Android, where it counts in place of Max Bodies: a phone has little to spare. In the Editor it counts while one of those is the build target, so that you see what players will. |
| `max_settled` | 1500 | Most pieces of settled rubble kept lying about, over all baked buildings. Past it the oldest out of sight goes first; one in view sinks into the ground. |
| `adapt_bodies` | off | Moves the limit on moving parts with the frame time: down in steps while the physics takes more than its share of a frame, or while parts are loose and whole frames stay longer than Frame Rate To Keep allows, since a loose part costs drawing as well as physics. Slowly up again once there has been time enough for a while. One long frame does nothing. What moves already stays as it is; only what comes loose from then on goes as visual debris. With the limit at its lowest and frames still too long, settled rubble is merged sooner. Off by default. Does nothing in a level with a RuptureRepeat, whose rounds may not hang on how fast the computer is. |
| `fewest_bodies` | 100 | The lowest the moving limit goes (with Adapt Bodies on). |
| `physics_share` | 0.4 | How much of a frame the physics may take before the limit goes down, 0 to 1 (with Adapt Bodies on). |
| `frame_rate_to_keep` | 60 | The frame rate to keep: a frame is this many to the second, physics, drawing and all (with Adapt Bodies on). A game that is held to fewer, by its target frame rate or by the screen, is measured by that. |

### Rubble against rubble

| Setting | Default | What it does |
| --- | --- | --- |
| `rubble_mass` | 0 | Loose fragments lighter than this (kg) do not collide with each other (0: they do). They still land on the ground, on standing structure, on heavy fragments and on vehicles. Contacts between thousands of small pieces are most of a collapse's physics. Needs the rubble layer. |

### Rubble against vehicles

| Setting | Default | What it does |
| --- | --- | --- |
| `vehicle_ignores_below` | 250 | Loose fragments lighter than this (kg) do not collide with vehicles (0: they do), so small rubble never wedges under a vehicle or stalls it. They still land on the ground, the structure and each other. Separate from rubbleMass. Needs the debris and vehicle layers. |

### Breakable objects

| Setting | Default | What it does |
| --- | --- | --- |
| `max_loose_pieces` | 0 | Most loose pieces of breakable objects in the scene at once (0: no limit). Past it, the oldest leave early, shrinking away. |
| `break_budget` | 0 | The time breaking objects may take in one frame, ms (0: no limit). Once a frame has spent it, objects struck later in that frame break in the next one instead. |
| `pieces_ahead` | 3000 | Most pieces of breakable objects that are made before anything strikes them, and wait out of sight (0: none). Making its pieces is most of what the frame costs in which an object breaks. A few are made in each frame while the objects stand, the first to be cut first; an object whose pieces do not fit under the limit any more has them made when it breaks. Each waiting piece takes a few kB of memory. |
| `pieces_ahead_time` | 0.5 | The time a frame spends on making pieces ahead, over all objects, ms. More of it has them ready sooner after a level starts, and makes each frame until then that much longer. |

# Resources

Concrete, brick, glass, timber and steel are in `addons/rupture/matter/`; copy one to make your own matter.

## RuptureMatter

| Setting | Default | What it does |
| --- | --- | --- |
| `Sounds` | none | What is heard when something of this breaks, one picked at random. Empty: the Breaking sounds of Rupture Sounds, which has to be in the scene for either. |

### Mass and strength

| Setting | Default | What it does |
| --- | --- | --- |
| `density` | 2400 | How heavy it is, kg/m3. Heavier pieces hit harder and are harder to throw. Concrete 2400, brick 1900, glass 2500, timber 600, steel 7850. |
| `compressive` | 30000000 | How much weight it carries before it is crushed, Pa. Higher: a building's lower storeys hold more above them before they give way. |
| `tensile` | 3000000 | How hard it is to pull apart, Pa. Higher: the joints between a building's pieces hold more before they let go. |
| `shear` | 4000000 | How hard it is to shear, Pa. Kept for a game's own use: Rupture does not read it yet. |

### Energy

| Setting | Default | What it does |
| --- | --- | --- |
| `shatter_energy` | 150000 | The energy it takes to break a cubic metre of it into fragments, J/m3. Higher: blows free fewer pieces. |
| `crush_energy` | 200000000 | The energy it takes to crush a cubic metre to powder (a bore or crater), J/m3. Kept for a game's own weapons: Rupture does not read it yet. |
| `cut_energy` | 1200000000 | The energy a blade spends on each cubic metre it removes, J/m3. Kept for a game's own saws: Rupture does not read it yet. |

### Heat

| Setting | Default | What it does |
| --- | --- | --- |
| `softens_at` | 0 | From this temperature on it loses strength, degrees C. 0: what is usual for how it fails (steel 400, concrete 300, brick 500, glass 500, timber 200). |
| `fails_at` | 0 | At this temperature none of its strength is left and it gives way, degrees C. 0: what is usual for how it fails (steel 900, concrete 1000, brick 1200, glass 700, timber 350). |
| `melts_at` | 0 | From this temperature on it runs like a thick liquid (see Meltable Object), degrees C. 0: what is usual for how it fails (steel 1400, concrete 1500, brick 1600, glass 1000; timber never does). |
| `heat_time` | 0 | How long it takes to take on two thirds of the heat it is held in, seconds. A game's time, much shorter than a real fire's. 0: what is usual for how it fails (steel 4, concrete 20, brick 25, glass 5, timber 8). |

### Breaking

| Setting | Default | What it does |
| --- | --- | --- |
| `behaviour` | Brittle | How it fails: Brittle (concrete) chunks, Masonry comes apart along its joints, Glass shatters through, Fibrous (timber) splinters, Ductile (steel) bends and stays whole. |
| `debris` | Chunk | The shape its small visual debris is drawn with (see RuptureSmallDebris). |
| `mark` | Usual | What a bullet leaves on it (see Rupture Marks). Usual: as is usual for how it fails (concrete chipped, brick crumbled, glass a star, timber splintered, steel pierced). |

### Style

| Setting | Default | What it does |
| --- | --- | --- |
| `pattern` | Voronoi | How its pieces are cut: Voronoi chunks, Splinters (timber), Slabs (brick, stone), Radial (glass), and more. |
| `axis_mode` | Fixed | Fixed: use Axis. Thinnest or Longest: the piece's own thinnest or longest side, so a pane rings across its face whatever way it stands. |
| `axis` | Y | The axis a Fixed pattern follows, in the piece's own space. |
| `strength` | 0.25 | Splinters and Slabs: how strongly cells are stretched or flattened. |
| `thin_bias` | 1 | Thickness: how much smaller the pieces get where the mesh is thin. 0 the same everywhere, 1 sized to the thickness. |
| `rings` | 4 | Radial: rings around the point of impact. |
| `rays` | 10 | Radial: rays out from the point of impact. |
| `web_radius` | 1 | Radial: how far out the rings reach, as a share of the object's size. Beyond them the shards run to the edge. |
| `random_rings` | 0.5 | Radial: how much each ring wanders in and out from one shard to the next. 0 neat circles. |
| `ring_focus` | 0.4 | Radial: how tightly the rings crowd round the centre. 0 evenly spaced. |
| `random_rays` | 0.5 | Radial: how unevenly the rays are spread round the centre. 0 evenly. |
| `cluster_amount` | 0 | Custom: how many more pieces crowd round each point, small ones within Cluster Radius. 0 one piece for each point. |
| `cluster_radius` | 0.15 | Custom: how far round each point its small pieces reach, m. |
| `cell_size` | 0 | Hexagon: the length of one side of a cell, m. The middle of a cell then lies on the object's pivot (see Offset), whatever its size and Pieces are. 0: sized to give about as many cells as Pieces. At most 1000 cells, of 1 cm or more. |
| `offset` | (0, 0, 0) | Hexagon: moves the whole honeycomb, m, along the object's own axes. Along the axis the cells run it does nothing. |
| `jitter` | 0.15 | Hexagon: how far each cell is moved out of its place at random. 0 a true honeycomb, 1 by up to half a cell. |
| `join_below` | 0.1 | Hexagon: a piece at the edge smaller than this share of a whole cell is joined to the cell beside it, so no slivers are left. 0: they stay. |

## RuptureBricks

| Setting | Default | What it does |
| --- | --- | --- |
| `HeightMap` | empty | The height map of the wall's texture, one tile of it: where it is dark there is mortar. Empty: a plain bond, as the numbers below say. |
| `TileSize` | 1 | How large one tile of the texture is on the wall, m. |
| `Rows` | 14 | A plain bond: rows of bricks up one tile. |
| `BricksInARow` | 5 | A plain bond: bricks along one row of a tile. |
| `RowOffset` | 0.5 | A plain bond: how far every other row is moved along, in bricks. Half a brick, and no joint is above another. |
| `Variation` | 0.1 | A plain bond: how much the bricks differ in length, as a share of it. |
| `Seed` | 1 | A plain bond: the same seed gives the same bricks. |

## RuptureWallLayer

| Setting | Default | What it does |
| --- | --- | --- |
| `Matter` | empty | What it is made of: how heavy and tough it is, and how it breaks. Empty: as concrete. |
| `Thickness` | 0.02 | How thick it is, m. 0: all that the other layers leave of the wall. One layer is that: the one that carries the others. |
| `Surface` | empty | What it is drawn in, its texture laid in metres. Empty: the wall's own look, as the wall wears it. |
| `Inside` | empty | What its broken faces are drawn in. Empty: as its surface, and without one a rough grey. |
| `Pieces` | 200 | How many pieces it breaks into. |
| `Toughness` | 1 | How many times its matter's own breaking energy it takes. Below 1 it breaks more easily. |
| `Joints` | empty | Where its joints are: how large its bricks or tiles are and how they are laid. Empty: a layer of brick breaks along the joints of a plain running bond, bricks of 20 x 7 cm, and any other in the pattern of its matter. |
