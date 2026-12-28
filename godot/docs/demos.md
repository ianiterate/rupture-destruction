# The demos

Rupture's own project (the `godot` folder of the repository) has two kinds: the testing hall, one large demo with everything in it, and twenty-two small scenes
to read and copy from.

## The testing hall

![The first chapter of the testing hall](images/hall_break.jpg)

Open the project and press Play. It is a hall with a bay for each of thirteen chapters and a shooting range behind it: things to break, the tools to break them with, and **every
option of every node** in a panel at the right. Change an option while things fall, and see what it does.

| Chapter | Shows |
| --- | --- |
| Break | Single things: a column that takes three blows, a vase, crates, a sign that hangs, a mast that sways on its bones |
| Patterns | Twelve ways to cut a mesh, and a large slab for a pattern of your own |
| Glass | A shop front that falls, a laminated pane that stays in its frame, and bottles |
| Cut | A laser, a saw and a cutter with several shapes, on stone, concrete, timber and steel |
| Marks and dents | Bullet marks, cracks, and steel that dents and bends |
| Fire | A steel frame that sags under its load, and things that melt |
| Buildings | A brick house: strike it, blast it, or take away what carries it, and it breaks from large to small as it lands |
| Loads | The frame of a building in the colours of what each part carries |
| Blasts and wind | A charge and a wall that shields what is behind it, a wind and a twister |
| Fields | An earthquake that finds the building that sways at its rate, a shockwave from wherever you click, and a zone that holds what is loose in mid-air |
| Rubble | A tower, its dust and its falling parts, within the limits you set |
| Replay | A collapse, forwards and backwards, or at any moment you draw to |
| Playground | Every tool at once, and a dozer to drive |
| Shooting range | Walked through in the first person, with a rifle, a cannon and grenades: a stand each for concrete, brick, timber, glass and steel, and a house that comes down once enough of its walls is gone |

![Two rockets into the brick house](images/hall_house.jpg)

![Two columns taken away: what the others carry now](images/hall_loads.jpg)

![A slow earthquake: the high building goes, the low one stands](images/hall_quake.jpg)

![The shooting range: a grenade into the house, past the glass that was hit](images/hall_range.jpg)

**The options panel.** The buttons at its top are the things of the chapter and the tool in your hand. *In this chapter* holds the options the chapter is
about; the headings below it hold all the others, as the inspector has them. Point at an option to read what it does. A number can be typed: click it. What
you changed is orange, with an arrow that puts it back. **Copy as code** puts all that is not Rupture's default on the clipboard, as C# or GDScript.

| Key | |
| --- | --- |
| Left button | Use the tool |
| Right button, wheel | Turn the view, nearer and farther |
| W A S D | Move the view, or drive the dozer |
| 1 to 0, E | Take up a tool, and turn it over |
| Space, Q | Stand still; slow motion |
| T, R | Rewind; put everything back |
| Page up, Page down | The chapter before, the next |
| F, H | Back to where the chapter began; hide the panels |
| Esc | The menu: picture, sound and keys |

On the shooting range the first click takes hold of the mouse: it turns your head, the left button fires where you look, the right one looks closely, the
wheel changes guns, W A S D walk and Shift runs. Esc lets the mouse go, for the panels.

**How it is made.** Everything is in `showcase/`. A chapter is one short script in `showcase/chapters/` that says what stands in it, which tools it has and
which options come first; read `BreakChapter.cs` first. A tool is one script in `showcase/tools/`. The panel reads the options from the nodes themselves,
so an option that is added to Rupture is in it by itself. The buildings were baked beforehand (`showcase/chapters/baked/`).

**A program of its own.** With Godot's export templates installed (**Editor > Manage Export Templates**), choose **Project > Export**, the preset *Testing hall,
macOS* and **Export Project**. For another system add a preset and give it the same list under **Resources**, so that the tests and the small scenes stay out.
Look at what Godot prints: when the C# code does not build it still writes a program, one that does nothing.

## The small scenes

Open `demo/demos.tscn` and run it (F6): a list opens. Click a demo, or press the number of one of the first ten. In every demo **R** puts everything back
or loads the scene again, the **arrows** turn the camera, a **click** fires at the mouse, and **Esc** goes back to the list.

