# Getting started

Two short walks: an object that breaks, and a building that comes down. Each takes a few minutes in an
empty scene.

## Install

In the Package Manager choose **+ > Install package from git URL** and enter
`https://github.com/ianiterate/rupture-destruction.git?path=/unity`.

## An object that breaks

1. Make a ground: **GameObject > 3D Object > Plane**.
2. **GameObject > Rupture > Sample Column**. This is an ordinary mesh with a
   [Breakable Object](components/BreakableObject.md) on it. Any closed mesh of your own works the same way:
   select it and choose **Add Component > Rupture > Breakable Object**.
3. Select the column. The scene view shows the pieces it will break into. In the Inspector, change
   **Pieces**, and drag the orange handle to move where the cracks gather.
4. Make something to hit it with: a Sphere with a **Rigidbody** and a
   [Rupture Projectile](components/RuptureProjectile.md), placed a few metres away. Give the Rigidbody a
   mass of 60.
5. Throw it with a one-line script on the sphere, then press Play:

   ```csharp
   void Start() => GetComponent<Rigidbody>().linearVelocity = transform.forward * 120f;
   ```

![A column struck by a slug](images/column-held.jpg)

The column loses the pieces round the point struck and the rest stands. That is **Hold Together**, on by
default. Untick it and the whole column shatters at once.

To break it from code instead of with a body:

```csharp
breakable.Break(hit.point, shotVelocity);
```

## A building that comes down

1. **GameObject > Rupture > Sample Building** makes a small three-storey one, and **Sample Tower** a
   twelve-storey tower built for a collapse that reads well: many pieces no larger than a bay. For your own, put a
   [Breakable Building](components/BreakableBuilding.md) on the root object of a building made of separate
   mesh objects: walls, slabs, columns, panes. Scaled cubes are fine.
2. Select it. The scene view outlines each piece in its material's colour and shows the joints in green,
   the ground contact in orange and anything nothing holds up in red.
3. Press **Bake** in the Inspector. This takes about a second for the sample. A
   [Baked Building](components/BakedBuilding.md) is added, which is what plays.
4. Press Play. Hit it with the sphere from the first walk, or from code:

   ```csharp
   var building = FindAnyObjectByType<Rupture.Baked.BakedBuilding>();
   building.Collapse(1f, 3f, Rupture.Baked.CollapseOrder.BottomUp);
   ```

![The sample building collapsing](images/collapse.jpg)

### Let every column carry its own load

By default a storey stands or goes as a whole. Tick **Strain** on the Baked Building, under **Carrying its load**, and
the load is followed through every column, wall and floor instead:

- Take a column out and those beside it carry more. Whatever carries more than it can cracks, gives way after a moment
  and leaves its load to the next.
- **Safety** is how many times its own load each part can carry. A tower on few columns wants 1.3 to 1.6: at 1.3 four
  of its twenty ground floor columns bring it down after about three seconds, at 1.6 after about five.
- **Strain Time** is how long a part lasts under twice what it can carry. Longer gives more warning.
- **Uneven** is how much stronger or weaker alike parts are than each other, 0.08 by default. Set it to 0 in a puzzle, where
  the player has to work out which column goes. Give the slab on the columns a material that breaks in even pieces too
  (**Voxels**, or **Radial** without its randomness): in random lumps it leans harder on one column than on the next,
  the more so the fewer pieces it has.
- Cut a floor with **Voxels** (the most even), **Voronoi**, **Slabs**, **Splinters**, **Hexagon**, **Bricks**, **Radial** or
  **Thickness**: what stands on it then comes down into what stands right below. **Tets** does not suit a floor, for
  now and then a post under it is passed over.
- A building baked with an earlier version works as it is. Baked again, each joint knows which way its face looks, and
  the loads in its floors are more exact.
- Select the building: the Scene view colours each part, green while it carries no more than it was made for, yellow
  halfway from there to its limit, red at its limit or over. A whole building is green, whatever its **Safety**.
  **Preview loads** in the Inspector turns that off. It works before you press Play.
- **Take parts away**, also in the Inspector, lets you click a column in the Scene view and see at once what the others
  then carry, what falls and what gives way first. Nothing in the scene changes. Click it again to put it back.

### Let what falls break from large to small

By default a part that lands cracks right through at random angles, wherever a crack happens to run, and its underside is
crushed. Tick **Large To Small** on the Baked Building, under **Giving way and crumbling**, and it comes apart the way it was built:

