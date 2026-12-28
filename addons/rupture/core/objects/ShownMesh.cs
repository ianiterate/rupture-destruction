// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>The mesh that an object shows.</summary>
    static class ShownMesh
    {
        /// <summary>The mesh in an object's Mesh Filter.</summary>
        /// <param name="of">The object.</param>
        /// <returns>Null: it has none.</returns>
        internal static Mesh Of(GameObject of) => of.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;

        /// <summary>The same, or for an object without a Mesh Filter the mesh in its Skinned Mesh Renderer.</summary>
        /// <param name="of">The object.</param>
        /// <returns>Null: it has none.</returns>
        internal static Mesh OrSkin(GameObject of)
        {
            if (of.TryGetComponent<MeshFilter>(out var filter)) return filter.sharedMesh;
            return of.TryGetComponent<SkinnedMeshRenderer>(out var skin) ? skin.sharedMesh : null;
        }
    }
}
