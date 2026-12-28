# The demos

Rupture comes with two samples: the testing hall, one large demo with everything in it, and small scenes to read and copy from.

## The testing hall

![The first chapter of the testing hall](images/hall_break.jpg)

One large demo with everything in it: a hall with a bay for each of thirteen chapters and a shooting range behind it. Things to break, the tools to break
them with, and **every option of every component** in a panel at the right. Change an option while things fall, and see what it does.

1. In the Package Manager select Rupture, open **Samples** and import **Testing Hall**. It is then in `Assets/Samples/Rupture/<version>/Testing Hall`.
2. A window says what the hall needs of your project: the Universal Render Pipeline and the Input System, and four settings. **Set all of it up** adds what
   is missing. Your own render pipeline asset and quality levels stay as they are: the hall brings its own, and takes them back out when you stop.
   (Later the window is under **Window > Rupture > Testing Hall > Set Up**.)
3. Open `Showcase.unity` and press Play.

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
| Blasts and wind | A bomb and a wall that shields what is behind it, a wind and a vortex |
| Fields | An earthquake that finds the building that sways at its rate, a shockwave from wherever you click, and a field that holds what is loose in mid-air |
| Rubble | A tower, its dust and its falling parts, within the limits you set |
| Replay | A collapse, forwards and backwards, or at any moment you draw to |
| Playground | Every tool at once, and a dozer to drive |
| Shooting range | Walked through in the first person, with a rifle, a cannon and grenades: a stand each for concrete, brick, timber, glass and steel, and a house that comes down once enough of its walls is gone |

![Two rockets into the brick house](images/hall_house.jpg)

![Two columns taken away: what the others carry now](images/hall_loads.jpg)

![A slow earthquake: the high building goes, the low one stands](images/hall_quake.jpg)

![The shooting range: a grenade into the timber stand](images/hall_range.jpg)

**The options panel.** The buttons at its top are the things of the chapter and the tool in your hand. *In this chapter* holds the options the chapter is
about; the headings below it hold all the others, as the Inspector has them. Point at an option to read what it does. A number can be typed: click it. What
you changed is orange, with an arrow that puts it back. **Copy as code** puts all that is not Rupture's default on the clipboard, as C#.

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

**Picture.** *High* has light that bounces (Surface Cache Global Illumination, from Unity 6.7 on, on a graphics card with compute shaders) and a floor that
mirrors the hall; *Medium* does without the light that bounces, *Low* without the mirror too and with simpler shadows. It is in the menu.

**How it is made.** A chapter is one short script in `Chapters/` that says what stands in it, which tools it has and which options come first; read
`BreakChapter.cs` first. A tool is one script in `Tools/`. The panel reads the options from the components themselves, so an option that is added to Rupture
is in it by itself. The buildings were baked beforehand (`Art/Buildings/`); **Window > Rupture > Testing Hall > Bake Its Buildings** makes them again.

**A program of its own.** Put `Showcase.unity` first in the scene list of **File > Build Profiles** and build: all it needs goes with it. It plays on a web page too, with WebGPU as the graphics API: there it has no bounced light,
because Unity has none on the web, and starts at the Medium picture.

## The small scenes

In the Package Manager select Rupture, open **Samples** and import **Demo**. The scenes are then in
`Assets/Samples/Rupture/<version>/Demo`. Their materials are fitted to your render pipeline as they are
imported (see [Render pipelines](render-pipelines.md)).

Open `Rupture Demos` and press Play: it lists every scene, and a click opens one. The first ten have a number key too.

![The list of demos](images/menu.jpg)

Every scene shows its keys on screen. In all of them **R** loads the scene again, the **arrow keys** turn
the camera, a **click** fires a heavy slug at the mouse, **Esc** goes back to the list and **H** hides the
key box for a clean picture or recording. The last line of the box is the time a frame takes.

Each scene has one short script, named below. They are written to be read: each is the few calls that
scene is about. `DemoStage.cs` holds what they share (the camera, the key box, the slug).

