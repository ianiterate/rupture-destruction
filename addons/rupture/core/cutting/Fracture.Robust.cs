// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // Cutting a cell where the plane goes badly: a hair further on, or in two halves. What still fails is said.
    public static partial class Fracture
    {
        /// <summary>How many cuts failed on this thread (for the tests).</summary>
        [field: ThreadStatic] internal static int Failures { get; private set; }

        static bool FromOpenMesh => CutRun.Now != null && CutRun.Now.IsOpen;

        /// <summary>
        /// Keep the part of the cell below the plane. A plane through existing vertices can leave no clean
        /// cap outline and the cut fails; nudging it by a fraction of a millimetre gets it off them. Where that
        /// does not help the cell is cut in two first, and each half by the plane.
        /// </summary>
        /// <returns>False: nothing is left (the cell is null), or it could not be cut and is as it was.</returns>
        static bool SliceRobust(ref MeshSlicer.Part cell, Plane plane)
        {
            if (Nudged(cell, plane, out var below, out bool clean) && clean) { cell = below; return cell != null; }
            // (Of an open mesh no cut is clean: it is taken as it comes.)
            if (below != null && FromOpenMesh) { cell = below; return true; }
            if (InHalves(cell, plane, out var joined)) { cell = joined; return cell != null; }
            // The mesh has a hole there: its outline is closed with a straight line.
            if (below == null && MeshSlicer.Slice(cell, plane, out _, out var closed, out bool all, true) && all) { cell = closed; return true; }
            Failures++;
            CutRun.Now?.Failed();
            if (below == null) return false;
            cell = below;
            return true;
        }

        // The part below the plane, which may move a hair: null when there is none. False: it cannot be cut.
        // Not clean: the best there is has an outline that did not close.
        static bool Nudged(MeshSlicer.Part cell, Plane plane, out MeshSlicer.Part below, out bool clean)
        {
            below = null;
            MeshSlicer.Part parted = null;
            foreach (float nudge in MeshSlicer.Nudges)
            {
                var p = new Plane(plane.normal, plane.distance + nudge);
                if (MeshSlicer.Slice(cell, p, out var above, out var under, out clean))
                {
                    if (clean) { below = under; return true; }
                    below ??= under;
                    continue;
                }
                // Two bits that only a hair joins come apart there. An open mesh may be just a skin, so of one only crumbs do.
                if (clean && !above.Empty && !under.Empty && (!FromOpenMesh || Crumb(cell, above, under))) parted ??= under;
                clean = true;
                Range(cell, p, out float lo, out float hi);
                if (hi <= 1e-5f) { below = cell; return true; }   // after the nudge the cell is wholly below
                if (lo >= -1e-5f) { below = null; return true; }
            }
            clean = parted != null;
            if (clean) below = parted;
            return below != null;
        }

        // Whether one of the two sides of a cell is less than the thickness of a hair all over it.
        static bool Crumb(MeshSlicer.Part cell, MeshSlicer.Part above, MeshSlicer.Part below) =>
            Mathf.Min(MeshSlicer.Volume(above), MeshSlicer.Volume(below)) < 2e-5f * MeshSlicer.Area(cell);

        // The part below the plane by way of two halves: the cell is parted across the plane, each half is cut,
        // and what is left of them is put together again without the faces between.
        internal static bool InHalves(MeshSlicer.Part cell, Plane plane, out MeshSlicer.Part below)
        {
            below = null;
            var bounds = BoundsOf(cell);
            var (u, v) = Geometry.Sideways(plane.normal);
            for (int turn = 0; turn < 6; turn++)
            {
                float a = (0.13f + turn) * Mathf.PI / 6f;
                Vector3 across = Mathf.Cos(a) * u + Mathf.Sin(a) * v;
                // (A little beside the middle, where a mesh made by hand has its corners.)
                var middle = new Plane(across, bounds.center + across * (bounds.size.magnitude * 0.0137f * (turn - 2.3f)));
                if (!MeshSlicer.Slice(cell, middle, out var one, out var other, out bool clean) || !clean) continue;
                if (!Nudged(one, plane, out var left, out clean) || !clean || !Nudged(other, plane, out var right, out clean) || !clean) continue;
                below = left == null ? right : right == null ? left : Rejoined(left, right, middle);
                return true;
            }
            return false;
        }

        // Two halves put together: the faces they were parted along go.
        static MeshSlicer.Part Rejoined(MeshSlicer.Part one, MeshSlicer.Part other, Plane along)
        {
            var whole = new MeshSlicer.Part();
            foreach (var half in new[] { one, other })
            {
                whole.Outside.AddRange(half.Outside);
                var t = half.Inside;
                for (int i = 0; i + 2 < t.Count; i += 3)
                {
                    bool between = true;
                    for (int k = 0; k < 3; k++) between &= Mathf.Abs(along.GetDistanceToPoint(t[i + k])) < 1e-5f;
                    if (!between) whole.Inside.AddRange(new List<Vector3> { t[i], t[i + 1], t[i + 2] });
                }
            }
            return whole;
        }
    }
}
