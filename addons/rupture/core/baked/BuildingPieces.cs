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
        /// <summary>What still stands, kg.</summary>
        internal float standingMass;
        /// <summary>Whether something changed that may have left pieces without support: they are looked for in the next step.</summary>
        internal bool supportDirty;
        /// <summary>Counted up each time what stands looks different: a piece left it, an element broke into its pieces, a section was opened.</summary>
        internal int changes;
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
            int n = s.pieceCount;
            standingMass = 0f; supportDirty = false;
            state = new int[n]; elementOf = new int[n]; mass = new float[n]; centre = new Vector3[n];
            elementState = new int[s.elements.Length]; moves = new int[s.elements.Length]; flat = new bool[s.elements.Length];
            grounded = new bool[n];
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
            }
            foreach (var l in s.links) if (l.b < 0) grounded[l.a] = true;
            StandingCount = n;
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
        internal Bounds BoundsOf(int g)
        {
            var e = structure.elements[elementOf[g]];
            return structure.shapes[e.shape].pieces[g - e.firstPiece].bounds;
        }
    }
}