- The falling block stays in one piece until it lands. What did not touch the ground stays together, and lands in its turn.
- What touched it comes off whole: floors drop flat, and on the outside a length of wall as wide as a room folds outwards. Only
  the walls and columns inside, which have nowhere to go, are crushed.
- Those parts break again when they land: a length of wall into single walls and columns, a wall or a floor into slabs, a slab
  into small pieces. The harder the landing, the more of these steps at once.
- A block that comes down on its side breaks open there, storey from storey and room from room.
- No storey stays standing on the rubble: its walls give way, the lowest storey first.
- What a ball, a saw or a blast hits goes straight to pieces, as always.
- A bake finds the storeys and rooms by itself: a storey is what stands on one floor with the floor above it, a room is
  what walls close off, and an open storey or a hall is divided into bays of about 5 m. The line under **Bake** says how
  many it found. A building baked by an earlier version has none, and breaks as if this were off until it is baked again:
  the scene check says so.
- The rubble is large: slabs and walls instead of crumbs. Those are real loose parts, up to the limit on how many may move,
  and they cost physics time: see
  [Performance](performance.md).

### Let the rubble break again

Rubble that has come to rest is merged into the ground: it costs next to nothing there, and nothing can break it any more. Tick
**Rubble Breaks** on the Baked Building, under **Settling**, and it can be broken as often as it is hit:

- Strike merged rubble and a heap of a few metres there is loose parts again, each where it lay. The rest stays merged.
- What the blow reaches breaks, a size smaller each time: a part goes into the pieces it was cut into, a piece into about four
  smaller ones, and one of those into crumbs. A blow that has not got the energy for that only pushes it.
- What lay on top of what is struck away falls, with the crumbs on it.
- Glass and steel are not cut smaller: glass goes to crumbs at once and steel stays as it is.
- What nobody strikes again is merged again after **Merge Settled After** seconds.
- Press **Bake** again after you tick it: the smaller pieces are cut there. Without them a loose piece goes straight to crumbs, and
  the scene check says so. The bake takes longer and its file is larger: see [Performance](performance.md).
- With a [Rupture World](components/RuptureWorld.md) the same blows end the same in every round. A recording shows it too.

Parts heavier than **Merge Below Mass** were never merged, and break with this on or off.

### Let one building knock over the next

Nothing to switch on: fell a tall building against its neighbour and it pushes the neighbour over, away from the blow,
and that one the next. It works with **Strain** on or off.

- A push turns every storey below the point of the blow over, the more the higher up it strikes. A storey tips when the
  middle of its load is pushed off what holds it up. With **Strain** on the columns on the far side carry more
  meanwhile, and those near the blow less.
- So a light or a slow blow, or one low down, does not fell a sound building, and one that is heavier or deeper than its
  neighbours stands where they go. Neighbours have to stand close enough to be struck near the top: about half their
  height apart.
- With **Strain** on, a push goes on through a whole row: the columns a building is turned over about give way together, and
  one that comes to rest leaning goes on pushing until one of the two gives way or both have come to rest. A few
  millimetres at the start do not change how far it gets.
- **Push Share**, under **Carrying its load**, is how much of the push counts. Lower than 1 makes buildings harder to knock over, higher easier. At 0
  only the weight of what falls against a building counts, on the side where it struck.
- For a push of your own (wind, a crane, a wave) call `Loaded(point, weight, push)`, with the push in newtons. For a blow,
  divide its momentum by the building's `BlowTime`. Like every load it counts for a second and a half.

### Let beams and bridge decks snap

With **Strain** on, tick **Bending** too. Every beam, floor and deck is then checked for how far it is bent between
what holds it up. Take the pier from under the middle of a concrete deck and it cracks and snaps; the same deck in
steel may hold. How much it takes follows from its material's tensile strength, its width and, most of all, its
thickness. **Bending Safety** is how many times the bending of the whole building every part can take at least.
What lies on a deck, such as a road, kerbs or parapets, weighs on it and breaks with it: it does not help to carry it.
Subscribe to `Snapped` for the sound of it. A part does not sag before it snaps.

A load of your own, such as a parked vehicle, counts for a second and a half after each call to `Loaded`.

## Next

- Open [the demos](demos.md) to see each feature working, with a short script to read for each.
- Add a [Rupture Dust](components/RuptureDust.md) to the scene for dust at every break.
- When something does not break as you expect, run **Window > Rupture > Scene Check** and see
  [Troubleshooting](Troubleshooting.md).