| Scene | Shows | Script |
| --- | --- | --- |
| `Rupture Demos` | The list that opens the others. | `DemoMenu.cs` |
| `Rupture Demo` | A baked building, a crane with a wrecking ball, a gun, explosions, crates and glass. | `RuptureDemo.cs` |
| `Scenes/1 Column` | Three columns: few large pieces, pieces that hold together, many small pieces. | `BreakDemo.cs` |
| `Scenes/2 Glass` | Three panes: a web that holds, a web that falls, plain shards. | `BreakDemo.cs` |
| `Scenes/3 Collapse` | A building brought down on command, in three orders, and put back. | `CollapseDemo.cs` |
| `Scenes/4 Blade` | A blade run through three columns, and a slice from code at the mouse. | `BladeDemo.cs` |
| `Scenes/5 Bomb` | A bomb with a reach, and a wall that shields what is behind it. | `BombDemo.cs` |
| `Scenes/6 Replay` | A break recorded, rewound until everything is whole, and played again. | `ReplayDemo.cs` |
| `Scenes/7 Carve` | Holes cut with a shape: a cylinder and a box through a wall and a column. | `CarveDemo.cs` |
| `Scenes/8 Animated` | Two swaying skinned meshes broken while they move. | `BreakDemo.cs`, `DemoSway.cs` |
| `Scenes/9 Tower` | A twelve-storey tower of 4,795 pieces: a wrecking ball through it, and a collapse on command. | `TowerDemo.cs` |
| `Scenes/10 Patterns` | Twelve slabs of the same size, each cut in another pattern. | `BreakDemo.cs` |
| `Scenes/11 Wind and vortex` | Rubble blown along by a wind and drawn up by a vortex. | `ForcesDemo.cs` |
| `Scenes/12 Damage` | Blows that add up, pieces that break again, pieces that sink, shrink or freeze. | `DamageDemo.cs` |
| `Scenes/13 Bridge` | A beam held up by foundation boxes, and a wall that breaks in its middle only. | `BreakDemo.cs` |
| `Scenes/14 Activator` | Columns that break as an activator is carried past them. | `ActivatorDemo.cs` |
| `Scenes/15 Dominoes` | A row of six towers: one blow, and each knocks over the next. | `DominoDemo.cs` |
| `Scenes/16 Heat` | A fire under a steel frame, a beam that sags under a weight, a bracket, a column whose foot is melted away until it topples, and a ball that a torch melts from one side. | `HeatDemo.cs` |
| `Scenes/17 Shockwave` | A wave through a street: a light one takes the glass, a strong one the walls, and a second field holds it all in the air. | `ShockwaveDemo.cs` |
| `Scenes/18 Earthquake` | A low, a middling and a tall building on ground that shakes: each answers at its own rate. | `QuakeDemo.cs` |
| `Range/Shooting range` | You walk round and shoot: a stand each for concrete, brick, timber, glass and steel, a small house, and three guns. | `ShootingDemo.cs`, `DemoGun.cs` |

## 1 Column

![Three columns breaking](images/column.jpg)

Keys: click to fire, **1** breaks all three from code, **2** puts them back. The three columns are the same
mesh with different settings on their [Breakable Object](components/BreakableObject.md).

## 2 Glass

![Three panes struck by slugs](images/glass.jpg)

Keys: click to fire, **1** breaks all three, **2** puts them back. The panes use the Radial pattern, which
centres its web where the pane is struck, and Voronoi for the shards.

## 3 Collapse

![The building coming down](images/collapse.jpg)

Keys: **1** bottom up, **2** top down, **3** weakest pieces first, **4** puts it back. The building is baked
the first time you press Play in the scene.

## 4 Blade

![Columns cut by the blade](images/blade.jpg)

Keys: **1** runs the blade through, **2** slices what is under the mouse from code, **3** puts everything
back. The blade is tilted so that what it cuts off slides away.

## 5 Bomb

![The bomb going off](images/bomb.jpg)

Keys: **1** sets off the bomb, **2** makes an explosion at the mouse, **3** puts everything back. The wall is
on a layer the bomb is shielded by, so the column behind it stays whole.

## 6 Replay

![Rubble flying back together](images/replay.jpg)

Keys: **1** starts recording and sets off the bomb, **2** rewinds until everything is whole again, **3**
plays the break forwards at half speed.

## 7 Carve

![Two holes carved through a wall](images/carve.jpg)

Keys: **1** carves a hole at the mouse, **2** changes the shape between a cylinder and a box, **3** puts
everything back. What is left can be shot, as the wall here, or carved again.

## 8 Animated

![Two masts broken while they sway](images/animated.jpg)

Keys: click to fire, **1** breaks both, **2** puts them back. Both masts are skinned meshes swayed by their
bones (`DemoSway.cs` stands in for an animation). The left one breaks whole, each piece thrown with its
bone's motion; the pieces of the right one stay on its bones and go on swaying until struck off, and what a
blow cuts off from the foot of the mast falls.

## 9 Tower

![The tower coming down from the top](images/tower.jpg)

