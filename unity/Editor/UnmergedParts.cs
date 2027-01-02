using System.Collections.Generic;
using System.Linq;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// What of a baked building is drawn piece by piece although Merge Draws is on, how much of it, and why. Counted as it is
    /// drawn: its elements while they are whole, and its pieces once they broke.
    /// </summary>
    sealed class UnmergedParts
    {
        readonly BakedStructure structure;
        readonly bool[] canMerge, canPlace;
        readonly Dictionary<Mesh, MergedFault[]> faults = new();
        readonly SortedDictionary<MergedFault, (int elements, int pieces)> why = new();
        int elements, pieces;

        UnmergedParts(BakedStructure structure)
        {
            this.structure = structure;
            canMerge = System.Array.ConvertAll(structure.materials, BuildingDraw.CanMerge);
            canPlace = System.Array.ConvertAll(structure.materials, PlacedTable.IsReadBy);
        }

        /// <summary>How many of its pieces have too many corners to be merged by the processor (see <see cref="BakedBuilding.mergeOnGpu"/>), and could be otherwise.</summary>
        internal int Large { get; private set; }

        /// <summary>Whether all of it can be merged.</summary>
        internal bool None => why.Count == 0;

        /// <summary>Looks through a building.</summary>
        /// <param name="structure">The baked asset.</param>
        /// <returns>What of it cannot be merged.</returns>
        internal static UnmergedParts Of(BakedStructure structure)
        {
            var found = new UnmergedParts(structure);
            var shapes = new (MergedFault whole, MergedFault[] pieces, bool[] large)[structure.shapes.Length];
            for (int i = 0; i < shapes.Length; i++) shapes[i] = found.OfShape(structure.shapes[i]);
            foreach (var element in structure.elements)
            {
                var (whole, parts, large) = shapes[element.shape];
                var decoration = element.decoration > 0 ? structure.decorations[element.decoration - 1] : null;
                found.Count(First(whole, decoration == null ? MergedFault.None : found.OfAll(decoration.mesh, 0, decoration.materials)), true);
                for (int k = 0; k < parts.Length; k++)
                {
                    var fault = First(parts[k], decoration == null ? MergedFault.None : found.OfDecoration(decoration, k));
                    found.Count(fault, false);
                    if (fault == MergedFault.None && large[k]) found.Large++;
                }
            }

            return found;
        }

        /// <summary>Says how many cannot be merged for what lies in their meshes, and what to do about it: a line for each reason.</summary>
        /// <returns>The lines. (What is see-through is not among them: that is as it should be.)</returns>
        internal IEnumerable<string> ToMend() => why.Where(w => w.Key != MergedFault.SeeThrough).Select(w => $"{HowMany(w.Value)} drawn one by one although Merge Draws is on: {Reason(w.Key)}");

        /// <summary>How much of it is merged, how much is not and why, in a few lines.</summary>
        /// <param name="byProcessor">The processor merges it, and so only what has few corners.</param>
        /// <returns>The lines.</returns>
        internal string Describe(bool byProcessor)
        {
            var lines = new List<string>();
            if (None) lines.Add($"All {pieces} pieces and {elements} elements can be merged.");
            foreach (var (fault, count) in why) lines.Add($"{HowMany(count)} drawn one by one: {Reason(fault)}");
            if (Large > 0)
                lines.Add($"{Large} of its {pieces} pieces have a great many corners. {(byProcessor ? "The processor merges this building, so they are" : "On the web they are")} drawn one by one, which costs less there than placing so many corners.");
            return string.Join("\n", lines);
        }

        static MergedFault First(MergedFault a, MergedFault b) => a != MergedFault.None ? a : b;

        static string Reason(MergedFault fault) => fault switch
        {
            MergedFault.Unreadable => "their mesh cannot be read. Tick Read/Write in its model's import settings.",
            MergedFault.MoreCoordinates => "their mesh has more than one set of texture coordinates. Take the others out of the mesh if its material does not use them, and bake again.",
            MergedFault.BrightColours => "their vertex colours are brighter than 1, and merged meshes hold no more than that.",
            MergedFault.SeeThrough => "their material is see-through, and what is see-through is sorted by how far away it is. This is as it should be.",
            _ => "their mesh has no normals, tangents or texture coordinates, or holds something besides those and vertex colours. Set normals and tangents to Import or Calculate in its model's import settings, and bake again.",
        };

        string HowMany((int elements, int pieces) count)
        {
            string whole = $"{count.elements} of its {elements} elements", broken = $"{count.pieces} of its {pieces} pieces";
            return count.elements == 0 ? $"{broken} are" : count.pieces == 0 ? $"{whole} are, while whole," : $"{broken} and, while whole, {whole} are";
        }

        void Count(MergedFault fault, bool whole)
        {
            if (whole) elements++;
            else pieces++;
            if (fault == MergedFault.None) return;
            why.TryGetValue(fault, out var so);
            why[fault] = whole ? (so.elements + 1, so.pieces) : (so.elements, so.pieces + 1);
        }

        (MergedFault whole, MergedFault[] pieces, bool[] large) OfShape(BakedShape shape)
        {
            var parts = new MergedFault[shape.pieces.Length];
            var large = new bool[parts.Length];
            for (int k = 0; k < parts.Length; k++)
            {
                var piece = shape.pieces[k];
                parts[k] = First(OfPart(shape.pieceMesh, piece.subMeshSurface, shape.surface), OfPart(shape.pieceMesh, piece.subMeshInside, shape.inside));
                large[k] = IsLarge(shape.pieceMesh, piece.subMeshSurface, shape.surface) || IsLarge(shape.pieceMesh, piece.subMeshInside, shape.inside);
            }

            return (OfAll(shape.whole, 0, shape.wholeMaterials), parts, large);
        }

        // (A shader that puts pieces in their places takes larger ones: see PlacedDraw.)
        bool IsLarge(Mesh mesh, int sub, int material) =>
            mesh && sub >= 0 && mesh.GetSubMesh(sub).vertexCount > (material >= 0 && material < canPlace.Length && canPlace[material] ? PlacedDraw.MostCorners : BuildingDraw.MostCorners);

        MergedFault OfDecoration(BakedDecoration decoration, int piece)
        {
            var fault = MergedFault.None;
            for (int i = decoration.firstPart[piece]; i < decoration.firstPart[piece + 1]; i++)
                fault = First(fault, OfPart(decoration.mesh, decoration.materials.Length + i, decoration.partMaterials[i]));
            return fault;
        }

        // Of sub-meshes one after the other, each in a material of its own.
        MergedFault OfAll(Mesh mesh, int first, int[] materials)
        {
            var fault = MergedFault.None;
            for (int i = 0; i < materials.Length; i++) fault = First(fault, OfPart(mesh, first + i, materials[i]));
            return fault;
        }

        // What is wrong with one sub-mesh, drawn in one material. (One without a mesh or a material is not drawn at all.)
        MergedFault OfPart(Mesh mesh, int sub, int material)
        {
            if (!mesh || sub < 0 || sub >= mesh.subMeshCount || material < 0 || material >= canMerge.Length) return MergedFault.None;
            if (!faults.TryGetValue(mesh, out var its)) faults[mesh] = its = MergedFaults.Of(mesh);
            return its[sub] != MergedFault.None ? its[sub] : canMerge[material] || !structure.materials[material] ? MergedFault.None : MergedFault.SeeThrough;
        }
    }
}
