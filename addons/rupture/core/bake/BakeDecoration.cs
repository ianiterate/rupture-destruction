// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>Something that sits on a <see cref="BakeElement"/> and is only drawn: tiles, icing, a gutter. It weighs and holds nothing.</summary>
    public class BakeDecoration
    {
        /// <summary>What is drawn. It need not be closed, and may have any number of sub-meshes.</summary>
        public Mesh mesh;
        /// <summary>The material of each sub-mesh.</summary>
        public Material[] materials;
        /// <summary>From the mesh's space to the element's mesh's.</summary>
        public Matrix4x4 toElement = Matrix4x4.identity;
        /// <summary>A part no longer than this (m) goes whole with the nearest piece; a longer one is divided where the pieces are.</summary>
        public float wholeBelow = 0.5f;
    }
}