Keys: **1** throws a wrecking ball at the mouse, **2** brings the tower down from the bottom up, **3** from
the top, **4** puts it back, **5** sets off two demolition charges inside it. The 60 tonne ball goes right
through and takes out a band of columns: the storeys under it are crushed, what stood above comes down as a
whole, breaks where it lands and ends as rubble. The charges take out the storeys round them, so what stood
above falls at once. The tower is the sample tower (`SampleTower.Create(position)`, or **GameObject >
Rupture > Sample Tower**): a concrete frame of columns and floor plates with a wall panel and a pane of
glass in every bay, baked the first time the scene is opened in about eight seconds. Two settings on its
Baked Building give the collapse its look: **Debris Below** at 150 kg, so small pieces crumble to rubble
instead of falling as bodies, and **Safety** at 1.15, so it stands on little in hand, as a tower on a few
columns does.

## 10 Patterns

![Twelve patterns on the same slab](images/patterns.jpg)

Keys: **1** breaks them all, **2** puts them back. Twelve slabs of one size, each with **Own Style** on and
another **Pattern**: Voronoi, Splinters, Slabs, Radial, Bricks, Hexagon, Voxels, Tets, Thickness, Slice,
Slices and Custom. The last two are cut where you say: Slices along the planes in its **Slices** list,
Custom round the points in its **Points** list. A name stands under each slab (`DemoLabel.cs`).

## 11 Wind and vortex

![Rubble in a vortex](images/vortex.jpg)

Keys: **1** breaks four columns, **2** switches a [Rupture Wind](components/RuptureWind.md), **3** a
[Rupture Vortex](components/RuptureVortex.md), **4** puts everything back. Both move only what is loose, so
nothing happens until the columns are broken. The key box counts the bodies each is moving.

## 12 Damage

![Columns after three blows](images/damage.jpg)

Keys: **1** deals every column a blow of a third of what breaks it, with `ApplyDamage`; **2** puts them
back. All five have **Damage Adds Up** on, so they stand through two blows and break at the third; the key
box shows the damage so far. The second column breaks into ten pieces with **Break Again** at 2: fire a slug
at a piece and it breaks once more. The last three have a **Piece Life** of two seconds counted from rest,
and a **Piece End** each: Sink, Shrink and Freeze.

## 13 Bridge

![A beam on two foundations, and a wall with a break region](images/bridge.jpg)

Keys: click to fire, **1** breaks both, **2** puts them back. The beam holds together, and a
[Rupture Foundation](components/RuptureFoundation.md) box at each end fixes the pieces inside it: shoot
through the beam twice and what is cut off from both ends falls, while the ends stay. The wall has
**Use Break Region** on with a box round its middle, so only the middle is cut into small pieces: one shot
knocks it out, what stood on it comes down in one block, and both sides stay whole.

## 14 Activator

![Columns breaking as the activator passes](images/activator.jpg)

Keys: **1** carries a [Rupture Activator](components/RuptureActivator.md) along a row of columns, **2** puts
them back. Nothing strikes the columns: each breaks as the activator's ball reaches it. It is how an
animation, a creature or a scripted event brings things down along a path.

## 15 Dominoes

![Towers in a row falling against each other](images/dominoes.jpg)

Keys: **1** sends a wrecking ball against the first tower, **2** does the same with **Push Share** at 0, **3**
puts them back. The first tower goes over against the second, which pushes the third, until the whole row is
down after about eight seconds. With **Push Share** at 0 a falling tower only weighs on the next one, and only
the first falls. The ball's own push is given by the script, in one call: `Loaded(point, 0, push)`, with its
momentum over the tower's `BlowTime` as the push. The scene holds one tower, seven storeys of the sample tower
one bay wide (`SampleTower.Create(position, 7, 1, 1)`), and the script stands five copies beside it, which share
its shapes. **Topple Landing** and **Crush Above** on it are at their defaults (10 and 5), so a tower that goes
over stays in one piece until it lands.

## 16 Heat

![A steel frame bowing over a fire](images/heat.jpg)

Keys: **1** lights a fire under the steel frame, **2** heats the beam, the bracket, the column and the ball, **3** puts
all fires out, **4** puts everything back, and the mouse button held down is a hot laser. The frame's columns glow and
bow, those beside them take over their load, and after about seven seconds the first gives way. Put the fire out in time and
it stands, bent. The laser is one call each physics step: `RuptureHeat.At(point, radius, temperature, seconds)`.

![A steel column whose foot melts and runs into a pool](images/melt.jpg)

The burner stands on one side of the column, so that side melts first: it runs down, pools, and after about nine seconds
the column has lost its foot and topples towards the burner. The torch does the same to the ball. Put the fires out and
the pools get a dark crust and set. A heater round all of a thing melts it down where it stands instead.

## 17 Shockwave

![A shockwave going down a street](images/shockwave.jpg)

Keys: **1** sends a light wave down the street, **2** a strong one, **3** holds everything loose in the air and lets it go
again, **4** puts everything back. It is one [Rupture Field](components/RuptureField.md) with a different **Damage** each time: 20 kJ
for each cubic metre breaks glass, 160 brick too. The floors come down because nothing holds them up any more.
Select the field before Play and turn on **Preview field** to run the wave with a slider.