The scenes are in `demo/`, each with one short script, written to be read: those in `demo/scripts/`, and `HouseDemo.cs`, `CarParkDemo.cs` and
`ObjectsDemo.cs`. What the first share (the camera, the box with the keys, the slug) is in `demo/stage/DemoStage.cs`; there **H** hides the box, whose last
line is the time of a frame.

| Scene | Shows | Script |
| --- | --- | --- |
| `wrecking_ball` | A baked building, a crane with a ball, a gun, explosions, crates and glass | `RuptureDemo.cs` |
| `column` | Three columns: few large pieces, pieces that hold together, many small pieces | `BreakDemo.cs` |
| `glass` | Three panes: a web that holds, a web that falls, plain shards | `BreakDemo.cs` |
| `collapse` | A building brought down on command, in three orders, and put back | `CollapseDemo.cs` |
| `blade` | A blade run through three columns, and a slice from code | `BladeDemo.cs` |
| `bomb` | A charge with a reach, and a wall that shields what is behind it | `BombDemo.cs` |
| `replay` | A break recorded, rewound until everything is whole, and played again | `ReplayDemo.cs` |
| `carve` | Holes cut with a shape | `CarveDemo.cs` |
| `animated` | Two swaying masts broken while they move | `BreakDemo.cs` |
| `tower` | Twelve storeys: a wrecking ball, charges, a collapse on command | `TowerDemo.cs` |
| `patterns` | Twelve slabs of one size, each cut in another pattern | `BreakDemo.cs` |
| `forces` | Rubble blown along by a wind and drawn up by a twister | `ForcesDemo.cs` |
| `damage` | Blows that add up, pieces that break again, sink, shrink or freeze | `DamageDemo.cs` |
| `bridge` | A beam held up by foundation boxes, and a wall that breaks in its middle only | `BreakDemo.cs` |
| `activator` | Columns that break as a ball is carried past them | `ActivatorDemo.cs` |
| `dominoes` | Six towers in a row: one blow, and each knocks over the next | `DominoDemo.cs` |
| `shockwave` | A wave that runs through a street: glass only, or the walls too; and everything loose held in the air | `ShockwaveDemo.cs` |
| `earthquake` | A low, a middling and a tall building on ground that shakes | `QuakeDemo.cs` |
| `heat` | Steel that bows, sags and melts | `HeatDemo.cs` |
| `house` | A brick house, a ball, a flame, a charge and a replay | `HouseDemo.cs` |
| `carpark` | Columns taken away one by one, and what the others then carry, in colours | `CarParkDemo.cs` |
| `objects` | Columns, a vase, a pane, a crate, and a saw to run through them | `ObjectsDemo.cs` |

## Wrecking ball

![A ball swings into a building](images/wrecking_ball.jpg)

**1** lets the ball go, **2** or a click fires a slug, **3** is an explosion at the mouse, **4** puts everything back. The ball hangs on a joint and is an
ordinary RigidBody3D with a RuptureStriker under it.

## Column

![Three columns breaking](images/column.jpg)

**1** breaks all three from code, **2** puts them back. It is the same mesh three times, with other settings.

## Glass

![Three panes, struck](images/glass.jpg)

**1** breaks all three, **2** puts them back. The web has its middle where the pane is struck.

## Collapse

![A building coming down from the bottom](images/collapse.jpg)

**1** from the bottom up, **2** from the top down, **3** the weakest pieces first, **4** puts it back.

## Blade

![A blade through three columns](images/blade.jpg)

**1** runs the blade through, **2** slices what is under the mouse from code, **3** puts everything back. The blade is tilted, so that what it cuts off
slides away.

## Bomb

![A charge going off, and a wall that shields a column](images/bomb.jpg)

**1** sets off the charge, **2** is an explosion at the mouse, **3** puts everything back. The wall is on a layer the charge is shielded by.

## Replay

**1** starts recording and sets off the charge, **2** rewinds until everything is whole, **3** plays it forwards at half speed.

## Carve

![Two holes through a wall](images/carve.jpg)

**1** carves a hole at the mouse, **2** changes the shape, **3** puts everything back. What is left can be shot, or carved again.

