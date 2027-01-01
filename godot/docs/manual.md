# Rupture for Godot: the manual

A building stands because its parts hold each other up. Take away what holds it and it comes down, by its own weight. A statue, a vase or
a pane of glass breaks with one node and no baking.

| Page | What is in it |
| --- | --- |
| This page | Setting up, your first building, and how to make it fall as you want. |
| [Single objects](objects.md) | One thing that breaks: patterns, saved cuts, characters, decoration, melting. |
| [What breaks things](tools.md) | Strikers, charges, saws, cutters, fire, wind, fields and earthquakes; dust, sound, replay, limits, the same collapse every time. |
| [Marks, cracks and dents](marks.md) | What does not break yet shows it: bullet marks, cracks, glass shot out in parts, bent steel. |
| [From a script](scripting.md) | The calls and signals, by task, and what to run from a command line. |
| [What it costs](performance.md) | The benchmark, the forecast, and how to stay inside a frame. |
| [When something is not right](troubleshooting.md) | What you see, why, and what to do. |
| [The demos](demos.md) | The testing hall, with every option in it to turn while it plays, and twenty-two small scenes. |
| [Every setting](settings.md) | Each node's settings with their defaults. In the inspector the tooltips say the same. |
| [Measurements](measurements.md) | The Godot version beside the Unity version. |

An AI coding agent learns to work with Rupture from eight skills that come with the addon: **Rupture > Install AI Skills** above the 3D view
copies them to `.claude/skills` in your project. See [skills](../addons/rupture/skills/README.md).

