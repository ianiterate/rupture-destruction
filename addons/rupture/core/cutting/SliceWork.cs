// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Works out what a plane or a shape cuts a <see cref="BreakableObject"/> into. It is made on the main thread and
    /// touches no Unity object after that, so the cutting runs on any.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "S1168", Justification = "Null is an answer of its own: the cut misses. An empty list is an object that is carved away whole.")]
    sealed class SliceWork
    {
        const int Outside = 0, Inside = 1;    // the sides of a shape; of a plane: above and below it
        const float Crumb = 1e-5f;            // of the whole: smaller parts are left out
        const float LeastBlock = 1e-7f;       // m3: smaller blocks get no collider

        readonly MeshSlicer.Part solid;
        readonly List<MeshSlicer.Part> blocks;
        readonly CutBody layers;
        readonly InsideLook look;
        readonly float least;

        /// <summary>Initializes a new instance of the <see cref="SliceWork"/> class.</summary>
        /// <param name="solid">The object as one closed solid, at its real size.</param>
        /// <param name="blocks">The convex blocks it collides as, if it is not convex itself. Null: it collides as one hull.</param>
        /// <param name="layers">What it is cut from when it keeps its surface or is several solids. Null: the plain solid will do.</param>
        /// <param name="look">How its broken faces look.</param>
        /// <param name="volume">How big all of it is, m3.</param>
        internal SliceWork(MeshSlicer.Part solid, List<MeshSlicer.Part> blocks, CutBody layers, InsideLook look, float volume)
        {
            this.solid = solid;
            this.blocks = blocks;
            this.layers = layers;
            this.look = look;
            least = Mathf.Max(1e-9f, volume) * Crumb;
        }

        /// <summary>Cuts it in two along a plane.</summary>
        /// <param name="plane">The plane, in the space the solid is in.</param>
        /// <returns>The parts either side, or null if the plane misses it.</returns>
        internal List<SlicedPart> Along(Plane plane)
        {
            var parts = layers != null ? SliceLayers(plane) : SliceSolid(plane);
            if (parts.Count == 0) return null;
            if (blocks == null) return parts;
            // Its blocks are cut along the same plane, and each side's parts take those that lie in them.
            List<MeshSlicer.Part> above = new(), below = new();
            foreach (var block in blocks)
            {
                if (MeshSlicer.Slice(block, plane, out var top, out var bottom))
                {
                    above.Add(top);
                    below.Add(bottom);
                }
                else (MeshSlicer.Side(block, plane) > 0f ? above : below).Add(block);
            }

            ShareOut(above, parts, Outside);
            ShareOut(below, parts, Inside);
            return parts;
        }

        List<SlicedPart> SliceSolid(Plane plane)
        {
            var parts = new List<SlicedPart>();
            if (!MeshSlicer.Slice(solid, plane, out var above, out var below)) return parts;
            Add(MeshSlicer.Islands(above), parts, Outside);
            Add(MeshSlicer.Islands(below), parts, Inside);
            return parts;
        }

        // Each solid is cut by itself, and what is left of them either side makes the parts.
        List<SlicedPart> SliceLayers(Plane plane)
        {
            var sides = NoSides();
            for (int i = 0; i < layers.solids.Count; i++)
            {
                var one = layers.solids[i].part;
                if (MeshSlicer.Slice(one, plane, out var above, out var below))
                {
                    sides[Outside].Add((above, i));
                    sides[Inside].Add((below, i));
                }
                else sides[MeshSlicer.Side(one, plane) > 0f ? Outside : Inside].Add((one, i));
            }

            return sides[Outside].Count == 0 || sides[Inside].Count == 0 ? new List<SlicedPart>() : Shaped(sides);
        }

        /// <summary>Cuts it with a convex shape.</summary>
        /// <param name="planes">The shape's planes, facing outward, in the space the solid is in.</param>
        /// <param name="mode">Which side of the shape stays.</param>
        /// <returns>The parts that stay, which may be none, or null if the shape misses it or would leave it as it is.</returns>
        internal List<SlicedPart> With(List<Plane> planes, ShapeCut mode)
        {
            if (planes.Count == 0) return null;
            // What is left round a hole is not convex: it collides as the convex blocks it was cut off in.
            List<MeshSlicer.Part> outer = new(), inner = new();
            var parts = layers != null ? CarveLayers(planes, mode, outer, inner) : CarveSolid(planes, mode, outer, inner);
            if (parts == null || parts.Count == 0) return parts;
            if (blocks != null)
            {
                // It was not convex before either: each block it had is cut with the shape in its turn.
                outer.Clear();
                inner.Clear();
                foreach (var block in blocks) Carve(block, planes, outer, inner);
            }

            ShareOut(outer, parts, Outside);
            ShareOut(inner, parts, Inside);
            return parts;
        }

        List<SlicedPart> CarveSolid(List<Plane> planes, ShapeCut mode, List<MeshSlicer.Part> outer, List<MeshSlicer.Part> inner)
        {
            var (outside, inside) = Carve(solid, planes, outer, inner);
            if (outside.Empty || inside.Empty) return OnOneSide(mode, !inside.Empty);
            var parts = new List<SlicedPart>();
            if (mode != ShapeCut.Carve) Add(MeshSlicer.Islands(inside), parts, Inside);
            if (mode != ShapeCut.Keep) Add(MeshSlicer.Separate(outside), parts, Outside);
            return parts;
        }

        List<SlicedPart> CarveLayers(List<Plane> planes, ShapeCut mode, List<MeshSlicer.Part> outer, List<MeshSlicer.Part> inner)
        {
            var sides = NoSides();
            for (int i = 0; i < layers.solids.Count; i++)
            {
                var (outside, inside) = Carve(layers.solids[i].part, planes, outer, inner);
                if (!outside.Empty) sides[Outside].Add((outside, i));
                if (!inside.Empty) sides[Inside].Add((inside, i));
            }

            if (sides[Outside].Count == 0 || sides[Inside].Count == 0) return OnOneSide(mode, sides[Inside].Count > 0);
            if (mode == ShapeCut.Carve) sides[Inside].Clear();
            if (mode == ShapeCut.Keep) sides[Outside].Clear();
            return Shaped(sides);
        }

        // All of it lies on one side of the shape. Carved away whole, nothing of it stays; otherwise it is left alone.
        static List<SlicedPart> OnOneSide(ShapeCut mode, bool inside) => mode == ShapeCut.Carve && inside ? new List<SlicedPart>() : null;

        // What of a part lies outside a shape and inside it, and the convex blocks that each is.
        static (MeshSlicer.Part outside, MeshSlicer.Part inside) Carve(MeshSlicer.Part part, List<Plane> planes, List<MeshSlicer.Part> outer, List<MeshSlicer.Part> inner)
        {
            if (MeshSlicer.Carve(part, planes, out var inside, out var outside, out var cutOff)) outer.AddRange(cutOff);
            else if (!outside.Empty) outer.Add(outside);
            if (!inside.Empty) inner.Add(inside);
            return (outside, inside);
        }

        static List<(MeshSlicer.Part, int)>[] NoSides() => new List<(MeshSlicer.Part, int)>[] { new(), new() };

        void Add(List<MeshSlicer.Part> islands, List<SlicedPart> parts, int side)
        {
            foreach (var island in islands)
            {
                if (island.Empty) continue;
                var arrays = island.ToArrays(Matrix4x4.identity);
                if (arrays.volume >= least) parts.Add(Part(island, arrays, side));
            }
        }

        SlicedPart Part(MeshSlicer.Part from, MeshSlicer.Part.Arrays arrays, int side)
        {
            look.Give(arrays);
            return new SlicedPart { solid = from, arrays = arrays, hull = arrays.LightHull(), side = side };
        }

        // The parts that several solids come to either side, as they will look.
        List<SlicedPart> Shaped(List<(MeshSlicer.Part, int)>[] sides)
        {
            var cells = new List<CutBody.Cell>();
            var sideOf = new List<int>();
            for (int side = 0; side < sides.Length; side++)
            {
                if (sides[side].Count == 0) continue;
                foreach (var held in Fracture.Apart(sides[side]))
                {
                    var cell = Fracture.ToCell(layers, held);
                    if (MeshSlicer.Volume(cell.whole) < least) continue;
                    cells.Add(cell);
                    sideOf.Add(side);
                }
            }

            var arrays = layers.Shape(cells, Matrix4x4.identity, 0f);
            var parts = new List<SlicedPart>();
            for (int i = 0; i < cells.Count; i++)
            {
                var part = Part(cells[i].whole, arrays[i], sideOf[i]);
                part.body = layers.Of(cells[i]);
                parts.Add(part);
            }

            return parts;
        }

        // Shares convex blocks out among the parts of one side: each takes the blocks that lie in it, and a part of
        // more than one block collides as its blocks.
        static void ShareOut(List<MeshSlicer.Part> blocks, List<SlicedPart> parts, int side)
        {
            var mine = parts.FindAll(p => p.side == side);
            if (mine.Count == 0) return;
            foreach (var block in blocks)
            {
                if (block.Empty || MeshSlicer.Volume(block) < LeastBlock) continue;
                var owner = mine.Count == 1 ? mine[0] : mine.Find(p => MeshSlicer.Contains(p.solid, MeshSlicer.Centroid(block)));
                owner?.blocks.Add(block);
            }

            foreach (var part in mine)
            {
                if (part.blocks.Count < 2) part.blocks.Clear();
                foreach (var block in part.blocks)
                {
                    var hull = block.ToArrays(Matrix4x4.identity).LightHull();
                    if (hull.Length >= 4) part.hulls.Add(hull);
                }
            }
        }
    }
}
