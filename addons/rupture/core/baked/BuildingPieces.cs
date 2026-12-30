// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;
using static Rupture.Baked.PieceState;

namespace Rupture.Baked
{
    /// <summary>
    /// What a baked building is made of, piece by piece, and where each piece is now: standing, riding a loose part, or gone.
    /// Loads and heat are followed for an element as one, or for a piece of a floor or of a broken element. Either goes by one
    /// number, its source: an element by its own, from 0 on, and a piece by ~piece.
    /// </summary>
    sealed class BuildingPieces
    {
        readonly BakedBuilding building;
        readonly BakedStructure structure;

        // The smaller pieces that loose ones break into (see BakedBuilding.rubbleBreaks) are numbered after all the others, element by
        // element. They are gone until the piece they are of is struck. A building that was baked without them has none.
        int[] firstSmaller;     // per element
        int[] cutFrom;          // per smaller piece: the piece it is of

        /// <summary>Per piece: Standing, Gone, or the number of the body it rides. Changed with <see cref="Put"/>.</summary>
        internal int[] state;
        /// <summary>Per piece: the element it is of.</summary>
        internal int[] elementOf;
        /// <summary>Per element: ElementStanding (whole, with the building), ElementBroken (in pieces), or the number of the body it rides whole. Changed with <see cref="PutElement"/>.</summary>
        internal int[] elementState;
        /// <summary>Per element: counted up each time it or a piece of it goes elsewhere.</summary>
        internal int[] moves;
        /// <summary>Per piece, kg.</summary>
        internal float[] mass;
        /// <summary>Per piece: its middle, in the building's own space.</summary>
        internal Vector3[] centre;
        /// <summary>Per element: from the building's space to that of its shape.</summary>
        internal Matrix4x4[] toShape;
        /// <summary>
        /// Per element: whether it is a floor or a beam. (A load goes through one only where it stands on it, so its pieces carry
        /// each for itself even while it is whole.)
        /// </summary>
        internal bool[] flat;
        /// <summary>Per piece: whether it stands on the ground.</summary>
        internal bool[] grounded;
        /// <summary>Per piece: whether it lies in the merged rubble and can come back out of it (see RubbleMemory). Null: none does.</summary>
        internal bool[] inRubble;
        /// <summary>What still stands, kg.</summary>
        internal float standingMass;
        /// <summary>Whether something changed that may have left pieces without support: they are looked for in the next step.</summary>
        internal bool supportDirty;
        /// <summary>Counted up each time what stands looks different: a piece left it, an element broke into its pieces, a section was opened.</summary>
        internal int changes;
        /// <summary>The box round each piece that a blade went through, in the building's own space (see <see cref="SawnPieces"/>).</summary>
        internal readonly Dictionary<int, Bounds> sawn = new();
        int standingCount;
        /// <summary>The structure's physical materials, with concrete standing in for any that were lost.</summary>
        internal RuptureMaterial[] matter;
        const float Flat = 0.25f;      // lower than this share of its length

        /// <summary>Initializes a new instance of the <see cref="BuildingPieces"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BuildingPieces(BakedBuilding building)
        {
            this.building = building;
            structure = building.structure;
        }

        /// <summary>How many pieces stand.</summary>
        internal int StandingCount
        {
            get => standingCount;
            set { standingCount = value; changes++; }
        }

        /// <summary>A piece is somewhere else from now on.</summary>
        /// <param name="piece">The piece.</param>
        /// <param name="where">Standing, Gone, or the number of the body it rides.</param>
        internal void Put(int piece, int where)
        {
            state[piece] = where;
            moves[elementOf[piece]]++;
        }

        /// <summary>An element is somewhere else from now on, or in pieces.</summary>
        /// <param name="element">The element.</param>
        /// <param name="where">ElementStanding, ElementBroken, or the number of the body it rides whole.</param>
        internal void PutElement(int element, int where)
        {
            elementState[element] = where;
            moves[element]++;
        }