## Animated

![A swaying mast bends as it breaks](images/animated.jpg)

**1** breaks both, **2** puts them back. The left mast breaks whole, each piece with the motion of its bone. The pieces of the right one stay on their
bones and go on swaying until they are struck off.

## Tower

![The tower comes down on its own foot](images/tower.jpg)

**1** or a click throws a ball of 60 tonnes, **2** brings it down from the bottom up, **3** from the top, **4** puts it back, **5** sets off two charges
inside. It is the sample tower of the Rupture menu: a concrete frame with wall panels and glass. Two settings give the collapse its look:
`debris_below` at 150 kg, so small pieces crumble instead of falling as bodies, and `safety` at 1.15, so it stands on little in hand.

## Patterns

![Twelve slabs, each cut another way](images/patterns.jpg)

**1** breaks them all, **2** puts them back. A name stands under each slab. Slices and Custom are cut where Marker3D nodes under the slab say.

## Wind and vortex

![Rubble drawn into a twister](images/forces.jpg)

**1** breaks four columns, **2** switches the wind, **3** the twister, **4** puts everything back. Both move only what is loose, so nothing happens until
the columns are broken.

## Damage

![Five columns after the third blow](images/damage.jpg)

**1** deals every column a third of what breaks it, with `ApplyDamage`: they stand through two blows and break at the third. **2** puts them back. The
pieces of the second can break again; those of the last three sink, shrink and freeze two seconds after they lie still.

## Bridge

![A beam on two foundations, and a wall with a break region](images/bridge.jpg)

**1** breaks both, **2** puts them back. A foundation box at each end holds the beam: what is shot loose from both ends falls. The wall has a break
region, so only its middle is cut into small pieces: one shot knocks it out, and both sides stay whole.

## Activator

![Columns breaking along a path](images/activator.jpg)

**1** carries a RuptureTouch along the row, **2** puts the columns back. Nothing strikes them. It is how an animation or a creature brings things down along
a path.

## Dominoes

![A row of towers falling against each other](images/dominoes.jpg)

**1** strikes the first tower with a ball, **2** does the same with `push_share` at 0, **3** puts them back. With it at 0 a falling tower only weighs on the
next one, and only the first falls. The scene has one tower; the script stands five copies beside it, which share its baked file.

## Shockwave

![A wave running through a street](images/shockwave.jpg)

**1** sends a light wave through the street, which breaks the glass, **2** a strong one, which takes the brick walls too, **3** holds everything loose in
the air and lets it go again, **4** puts everything back. Both waves are one RuptureZone with another `damage`. It breaks parts and no more: what comes
down after it does so because nothing carries it.

## Earthquake

![A tall building coming down in an earthquake](images/earthquake.jpg)

**1** is a slow earthquake, **2** a quick one, **3** a strong one, **4** puts everything back. The slow one brings down the tall building and the quick one
the low one, because every building answers at its own rate. The camera shakes by `RuptureZone.ShakingAt`.

## Heat

![Steel over a fire](images/heat.jpg)

**1** lights a fire under the steel frame, **2** heats the beam, the bracket, the column and the ball, **3** puts all fires out, **4** puts everything back,
and the mouse button held down is a hot laser. The frame bows and leaves its load to the columns beside it until they give way. Put the fire out in time
and it stands, bent. The burner stands on one side of the column, so that side melts first and it topples towards it.

## House

![A brick house with its ground floor breaking](images/house.jpg)

Left mouse throws a ball, the right one held is a flame, **B** is a blast where you point, **C** cuts the columns of the ground floor, **T** plays back
what happened and **G** runs it backwards. **L** puts the house back and switches [from large to small](manual.md#from-large-to-small) on or off.

## Car park

Click a part to take it away; **L** switches the colours of what each part carries. Take away one column at a time and see its neighbours go from green
to red.

## Objects

![A saw through two columns](images/objects.jpg)

Left mouse fires, **S** runs the saw through, **B** breaks them all.

## In an exported game

They run there as they do in the editor. The buildings are baked and their files are with the scenes. In a project of your own bake each building once
and save the scene: an export bakes nothing, and names the buildings that are not baked.

[Back to the manual](manual.md)
