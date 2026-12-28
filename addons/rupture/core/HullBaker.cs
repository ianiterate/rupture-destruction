// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>How Rupture cooks its convex hull colliders, so a shape cooked ahead of time is the one used.</summary>
    internal static class HullBaker
    {
        /// <summary>Cooking options every fragment hull is made and cooked with (they must match for the cooked shape to be used).</summary>
        public const MeshColliderCookingOptions Cooking =
            MeshColliderCookingOptions.CookForFasterSimulation | MeshColliderCookingOptions.EnableMeshCleaning |
            MeshColliderCookingOptions.WeldColocatedVertices | MeshColliderCookingOptions.UseFastMidphase;
    }
}