        /// <summary>Every piece stands, as baked.</summary>
        internal void Stand()
        {
            var s = structure;
            int n = s.pieceCount, all = n;
            firstSmaller = null;
            if (s.HasSmallerPieces)
            {
                firstSmaller = new int[s.elements.Length];
                for (int m = 0; m < firstSmaller.Length; m++) { firstSmaller[m] = all; all += s.shapes[s.elements[m].shape].smaller.Length; }
            }

            standingMass = 0f; supportDirty = false;
            state = new int[all]; elementOf = new int[all]; mass = new float[all]; centre = new Vector3[all]; cutFrom = new int[all - n];
            elementState = new int[s.elements.Length]; moves = new int[s.elements.Length]; flat = new bool[s.elements.Length];
            grounded = new bool[all];
            toShape = new Matrix4x4[s.elements.Length];
            for (int m = 0; m < s.elements.Length; m++)
            {
                elementState[m] = ElementStanding;
                var mod = s.elements[m];
                toShape[m] = mod.toStructure.inverse;
                flat[m] = LiesFlat(mod.bounds);
                var shape = s.shapes[mod.shape];
                float density = matter[shape.physical].density * Mathf.Abs(mod.toStructure.determinant);
                for (int k = 0; k < shape.pieces.Length; k++)
                {
                    int g = mod.firstPiece + k;
                    state[g] = Standing; elementOf[g] = m;
                    mass[g] = shape.pieces[k].volume * density;
                    centre[g] = mod.toStructure.MultiplyPoint3x4(shape.pieces[k].centre);
                    grounded[g] = mod.anchor;
                    standingMass += mass[g];
                }

                if (firstSmaller != null) StandSmaller(m, density);
            }
            foreach (var l in s.links) if (l.b < 0) grounded[l.a] = true;
            StandingCount = n;
        }

        void StandSmaller(int m, float density)
        {
            var e = structure.elements[m];
            var shape = structure.shapes[e.shape];
            for (int k = 0; k + 1 < shape.firstSmaller.Length; k++)
                for (int j = shape.firstSmaller[k]; j < shape.firstSmaller[k + 1]; j++)
                {
                    int g = firstSmaller[m] + j;
                    state[g] = Gone; elementOf[g] = m;
                    cutFrom[g - structure.pieceCount] = e.firstPiece + k;
                    mass[g] = shape.smaller[j].volume * density;
                    centre[g] = e.toStructure.MultiplyPoint3x4(shape.smaller[j].centre);
                }
        }

        /// <summary>Whether it is one of the smaller pieces that a loose piece breaks into.</summary>
        internal bool IsSmaller(int piece) => piece >= structure.pieceCount;

        /// <summary>The smaller pieces that a piece breaks into, which follow each other. None: it goes to crumbs.</summary>
        internal (int first, int end) SmallerOf(int piece)
        {
            if (firstSmaller == null || IsSmaller(piece) || sawn.ContainsKey(piece)) return (0, 0);
            int m = elementOf[piece], k = piece - structure.elements[m].firstPiece, first = firstSmaller[m];
            var shape = structure.shapes[structure.elements[m].shape];
            return shape.firstSmaller.Length == 0 ? (0, 0) : (first + shape.firstSmaller[k], first + shape.firstSmaller[k + 1]);
        }

        /// <summary>Whether loose pieces break into smaller ones at all.</summary>
        internal bool HasSmaller => firstSmaller != null;

        /// <summary>The piece that a smaller one is of. Any other is of itself.</summary>
        internal int WholeOf(int piece) => IsSmaller(piece) ? cutFrom[piece - structure.pieceCount] : piece;

        /// <summary>Its number among those of its shape: of the smaller ones for one of those.</summary>
        internal int InShape(int piece) => piece - (IsSmaller(piece) ? firstSmaller[elementOf[piece]] : structure.elements[elementOf[piece]].firstPiece);

        /// <summary>A piece as it was baked, in the space of its shape.</summary>
        internal ref readonly BakedPiece Baked(int piece)
        {
            var shape = structure.shapes[structure.elements[elementOf[piece]].shape];
            if (IsSmaller(piece)) return ref shape.smaller[InShape(piece)];
            return ref shape.pieces[InShape(piece)];
        }

