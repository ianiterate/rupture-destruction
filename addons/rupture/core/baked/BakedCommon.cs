// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>
    /// What all copies of a baked building have in common while they are in the scene, and what is not in the baked asset: the
    /// hulls its pieces collide with, prepared for the physics engine, and materials that can be drawn many at a time.
    /// </summary>
    sealed class BakedCommon : IDisposable
    {
        static readonly PerStructure<BakedCommon> inUse = new(s => new BakedCommon(s));

        readonly BakedStructure structure;
        readonly Mesh[][] hulls;            // per shape, per piece (convex hulls only)
        readonly Mesh[][] smallerHulls;     // the same for the smaller pieces
        bool readForRubble;

        /// <summary>Where its shapes can crack.</summary>
        internal readonly CrackMaps cracks;

        BakedCommon(BakedStructure structure)
        {
            this.structure = structure;
            Materials = Instanced(structure.materials);
            cracks = new CrackMaps(structure);
            hulls = new Mesh[structure.shapes.Length][];
            smallerHulls = new Mesh[hulls.Length][];
            for (int i = 0; i < hulls.Length; i++)
            {
                hulls[i] = HullsOf(structure.shapes[i], structure.shapes[i].pieces);
                smallerHulls[i] = HullsOf(structure.shapes[i], structure.shapes[i].smaller);
            }
        }

        /// <summary>The structure's materials for drawing many things in one call: its own, or a copy of one that does not allow that.</summary>
        internal Material[] Materials { get; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => inUse.Clear();

        /// <summary>What belongs to a structure, made for the first building that asks.</summary>
        /// <param name="structure">The baked asset.</param>
        /// <returns>The same for every copy. To be given back.</returns>
        internal static BakedCommon Take(BakedStructure structure) => inUse.Take(structure);

        /// <summary>Says that a building is done with it.</summary>
        /// <param name="common">What it took, or null.</param>
        internal static void Give(BakedCommon common)
        {
            if (common != null) inUse.Give(common.structure, common);
        }

        /// <summary>The hull of a piece. Null: it collides as a box.</summary>
        /// <param name="shape">The number of its shape.</param>
        /// <param name="piece">Its number in the shape.</param>
        /// <param name="smaller">Whether it is one of the shape's smaller pieces.</param>
        /// <returns>The mesh, cooked with <see cref="HullBaker.Cooking"/>.</returns>
        internal Mesh HullOf(int shape, int piece, bool smaller = false) => (smaller ? smallerHulls : hulls)[shape][piece];

        /// <summary>Reads the building's meshes now, so that merging its rubble does not have to in the middle of play.</summary>
        internal void ReadForRubble()
        {
            if (readForRubble) return;
            readForRubble = true;
            foreach (var shape in structure.shapes) { RubbleGeometry.Preload(shape.pieceMesh); RubbleGeometry.Preload(shape.smallerMesh); RubbleGeometry.Preload(shape.whole); }
            foreach (var decoration in structure.decorations) RubbleGeometry.Preload(decoration.mesh);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            foreach (var ofShape in System.Linq.Enumerable.Concat(hulls, smallerHulls))
                foreach (var hull in ofShape)
                {
                    if (!hull) continue;
                    RubbleGeometry.Forget(hull);
                    Disposal.Destroy(hull);
                }
            cracks.Forget();
            for (int i = 0; i < Materials.Length; i++) if (structure && Materials[i] != structure.materials[i]) Disposal.Destroy(Materials[i]);
            if (!readForRubble || !structure) return;
            foreach (var shape in structure.shapes) { RubbleGeometry.Forget(shape.pieceMesh); RubbleGeometry.Forget(shape.smallerMesh); RubbleGeometry.Forget(shape.whole); }
            foreach (var decoration in structure.decorations) RubbleGeometry.Forget(decoration.mesh);
        }

        // (The baker sees to it that they allow it. One that no longer does is copied: the asset is not changed in play.)
        static Material[] Instanced(Material[] own)
        {
            var all = new Material[own.Length];
            for (int i = 0; i < all.Length; i++)
                all[i] = !own[i] || own[i].enableInstancing ? own[i] : new Material(own[i]) { enableInstancing = true, hideFlags = HideFlags.HideAndDontSave };
            return all;
        }

        static Mesh[] HullsOf(BakedShape shape, BakedPiece[] pieces)
        {
            var all = new Mesh[pieces.Length];
            for (int k = 0; k < all.Length; k++)
            {
                var piece = pieces[k];
                if (piece.hull != HullKind.Convex || piece.hullCount < 4) continue;
                var corners = new Vector3[piece.hullCount];
                Array.Copy(shape.hullPoints, piece.hullStart, corners, 0, piece.hullCount);
                all[k] = MeshSlicer.Part.Arrays.HullMesh("Rupture", corners);
                all[k].hideFlags = HideFlags.HideAndDontSave;
                Physics.BakeMesh(all[k].GetEntityId(), true, HullBaker.Cooking);
            }
            return all;
        }
    }
}
