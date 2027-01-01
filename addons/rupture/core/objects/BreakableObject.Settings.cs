// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // The settings, all in this file: Unity saves and shows a component's settings in the order it finds them, and that order is only
    // certain within one file.
    public partial class BreakableObject
    {
        /// <summary>How many more times its pieces can break: 0 never, 1 the pieces break once more, and so on. A piece is cut when it is struck, round the point struck.</summary>
        [Range(0, 4), Tooltip("How many more times its pieces can break: 0 never, 1 the pieces break once more, and so on. A piece is cut when it is struck, round the point struck.")]
        public int breakAgain;
        /// <summary>Each time a piece breaks again it breaks into this share of the pieces its parent did.</summary>
        [Range(0.05f, 1f), Tooltip("Each time a piece breaks again it breaks into this share of the pieces its parent did.")]
        public float againPieces = 0.4f;
        /// <summary>Pieces smaller across than this never break again, m.</summary>
        [Min(0f), Tooltip("Pieces smaller across than this never break again, m.")]
        public float againMinSize = 0.25f;
        /// <summary>Break into one of these instead of being cut: prefabs (or objects in the scene, kept inactive) made by hand or in another tool, picked at random. Each child with a mesh becomes a loose piece; one that has no collider or body is given them. Empty: it is cut.</summary>
        [Tooltip("Break into one of these instead of being cut: prefabs (or objects in the scene, kept inactive) made by hand or in another tool, picked at random. Each child with a mesh becomes a loose piece; one that has no collider or body is given them. Empty: it is cut.")]
        public List<GameObject> brokenVersions = new();

        /// <summary>Its pieces cut in the Editor and saved (the Save Cut button). With one, nothing is cut when the scene starts or when it is struck; without, it is cut in play (see Cut Ahead). It must be saved again after the mesh, the scale or a cut setting changes: the Inspector says when. A skinned mesh never uses one.</summary>
        [Tooltip("Its pieces cut in the Editor and saved (the Save Cut button). With one, nothing is cut when the scene starts or when it is struck; without, it is cut in play (see Cut Ahead). It must be saved again after the mesh, the scale or a cut setting changes: the Inspector says when. A skinned mesh never uses one.")]
        public BakedPieces baked;

        /// <summary>For a skinned (animated) mesh: cut ahead in its rest pose, so it breaks with no pause wherever the animation has it, or cut at the moment of the blow in the exact pose it holds.</summary>
        [Tooltip("For a skinned (animated) mesh. Ahead: cut in its rest pose before any blow, each piece put where its bone is when it breaks, with no pause. In Pose: cut at the moment of the blow in the exact pose, and the blow waits for the cut.")]
        public SkinnedCut skinnedCut = SkinnedCut.Ahead;
        /// <summary>For a skinned mesh with <see cref="holdTogether"/>: each piece stays on the bone it belongs to and goes on moving with the animation until a blow frees it or cuts it off from the bone nearest the skeleton's root. Set the Animator's Culling Mode to Always Animate, or the bones stop when the mesh is no longer drawn.</summary>
        [Tooltip("For a skinned mesh with Hold Together: each piece stays on the bone it belongs to and goes on moving with the animation until a blow frees it or cuts it off from the bone nearest the skeleton's root. Set the Animator's Culling Mode to Always Animate, or the bones stop when the mesh is no longer drawn.")]
        public bool followBones;

        /// <summary>Blows too weak to break anything are remembered, and their energy is added to the next: it takes several hits and then breaks. Off: each blow breaks it or leaves it as it was.</summary>
        [Tooltip("Blows too weak to break anything are remembered, and their energy is added to the next: it takes several hits and then breaks. Off: each blow breaks it or leaves it as it was.")]
        public bool damageAddsUp;
        /// <summary>With <see cref="damageAddsUp"/>, blows weaker than this share of what breaks it leave no mark, so resting and rolling never wear it down.</summary>
        [Range(0f, 1f), Tooltip("With Damage Adds Up, blows weaker than this share of what breaks it leave no mark, so resting and rolling never wear it down.")]
        public float ignoreBelow = 0.05f;
        /// <summary>Whether it cracks before it breaks: where a bullet or a blow too weak to break it lands, where a <see cref="RuptureField"/> damages it, and, with <see cref="holdTogether"/>, round what was struck out of it. Concrete cracks in a web, brick along its mortar, timber along the grain, a pane from edge to edge; steel does not. Only how it looks. The cracks run where it will come apart, so it has to be cut ahead; a skinned mesh shows none.</summary>
        [Tooltip("Whether it cracks before it breaks: where a bullet or a blow too weak to break it lands, where a Rupture Field damages it, and, with Hold Together, round what was struck out of it. Concrete cracks in a web, brick along its mortar, timber along the grain, a pane from edge to edge; steel does not. Only how it looks. The cracks run where it will come apart, so it has to be cut ahead; a skinned mesh shows none.")]
        public bool showCracks = true;
        /// <summary>With a material that is Ductile (steel): whether blows dent it, bend it when it is long and thin, and leave its pieces bent. Only how it looks: it breaks, weighs and collides as before. A skinned mesh does not. For metal that nothing breaks there is <see cref="DentableObject"/>.</summary>
        [Tooltip("With a material that is Ductile (steel): whether blows dent it, bend it when it is long and thin, and leave its pieces bent. Only how it looks: it breaks, weighs and collides as before. A skinned mesh does not. For metal that nothing breaks there is Dentable Object.")]
        public bool showDents = true;
        /// <summary>With a material that is Ductile (steel): whether a blow, a bullet or a blast can break it into pieces. Off: it is dented and bent, and stays in one piece, however hard it is hit. Blades and lasers cut it, great heat and <see cref="Break"/> part it, and a broken version of your own is shown, either way.</summary>
        [Tooltip("With a material that is Ductile (steel): whether a blow, a bullet or a blast can break it into pieces. Off: it is dented and bent, and stays in one piece, however hard it is hit. Blades and lasers cut it, great heat and Break part it, and a broken version of your own is shown, either way.")]
        public bool blowsBreakSteel;
        /// <summary>Only collisions with these layers break it (Break, Apply Damage and blasts always can).</summary>
        [Tooltip("Only collisions with these layers break it (Break, Apply Damage and blasts always can).")]
        public LayerMask brokenBy = ~0;

        /// <summary>How large the inside's texture is drawn on the broken faces: 1 one texture to a metre, 2 twice as fine.</summary>
        [Min(0.01f), Tooltip("How large the inside's texture is drawn on the broken faces: 1 one texture to a metre, 2 twice as fine.")]
        public float insideScale = 1f;
        /// <summary>Draw each piece's broken faces from only one part of the texture (<see cref="insideRegion"/>), for a texture that holds several looks.</summary>
        [Tooltip("Draw each piece's broken faces from only one part of the texture (Inside Region), for a texture that holds several looks.")]
        public bool useInsideRegion;
        /// <summary>The part of the texture the broken faces are drawn from, in UV (0 to 1).</summary>
        [Tooltip("The part of the texture the broken faces are drawn from, in UV (0 to 1).")]
        public Rect insideRegion = new(0f, 0f, 1f, 1f);
        /// <summary>Shade the broken faces smooth across their edges, for rounded, worn-looking breaks. Off: sharp, freshly broken edges.</summary>
        [Tooltip("Shade the broken faces smooth across their edges, for rounded, worn-looking breaks. Off: sharp, freshly broken edges.")]
        public bool smoothInside;
        /// <summary>Break each separate island of the mesh (its parts that do not touch) on its own, and part what a piece holds on both sides of a gap, so every piece is one bit.</summary>
        [Tooltip("Break each separate island of the mesh (its parts that do not touch) on its own, and part what a piece holds on both sides of a gap, so every piece is one bit.")]
        [UnityEngine.Serialization.FormerlySerializedAs("separateElements")]
        public bool separateIslands = true;
        /// <summary>Islands smaller than this share of the object's size stay whole.</summary>
        [Range(0f, 1f), Tooltip("Islands smaller than this share of the object's size stay whole.")]
        [UnityEngine.Serialization.FormerlySerializedAs("elementSize")]
        public float islandSize = 0.05f;
        /// <summary>The small islands that stay whole are joined into one piece.</summary>
        [Tooltip("The small islands that stay whole are joined into one piece.")]
        [UnityEngine.Serialization.FormerlySerializedAs("combineElements")]
        public bool combineIslands;
        /// <summary>Fill the holes of an open mesh before breaking it (a cup's rim, a missing face), so its pieces are solid. A sheet such as a Plane is given <see cref="sheetThickness"/> instead.</summary>
        [Tooltip("Fill the holes of an open mesh before breaking it (a cup's rim, a missing face), so its pieces are solid. A sheet such as a Plane is given Sheet Thickness instead.")]
        public bool closeHoles = true;
        /// <summary>Join the pieces into this many larger chunks of irregular outline, each made of the small pieces round it. 0: off.</summary>
        [Min(0), Tooltip("Join the pieces into this many larger chunks of irregular outline, each made of the small pieces round it. 0: off.")]
        public int clusters;
        /// <summary>Leave out the pieces deep inside, those with no part of the outer surface, so the object breaks hollow.</summary>
        [Tooltip("Leave out the pieces deep inside, those with no part of the outer surface, so the object breaks hollow.")]
        [UnityEngine.Serialization.FormerlySerializedAs("dropInner")]
        public bool dropInside;
        /// <summary>Leave out pieces smaller across than this, m. 0: keep all.</summary>
        [Min(0f), Tooltip("Leave out pieces smaller across than this, m. 0: keep all.")]
        public float dropSmallerThan;
        /// <summary>How thick an open sheet (a Plane) is made when it breaks, m.</summary>
        [Min(0.001f), Tooltip("How thick an open sheet (a Plane) is made when it breaks, m.")]
        public float sheetThickness = 0.02f;
        /// <summary>Make any open mesh a shell <see cref="sheetThickness"/> thick, never filling its holes: a bowl breaks as a bowl, not as a solid lump.</summary>
        [Tooltip("Make any open mesh a shell Sheet Thickness thick, never filling its holes: a bowl breaks as a bowl, not as a solid lump.")]
        public bool shell;
        /// <summary>Break only inside <see cref="breakRegion"/>: the rest of the object stays in a few large pieces.</summary>
        [Tooltip("Break only inside Break Region: the rest of the object stays in a few large pieces.")]
        public bool useBreakRegion;
        /// <summary>The box that breaks, in the object's own space.</summary>
        [Tooltip("The box that breaks, in the object's own space.")]
        public Bounds breakRegion = new(Vector3.zero, Vector3.one);

        /// <summary>The speed its pieces part from the middle with as they come loose, m/s, whatever they weigh: the farthest piece at this speed, one half as far out at half of it, so every crack opens alike. 0: only what struck it moves them.</summary>
        [Min(0f), Tooltip("The speed its pieces part from the middle with as they come loose, m/s, whatever they weigh: the farthest piece at this speed, one half as far out at half of it, so every crack opens alike. 0: only what struck it moves them.")]
        public float openSpeed;
        /// <summary>With the Bricks pattern: where the joints are, along the object's longer level side and up. Empty: a plain running bond of bricks 20 cm long and 7 cm high.</summary>
        [Tooltip("With the Bricks pattern: where the joints are, along the object's longer level side and up. Empty: a plain running bond of bricks 20 cm long and 7 cm high.")]
        public BrickLayout bricks;

        /// <summary>The pieces' outside keeps the look of the mesh: its normals (a smooth ball stays smooth), UVs, vertex colours and every one of its materials. Off: flat faces with the texture laid on in metres, in the first material only, and the mesh's other sub-meshes drawn as inside. The broken faces are the same either way.</summary>
        [Tooltip("The pieces' outside keeps the look of the mesh: its normals (a smooth ball stays smooth), UVs, vertex colours and every one of its materials. Off: flat faces with the texture laid on in metres, in the first material only, and the mesh's other sub-meshes drawn as inside. The broken faces are the same either way.")]
        public bool keepSurface;
        /// <summary>Other mesh renderers that break with this one as one body: the cream and the second half of a biscuit. The same cracks run through all of them, and what one crack closes in is one piece with one body. Each is a closed mesh of its own. They keep their surface, and are best children of this object.</summary>
        [Tooltip("Other mesh renderers that break with this one as one body: the cream and the second half of a biscuit. The same cracks run through all of them, and what one crack closes in is one piece with one body. Each is a closed mesh of its own. They keep their surface, and are best children of this object.")]
        public List<Renderer> cutTogether = new();
        /// <summary>The broken faces' material for each material, in order: this renderer's, then those of <see cref="cutTogether"/>. One that is empty or missing: <see cref="inside"/>. Materials that close a solid only together share the first one's.</summary>
        [Tooltip("The broken faces' material for each material, in order: this renderer's, then those of Cut Together. One that is empty or missing: Inside. Materials that close a solid only together share the first one's.")]
        public List<Material> insides = new();

        /// <summary>What it is made of: its weight, how much energy breaks it, and how it breaks. Empty: concrete.</summary>
        [Tooltip("What it is made of: its weight, how much energy breaks it, and how it breaks. Empty: concrete.")]
        public RuptureMaterial material;
        /// <summary>Drawn on the faces breaking opens (set to the package's Broken Inside when the component is added). Empty: the renderer's own material.</summary>
        [Tooltip("Drawn on the faces breaking opens (set to the package's Broken Inside when the component is added). Empty: the renderer's own material.")]
        [UnityEngine.Serialization.FormerlySerializedAs("interior")]
        public Material inside;
        /// <summary>How many pieces it breaks into.</summary>
        [Range(2, 1000), Tooltip("How many pieces it breaks into. More pieces take longer to cut, in the background as it loads: about a second for 150, more for many hundreds.")]
        public int pieces = 24;
        /// <summary>Cut it in the background as soon as it is enabled, so it breaks the moment it is struck; glass then webs round Focus. Off: cut when struck, finer around the point struck and glass webbing there; a blow in play then breaks it a moment later, when the cut is done, and never holds the game up.</summary>
        [Tooltip("Cut it in the background as soon as it is enabled, so it breaks the moment it is struck; glass then webs round Focus. Off: cut when struck, finer around the point struck and glass webbing there; a blow in play then breaks it a moment later, when the cut is done, and never holds the game up.")]
        public bool cutAhead = true;
        /// <summary>How many times the material's own breaking energy it takes. Below 1 it breaks more easily, whole or piece by piece; at 0 any touch breaks it.</summary>
        [Tooltip("How many times the material's own breaking energy it takes. Below 1 it breaks more easily, whole or piece by piece; at 0 any touch breaks it.")]
        public float toughness = 1f;
        /// <summary>Break when a collision brings enough energy (otherwise only Break and Rupture Projectiles break it).</summary>
        [Tooltip("Break when a collision brings enough energy (otherwise only Break and Rupture Projectiles break it).")]
        public bool breakOnCollision = true;
        /// <summary>The pieces are removed after this many seconds (0: they stay).</summary>
        [Tooltip("The pieces are removed after this many seconds (0: they stay).")]
        public float pieceLife = 0f;
        /// <summary>How a piece leaves when its life is over: removed, sinking into the ground, shrinking away, or staying as scenery that is no longer simulated.</summary>
        [Tooltip("How a piece leaves when its life is over: removed, sinking into the ground, shrinking away, or staying as scenery that is no longer simulated.")]
        public PieceEnd pieceEnd = PieceEnd.Remove;
        /// <summary>How long sinking or shrinking takes, seconds.</summary>
        [Min(0f), Tooltip("How long sinking or shrinking takes, seconds.")]
        public float endTime = 1.5f;
        /// <summary>Count a piece's life from when it comes to rest, not from when it breaks off.</summary>
        [Tooltip("Count a piece's life from when it comes to rest, not from when it breaks off.")]
        public bool lifeFromRest;
        /// <summary>A seed for the pattern: the same seed cuts the same object the same way.</summary>
        [Tooltip("A seed for the pattern: the same seed cuts the same object the same way.")]
        public int seed = 1;
        /// <summary>A blow breaks off only what its energy can free around the point struck; the rest holds together, and stands while it still rests on its base. Off: the whole object breaks at once.</summary>
        [Tooltip("A blow breaks off only what its energy can free around the point struck; the rest holds together, and stands while it still rests on its base. Off: the whole object breaks at once.")]
        public bool holdTogether = true;
        /// <summary>What this one is fixed to, as tiles are to plaster and plaster is to a wall. A piece of it holds on while there is enough of that behind it, and falls when that is gone; it does not stand on its own base. Each breaks by itself, as tough as its own material. Whatever strikes hard makes a hole here about as large as in what is behind it. With <see cref="holdTogether"/>. Set it before the object is struck.</summary>
        [Tooltip("What this one is fixed to, as tiles are to plaster and plaster is to a wall. A piece of it holds on while there is enough of that behind it, and falls when that is gone; it does not stand on its own base. Each breaks by itself, as tough as its own material. Whatever strikes hard makes a hole here about as large as in what is behind it. With Hold Together. Set it before the object is struck.")]
        public BreakableObject fixedTo;
        /// <summary>Of brick (a material that is Masonry), with <see cref="holdTogether"/>: a brick stands only while it rests on what is under it, or leans out a little from one beside it (see <see cref="bricksStickOut"/>). It never hangs from those above. An arch, or the bricks over a window, stay as they were built until what they lean on is gone. Concrete, steel and timber are not touched by this. On for one added in the Editor. Off: a brick stays while it touches one that stands, on any side.</summary>
        [Tooltip("Of brick (a material that is Masonry), with Hold Together: a brick stands only while it rests on what is under it, or leans out a little from one beside it (see Bricks Stick Out). It never hangs from those above. An arch, or the bricks over a window, stay as they were built until what they lean on is gone. Concrete, steel and timber are not touched by this. On for one added in the Editor. Off: a brick stays while it touches one that stands, on any side.")]
        public bool looseBricksFall;
        /// <summary>With <see cref="looseBricksFall"/>: how far bricks may stick out over nothing, m, from the middle of the last that rests on something. About one brick: 0.25. More for large stones.</summary>
        [Min(0f), Tooltip("With Loose Bricks Fall: how far bricks may stick out over nothing, m, from the middle of the last that rests on something. About one brick: 0.25. More for large stones.")]
        public float bricksStickOut = 0.25f;
        /// <summary>Use the pattern set here instead of its material's.</summary>
        [Tooltip("Use the pattern set here instead of its material's.")]
        [UnityEngine.Serialization.FormerlySerializedAs("ownPattern")]
        public bool ownStyle;
        /// <summary>The pattern it is cut in when <see cref="ownStyle"/> is on: chunks, splinters, slabs, rings and rays, or sized by its thickness.</summary>
        [Tooltip("The pattern it is cut in when Own Style is on: chunks, splinters, slabs, rings and rays, or sized by its thickness.")]
        [UnityEngine.Serialization.FormerlySerializedAs("pattern")]
        public FractureStyle style = new();
        /// <summary>The point the cracks gather around, in the object's own space (drag its handle in the scene view). Used when it is cut ahead.</summary>
        [Tooltip("The point the cracks gather around, in the object's own space (drag its handle in the scene view). Used when it is cut ahead.")]
        public Vector3 focus;
        /// <summary>The Custom pattern's points, in the object's own space: one piece round each (place them with the handles in the scene view).</summary>
        [Tooltip("The Custom pattern's points, in the object's own space: one piece round each (place them with the handles in the scene view).")]
        public List<Vector3> points = new();
        /// <summary>The Slices pattern's cutting planes, in the object's own space: each a position and a turn, the plane facing the turn's up (place them with the handles in the scene view).</summary>
        [Tooltip("The Slices pattern's cutting planes, in the object's own space (place them with the handles in the scene view).")]
        public List<Pose> slices = new();
        /// <summary>How strongly the pieces crowd around <see cref="focus"/>: 0 even all over, 1 nearly all of them small and close to it.</summary>
        [Range(0f, 1f), Tooltip("How strongly the pieces crowd around Focus: 0 even all over, 1 nearly all of them small and close to it.")]
        public float focusStrength;
        /// <summary>How far round <see cref="focus"/> the crowding reaches, as a share of the object's size.</summary>
        [Range(0.05f, 1f), Tooltip("How far round Focus the crowding reaches, as a share of the object's size.")]
        public float focusSize = 0.3f;
        /// <summary>How uneven the pieces are: 0 all of a size, higher a mix of big chunks and small bits around them.</summary>
        [Range(0, 6), Tooltip("How uneven the pieces are: 0 all of a size, higher a mix of big chunks and small bits around them.")]
        public int unevenness;
        /// <summary>The width of the cracks between pieces, m: each piece is pulled in by about this much from its neighbours.</summary>
        [Min(0f), Tooltip("The width of the cracks between pieces, m: each piece is pulled in by about this much from its neighbours.")]
        public float crackWidth;
    }
}
