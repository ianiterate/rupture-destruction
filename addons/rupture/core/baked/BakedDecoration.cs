// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>What sits on an element and is only drawn (tiles, icing, a gutter), shared out over the element's pieces. In the element's shape's own space.</summary>
    [Serializable]
    public class BakedDecoration
    {
        /// <summary>All of it: first one sub-mesh for each material, with everything in that material; then the parts, one for each piece and material.</summary>
        [Tooltip("All of it: first one sub-mesh for each material, with everything in that material; then the parts, one for each piece and material.")]
        public Mesh mesh;
        /// <summary>The materials of the first sub-meshes (indices into the structure's materials).</summary>
        [Tooltip("The materials of the first sub-meshes (indices into the structure's materials).")]
        public int[] materials = Array.Empty<int>();
        /// <summary>The material of each part (indices into the structure's materials). Part i is sub-mesh materials.Length + i.</summary>
        [Tooltip("The material of each part (indices into the structure's materials). Part i is sub-mesh materials.Length + i.")]
        public int[] partMaterials = Array.Empty<int>();
        /// <summary>For each piece of the shape its first part, and one more number for the end: piece k has the parts from firstPart[k] up to firstPart[k + 1].</summary>
        [Tooltip("For each piece of the shape its first part, and one more number for the end: piece k has the parts from firstPart[k] up to firstPart[k + 1].")]
        public int[] firstPart = Array.Empty<int>();
    }
}
