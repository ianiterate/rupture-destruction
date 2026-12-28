// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // Cells round points: what lies nearer to a point than to any other.
    public static partial class Fracture
    {
        /// <summary>
        /// Cut a closed part into Voronoi cells around the seeds (in the part's space, measured in the
        /// stretched cell space). Each cell is clipped by the bisector planes to its neighbours, nearest first,
        /// until the rest are too far away to reach it, so no two cells overlap however the seeds crowd.
        /// Returns closed parts; cells smaller than minVolume are merged away by being left out of the
        /// cut, so no slivers.
        /// </summary>
        public static List<MeshSlicer.Part> Voronoi(MeshSlicer.Part part, List<Vector3> seeds, Vector3 stretch, int neighbours = int.MaxValue, float minVolume = 2e-4f)
        {
            using var run = CutRun.Begin(null, part);
            var cells = new List<MeshSlicer.Part>();
            var round = new Seeds(seeds, stretch);
            for (int i = 0; i < round.Count; i++)
            {
                var cell = round.CellOf(part, i, neighbours);
                if (cell != null && !cell.Empty && MeshSlicer.Volume(cell) >= minVolume) cells.Add(cell);
            }

            return cells;
        }

        // The points that cells are cut round, in the part's space and in the stretched one that distances are measured in.
        sealed class Seeds
        {
            readonly List<Vector3> at = new();
            readonly Vector3[] stretched;
            readonly Vector3 stretch;
            readonly List<int> others = new();

            /// <summary>Initializes a new instance of the <see cref="Seeds"/> class.</summary>
            internal Seeds(List<Vector3> points, Vector3 stretch)
            {
                this.stretch = stretch;
                // Seeds closer than 1 cm would give a degenerate bisector and two overlapping cells.
                foreach (var p in points) if (!at.Exists(q => (p - q).sqrMagnitude < 1e-4f)) at.Add(p);
                stretched = new Vector3[at.Count];
                for (int i = 0; i < stretched.Length; i++) stretched[i] = Vector3.Scale(at[i], stretch);
            }

            internal int Count => at.Count;

            // What of a part lies nearer to one seed than to any other. Null: nothing.
            internal MeshSlicer.Part CellOf(MeshSlicer.Part part, int i, int neighbours)
            {
                OrderOthers(i);
                var cell = part;
                float reach = Reach(cell, i);
                for (int k = 0; k < others.Count && k < neighbours; k++)
                {
                    int j = others[k];
                    // A seed more than twice as far as the cell's farthest corner cannot take any of it.
                    if (SquaredBetween(i, j) > 4f * reach) break;
                    var plane = Between(i, j);
                    // Most bisectors miss the cell entirely: check the vertex range before slicing.
                    Range(cell, plane, out float lo, out float hi);
                    if (hi <= 1e-5f) continue;              // cell already wholly on this side
                    if (lo >= -1e-5f) return null;          // wholly on the neighbour's side
                    if (SliceRobust(ref cell, plane)) reach = Reach(cell, i);
                    else if (cell == null) return null;
                }

                return cell;
            }

            // The other seeds, nearest first.
            void OrderOthers(int i)
            {
                others.Clear();
                for (int j = 0; j < Count; j++) if (j != i) others.Add(j);
                others.Sort((a, c) => SquaredBetween(i, a).CompareTo(SquaredBetween(i, c)));
            }

            // Squared, in the stretched space.
            float SquaredBetween(int i, int j) => (stretched[j] - stretched[i]).sqrMagnitude;

            // The plane halfway between two seeds in the stretched space, mapped back to the part's: its normal by the stretch, its middle by the inverse.
            Plane Between(int i, int j)
            {
                Vector3 normal = Vector3.Scale((stretched[j] - stretched[i]).normalized, stretch).normalized;
                return new Plane(normal, (at[i] + at[j]) * 0.5f);
            }

            // The squared distance from a seed to a part's farthest corner, in the stretched space.
            float Reach(MeshSlicer.Part part, int i)
            {
                float far = 0f;
                for (int t = 0; t < 2; t++)
                    foreach (var v in part.tris[t]) far = Mathf.Max(far, (Vector3.Scale(v, stretch) - stretched[i]).sqrMagnitude);
                return far;
            }
        }
    }
}