        /// <summary>
        /// Finds what everything is made of. A baked asset that lost a physical material (deleted, or baked by an older version)
        /// still plays, as plain concrete, rather than failing. The stand-in is this building's own: the asset on disk is never
        /// written to in Play mode.
        /// </summary>
        internal void FindMatter()
        {
            var s = structure;
            matter = s.physical;
            for (int i = 0; i < matter.Length; i++)
                if (!matter[i])
                {
                    Debug.LogWarning($"{building.name}: the baked asset {s.name} has lost a physical material; bake it again. Using concrete.", building);
                    if (matter == s.physical) matter = (RuptureMaterial[])s.physical.Clone();
                    matter[i] = RuptureMaterial.CreateConcrete();
                }
        }

        /// <summary>What an element is made of.</summary>
        internal RuptureMaterial MatterOf(int element) => matter[structure.shapes[structure.elements[element].shape].physical];

        /// <summary>Whether a box is a floor or a beam: low for its length.</summary>
        internal static bool LiesFlat(Bounds box) => box.size.y < Mathf.Max(box.size.x, box.size.z) * Flat;

        /// <summary>The element that a source is, or is of.</summary>
        internal int ElementOf(int source) => source >= 0 ? source : elementOf[~source];

        /// <summary>Its first piece, the others follow. (One that is a piece has only that.)</summary>
        internal int FirstOf(int source) => source >= 0 ? structure.elements[source].firstPiece : ~source;

        /// <summary>How many pieces it has.</summary>
        internal int CountOf(int source) => source >= 0 ? structure.PieceCountOf(source) : 1;

        /// <summary>What it weighs, kg.</summary>
        internal float MassOf(int source) => source >= 0 ? structure.elements[source].mass : mass[~source];

        /// <summary>Its middle, in the building's own space.</summary>
        internal Vector3 CentreOf(int source) => source >= 0 ? structure.elements[source].bounds.center : centre[~source];

        /// <summary>Whether it still stands as one.</summary>
        internal bool Stands(int source) => source >= 0 ? elementState[source] == ElementStanding : state[~source] == Standing;

        /// <summary>Whether an element stands in pieces: it is cracked, or cut through.</summary>
        internal bool InPieces(int m) => elementState[m] == ElementBroken;

        /// <summary>Whether a piece still stands where it was built.</summary>
        internal bool StandsYet(int piece) => state[piece] == Standing;

        /// <summary>Whether a piece is no body of its own any more: crumbled, removed or merged into the rubble (for the tests).</summary>
        internal bool IsGone(int piece) => state[piece] == Gone;

        /// <summary>Whether a piece that is gone may come back: it lies in merged rubble that can break again.</summary>
        internal bool MayComeBack(int piece) => inRubble != null && inRubble[piece];

        /// <summary>Whether one of an element's pieces lies there.</summary>
        internal bool SomeMayComeBack(int element)
        {
            if (inRubble == null) return false;
            var (first, end) = structure.PiecesOf(element);
            for (int g = first; g < end; g++) if (inRubble[g]) return true;
            return false;
        }

        /// <summary>Whether an element is of a material that shatters (glass): its pieces never ride or fly whole, they go to shards.</summary>
        internal bool Shatters(int element) => MatterOf(element).behaviour == BreakBehaviour.Glass;

        /// <summary>What gives way by being bent: beams, floors and decks, unless of glass.</summary>
        internal bool CanBend(int m) => flat[m] && MatterOf(m).behaviour != BreakBehaviour.Glass;

        /// <summary>The middle of where pieces were baked, in the building's own space.</summary>
        internal Vector3 MiddleOf(List<int> pieces)
        {
            Vector3 sum = Vector3.zero;
            foreach (int g in pieces) sum += centre[g];
            return sum / pieces.Count;
        }

        /// <summary>The box round a piece, in the space of its shape.</summary>
        internal Bounds BoundsOf(int g) => sawn.Count > 0 && sawn.TryGetValue(g, out var box) ? Geometry.Across(box, toShape[elementOf[g]]) : Baked(g).bounds;
    }
}
