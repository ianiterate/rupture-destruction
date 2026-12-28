// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>One of the parts a <see cref="SliceWork"/> cuts an object into, ready to be made.</summary>
    sealed class SlicedPart
    {
        /// <summary>The part itself, to cut again.</summary>
        internal MeshSlicer.Part solid;
        /// <summary>What its mesh is made from.</summary>
        internal MeshSlicer.Part.Arrays arrays;
        /// <summary>The corners of the hull it collides as.</summary>
        internal Vector3[] hull;
        /// <summary>Of a part that is not convex (what is left round a carved hole): the convex blocks it is made of.</summary>
        internal readonly List<MeshSlicer.Part> blocks = new();
        /// <summary>A hull for each of those blocks: it collides as these together.</summary>
        internal readonly List<Vector3[]> hulls = new();
        /// <summary>Where it lies: 0 above the plane or outside the shape, 1 below the plane or inside the shape.</summary>
        internal int side;
        /// <summary>Of an object that keeps its surface: what the part is cut from in its turn.</summary>
        internal CutBody body;
    }
}
