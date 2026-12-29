using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Baked
{
    /// <summary>
    /// The shapes in use, one lot for each baked structure: ten copies of a building draw from one, so the
    /// tenth costs the memory of none. The graphics card needs a copy of them; the processor reads the meshes themselves.
    /// </summary>
    static class MergedPools
    {
        static readonly PerStructure<MergedPool> pools = new(Make);
        static readonly PerStructure<MergedViews> views = new(s => new MergedViews(HasColours(s)));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            pools.Clear();
            views.Clear();
        }

        /// <summary>The shapes of a structure, made for its first user.</summary>
        /// <param name="structure">The baked asset.</param>
        /// <param name="forCard">For the graphics card. False: for the processor.</param>
        public static MergedShapes Take(BakedStructure structure, bool forCard) => forCard ? pools.Take(structure) : views.Take(structure);

        /// <summary>Says one user is done with them. Their memory goes with the last.</summary>
        public static void Give(BakedStructure structure, MergedShapes shapes)
        {
            if (shapes is MergedPool pool) pools.Give(structure, pool);
            else views.Give(structure, (MergedViews)shapes);
        }

        // Whether any mesh of the building has vertex colours: only then does what is merged carry any.
        static bool HasColours(BakedStructure s)
        {
            foreach (var shape in s.shapes) if (Coloured(shape.whole) || Coloured(shape.pieceMesh) || Coloured(shape.smallerMesh)) return true;
            foreach (var decoration in s.decorations) if (Coloured(decoration.mesh)) return true;
            return false;

            static bool Coloured(Mesh mesh) => mesh && mesh.HasVertexAttribute(VertexAttribute.Color);
        }

        // Room for every shape of the building, whole and in pieces.
        static MergedPool Make(BakedStructure s)
        {
            int corners = 0, numbers = 0, largest = 0;
            foreach (var shape in s.shapes)
                foreach (var mesh in new[] { shape.whole, shape.pieceMesh, shape.smallerMesh })
                {
                    if (!mesh) continue;
                    corners += mesh.vertexCount;
                    largest = Mathf.Max(largest, mesh.vertexCount);
                    for (int sub = 0; sub < mesh.subMeshCount; sub++) numbers += (int)mesh.GetIndexCount(sub);
                }
            foreach (var decoration in s.decorations)
            {
                if (!decoration.mesh) continue;
                corners += decoration.mesh.vertexCount * 2;   // (as a whole, and part by part)
                largest = Mathf.Max(largest, decoration.mesh.vertexCount);
                for (int sub = 0; sub < decoration.mesh.subMeshCount; sub++) numbers += (int)decoration.mesh.GetIndexCount(sub);
            }
            return new MergedPool(corners + largest, numbers, HasColours(s));
        }
    }
}
