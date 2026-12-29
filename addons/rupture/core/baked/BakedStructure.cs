// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>
    /// A destructible building as it is made in the Editor, before the game runs. Every piece it can break
    /// into is already cut: its drawn mesh, its simple collision hull, its mass. Pieces belong to elements
    /// (a wall panel, a column length, a floor slab), elements to multi-storey sections, and links record what
    /// holds what, down to the ground. Nothing is cut or cooked while the game plays: breaking is switching
    /// pieces of this asset on. Made by <c>Rupture.Editor.StructureBaker</c>, played by <see cref="BakedBuilding"/>.
    /// </summary>
    [PreferBinarySerialization]   // thousands of meshes: as text the file is several times the size and slow to save
    public class BakedStructure : ScriptableObject
    {
        /// <summary>The shapes elements are made from. Elements that are the same solid share one shape, so a tower of a thousand panels stores a few dozen.</summary>
        [Tooltip("The shapes elements are made from. Elements that are the same solid share one shape, so a tower of a thousand panels stores a few dozen.")]
        public BakedShape[] shapes = Array.Empty<BakedShape>();
        /// <summary>Every panel, column length and slab of the building: a shape and where it stands.</summary>
        [Tooltip("Every panel, column length and slab of the building: a shape and where it stands.")]
        [UnityEngine.Serialization.FormerlySerializedAs("modules")]
        public BakedElement[] elements = Array.Empty<BakedElement>();
        /// <summary>What sits on the elements and is only drawn. Elements that are the same solid with the same decoration share one.</summary>
        [Tooltip("What sits on the elements and is only drawn. Elements that are the same solid with the same decoration share one.")]
        public BakedDecoration[] decorations = Array.Empty<BakedDecoration>();
        /// <summary>Multi-storey sections, each drawn as one mesh while nothing in it is broken.</summary>
        [Tooltip("Multi-storey sections, each drawn as one mesh while nothing in it is broken.")]
        public BakedSection[] sections = Array.Empty<BakedSection>();
        /// <summary>What holds what between elements and to the ground. (Links inside an element are in its shape.)</summary>
        [Tooltip("What holds what between elements and to the ground. (Links inside an element are in its shape.)")]
        public BakedLink[] links = Array.Empty<BakedLink>();
        /// <summary>The materials the meshes are drawn with, by index.</summary>
        [Tooltip("The materials the meshes are drawn with, by index.")]
        public Material[] materials = Array.Empty<Material>();
        /// <summary>The physical materials of the elements, by index.</summary>
        [Tooltip("The physical materials of the elements, by index.")]
        public RuptureMaterial[] physical = Array.Empty<RuptureMaterial>();
        /// <summary>The whole building, in its own space.</summary>
        [Tooltip("The whole building, in its own space.")]
        public Bounds bounds;
        /// <summary>kg</summary>
        [Tooltip("kg")]
        public float totalMass;
        /// <summary>How many pieces the building is cut into, all elements together.</summary>
        [Tooltip("How many pieces the building is cut into, all elements together.")]
        public int pieceCount;
        /// <summary>Its glass carries nothing of the building's weight, as in life: panes can be shot out of it one part after another and what is above them stays up. Off for a building baked with BreakableBuilding.glassPieces at 0, where glass counts like any other part.</summary>
        [Tooltip("Its glass carries nothing of the building's weight, as in life: panes can be shot out of it one part after another and what is above them stays up. Off for a building baked with BreakableBuilding.glassPieces at 0, where glass counts like any other part.")]
        public bool glassCarriesNothing;

        /// <summary>Whether it was baked with its storeys and rooms, which breaking from large to small needs. (One baked before there were such was not.)</summary>
        internal bool KnowsStoreys => elements.Length > 0 && elements[0].storey > 0;

        /// <summary>Whether it was baked with the smaller pieces that loose ones break into when they are struck again.</summary>
        internal bool HasSmallerPieces => Array.Exists(shapes, s => s.smaller.Length > 0);

        /// <summary>How many pieces there are with those smaller ones.</summary>
        internal int CountWithSmaller
        {
            get
            {
                int count = pieceCount;
                foreach (var e in elements) count += shapes[e.shape].smaller.Length;
                return count;
            }
        }

        /// <summary>How many pieces an element is cut into.</summary>
        /// <param name="element">Its index.</param>
        /// <returns>The number of pieces.</returns>
        internal int PieceCountOf(int element) => shapes[elements[element].shape].pieces.Length;

        /// <summary>The pieces of an element, which follow each other.</summary>
        /// <param name="element">Its index.</param>
        /// <returns>The first of them, and the one after the last.</returns>
        internal (int first, int end) PiecesOf(int element)
        {
            int first = elements[element].firstPiece;
            return (first, first + PieceCountOf(element));
        }

        /// <summary>The element a piece belongs to and its index inside that element's shape.</summary>
        public void Locate(int piece, out int element, out int local)
        {
            int lo = 0, hi = elements.Length - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) >> 1;
                if (elements[mid].firstPiece <= piece) lo = mid; else hi = mid - 1;
            }
            element = lo;
            local = piece - elements[lo].firstPiece;
        }
    }

    /// <summary>The collision shape of a piece: a box where the piece nearly is one, else a small convex hull.</summary>
    public enum HullKind : byte
    {
        /// <summary>A box collider.</summary>
        Box,
        /// <summary>A convex mesh collider.</summary>
        Convex,
    }

    /// <summary>One solid, pre-cut: its whole mesh, the meshes of its pieces and what holds them together. In the shape's own space.</summary>
    [Serializable]
    public class BakedShape
    {
        /// <summary>The solid whole.</summary>
        [Tooltip("The solid whole.")]
        public Mesh whole;
        /// <summary>The material of each sub-mesh of the whole (indices into the structure's materials).</summary>
        [Tooltip("The material of each sub-mesh of the whole (indices into the structure's materials).")]
        public int[] wholeMaterials = Array.Empty<int>();
        /// <summary>All its pieces in one mesh: each piece is one or two sub-meshes (its outer surface, its inside).</summary>
        [Tooltip("All its pieces in one mesh: each piece is one or two sub-meshes (its outer surface, its inside).")]
        public Mesh pieceMesh;
        /// <summary>Its pieces.</summary>
        [Tooltip("Its pieces.")]
        public BakedPiece[] pieces = Array.Empty<BakedPiece>();
        /// <summary>The smaller pieces that each piece breaks into when it is struck again once it is loose, those of the first piece first (see <see cref="BakedBuilding.rubbleBreaks"/>). None: it was baked without that, or its material does not break so.</summary>
        [Tooltip("The smaller pieces that each piece breaks into when it is struck again once it is loose, those of the first piece first (see BakedBuilding.rubbleBreaks). None: it was baked without that, or its material does not break so.")]
        public BakedPiece[] smaller = Array.Empty<BakedPiece>();
        /// <summary>For each piece the index of its first smaller one, and at the end how many there are. Empty when there are none.</summary>
        [Tooltip("For each piece the index of its first smaller one, and at the end how many there are. Empty when there are none.")]
        public int[] firstSmaller = Array.Empty<int>();
        /// <summary>All the smaller pieces in one mesh, as <see cref="pieceMesh"/> has the others.</summary>
        [Tooltip("All the smaller pieces in one mesh, as Piece Mesh has the others.")]
        public Mesh smallerMesh;
        /// <summary>Links between this shape's own pieces (indices into pieces).</summary>
        [Tooltip("Links between this shape's own pieces (indices into pieces).")]
        public BakedLink[] links = Array.Empty<BakedLink>();
        /// <summary>Corners of the convex hulls, piece after piece.</summary>
        [Tooltip("Corners of the convex hulls, piece after piece.")]
        public Vector3[] hullPoints = Array.Empty<Vector3>();
        /// <summary>Indices into the structure's materials: outer surface and inside.</summary>
        [Tooltip("Indices into the structure's materials: outer surface and inside.")]
        public int surface;
        /// <summary>Index into the structure's materials of what is drawn on the faces breaking opens.</summary>
        [UnityEngine.Serialization.FormerlySerializedAs("interior")]
        public int inside;
        /// <summary>Index into the structure's physical materials.</summary>
        [Tooltip("Index into the structure's physical materials.")]
        public int physical;
        /// <summary>In the shape's space.</summary>
        [Tooltip("In the shape's space.")]
        public Bounds bounds;
        /// <summary>m3</summary>
        [Tooltip("m3")]
        public float volume;
    }

    /// <summary>One pre-cut piece of a shape.</summary>
    [Serializable]
    public struct BakedPiece
    {
        /// <summary>Sub-meshes of the shape's piece mesh: outer surface and inside (-1: none).</summary>
        [Tooltip("Sub-meshes of the shape's piece mesh: outer surface and inside (-1: none).")]
        public int subMeshSurface;
        /// <summary>The sub-mesh of the piece mesh that holds this piece's inside faces.</summary>
        [UnityEngine.Serialization.FormerlySerializedAs("subMeshInterior")]
        public int subMeshInside;
        /// <summary>Whether its collider is a box or a convex hull.</summary>
        [Tooltip("Whether its collider is a box or a convex hull.")]
        public HullKind hull;
        /// <summary>Box hull: centre and size, along the shape's axes.</summary>
        [Tooltip("Box hull: centre and size, along the shape's axes.")]
        public Vector3 boxCentre, boxSize;
        /// <summary>Convex hull: its corners in the shape's hullPoints.</summary>
        [Tooltip("Convex hull: its corners in the shape's hullPoints.")]
        public int hullStart, hullCount;
        /// <summary>Centre of mass.</summary>
        [Tooltip("Centre of mass.")]
        public Vector3 centre;
        /// <summary>m3</summary>
        [Tooltip("m3")]
        public float volume;
        /// <summary>In the shape's space.</summary>
        [Tooltip("In the shape's space.")]
        public Bounds bounds;
    }

    /// <summary>A shape standing in the building.</summary>
    [Serializable]
    public struct BakedElement
    {
        /// <summary>The name of the object it was baked from.</summary>
        [Tooltip("The name of the object it was baked from.")]
        public string name;
        /// <summary>Index into the structure's shapes: copies of one solid share one shape.</summary>
        [Tooltip("Index into the structure's shapes: copies of one solid share one shape.")]
        public int shape;
        /// <summary>From the shape's space to the building's.</summary>
        [Tooltip("From the shape's space to the building's.")]
        public Matrix4x4 toStructure;
        /// <summary>Index into the structure's sections.</summary>
        [Tooltip("Index into the structure's sections.")]
        public int section;
        /// <summary>Index of its first piece among all the building's pieces.</summary>
        [Tooltip("Index of its first piece among all the building's pieces.")]
        public int firstPiece;
        /// <summary>Part of the foundation: it holds the rest up and is never freed by loss of support.</summary>
        [Tooltip("Part of the foundation: it holds the rest up and is never freed by loss of support.")]
        public bool anchor;
        /// <summary>kg</summary>
        [Tooltip("kg")]
        public float mass;
        /// <summary>In the building's space.</summary>
        [Tooltip("In the building's space.")]
        public Bounds bounds;
        /// <summary>A number of the user's own (a game's material kind, a gameplay tag).</summary>
        [Tooltip("A number of the user's own (a game's material kind, a gameplay tag).")]
        public int tag;
        /// <summary>Its decoration: 1 for the first of the structure's decorations, 0 for none.</summary>
        [Tooltip("Its decoration: 1 for the first of the structure's decorations, 0 for none.")]
        public int decoration;
        /// <summary>The storey it is in, 1 for the lowest: what stands on one floor, with the floor above it. 0: baked before storeys were found.</summary>
        [Tooltip("The storey it is in, 1 for the lowest: what stands on one floor, with the floor above it. 0: baked before storeys were found.")]
        public int storey;
        /// <summary>The room or bay it goes with, numbered from 1 through the whole building. 0: baked before rooms were found.</summary>
        [Tooltip("The room or bay it goes with, numbered from 1 through the whole building. 0: baked before rooms were found.")]
        public int room;
    }

    /// <summary>A run of storeys: its elements and the single mesh they are drawn with while whole.</summary>
    [Serializable]
    public class BakedSection
    {
        /// <summary>Section 0 is the lowest.</summary>
        [Tooltip("Section 0 is the lowest.")]
        public string name;
        /// <summary>Indices into the structure's elements.</summary>
        [Tooltip("Indices into the structure's elements.")]
        [UnityEngine.Serialization.FormerlySerializedAs("modules")]
        public int[] elements = Array.Empty<int>();
        /// <summary>Every element of the section in one mesh, one sub-mesh per material, in the building's space.</summary>
        [Tooltip("Every element of the section in one mesh, one sub-mesh per material, in the building's space.")]
        public Mesh mesh;
        /// <summary>The material of each sub-mesh (indices into the structure's materials).</summary>
        [Tooltip("The material of each sub-mesh (indices into the structure's materials).")]
        public int[] meshMaterials = Array.Empty<int>();
        /// <summary>In the building's space.</summary>
        [Tooltip("In the building's space.")]
        public Bounds bounds;
    }

    /// <summary>A shared face that holds two pieces together, or a piece to the ground.</summary>
    [Serializable]
    public struct BakedLink
    {
        /// <summary>The two pieces; b is -1 for the ground.</summary>
        [Tooltip("The two pieces; b is -1 for the ground.")]
        public int a, b;
        /// <summary>Shared area, m2.</summary>
        [Tooltip("Shared area, m2.")]
        public float area;
        /// <summary>Where it is (the shape's space for a shape's own links, the building's for the rest).</summary>
        [Tooltip("Where it is (the shape's space for a shape's own links, the building's for the rest).")]
        public Vector3 point;
        /// <summary>The way the shared face looks, from a to b, in the shape's space. Zero where it is not known: between elements, and in a building baked before there was such a field.</summary>
        [Tooltip("The way the shared face looks, from a to b, in the shape's space. Zero where it is not known: between elements, and in a building baked before there was such a field.")]
        public Vector3 normal;
        /// <summary>The pull it holds, N.</summary>
        [Tooltip("The pull it holds, N.")]
        public float strength;
    }
}
