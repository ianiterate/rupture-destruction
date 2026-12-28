// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // Breaking only inside a box: the part of the mesh inside it is cut out and fractured, and what is left
    // round it stays in a few large pieces.
    public static partial class Fracture
    {
        /// <summary>
        /// Fracture only what lies inside <paramref name="box"/>: the mesh is cut along the box's faces, the
        /// part inside is fractured with the settings, and the parts outside are returned whole after the
        /// fragments. A box that misses the mesh returns the mesh uncut.
        /// </summary>
        /// <param name="part">The closed part to fracture.</param>
        /// <param name="box">The region that breaks, in the part's space.</param>
        /// <param name="s">The fracture settings, used inside the box.</param>
        /// <returns>The fragments, then the parts left whole.</returns>
        public static List<MeshSlicer.Part> Inside(MeshSlicer.Part part, Bounds box, FractureSettings s)
        {
            var rest = new List<MeshSlicer.Part>();
            var inner = part;
            for (int face = 0; face < 6 && inner != null; face++)
            {
                Vector3 normal = Vector3.zero;
                normal[face / 2] = face % 2 == 0 ? 1f : -1f;
                var plane = new Plane(normal, face % 2 == 0 ? box.max : box.min);
                if (MeshSlicer.Slice(inner, plane, out var outside, out var inside))
                {
                    rest.AddRange(MeshSlicer.Islands(outside));
                    inner = inside;
                }
                else if (plane.GetSide(MeshSlicer.Centroid(inner)))
                {
                    // All of what is left lies outside this face: nothing is inside the box.
                    rest.Add(inner);
                    inner = null;
                }
            }
            var cells = inner != null ? Run(inner, BoundsOf(inner), s) : new List<MeshSlicer.Part>();
            rest.RemoveAll(p => p.Empty || MeshSlicer.Volume(p) < s.minVolume);
            cells.AddRange(rest);
            return cells;
        }
    }
}
