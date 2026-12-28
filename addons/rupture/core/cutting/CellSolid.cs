// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// A solid pre-fractured into cells that partition it exactly: closed convex (or brick) cells with no gap
    /// and no overlap, each cell's outer faces on sub-mesh 0 and its cut faces on sub-mesh 1, and the face
    /// adjacency between them (which cells touch, and over what area). Built off the main thread; nothing
    /// here touches a Unity object.
    /// </summary>
    internal sealed class CellSolid
    {
        /// <summary>The cells, each a closed solid.</summary>
        public readonly List<MeshSlicer.Part> cells;
        /// <summary>Each cell's volume, m3.</summary>
        public readonly float[] volumes;
        /// <summary>Each cell's centre of mass.</summary>
        public readonly Vector3[] centroids;
        /// <summary>Each cell's bounds.</summary>
        public readonly Bounds[] bounds;
        /// <summary>Every shared face: the two cells, its area, its centroid and the way it looks, from a to b (the solid's space).</summary>
        public readonly List<(int a, int b, float area, Vector3 centroid, Vector3 normal)> faces;
        /// <summary>The volume of all the cells, m3.</summary>
        public readonly float totalVolume;

        // For each cell, the cells it shares a face with.
        readonly List<int>[] neighbours;

        /// <summary>How many cells.</summary>
        public int Count => cells.Count;

        CellSolid(List<MeshSlicer.Part> cells)
        {
            this.cells = cells;
            int n = cells.Count;
            volumes = new float[n];
            centroids = new Vector3[n];
            bounds = new Bounds[n];
            neighbours = new List<int>[n];
            for (int i = 0; i < n; i++)
            {
                volumes[i] = MeshSlicer.Volume(cells[i]);
                centroids[i] = MeshSlicer.Centroid(cells[i]);
                bounds[i] = PartBounds(cells[i]);
                neighbours[i] = new List<int>();
                totalVolume += volumes[i];
            }
            faces = Fracture.Faces(cells);
            foreach (var (a, b, _, _, _) in faces)
            {
                neighbours[a].Add(b);
                neighbours[b].Add(a);
            }
        }

        /// <summary>Fracture a closed part with the given settings and gather the cells and their adjacency.</summary>
        public static CellSolid Build(MeshSlicer.Part part, Bounds b, FractureSettings settings)
        {
            var solid = new CellSolid(Fracture.Run(part, b, settings));
            solid.SimplifyBoxes();
            return solid;
        }

        /// <summary>The cells as they are (for cells made some other way).</summary>
        public static CellSolid FromCells(List<MeshSlicer.Part> cells) => new(cells);

        // A cell that is exactly a box is rebuilt as twelve triangles. Cutting leaves a brick's faces in dozens of
        // slivers (72 triangles a brick, measured): six times the arithmetic every time a brick's mesh is made, and six
        // times the triangles drawn and shadowed for every loose brick. Same shape, same surface on each face. (Done
        // after the neighbours were found from the cut faces.)
        void SimplifyBoxes()
        {
            for (int i = 0; i < cells.Count; i++)
                if (IsBox(i) && !BoxMesh.IsPlain(cells[i]) && BoxMesh.TrySidesOf(cells[i], bounds[i], out int[] sides)) cells[i] = BoxMesh.Plain(bounds[i], sides);
        }

        static Bounds PartBounds(MeshSlicer.Part p)
        {
            Vector3 lo = Vector3.one * float.MaxValue, hi = Vector3.one * float.MinValue;
            foreach (var t in p.tris) foreach (var v in t) { lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); }
            Bounds bb = default;
            bb.SetMinMax(lo, hi);
            return bb;
        }

        /// <summary>Glue the given cells into clusters of a few neighbours each (concave chunks).</summary>
        public List<List<int>> Glue(List<int> members, Vector2Int size, int seed)
        {
            var rng = new System.Random(seed);
            var set = new HashSet<int>(members);
            var taken = new HashSet<int>();
            var result = new List<List<int>>();
            var order = new List<int>(members);
            for (int i = order.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
            foreach (int start in order) if (!taken.Contains(start)) result.Add(Cluster(start, rng.Next(size.x, size.y + 1), set, taken, rng));
            return result;
        }

        // A cell with those that lie next to it, one by one, until there are as many as wanted or no more are free.
        List<int> Cluster(int start, int want, HashSet<int> of, HashSet<int> taken, System.Random rng)
        {
            var cluster = new List<int> { start };
            taken.Add(start);
            var frontier = new List<int> { start };
            while (cluster.Count < want && frontier.Count > 0)
            {
                int f = frontier[rng.Next(frontier.Count)], at = neighbours[f].FindIndex(o => of.Contains(o) && !taken.Contains(o));
                if (at < 0) { frontier.Remove(f); continue; }
                int next = neighbours[f][at];
                cluster.Add(next); taken.Add(next); frontier.Add(next);
            }
            return cluster;
        }

        /// <summary>
        /// Weld cells that are all plain boxes (bricks) into one closed mesh with as few faces as it takes:
        /// faces between them dropped, and flat runs of faces merged into single rectangles. A lump of thirty
        /// bricks is then a few dozen rectangles, not three hundred triangles. Null when a cell is not a box.
        /// </summary>
        public MeshSlicer.Part.Arrays WeldBoxes(List<int> members, Matrix4x4 uvFrame) => WeldBoxesPart(members)?.ToArrays(uvFrame);

        /// <summary>As <see cref="WeldBoxes"/>, before it is turned into mesh arrays. Null when a cell is not a box.</summary>
        public MeshSlicer.Part WeldBoxesPart(List<int> members)
        {
            var boxes = new List<(Bounds box, int[] sides)>(members.Count);
            foreach (int i in members)
            {
                if (!BoxMesh.IsPlain(cells[i]) || !BoxMesh.TrySidesOf(cells[i], bounds[i], out int[] sides)) return null;
                boxes.Add((bounds[i], sides));
            }

            return BoxMesh.Weld(boxes);
        }

        /// <summary>Whether a cell is a plain twelve-triangle box (see <see cref="WeldBoxes"/>).</summary>
        public bool IsPlainBox(int i) => BoxMesh.IsPlain(cells[i]) && IsBox(i);

        // Whether a cell is (nearly) a box aligned with the part's axes: it can collide as a box collider.
        bool IsBox(int i) => volumes[i] > 0.92f * bounds[i].size.x * bounds[i].size.y * bounds[i].size.z;
    }
}