**On this page:** [what it needs](#what-it-needs), [updates](#updates), [using GDScript](#using-gdscript), [the first building](#the-first-building), [bake](#bake),
[what it is made of](#what-it-is-made-of), [what each part carries](#what-each-part-carries), [decoration](#decoration),
[making it fall as you want](#making-it-fall-as-you-want), [the Rupture menu and the scene check](#the-rupture-menu-and-the-scene-check),
[what it does not do](#what-it-does-not-do).

## What it needs

- Godot 4.8 in its **.NET edition**. The standard edition cannot run C# code, and Rupture is C#. Your own game may be
  [GDScript](#using-gdscript).
- The .NET 10 SDK.
- Jolt as the 3D physics engine, which is Godot's default (Project Settings, Physics, 3D).
- Windows, macOS or Linux. Godot does not export C# projects to the web yet, and to phones only as an experiment.

Put the folder `addons/rupture` in your project, build once (the hammer at the top right; Godot makes the C# project the first
time you ask it to), and switch Rupture on under Project Settings, Plugins.

Then put one line in that C# project, the `.csproj` file beside `project.godot`, inside its first `<PropertyGroup>`:

```xml
<TieredPGO>false</TieredPGO>
```

A break is code that runs for the first time, much of it in one frame, and .NET at first runs such code slowly to learn how to make it faster. This leaves
the learning out: the frame in which four towers break takes 14 ms and not 19. It holds for all C# in your game, and later frames cost the
same. Rupture works without it too.

## Updates

**Rupture > Updates** above the 3D view shows which version you have and whether there is a newer one; Godot's list of plugins shows
the version too. Once a day the editor looks by itself, and the window opens once for each newer version. Turn that off with **Look for updates
once a day** in the window; it holds for all projects on your computer. It reads one file with the version number from GitHub and
sends nothing about you or your project. Without a window (`--headless`) it never looks, and none of it is in your game.
[What is new in each version](https://github.com/ianiterate/rupture-destruction/releases).

To update, [download the addon](https://github.com/ianiterate/rupture-destruction/archive/refs/heads/godot-addon.zip), put its `addons/rupture` in
the place of yours and build again.

## Using GDScript

You write no C#. Rupture's nodes are used from GDScript as Godot's own are. What is different from a project without Rupture:

1. Open your project in the .NET edition of Godot 4.8, with the .NET 10 SDK installed. Your scenes and scripts stay as they are.
2. Put `addons/rupture` in the project and press the hammer at the top right. Godot makes a `.csproj` and a `.sln` file: keep both in
   version control. Until this build is done, GDScript does not know `RuptureObject` and the others.
3. Switch Rupture on under Project Settings, Plugins.

Build again after you update Rupture. Changing your own GDScript needs no build. To try it, put this on a Node3D in an empty scene:

```gdscript
extends Node3D

func _ready() -> void:
	var block := RuptureObject.new()
	block.Matter = load("res://addons/rupture/matter/concrete.tres")
	block.set("pieces", 20)
	var mesh := MeshInstance3D.new()
	mesh.mesh = BoxMesh.new()
	block.add_child(mesh)
	add_child(block)
	block.Broken.connect(func(at): print("Broken at ", at))
	while not block.IsReady:
		await get_tree().physics_frame
	block.Break(Vector3.ZERO, Vector3(0, 0, -4))
```

It prints `Broken at (0.0, 0.0, 0.0)`. Good to know:

- Methods and signals are written as in C#: `house.Collapse()`, `house.Broke.connect(...)`. Most settings are written as in GDScript: `house.ragged_break`.
- With a typed variable (`var block := RuptureObject.new()`) write those settings with `block.set("pieces", 20)`. With an untyped one `block.pieces = 20` works.
- A GDScript class cannot extend a Rupture node, because Godot does not let GDScript inherit from C#. Put your script on a parent or a child of it.
- A game with Rupture in it cannot be exported to the web, also when the rest is GDScript.

All calls and signals, with GDScript examples: [from a script](scripting.md).

## The first building

The quickest way to see one fall: in the **Rupture** menu above the 3D view choose **Sample Building**, press **Bake** in the inspector, choose
**Charge** in the same menu, put it against a wall, tick **Explode At Start** and press Play.

One of your own:

1. Add a **RuptureBuilding** to your scene. (Or select the node your meshes are under and choose **Rupture > A Building**.)
2. Put the building's parts under it. Each wall, column, floor and pane is a **MeshInstance3D of its own**, closed and with real
   thickness. Boxes do. Parts that should hold each other must touch.
3. Select the RuptureBuilding and press **Bake** in the inspector. It is pre-cut and saved beside your scene as a `.res` file.
4. Move the slider **Preview pieces** to see what it was cut into.
5. Give the building something that hits it: a RigidBody3D with a collision shape and, under it, a **RuptureStriker**. Give it a
   `linear_velocity` towards the building. (**Rupture > Ball** makes one.)
6. Add a **RuptureDustCloud** anywhere. Press Play.

While the game runs, select the building in the editor's own scene tree: the inspector says how much of it stands and how hard the part that is
pressed hardest is pressed, with the buttons **Collapse** and **Restore**. Charges, cutters, replays and the others have such buttons too.

`demo/house.tscn` is a finished example: a four-storey brick house with floors, partitions, windows and a roof.

## Bake

Baking cuts every part into pieces beforehand and works out which pieces touch. In play nothing has to be cut any more, so a
blow costs next to nothing. Bake again after you have moved, added or changed a part: a yellow triangle in the scene
tree says so when you forget.

A building that was never baked is baked by itself when you run the game from the editor (switch this off under Project Settings, Rupture,
Editor). An exported game bakes nothing; the export says which buildings it found that are not baked.

| Setting | What it does |
| --- | --- |
| Matter | What the parts are made of. Empty: concrete. |
| Inside | The material on the faces that breaking opens. Empty: a part's second material, or a rough grey. |
| Piece Mass | Parts are cut into pieces about this heavy. Smaller: more pieces, finer breaks, more to compute. |
| Glass Pieces | Into how many a pane is cut, however light it is: a shot then takes out part of it, and [the rest stays in its frame, cracked](marks.md#glass). 0: as any other part. |
| Max Pieces | The most pieces one part is cut into. |
| Section Height | A stretch of the building this tall is drawn as one mesh while it is whole. |
| Contact Gap | Parts closer than this are joined. |
| Ground Height | Parts that reach down to within this height of the lowest point stand on the ground, and never fall for want of support. |

To say something about one part, put a **RuptureElement** under it: another matter, another inside, how it is cut and into how
many pieces, that it is a **foundation**, or that it is to be **ignored** (it stays as it is and does not break).

To hold a stretch of a building up for good, whatever happens to the rest, put a **RuptureFoundationBox** over it and bake again.

A building with the same parts can share one baked file: give several RuptureBuildings the same Structure.

A game can bake too: `building.BakeParts()`, before the building enters the scene. The four-storey house takes about 0.4 seconds.

### What a good building looks like

- Every part closed, with thickness, and one part for one thing. A whole house as a single mesh is one part, and breaks as one.
- Floors that lie on walls or columns, and columns that go down to the ground. The house can only fall like a house if it stands
  like one.
- A window is a frame and a pane, each a part of its own, the pane of glass.
- Inside walls and floors, even if nobody looks in. They are what is seen once a wall is gone, and they make the heap.

## What it is made of

Concrete, brick, glass, timber and steel are in `addons/rupture/matter`. A matter says how heavy something is, how much it carries,
how much energy it takes to break, what heat does to it and how its pieces are cut. To make your own, copy one of them and change
the copy. In the inspector a matter draws how much strength it
keeps as it gets hotter.

## What each part carries

Switch **Strain** on (under Carrying Its Load) and the building follows its load through every column, wall and floor. Take one away
and those beside it carry more; what carries more than it can gives way.

Under the Bake button, **Preview loads** then colours the building by what each part carries: green no more than it was made for, yellow
half way to its limit, red at its limit or over it. The game does not have to run. Press **Take parts away** and click a column or a wall in the
3D view: you see at once what the others carry without it, and what falls (outlined in red). A line under it names the part that works
hardest, and how hard. Click the part again, or press Put back, and it is there again. Nothing in the scene changes.

To see the same in play, tick **Show Loads** on the building. It takes some time every frame, so it is for trying out, and for games that are about it.

`demo/carpark.tscn` is an open frame with the colours on: click a column away and watch where its load goes.

**Bending** (with Strain on): beams, floors and bridge decks snap when what holds them is taken away. What they are made of and how thick they
are decides: concrete snaps where steel holds. `Snapped` tells a script where, `Strained` tells of a part that is about to go.

A push is followed too. A tower that falls against the next one knocks it over, and with Strain on a push goes on through a whole row
(`demo/dominoes.tscn`). Stand them no further apart than about half their height. **Push Share** says how much of it counts.

## Decoration

Icing, ivy, tiles, gutters, signs: a mesh that is only drawn. Put it under the building (or under a [single object](objects.md)) and a
**RuptureDecoration** under it, or under a node for all the meshes below that. It weighs nothing and holds nothing, so the building falls exactly
as it does without it, and it goes with the piece it lies on. Meshes up to **Whole Below** (0.5 m) go whole with one piece; longer ones are
divided where the pieces are. Bake again after changing it.

Every material is a draw of its own while a building breaks: use few.

## From large to small

By default a part that lands cracks right through at random angles, and its underside is crushed. Turn **Large To Small** on and it comes apart
the way it was built:

- The falling block stays in one piece until it lands. What did not touch the ground stays together, and lands in its turn.
- What touched it comes off whole: floors drop flat, and on the outside a length of wall as wide as a room folds outwards. Only the walls and
  columns inside, which have nowhere to go, are crushed.
- Those parts break again when they land: a length of wall into single walls and columns, a wall or a floor into slabs, a slab into small pieces.
  The harder the landing, the more of these steps at once.
- A block that comes down on its side breaks open there, storey from storey and room from room.
- No storey stays standing on the rubble: its walls give way, the lowest storey first.
- What a ball, a saw or a charge hits goes straight to pieces, as always.

A bake finds the storeys and rooms by itself: a storey is what stands on one floor with the floor above it, a room is what walls close off, and an
open storey or a hall is divided into bays of about 5 m. The Summary of the baked file says how many there are. A building that was baked before
there were any breaks as if this were off, and Rupture Check asks for a new bake.

The rubble is large: slabs and walls instead of crumbs. Those are real loose parts, up to `max_bodies`, and they cost physics time: see [what it costs](performance.md#from-large-to-small).

## Brick that does not hang

With **Loose Bricks Fall** (`loose_bricks_fall`), under Brick, what is made of brick (a Masonry material) stands only on what is under it, or leans out a little from what is
beside it: **Bricks Stick Out**. The brick over a hole comes down; the bricks over a window stay until what they lean on is gone. Without it a piece stays while
it touches anything that stands, so brick can hang from the floor above a hole.

- **On or off.** It is on for a building made with **Rupture > A Building**. One you had already falls as it did, and one from Add Node or from a script has it off: turn it
  on in the inspector, no new bake is needed, or with `$House.loose_bricks_fall = true`.
- **What it costs.** More comes down, and it has to be moved and drawn. Measured in the Unity version: four brick houses on concrete frames take 1.2 ms a frame without it
  and 1.5 with it; four mills with walls of 24 x 15 m that come down whole, 3.8 and 4.2 on average, and 14 and 20 in the slowest frame. The inspector says how much brick there is and how much of it hangs together: up to 700 pieces were let go at once without a slow frame. With more than that, or where many
  buildings fall together and every millisecond counts, measure it and turn it off if it is too much.
- Only brick follows the rule. Floors, beams and lintels span a gap, which bricks cannot do, so they are left out even when they are said to be of brick, and
  Rupture Check names them: give them their own material with a RuptureElement.
- Of many buildings that fall together only one looks at its bricks in a physics step, so another may let go up to four steps later.
- It works on a building that was baked before. Off, a building falls exactly as it did.

A single wall has the same settings: see [objects](objects.md#a-wall-of-brick).

## Rubble that breaks again

Rubble that has come to rest becomes part of the ground: it costs next to nothing there, and nothing can break it any more. Turn **Rubble Breaks**
on, under Settling, and it can be broken as often as it is hit:

- Strike rubble on the ground and a heap of a few metres there is loose parts again, each where it lay. The rest stays as it is.
- What the blow reaches breaks, a size smaller each time: a part goes into the pieces it was cut into, a piece into about four smaller ones, and
  one of those into crumbs. A blow that has not got the energy for that only pushes it.
- What lay on top of what is struck away falls, with the crumbs on it.
- Glass and steel are not cut smaller: glass goes to crumbs at once and steel stays as it is.
- What nobody strikes again is part of the ground again after `merge_settled_after` seconds.

Bake again after you turn it on: the smaller pieces are cut there. Without them a loose piece goes straight to crumbs, and Rupture Check says so. The
bake takes longer and its file is larger: see [what it costs](performance.md#rubble-that-breaks-again). With a
[RuptureRepeat](tools.md#the-same-collapse-every-time) in the scene the same blows end the same in every round, and a recording shows it too.

## Making it fall as you want

| You see | Change |
| --- | --- |
| It stands although half its ground floor is gone | Safety down (1.4 is a tower on a few columns), or Strain on |
| The rest of the storey should feel it when one column goes | Strain on: the load is followed through every column, wall and floor |
| Beams and floors stay stiff when their support goes | Strain and Bending on: they snap |
| It breaks along a straight, level line | Ragged Break up |
| A tall part splits upright over its whole height as it lands | Landing Crack Reach: 4 to 6 m. Then only that much of it round the blow cracks |
| A block that falls cracks at odd angles, or lies on the ground as one large part | [Large To Small](#from-large-to-small) on: whole floors and lengths of wall, then slabs, then pieces |
| It crumbles into too much fine stuff, or too little | Chunk Size and Chunk Amount; Piece Mass, and bake again |
| The rubble on the ground should break too | [Rubble Breaks](#rubble-that-breaks-again) on, and bake again |
| Small rubble should disappear after a while | Piece Life, see [below](#small-rubble-that-disappears) |
| It should come down altogether once enough is gone | Collapse Below |
| What fell stays standing in tall parts | Propped Above down |
| Parts hang in the air above the rubble | Boxes Apart up: larger loose parts collide as what is seen of them |
| A whole floor goes in one instant | Give Way Time up: 0.5 s from the side that was hit to the far one, 0.8 to 1.2 is slower and heavier |
| A part that is cut off rolls away whole, like a box | Topple Landing 0, Crush Above 2.5, Crush Depth 1, Split Above 1.5: it breaks as it lands |
| A house still stands on its own rubble | Rubble Carries down, or Crush Depth up |
| Alike columns do not go in the order a player expects | Uneven 0, and a floor cut in even pieces (the pattern Voxels) |

### Small rubble that disappears

Rubble stays for ever unless you say otherwise. Under **Small Rubble**, set **Piece Life** to a number of seconds, and the small loose
pieces leave after that while the big ones stay.

| Setting | What it does |
| --- | --- |
| Piece Life | After how many seconds. 0, the default: everything stays. |
| Piece Life Below | Only pieces lighter than this leave (50 kg). |
| Life From Rest | Count from when a piece comes to rest, not from when it comes loose. |
| Piece End | How they go: shrink away, sink into the ground, or be gone at once. Freeze: none leaves. |
| End Time | How long shrinking or sinking takes. |

- The small chunks that pieces crumble into always go too. A piece lighter than **Debris Below** is chunks from the start, so with a
  Piece Life Below that is lower than that only chunks leave. The sample tower has Debris Below at 150 kg.
- What lies on a piece that goes comes down.
- `Restore` brings everything back, and a script may change the settings in play: `house.piece_life = 10.0`.
- It is there for the look, or to keep a road clear. [It does not make a game faster](performance.md#one-computers-numbers).

### The same every time

The same blows give the same collapse, on one computer. On another, or after an update of the engine, the physics may round
differently. For a level that has to go the same way in every round, see
[the same collapse every time](tools.md#the-same-collapse-every-time).

## The Rupture menu and the scene check

The **Rupture** menu above the 3D view puts ready-made things in the scene: a sample building, tower, column and pane; every tool; and *Make what is
selected* turns your own meshes into a building, a breakable object or something that melts. Undo takes any of it back.

**Rupture Check**, a dock at the bottom of the editor, looks through the open scene for what will not break as it is meant to: a building baked
before its parts moved, a part that nothing holds up, a striker that is under no body. Click a line to select the node; **Fix** puts the simple
ones right. The same is said by the yellow triangles in the scene tree.

**Rupture Impact**, a tab beside the Inspector, says what a building will cost the game: see [what it costs](performance.md#ask-before-you-build).

## What it does not do

- It cannot be exported to the web: Godot does not export C# projects there yet.
- What comes loose is drawn merged when its material is an opaque StandardMaterial3D or ORMMaterial3D, vertex colours included. A part with a ShaderMaterial, or one
  that is transparent, is drawn piece by piece: fine for windows, not for walls. Rupture Check
  says how many parts of a building have a shader of your own.
- A recording does not show bending or glow, nor the cracks and dents of single objects, and backwards there is no dust.
- Heat does not go from one thing to another, and an animated character does not melt.
- The Unity version draws all its small debris with a shader of its own, and lets you give the dust a particle system. Here both are drawn
  Rupture's own way.
