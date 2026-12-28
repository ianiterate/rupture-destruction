// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// What a <see cref="BreakableObject"/> is cut from: one or more solids that break as one body, what their
    /// surface looks like, and the decoration on them. Made on the main thread; everything after runs on any.
    /// </summary>
    sealed class CutBody
    {
        /// <summary>One closed solid of the body.</summary>
        public sealed class Solid
        {
            public MeshSlicer.Part part;
            /// <summary>Of its first material: the faces a cut opens in it take that one's inside.</summary>
            public int material;
        }

        /// <summary>Decoration and how small a part of it stays whole.</summary>
        public sealed class Trim
        {
            public List<DecorationCutter.Triangle> triangles;
            public float wholeBelow;
        }

        /// <summary>A piece: what it has of each solid, and all of that as one part, solid after solid.</summary>
        public sealed class Cell
        {
            public MeshSlicer.Part whole;
            public List<Solid> solids;
            /// <summary>For each entry of <see cref="solids"/>, its number in the body.</summary>
            public List<int> of;
            public List<Trim> trims;

            /// <summary>Puts a piece together from its share of each solid.</summary>
            public static Cell From(List<Solid> solids, List<int> of)
            {
                var cell = new Cell { solids = solids, of = of, whole = solids[0].part };
                if (solids.Count == 1) return cell;
                cell.whole = new MeshSlicer.Part();
                foreach (var s in solids) cell.whole.Add(s.part);
                return cell;
            }
        }

        public readonly List<Solid> solids = new();
        public Bounds bounds;
        /// <summary>What its outside looks like. Null: pieces get flat faces, textured in metres.</summary>
        public SurfaceMap surface;
        /// <summary>The number each solid has in <see cref="surface"/>. (A piece cut again may have lost some.)</summary>
        public readonly List<int> numbers = new();
        public readonly List<Trim> trims = new();
        /// <summary>Keep each piece's solids, for pieces that can break again.</summary>
        public bool again;

        /// <summary>Whether its pieces need more than a surface and an inside.</summary>
        public bool Layered => surface != null || trims.Count > 0;

        /// <summary>The solids of a piece, as a body to cut again.</summary>
        public CutBody Of(Cell cell)
        {
            var body = new CutBody { surface = surface, again = again, bounds = Fracture.BoundsOf(cell.whole) };
            body.solids.AddRange(cell.solids);
            foreach (int n in cell.of) body.numbers.Add(numbers[n]);
            if (cell.trims != null) body.trims.AddRange(cell.trims);
            return body;
        }

        /// <summary>The pieces its pattern cuts it into.</summary>
        public List<Cell> Cut(FractureSettings settings)
        {
            if (solids.Count > 1) return Fracture.Together(this, settings);
            var part = solids[0].part;
            var cells = settings.onlyInside is Bounds box ? Fracture.Inside(part, box, settings) : Fracture.Run(part, bounds, settings);
            cells.RemoveAll(c => c.Empty);
            return cells.ConvertAll(c => Cell.From(new List<Solid> { new() { part = c, material = solids[0].material } }, new List<int> { 0 }));
        }

        /// <summary>
        /// The mesh arrays of the pieces: their shape, and what the surface, the materials and the decoration add.
        /// </summary>
        public List<MeshSlicer.Part.Arrays> Shape(List<Cell> cells, Matrix4x4 uvFrame, float gap)
        {
            var arrays = new List<MeshSlicer.Part.Arrays>(cells.Count);
            foreach (var cell in cells)
            {
                var a = cell.whole.ToArrays(uvFrame);
                if (Layered) Dress(a, cell);
                arrays.Add(a);
            }
            if (trims.Count > 0 && cells.Count > 0) Decorate(arrays, cells);
            for (int i = 0; i < arrays.Count; i++)
            {
                float k = arrays[i].ShrinkBy(gap, out var towards);
                if (again && k < 1f) Shrink(cells[i], towards, k);
            }
            return arrays;
        }

        // A piece that can break again is cut from what it has become: as small as its cracks left it.
        static void Shrink(Cell cell, Vector3 towards, float k)
        {
            Vector3 At(Vector3 p) => towards + (p - towards) * k;
            for (int s = 0; s < cell.solids.Count; s++)
            {
                var part = new MeshSlicer.Part();
                for (int t = 0; t < 2; t++) part.tris[t].AddRange(cell.solids[s].part.tris[t].ConvertAll(At));
                cell.solids[s] = new Solid { part = part, material = cell.solids[s].material };
            }
            cell.whole = Cell.From(cell.solids, cell.of).whole;
            if (cell.trims != null) foreach (var trim in cell.trims) trim.triangles = trim.triangles.ConvertAll(t => t.Moved(At));
        }

        // Each triangle's material, and with a surface to keep, how it looked.
        void Dress(MeshSlicer.Part.Arrays a, Cell cell)
        {
            surface?.Prepare(a);
            var outside = new SortedDictionary<int, List<int>>();
            var inside = new SortedDictionary<int, List<int>>();
            static void Put(SortedDictionary<int, List<int>> into, int material, int[] from, int i)
            {
                if (!into.TryGetValue(material, out var list)) into[material] = list = new List<int>();
                list.Add(from[i]); list.Add(from[i + 1]); list.Add(from[i + 2]);
            }
            int outer = 0, inner = 0;
            for (int s = 0; s < cell.solids.Count; s++)
            {
                var solid = cell.solids[s];
                for (int end = outer + solid.part.Outside.Count; outer < end; outer += 3)
                {
                    int m = surface != null ? surface.Dress(a, a.outer[outer], numbers[cell.of[s]]) : solid.material;
                    Put(outside, m < 0 ? solid.material : m, a.outer, outer);
                }
                for (int end = inner + solid.part.Inside.Count; inner < end; inner += 3) Put(inside, solid.material, a.inner, inner);
            }
            a.layers = new List<MeshSlicer.Part.Arrays.Layer>();
            foreach (var (material, list) in outside) a.layers.Add(new MeshSlicer.Part.Arrays.Layer { triangles = list.ToArray(), material = material });
            foreach (var (material, list) in inside) a.layers.Add(new MeshSlicer.Part.Arrays.Layer { triangles = list.ToArray(), material = material, inside = true });
        }

        // Shares the decoration out over the pieces, cut where the cracks run over the surface under it.
        void Decorate(List<MeshSlicer.Part.Arrays> arrays, List<Cell> cells)
        {
            var corners = new List<Vector3>();
            var owner = new List<int>();
            float volume = 0f;
            for (int i = 0; i < cells.Count; i++)
            {
                var t = cells[i].whole.tris[cells[i].whole.Outside.Count > 0 ? 0 : 1];
                corners.AddRange(t);
                for (int k = 0; k + 2 < t.Count; k += 3) owner.Add(i);
                volume += arrays[i].volume;
            }
            var grid = new TriangleGrid(corners.ToArray());
            int Nearest(Vector3 p)
            {
                int on = grid.Nearest(p, float.MaxValue / 4f);
                return on >= 0 ? owner[on] : 0;
            }
            // How large a piece is across: decoration longer than that lies over more than one.
            float across = Mathf.Pow(Mathf.Max(1e-12f, volume / cells.Count), 1f / 3f);
            foreach (var trim in trims)
            {
                float whole = cells.Count == 1 ? float.MaxValue : Mathf.Min(trim.wholeBelow, across);
                var cutter = new DecorationCutter(Nearest, Mathf.Clamp(across * 0.25f, 1e-3f, 0.2f));
                cutter.Add(trim.triangles, whole);
                var share = new Dictionary<int, List<DecorationCutter.Triangle>>();
                foreach (var t in cutter.shared)
                {
                    if (!share.TryGetValue(t.piece, out var list)) share[t.piece] = list = new List<DecorationCutter.Triangle>();
                    list.Add(t);
                }
                foreach (var (piece, list) in share)
                {
                    arrays[piece].Decorate(list);
                    (cells[piece].trims ??= new List<Trim>()).Add(new Trim { triangles = list, wholeBelow = trim.wholeBelow });
                }
            }
        }
    }
}