## 18 Earthquake

![A tall building giving way in an earthquake](images/earthquake.jpg)

Keys: **1** a slow earthquake, which brings down the tall building, **2** a quick one, which brings down the low one, **3** a
strong one, which brings down all three, **4** puts everything back. The buildings have **Strain** on, so their own loads decide what gives way first. The
camera shakes with the ground: `RuptureField.ShakingAt(point)` says how that goes.

## Shooting range

![Concrete shot through by a rifle](images/range.jpg)

Keys: **WASD** walks, **Shift** runs, **Space** jumps, the mouse looks round, the mouse button fires, **1** is a rifle, **2** a cannon, **3** a
grenade launcher and **4** puts everything back. Every stand shows what its material does: concrete chips, cracks in a web
and breaks into lumps, brick crumbles along its mortar, timber splinters along its grain, a pane loses the part that was shot out
and hangs cracked in its frame, and steel does not break: the plate takes holes and dents, the column bends where the cannon hits
it and goes over in one piece. The house behind them is
baked, with **Strain**, **Bending** and **Large To Small** on and a **Safety** of 1.5: shoot enough of its posts and walls away on one side and the house comes down.

The guns are `DemoGun.cs`: a round is a sphere with a mass and a speed and a [Rupture Projectile](components/RuptureProjectile.md),
nothing more. A grenade is one call where it lands: `RuptureBlast.At(point, energy)`. The panes stay in their frame by
four [Rupture Foundation](components/RuptureFoundation.md) boxes along the edge, and **Toughness** says how much of a pane one
round takes out. The plate, the drums and the column are each a [Dentable Object](components/DentableObject.md). That changes what
is drawn, not what it collides as, so the column has `DemoBentCollider.cs` too, which gives its collider the bent shape: it comes
to lie on its bend. **Show Keys** and **Show Cross** on the object `Shooting demo` leave nothing on screen but the scene.

## A build of the demos

The scenes run in a build as they do in the Editor. Two things to do first:

1. **Bake the buildings.** `Rupture Demo`, `3 Collapse`, `9 Tower`, `15 Dominoes`, `16 Heat`, `17 Shockwave`, `18 Earthquake` and `Shooting range` hold a building. In the Editor each
   is baked for you as its scene opens or Play starts; a build bakes nothing. Open each of the eight once,
   save it, and the baked asset goes into the build with it. A build that takes in a building that is not
   baked says so in the Console.
2. **List the scenes.** In **File > Build Profiles**, put `Rupture Demos` first in the scene list and the
   other scenes after it. The list and **Esc** then work as in the Editor.

Measured in a macOS build on an Apple M5 Pro at 1280 x 720 with VSync off, over the five seconds after the
scene's first key:

| Scene | Bodies moving | A frame, on average | The worst frame |
| --- | --- | --- | --- |
| `Rupture Demo` (the wrecking ball) | 25 | 2.2 ms | 6 ms |
| `1 Column` (all three broken at once) | 441 | 1.4 ms | 80 ms |
| `2 Glass` (all three broken at once) | 318 | 0.4 ms | 10 ms |
| `3 Collapse` | 73 | 2.7 ms | 7 ms |
| `4 Blade` | 4 | 0.5 ms | 3 ms |
| `5 Bomb` | 450 | 0.7 ms | 57 ms |
| `6 Replay` | 429 | 0.6 ms | 41 ms |
| `7 Carve` (two holes) | 2 | 0.4 ms | 33 ms |
| `8 Animated` | 103 | 0.5 ms | 10 ms |
| `17 Shockwave` (the strong one, key 2) | 1200 | 3.1 ms | 20 ms |
| `18 Earthquake` (the slow one, key 1) | 169 | 0.8 ms | 16 ms |

The worst frame is the one in which objects break: three columns broken from code in the same frame make
some 440 bodies at once. [Rupture Manager](components/RuptureManager.md)'s Break Budget spreads such a
frame over several.

## Checked

Each scene is played by a test that presses its keys and checks the result: every column and pane breaks
and is restored, the building falls below 30% standing and returns to 100%, the blade makes its cuts, the
shielded column survives the bomb, the rewind leaves nothing broken, a ray passes through a carved hole,
pieces on a swaying mast move with it, a wrecking ball leaves the tower standing and the collapse brings it
below 20%, and the list opens a scene and comes back. The test passes under the Built-in, Universal and
High Definition pipelines in Unity 6.7.

`17 Shockwave` and `18 Earthquake` were played in a macOS build under the Universal pipeline: the strong
shockwave brings down all six buildings, and the slow earthquake brings down the tall one and leaves the
two others at 100%.
