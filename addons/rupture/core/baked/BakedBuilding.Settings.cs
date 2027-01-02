// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Baked
{
    // The settings, all in this file: Unity saves and shows a component's settings in the order it finds them, and that order is only
    // certain within one file.
    public partial class BakedBuilding
    {
        /// <summary>With Strain: beams, floors and bridge decks (anything at least four times as long as it is thick) are bent by what lies on them, and snap where they are bent more than they can bear. How much that is follows from how thick they are and what they are made of: steel and timber bear far more than concrete. Off: they only fall when what they stand on is gone.</summary>
        [Tooltip("With Strain: beams, floors and bridge decks (anything at least four times as long as it is thick) are bent by what lies on them, and snap where they are bent more than they can bear. How much that is follows from how thick they are and what they are made of: steel and timber bear far more than concrete. Off: they only fall when what they stand on is gone.")]
        public bool bending;
        /// <summary>With Bending: how many times the bending in the whole building, or what its material bears by itself if that is more, a beam or floor takes before it snaps. Lower: spans snap sooner after they lose a support.</summary>
        [Range(1.1f, 20f), Tooltip("With Bending: how many times the bending in the whole building, or what its material bears by itself if that is more, a beam or floor takes before it snaps. Lower: spans snap sooner after they lose a support.")]
        public float bendingSafety = 2f;

        /// <summary>A loose piece under a big part that comes to rest carries at most this many times its own weight; what still stands there carries what its storey was built for (see <see cref="safety"/>). What carries more is crushed, and the part falls on. Lying within half a metre of the ground, it is ground. 0: anything carries any weight.</summary>
        [Min(0f), Tooltip("A loose piece under a big part that comes to rest carries at most this many times its own weight; what still stands there carries what its storey was built for (see Safety). What carries more is crushed, and the part falls on. Lying within half a metre of the ground, it is ground. 0: anything carries any weight.")]
        public float rubbleCarries = 10f;

        /// <summary>Once less than this share of the building still stands, the rest is brought down by itself (see <see cref="Collapse"/>). 0: never.</summary>
        [Header("Collapse")]
        [Range(0f, 1f), Tooltip("Once less than this share of the building still stands, the rest is brought down by itself. 0: never.")]
        public float collapseBelow = 0f;
        /// <summary>How long that collapse takes, seconds.</summary>
        [Min(0f), Tooltip("How long that collapse takes, seconds.")]
        public float collapseTime = 3f;
        /// <summary>Which pieces give way first in that collapse.</summary>
        [Tooltip("Which pieces give way first in that collapse.")]
        public CollapseOrder collapseOrder = CollapseOrder.BottomUp;

        /// <summary>How long a storey that cannot carry its load takes to give way, seconds: from the side it was hurt on to the far one. The underside of a part that lands goes in the same way, from where it struck, in half this time. 0: the whole storey in one instant.</summary>
        [Min(0f), Tooltip("How long a storey that cannot carry its load takes to give way, seconds: from the side it was hurt on to the far one. The underside of a part that lands goes in the same way, from where it struck, in half this time. 0: the whole storey in one instant.")]
        public float giveWayTime = 0.5f;
        /// <summary>How much of the storeys just above and below goes with one that gives way: most on the side it was hurt, next to nothing on the far side, so the break is a ragged wedge and not a level cut one storey high. 0: only the storey itself.</summary>
        [Range(0f, 1f), Tooltip("How much of the storeys just above and below goes with one that gives way: most on the side it was hurt, next to nothing on the far side, so the break is a ragged wedge and not a level cut one storey high. 0: only the storey itself.")]
        public float raggedBreak = 0.6f;

        /// <summary>A falling part bigger than this (m, its radius) cracks into a few parts when it lands; smaller ones only chip.</summary>
        [Tooltip("A falling part bigger than this (m, its radius) cracks into a few parts when it lands; smaller ones only chip.")]
        public float splitAbove = 1.5f;
        /// <summary>A falling part breaks in the order it was built in, from large to small. It stays whole until it lands; what touches the ground then comes off as whole floors and lengths of outside wall one room wide, those break into single walls and slabs, and those into small pieces, more steps at once the harder it lands. What did not touch the ground lands in its turn, and no storey stays standing on the rubble. What a ball, a saw or a blast hits still goes straight to pieces. Makes more and larger loose parts. Only for a building baked with its storeys and rooms: bake an older one again. Off: a part cracks right through at random angles, and its underside is crushed.</summary>
        [Tooltip("A falling part breaks in the order it was built in, from large to small. It stays whole until it lands; what touches the ground then comes off as whole floors and lengths of outside wall one room wide, those break into single walls and slabs, and those into small pieces, more steps at once the harder it lands. What did not touch the ground lands in its turn, and no storey stays standing on the rubble. What a ball, a saw or a blast hits still goes straight to pieces. Makes more and larger loose parts. Only for a building baked with its storeys and rooms: bake an older one again. Off: a part cracks right through at random angles, and its underside is crushed.")]
        public bool largeToSmall;
        /// <summary>What is made of brick (a Masonry material) stands only on what is under it, or leans out a little from what is beside it: none hangs from what is above a hole. Arches, and the bricks over a window, stay as they were built until what they lean on is gone. Concrete, steel and timber are as they were, and so are floors and lintels, whatever they are made of. More comes down, so a collapse costs more. On for a new building, off for one you had already and for one that a script makes. Off: brick stays while it touches anything that stands.</summary>
        [Tooltip("What is made of brick (a Masonry material) stands only on what is under it, or leans out a little from what is beside it: none hangs from what is above a hole. Arches, and the bricks over a window, stay as they were built until what they lean on is gone. Concrete, steel and timber are as they were, and so are floors and lintels, whatever they are made of. More comes down, so a collapse costs more. On for a new building, off for one you had already and for one that a script makes. Off: brick stays while it touches anything that stands.")]
        public bool looseBricksFall;
        /// <summary>With Loose Bricks Fall: how far brickwork may stick out over nothing, m, from the middle of the last piece that rests on something. More leaves more standing round a hole.</summary>
        [Min(0f), Tooltip("With Loose Bricks Fall: how far brickwork may stick out over nothing, m, from the middle of the last piece that rests on something. More leaves more standing round a hole.")]
        public float bricksStickOut = 0.25f;

        /// <summary>A falling part larger than this (m, radius) has its bottom crushed where it lands instead of landing whole. (A single panel or slab cracks instead.)</summary>
        [Tooltip("A falling part larger than this (m, radius) has its bottom crushed where it lands instead of landing whole. (A single panel or slab cracks instead.)")]
        public float crushAbove = 5f;
        /// <summary>How deep the bottom of a landing part is crushed, m per m/s of landing speed.</summary>
        [Tooltip("How deep the bottom of a landing part is crushed, m per m/s of landing speed.")]
        public float crushDepth = 0.35f;
        /// <summary>How far from the blow the upright cracks reach in a large part that lands on its foot (a tower or a block of storeys that lost its ground floor), m. Two storeys is about right: its foot breaks up and the rest stays one part, to go over or to land in turn, and it only comes apart along its height when it lies on the ground. 0: over its whole height, so that it comes down in upright slices.</summary>
        [Min(0f), Tooltip("How far from the blow the upright cracks reach in a large part that lands on its foot (a tower or a block of storeys that lost its ground floor), m. Two storeys is about right: its foot breaks up and the rest stays one part, to go over or to land in turn, and it only comes apart along its height when it lies on the ground. 0: over its whole height, so that it comes down in upright slices.")]
        public float landingCrackReach;
        /// <summary>How far from a blow the glass of a falling part shatters, m per m/s of the blow.</summary>
        [Tooltip("How far from a blow the glass of a falling part shatters, m per m/s of the blow.")]
        public float shatterReach = 1.2f;
        /// <summary>In the crushed bottom of a landing part, pieces lighter than this (kg) are ground to visual debris: they would only be squeezed out from under it.</summary>
        [Tooltip("In the crushed bottom of a landing part, pieces lighter than this (kg) are ground to visual debris: they would only be squeezed out from under it.")]
        public float crushedBelow = 500f;
        /// <summary>When more pieces than this come loose in one break (a crushed storey), each goes on as one or two lumps of visual debris instead of several...</summary>
        [Tooltip("When more pieces than this come loose in one break (a crushed storey), each goes on as one or two lumps of visual debris instead of several...")]
        public int debrisPerBreak = 160;
        /// <summary>...and past this many, every so-many-th piece is left out (the debris ring holds only so much).</summary>
        [Tooltip("...and past this many, every so-many-th piece is left out (the debris ring holds only so much).")]
        public int debrisMost = 2500;
        /// <summary>...and at most this many of them get a body.</summary>
        [Tooltip("...and at most this many of them get a body.")]
        public int bodiesPerBreak = 48;
        /// <summary>A loose part of several elements that comes to rest standing taller than this (m) comes down when nothing holds it firmly: it stands or leans there, thin for its height, or its middle hangs over the edge of what it rests on. It gives way where it carries most, and its parts after it. A part that lies firmly stays, however thick it is.</summary>
        [Tooltip("A loose part of several elements that comes to rest standing taller than this (m) comes down when nothing holds it firmly: it stands or leans there, thin for its height, or its middle hangs over the edge of what it rests on. It gives way where it carries most, and its parts after it. A part that lies firmly stays, however thick it is.")]
        public float proppedAbove = 3f;
        /// <summary>A part that cannot stay as it came to rest (see Propped Above) comes apart into all its elements at once, though nothing strikes it, instead of giving way in one place after another.</summary>
        [Tooltip("A part that cannot stay as it came to rest (see Propped Above) comes apart into all its elements at once, though nothing strikes it, instead of giving way in one place after another.")]
        public bool burstAtRest;
        /// <summary>A falling part larger than this (m, radius) trails rubble from its broken underside.</summary>
        [Tooltip("A falling part larger than this (m, radius) trails rubble from its broken underside.")]
        public float shedAbove = 3f;
        /// <summary>Handfuls of rubble a falling part sheds per second (0: none)...</summary>
        [Tooltip("Handfuls of rubble a falling part sheds per second (0: none)...")]
        public float shedRate = 8f;
        /// <summary>...for this long after it comes loose, s.</summary>
        [Tooltip("...for this long after it comes loose, s.")]
        public float shedFor = 2.5f;
        /// <summary>A falling part longer than this (m, radius) snaps across when it turns fast enough as it falls (0: never).</summary>
        [Tooltip("A falling part longer than this (m, radius) snaps across when it turns fast enough as it falls (0: never).")]
        public float snapAbove = 0f;   // off: a building does not come apart in the air, it breaks where it lands
        /// <summary>How fast its ends must be swinging round, m/s, for it to snap.</summary>
        [Tooltip("How fast its ends must be swinging round, m/s, for it to snap.")]
        public float snapTipSpeed = 12f;
        /// <summary>A falling part leaning further than this off upright (degrees) is going over while it turns about the foot it stood on: it is not crushed or cracked there on the way...</summary>
        [Tooltip("A falling part leaning further than this off upright (degrees) is going over while it turns about the foot it stood on: it is not crushed or cracked there on the way...")]
        public float toppleTilt = 8f;
        /// <summary>...or turning faster than this (rad/s): it has started to go over, however little it leans yet...</summary>
        [Tooltip("...or turning faster than this (rad/s): it has started to go over, however little it leans yet...")]
        public float toppleTurn = 0.1f;
        /// <summary>...unless it strikes harder than this (m/s): then it has landed.</summary>
        [Tooltip("...unless it strikes harder than this (m/s): then it has landed.")]
        public float toppleLanding = 10f;
        /// <summary>Seconds between snaps of one part.</summary>
        [Tooltip("Seconds between snaps of one part.")]
        public float snapEvery = 1.2f;
        /// <summary>Rubble that has lain frozen this long (s) is merged into the scene's rubble field: one mesh and one collider per ground cell, and its bodies are free again. 0: never.</summary>
        [Tooltip("Rubble that has lain frozen this long (s) is merged into the scene's rubble field: one mesh and one collider per ground cell, and its bodies are free again. 0: never.")]
        public float mergeSettledAfter = 1.5f;
        /// <summary>Settled parts in one ground cell before they are merged as a batch (fewer wait a few seconds, then go anyway).</summary>
        [Tooltip("Settled parts in one ground cell before they are merged as a batch (fewer wait a few seconds, then go anyway).")]
        public int mergeBatch = 12;
        /// <summary>Only settled parts lighter than this (kg) are merged; heavier ones stay bodies, which a hard enough knock sets moving again.</summary>
        [Tooltip("Only settled parts lighter than this (kg) are merged; heavier ones stay bodies, which a hard enough knock sets moving again.")]
        public float mergeBelowMass = 1500f;
        /// <summary>Rubble breaks again, as often as it is hit: merged rubble is loose parts again where something strikes it, and what lies on what is struck away falls. A loose piece that is struck breaks into a few smaller ones, and those into crumbs (for the smaller ones the building has to be baked with this on). Off: merged rubble stays as it lies for good, and a loose piece is only pushed.</summary>
        [Tooltip("Rubble breaks again, as often as it is hit: merged rubble is loose parts again where something strikes it, and what lies on what is struck away falls. A loose piece that is struck breaks into a few smaller ones, and those into crumbs (for the smaller ones the building has to be baked with this on). Off: merged rubble stays as it lies for good, and a loose piece is only pushed.")]
        public bool rubbleBreaks;
        /// <summary>Landings broken up per physics step; the rest wait their turn (the blow of a weapon never waits).</summary>
        [Tooltip("Landings broken up per physics step; the rest wait their turn (the blow of a weapon never waits).")]
        public int impactsPerStep = 3;

        /// <summary>Its small loose pieces leave after this many seconds, so that rubble does not pile up: those lighter than Piece Life Below, and the chunks that crumble off. 0: they stay, and are merged into the ground once they lie still.</summary>
        [Min(0f), Tooltip("Its small loose pieces leave after this many seconds, so that rubble does not pile up: those lighter than Piece Life Below, and the chunks that crumble off. 0: they stay, and are merged into the ground once they lie still.")]
        public float pieceLife = 0f;
        /// <summary>With Piece Life: only loose pieces lighter than this (kg) leave. Heavier ones stay.</summary>
        [Min(0f), Tooltip("With Piece Life: only loose pieces lighter than this (kg) leave. Heavier ones stay.")]
        public float pieceLifeBelow = 50f;
        /// <summary>With Piece Life: count it from when a piece first comes to rest, not from when it comes loose.</summary>
        [Tooltip("With Piece Life: count it from when a piece first comes to rest, not from when it comes loose.")]
        public bool lifeFromRest;
        /// <summary>How a small piece leaves when its life is over: removed, sinking into the ground or shrinking away. Freeze: none leaves.</summary>
        [Tooltip("How a small piece leaves when its life is over: removed, sinking into the ground or shrinking away. Freeze: none leaves.")]
        public PieceEnd pieceEnd = PieceEnd.Shrink;
        /// <summary>How long sinking or shrinking takes, seconds.</summary>
        [Min(0f), Tooltip("How long sinking or shrinking takes, seconds.")]
        public float endTime = 1.5f;

        /// <summary>How much of the push counts that a falling part of another building gives when it strikes this one or leans on it: 1 all of it, so that a tall building felled against the next can knock it over, away from the blow. 0: only its weight counts, on the side where it struck.</summary>
        [Range(0f, 2f), Tooltip("How much of the push counts that a falling part of another building gives when it strikes this one or leans on it: 1 all of it, so that a tall building felled against the next can knock it over, away from the blow. 0: only its weight counts, on the side where it struck.")]
        public float pushShare = 1f;

        /// <summary>Follows the load through every column, wall and floor instead of one sum for each storey. Take a column out and those beside it carry more; one that carries more than it can (Safety times what it was made for) cracks, gives way after a moment and leaves its load to the next. Off: a storey stands or goes as a whole. For floors the pattern Voxels is the most even; Voronoi, Slabs, Splinters, Hexagon, Bricks, Radial and Thickness suit them too, Tets does not.</summary>
        [Tooltip("Follows the load through every column, wall and floor instead of one sum for each storey. Take a column out and those beside it carry more; one that carries more than it can (Safety times what it was made for) cracks, gives way after a moment and leaves its load to the next. Off: a storey stands or goes as a whole. For floors the pattern Voxels is the most even; Voronoi, Slabs, Splinters, Hexagon, Bricks, Radial and Thickness suit them too, Tets does not.")]
        public bool strain;
        /// <summary>With Strain: how long a part lasts under twice the load it can carry, seconds. With less over its limit it lasts longer (a tenth over: ten times as long), with more it goes sooner.</summary>
        [Min(0.02f), Tooltip("With Strain: how long a part lasts under twice the load it can carry, seconds. With less over its limit it lasts longer (a tenth over: ten times as long), with more it goes sooner.")]
        public float strainTime = 0.4f;
        /// <summary>With Strain: how much stronger or weaker than the next a part is that looks just the same, as a share: at 0.08 up to 8% either way, by its place in the bake. 0: parts that are alike are equally strong, for a game in which the player has to reason about which column goes. It may be changed while the game plays.</summary>
        [Range(0f, 0.3f), Tooltip("With Strain: how much stronger or weaker than the next a part is that looks just the same, as a share: at 0.08 up to 8% either way, by its place in the bake. 0: parts that are alike are equally strong, for a game in which the player has to reason about which column goes. It may be changed while the game plays.")]
        public float uneven = 0.08f;

        /// <summary>A striker slower than this (m/s) breaks nothing: it pushes like any other body.</summary>
        [Tooltip("A striker slower than this (m/s) breaks nothing: it pushes like any other body.")]
        public float minStrikeSpeed = 4f;
        /// <summary>Share of a striker's speed the pieces it frees are given. Low: it ploughs through and shoves rubble aside; high: it throws rubble ahead of itself, and stops sooner unless <see cref="strikeCarryCost"/> is lowered.</summary>
        [Tooltip("Share of a striker's speed the pieces it frees are given. Low: it ploughs through and shoves rubble aside; high: it throws rubble ahead of itself, and stops sooner unless Strike Carry Cost is lowered.")]
        [Range(0f, 1f)] public float strikeCarry = 0.12f;
        /// <summary>How much of the momentum the freed pieces are given comes out of the striker. 1: all of it; 0: none, so a light striker can throw rubble far ahead of itself and keep its speed. What breaking them costs is <see cref="strikeEnergyCost"/>.</summary>
        [Tooltip("How much of the momentum the freed pieces are given comes out of the striker. 1: all of it; 0: none, so a light striker can throw rubble far ahead of itself and keep its speed. What breaking them costs is Strike Energy Cost.")]
        [Range(0f, 1f)] public float strikeCarryCost = 1f;
        /// <summary>Speed upward (m/s) that the pieces a striker frees are given on top. What sets off level is soon on the ground, where it rubs to a stop; a few m/s keeps it in the air.</summary>
        [Tooltip("Speed upward (m/s) that the pieces a striker frees are given on top. What sets off level is soon on the ground, where it rubs to a stop; a few m/s keeps it in the air.")]
        [Min(0f)] public float strikeLift;
        /// <summary>How far (degrees) the pieces a striker frees may turn away from its direction, each its own way. 0: all go the same way.</summary>
        [Tooltip("How far (degrees) the pieces a striker frees may turn away from its direction, each its own way. 0: all go the same way.")]
        [Range(0f, 90f)] public float strikeSpread;
        /// <summary>The most one blow of a striker opens, m (radius), however big or fast the striker is.</summary>
        [Tooltip("The most one blow of a striker opens, m (radius), however big or fast the striker is.")]
        public float maxStrikeReach = 1.6f;
        /// <summary>How much of the energy it takes to break pieces out (their volume times the material's shatter energy) comes out of the striker's speed. 1: all of it; 0: none, a striker is only slowed by the momentum it hands on.</summary>
        [Tooltip("How much of the energy it takes to break pieces out (their volume times the material's shatter energy) comes out of the striker's speed. 1: all of it; 0: none, a striker is only slowed by the momentum it hands on.")]
        [Range(0f, 3f)] public float strikeEnergyCost = 1f;
        /// <summary>A striker wider than this (m, radius) is blunt: a vehicle's hull, not a ball or a round.</summary>
        [Tooltip("A striker wider than this (m, radius) is blunt: a vehicle's hull, not a ball or a round.")]
        public float bluntAbove = 1.5f;
        /// <summary>What one blow of a blunt striker opens, m (radius).</summary>
        [Tooltip("What one blow of a blunt striker opens, m (radius).")]
        public float bluntReach = 1f;
        /// <summary>A blunt striker slower than this (m/s) only pushes. Lower than for a ball: a heavy vehicle leaning on a wall grinds its way in, paying for every bite.</summary>
        [Tooltip("A blunt striker slower than this (m/s) only pushes. Lower than for a ball: a heavy vehicle leaning on a wall grinds its way in, paying for every bite.")]
        public float bluntMinSpeed = 1f;
        /// <summary>How many times the breaking energy a blunt striker pays: ramming is a costly way through a wall.</summary>
        [Tooltip("How many times the breaking energy a blunt striker pays: ramming is a costly way through a wall.")]
        public float bluntEnergyCost = 4f;

        /// <summary>The building as baked in the Editor: by the Bake button of a Breakable Building, or by StructureBaker.Bake.</summary>
        [Tooltip("The building as baked in the Editor: by the Bake button of a Breakable Building, or by StructureBaker.Bake.")]
        public BakedStructure structure;
        /// <summary>A falling part that lands harder than this change of speed (m/s) breaks up where it struck.</summary>
        [Tooltip("A falling part that lands harder than this change of speed (m/s) breaks up where it struck.")]
        public float breakSpeed = 3f;
        /// <summary>How far round a landing a falling part breaks up, m per m/s of the blow.</summary>
        [Tooltip("How far round a landing a falling part breaks up, m per m/s of the blow.")]
        public float breakReach = 0.25f;
        /// <summary>Pieces lighter than this (kg) come loose as visual debris (RuptureDebris): no body, no collisions with anything but the ground.</summary>
        [Tooltip("Pieces lighter than this (kg) come loose as visual debris (RuptureDebris): no body, no collisions with anything but the ground.")]
        public float debrisBelow = 5f;
        /// <summary>How big the rough lumps are that such pieces crumble into, as a share of the usual size: 0.5 is fine rubble, 2 big chunks. Big lumps are fewer, so the heap stays about as full; none is longer than the piece it came from. Bricks and glass keep their own size.</summary>
        [Range(0.25f, 4f), Tooltip("How big the rough lumps are that such pieces crumble into, as a share of the usual size: 0.5 is fine rubble, 2 big chunks. Big lumps are fewer, so the heap stays about as full; none is longer than the piece it came from. Bricks and glass keep their own size.")]
        public float chunkSize = 1f;
        /// <summary>How many lumps, bricks and shards they crumble into, as a share of the usual number: 0 none, 2 twice as many. More costs more to draw, and the scene's debris (RuptureDebris) holds only so many.</summary>
        [Range(0f, 4f), Tooltip("How many lumps, bricks and shards they crumble into, as a share of the usual number: 0 none, 2 twice as many. More costs more to draw, and the scene's debris (RuptureDebris) holds only so many.")]
        public float chunkAmount = 1f;
        /// <summary>Small pieces of visual debris thrown from the point of every blow, whatever else it frees.</summary>
        [Tooltip("Small pieces of visual debris thrown from the point of every blow, whatever else it frees.")]
        public int crunch = 30;
        /// <summary>Layer of the standing building and of its falling parts.</summary>
        [Tooltip("Layer of the standing building and of its falling parts.")]
        public int layer;
        /// <summary>A loose part of no more whole elements than this collides as each of them, so that what falls on it lies on what is seen. One of more collides as a few boxes round them, which costs less. 0: always those boxes.</summary>
        [Min(0), Tooltip("A loose part of no more whole elements than this collides as each of them, so that what falls on it lies on what is seen. One of more collides as a few boxes round them, which costs less. 0: always those boxes.")]
        public int boxesApart = 24;
        /// <summary>Rubble is frozen where it lies only after it has been loose this long, s.</summary>
        [Tooltip("Rubble is frozen where it lies only after it has been loose this long, s.")]
        public float freezeAfterLife = 2.1f;
        /// <summary>...and has lain still this long, s. (Frozen rubble costs no physics; a blow or a landing on it frees it again.)</summary>
        [Tooltip("...and has lain still this long, s. (Frozen rubble costs no physics; a blow or a landing on it frees it again.)")]
        public float freezeAfterStill = 0.8f;
        /// <summary>Still means slower than this, m/s (and turning slower than this many radians a second).</summary>
        [Tooltip("Still means slower than this, m/s (and turning slower than this many radians a second).")]
        public float stillSpeed = 0.15f;
        /// <summary>Draws everything loose or opened up as one mesh per material instead of one draw per piece. Far fewer draw calls in a collapse; the picture is the same, vertex colours included. What is see-through is still drawn by itself, and so is a mesh that carries more than the baker writes; below Merge On Gpu the Inspector says how much of this building that is, and why. Where the processor places the pieces (WebGL, or Merge On Gpu off) it does so for the small ones, and the few with many corners are drawn by themselves.</summary>
        [Tooltip("Draws everything loose or opened up as one mesh per material instead of one draw per piece. Far fewer draw calls in a collapse; the picture is the same, vertex colours included. What is see-through is still drawn by itself, and so is a mesh that carries more than the baker writes; below Merge On Gpu the Inspector says how much of this building that is, and why. Where the processor places the pieces (WebGL, or Merge On Gpu off) it does so for the small ones, and the few with many corners are drawn by themselves.")]
        public bool mergeDraws = true;
        /// <summary>With Merge Draws: the graphics card puts the loose pieces in their places, and the processor sends it only where those that moved are. Where there are no compute shaders (WebGL), or switched off, the processor does it, or a shader of your own that can (the manual, Performance, In a browser). Read when the building first comes apart.</summary>
        [Tooltip("With Merge Draws: the graphics card puts the loose pieces in their places, and the processor sends it only where those that moved are. Where there are no compute shaders (WebGL), or switched off, the processor does it, or a shader of your own that can (the manual, Performance, In a browser). Read when the building first comes apart.")]
        public bool mergeOnGpu = true;
        /// <summary>Whether what has come loose or been opened up casts shadows.</summary>
        [Tooltip("Whether what has come loose or been opened up casts shadows.")]
        public ShadowCastingMode shadows = ShadowCastingMode.On;
        /// <summary>Loose pieces farther from the camera than this (m) cast no shadow. Whole elements and standing structure always do.</summary>
        [Tooltip("Loose pieces farther from the camera than this (m) cast no shadow. Whole elements and standing structure always do.")]
        public float pieceShadowDistance = 38f;
        /// <summary>Loose pieces lighter than this (kg) cast no shadow at any distance.</summary>
        [Tooltip("Loose pieces lighter than this (kg) cast no shadow at any distance.")]
        public float pieceShadowMass = 50f;
        /// <summary>How many times its own load each storey of the intact building can carry (with Strain on: each column, wall and floor of it). At 3 (walled buildings) a storey stands until about two thirds of what joins it to the storey below is gone; at 1.4 (a tower on a few columns) it gives way once about three tenths is.</summary>
        [Tooltip("How many times its own load each storey of the intact building can carry (with Strain on: each column, wall and floor of it). At 3 (walled buildings) a storey stands until about two thirds of what joins it to the storey below is gone; at 1.4 (a tower on a few columns) it gives way once about three tenths is.")]
        [Range(1.1f, 10f)] public float safety = 3f;
        /// <summary>A part of the building whose centre of mass comes within this distance (m) of the edge of what still holds it up, or beyond it, tips over that edge.</summary>
        [Tooltip("A part of the building whose centre of mass comes within this distance (m) of the edge of what still holds it up, or beyond it, tips over that edge.")]
        public float tippingMargin = 0.5f;
        /// <summary>How long a part that was heated takes to lose two thirds of its heat, s. What gets hot loses strength as its material says (see <see cref="RuptureHeater"/>); a building that nothing heats is not touched by this.</summary>
        [Min(0.1f), Tooltip("How long a part that was heated takes to lose two thirds of its heat, s. What gets hot loses strength as its material says (see Rupture Heater); a building that nothing heats is not touched by this.")]
        public float coolTime = 25f;
        /// <summary>How brightly its hot parts glow. 0: not at all.</summary>
        [Range(0f, 4f), Tooltip("How brightly its hot parts glow. 0: not at all.")]
        public float heatGlow = 1f;
        /// <summary>Whether it cracks before it breaks: round what is struck out of it, where a bullet or a light blow lands, in what a Rupture Field damages and, with Strain, in the parts that carry more than they were made for. Concrete cracks in a web, brick along its mortar, timber along the grain, a pane from edge to edge; steel does not. Only how it looks: a cracked part is as strong as before.</summary>
        [Tooltip("Whether it cracks before it breaks: round what is struck out of it, where a bullet or a light blow lands, in what a Rupture Field damages and, with Strain, in the parts that carry more than they were made for. Concrete cracks in a web, brick along its mortar, timber along the grain, a pane from edge to edge; steel does not. Only how it looks: a cracked part is as strong as before.")]
        public bool showCracks = true;
        /// <summary>Whether its steel (a material that is Ductile) bends: columns and beams bow and twist where a heavy blow lands near them and, with Strain, under more than their load, and what strikes steel dents it. Only how it looks: a bent beam carries, weighs and collides as before.</summary>
        [Tooltip("Whether its steel (a material that is Ductile) bends: columns and beams bow and twist where a heavy blow lands near them and, with Strain, under more than their load, and what strikes steel dents it. Only how it looks: a bent beam carries, weighs and collides as before.")]
        public bool showDents = true;
        /// <summary>Height between the levels at which the building is checked, m.</summary>
        [Tooltip("Height between the levels at which the building is checked, m.")]
        public float levelHeight = 1.5f;
    }
}
