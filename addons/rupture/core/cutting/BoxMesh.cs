// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Solids made of plain boxes, square to the axes: bricks. As few faces as it takes, each showing the surface it did (0 the
    /// outside, 1 a cut). The six sides of a box are numbered axis by axis, the low side before the high one. Thread-safe.
    /// </summary>
    static class BoxMesh
    {
        const int PlainCorners = 36;       // of twelve triangles
        const long MostCells = 400000;     // of the grid that boxes are welded on

        /// <summary>Whether a solid has just the twelve triangles of a box.</summary>
        /// <param name="solid">A closed solid.</param>
        /// <returns>True if there are twelve; whether they make a box <see cref="TrySidesOf"/> tells.</returns>
        internal static bool IsPlain(MeshSlicer.Part solid) => solid.Outside.Count + solid.Inside.Count == PlainCorners;

        /// <summary>Which surface each of the six sides of a box shows.</summary>
        /// <param name="solid">A closed solid.</param>
        /// <param name="box">Its bounds.</param>
        /// <param name="sides">0 or 1 for each side.</param>
        /// <returns>False if it is no box, or one of its sides is part outside, part cut.</returns>
        internal static bool TrySidesOf(MeshSlicer.Part solid, Bounds box, out int[] sides)
        {
            sides = new[] { -1, -1, -1, -1, -1, -1 };
            float within = 1e-3f + 1e-3f * box.size.magnitude;
            for (int surface = 0; surface < 2; surface++)
            {
                var t = solid.tris[surface];
                for (int i = 0; i < t.Count; i += 3)
                {
                    Vector3 n = Vector3.Cross(t[i + 1] - t[i], t[i + 2] - t[i]);
                    if (n.magnitude < 1e-10f) continue;   // a sliver with no area
                    int side = SideLooking(n / n.magnitude);
                    if (side < 0 || !LiesIn(At(box, side), side / 2, within, t[i], t[i + 1], t[i + 2]) || (sides[side] >= 0 && sides[side] != surface)) return false;
                    sides[side] = surface;
                }
            }

            return System.Array.IndexOf(sides, -1) < 0;
        }

        static bool LiesIn(float plane, int axis, float within, Vector3 a, Vector3 b, Vector3 c) =>
            Mathf.Abs(a[axis] - plane) <= within && Mathf.Abs(b[axis] - plane) <= within && Mathf.Abs(c[axis] - plane) <= within;

        // The side of a box that looks this way, or -1.
        static int SideLooking(Vector3 normal)
        {
            for (int axis = 0; axis < 3; axis++) if (Mathf.Abs(normal[axis]) > 0.999f) return axis * 2 + (normal[axis] > 0f ? 1 : 0);
            return -1;
        }

        static float At(Bounds box, int side) => (side % 2 == 1 ? box.max : box.min)[side / 2];

        /// <summary>A box of twelve triangles.</summary>
        /// <param name="box">Where it is.</param>
        /// <param name="sides">Which surface each side shows.</param>
        /// <returns>The box as a closed solid.</returns>
        internal static MeshSlicer.Part Plain(Bounds box, int[] sides)
        {
            var made = new MeshSlicer.Part();
            for (int side = 0; side < 6; side++) AddRectangle(made.tris[sides[side]], side, At(box, side), box.min, box.max);
            return made;
        }

        // A rectangle in the plane of a side, from the low corner to the high one.
        static void AddRectangle(List<Vector3> to, int side, float at, Vector3 low, Vector3 high)
        {
            int axis = side / 2, u = (axis + 1) % 3, v = (axis + 2) % 3;
            low[axis] = at;
            Vector3 alongU = low, alongV = low, far = low;
            alongU[u] = far[u] = high[u];
            alongV[v] = far[v] = high[v];
            if (side % 2 == 1) { to.Add(low); to.Add(alongU); to.Add(far); to.Add(low); to.Add(far); to.Add(alongV); }
            else { to.Add(low); to.Add(far); to.Add(alongU); to.Add(low); to.Add(alongV); to.Add(far); }
        }

        /// <summary>Boxes as one solid: the sides between them are left out, and flat runs of what shows become single rectangles.</summary>
        /// <param name="boxes">Each box, and which surface its sides show.</param>
        /// <returns>The solid. Null: they are too many to weld.</returns>
        internal static MeshSlicer.Part Weld(List<(Bounds box, int[] sides)> boxes)
        {
            var grid = new Grid(boxes);
            return grid.Cells > 0 && grid.Cells <= MostCells ? grid.ToPart() : null;
        }

        // The boxes on a grid with a line at every side of any of them.
        sealed class Grid
        {
            readonly List<(Bounds box, int[] sides)> boxes;
            readonly List<float>[] lines = new List<float>[3];
            readonly int[] count = new int[3];
            int[] filled;   // for each cell the box that fills it, counted from 1

            internal Grid(List<(Bounds box, int[] sides)> boxes)
            {
                this.boxes = boxes;
                for (int axis = 0; axis < 3; axis++)
                {
                    var sides = new List<float>();
                    foreach (var (box, _) in boxes) { sides.Add(box.min[axis]); sides.Add(box.max[axis]); }
                    lines[axis] = Distinct(sides);
                    count[axis] = lines[axis].Count - 1;
                }
            }

            internal long Cells => (long)count[0] * count[1] * count[2];

            static List<float> Distinct(List<float> values)
            {
                values.Sort();
                var found = new List<float>();
                foreach (float v in values) if (found.Count == 0 || v - found[^1] > 1e-4f) found.Add(v);
                return found;
            }

            static int Nearest(List<float> among, float value)
            {
                int best = 0;
                for (int i = 1; i < among.Count; i++) if (Mathf.Abs(among[i] - value) < Mathf.Abs(among[best] - value)) best = i;
                return best;
            }

            Vector3Int Cell(Vector3 p) => new(Nearest(lines[0], p.x), Nearest(lines[1], p.y), Nearest(lines[2], p.z));

            int Index(int x, int y, int z) => (x * count[1] + y) * count[2] + z;

            void Fill()
            {
                filled = new int[Cells];
                for (int n = 0; n < boxes.Count; n++)
                {
                    Vector3Int from = Cell(boxes[n].box.min), to = Cell(boxes[n].box.max);
                    for (int x = from.x; x < to.x; x++) for (int y = from.y; y < to.y; y++) for (int z = from.z; z < to.z; z++) filled[Index(x, y, z)] = n + 1;
                }
            }

            int FilledAt(Vector3Int at)
            {
                for (int axis = 0; axis < 3; axis++) if (at[axis] < 0 || at[axis] >= count[axis]) return 0;
                return filled[Index(at.x, at.y, at.z)];
            }

            internal MeshSlicer.Part ToPart()
            {
                Fill();
                var part = new MeshSlicer.Part();
                for (int side = 0; side < 6; side++)
                {
                    var shows = new int[count[(side / 2 + 1) % 3] * count[(side / 2 + 2) % 3]];
                    for (int layer = 0; layer < count[side / 2]; layer++)
                        if (Look(side, layer, shows)) Cover(side, lines[side / 2][layer + side % 2], shows, part);
                }

                return part;
            }

            // What shows of one layer of cells from one side, row by row: 1 and up for the surface, 0 where there is nothing or something lies against it.
            bool Look(int side, int layer, int[] shows)
            {
                int axis = side / 2, u = (axis + 1) % 3, v = (axis + 2) % 3;
                bool any = false;
                Vector3Int here = default, next = default;
                here[axis] = layer;
                next[axis] = layer + (side % 2 == 1 ? 1 : -1);
                for (here[u] = 0; here[u] < count[u]; here[u]++)
                    for (here[v] = 0; here[v] < count[v]; here[v]++)
                    {
                        next[u] = here[u];
                        next[v] = here[v];
                        int box = FilledAt(here);
                        int surface = box != 0 && FilledAt(next) == 0 ? boxes[box - 1].sides[side] + 1 : 0;
                        shows[here[u] * count[v] + here[v]] = surface;
                        any |= surface != 0;
                    }

                return any;
            }

            // Covers what shows with rectangles, each as large as it goes.
            void Cover(int side, float at, int[] shows, MeshSlicer.Part part)
            {
                int u = (side / 2 + 1) % 3, v = (side / 2 + 2) % 3, row = count[v];
                for (int a = 0; a < count[u]; a++)
                    for (int b = 0; b < row; b++)
                    {
                        int surface = shows[a * row + b];
                        if (surface == 0) continue;
                        var (high, wide) = Grow(shows, row, a, b);
                        for (int i = 0; i < high; i++) System.Array.Clear(shows, (a + i) * row + b, wide);
                        Vector3 low = default, far = default;
                        low[u] = lines[u][a]; low[v] = lines[v][b];
                        far[u] = lines[u][a + high]; far[v] = lines[v][b + wide];
                        AddRectangle(part.tris[surface - 1], side, at, low, far);
                    }
            }

            // How far a rectangle that shows one surface goes from a cell: first along the second direction, then along the first.
            static (int high, int wide) Grow(int[] shows, int row, int a, int b)
            {
                int from = a * row + b, surface = shows[from], wide = 1, high = 1;
                while (b + wide < row && shows[from + wide] == surface) wide++;
                while (from + high * row < shows.Length && Alike(from + high * row)) high++;
                return (high, wide);

                bool Alike(int start)
                {
                    for (int k = 0; k < wide; k++) if (shows[start + k] != surface) return false;
                    return true;
                }
            }
        }
    }
}
