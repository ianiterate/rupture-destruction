// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Editor
{
    /// <summary>Cuts one element of a building into its pieces: their meshes, hulls and weights, and what holds them to each other.</summary>
    internal sealed partial class ShapeCutter
    {
        const float LooksOneWay = 0.2f;        // how much of a joint's faces must look the same way for it to have a normal

        readonly BakeElement element;
        readonly BakeOptions options;
        readonly CellSolid solid;
        readonly List<List<int>> groups;       // the cells of each piece
        readonly int[] pieceOf;                // the piece of each cell
        readonly float scale;                  // how much larger the element stands in the building than it is, by volume
        readonly SurfaceMap look;              // of the element's own mesh, for its pieces to keep; null: they do not

        readonly Drawing drawn = new();        // all pieces, one after another
        readonly List<Vector3> hulls = new();  // and their corners

        ShapeCutter(BakeElement element, BakeOptions options, int seed)
        {
            this.element = element;
            this.options = options;
            scale = Mathf.Abs(element.toStructure.determinant);
            solid = Cells(101 + seed * 7);
            groups = Groups(seed + 17);
            pieceOf = new int[solid.Count];
            for (int g = 0; g < groups.Count; g++)
                foreach (int c in groups[g]) pieceOf[c] = g;
            look = element.keepSurface ? LookOf(element.mesh) : null;
        }

        /// <summary>Cuts an element. The materials it is drawn with are left for the caller to fill in.</summary>
        /// <param name="element">The element.</param>
        /// <param name="options">How the building is cut.</param>
        /// <param name="seed">Another number cuts it another way.</param>
        /// <returns>The shape: its piece mesh is new, its whole is the element's own.</returns>
        internal static BakedShape Cut(BakeElement element, BakeOptions options, int seed) => new ShapeCutter(element, options, seed).Make();

        /// <summary>How many pieces an element is to be cut into: as many as its weight asks for (a floor slab many, a mullion two).</summary>
        /// <param name="element">The element.</param>
        /// <param name="mass">What it weighs, kg.</param>
        /// <param name="options">How the building is cut.</param>
        /// <returns>At least 2, unless it says itself how many.</returns>
        internal static int PiecesFor(BakeElement element, float mass, BakeOptions options) =>
            element.pieces > 0 ? element.pieces : Mathf.Clamp(Mathf.RoundToInt(mass / Mathf.Max(1f, options.pieceMass)), Mathf.Max(2, LeastFor(element, options)), Mathf.Max(2, options.maxPieces, LeastFor(element, options)));

        static int LeastFor(BakeElement element, BakeOptions options) => element.material.behaviour == BreakBehaviour.Glass ? options.glassPieces : 0;

        BakedShape Make()
        {
            var shape = new BakedShape { whole = element.mesh, bounds = element.mesh.bounds, volume = solid.totalVolume, pieces = new BakedPiece[groups.Count] };
            for (int g = 0; g < groups.Count; g++) shape.pieces[g] = PieceOf(solid, groups[g], groups.Count > 1 ? 1f : 0f, drawn);
            shape.pieceMesh = drawn.Made(element.name + " pieces");
            if (options.smallerPieces > 1) CutSmaller(shape);
            shape.hullPoints = hulls.ToArray();
            var links = Links();
            StructureBaker.LinkLoose(shape, links, element.material.tensile, Mathf.Pow(scale, 2f / 3f));
            shape.links = links.ToArray();
            return shape;
        }

        // The element cut in its own pattern, or its material's with every setting that shapes it (rings, rays, thin bias and the rest).
        CellSolid Cells(int seed)
        {
            var part = MeshSlicer.FromMesh(element.mesh);
            if (element.whole) return CellSolid.FromCells(new List<MeshSlicer.Part> { part });
            var bounds = element.mesh.bounds;
            var pattern = element.pattern != null ? element.pattern.Clone() : element.material.style.ToSettings(bounds);
            pattern.of = element.name;
            pattern.seed = seed;
            pattern.pieces = PiecesFor(element, MeshSlicer.Volume(part) * scale * element.material.density, options);
            if (pattern.focus == Vector3.zero) pattern.focus = bounds.center;
            return CellSolid.Build(part, bounds, pattern);
        }

        // Cells lighter than a piece should be (bricks) are glued into lumps of that weight: the lump's
        // outline follows the cells, so masonry comes apart along stepped, toothed edges.
        List<List<int>> Groups(int seed)
        {
            var all = new List<int>();
            for (int i = 0; i < solid.Count; i++) all.Add(i);
            float mass = solid.totalVolume * scale * element.material.density, cellMass = mass / Mathf.Max(1, solid.Count);
            // (As heavy as any other piece, unless it is to be cut into so many.)
            int least = LeastFor(element, options);
            float lump = element.pieces > 0 ? mass / element.pieces : least > 0 ? Mathf.Min(options.pieceMass, mass / least) : options.pieceMass;
            if (cellMass >= lump * 0.5f || solid.Count <= 1) return all.ConvertAll(i => new List<int> { i });
            int n = Mathf.Max(2, Mathf.RoundToInt(lump / Mathf.Max(0.01f, cellMass)));
            return solid.Glue(all, new Vector2Int(Mathf.Max(2, Mathf.RoundToInt(n * 0.6f)), Mathf.RoundToInt(n * 1.6f)), seed);
        }

        // coarse: how coarsely its cut faces are roughened. 0: it has none.
        BakedPiece PieceOf(CellSolid solid, List<int> group, float coarse, Drawing drawn)
        {
            var arrays = ArraysOf(solid, group, coarse);
            if (look != null)
            {
                look.Prepare(arrays);
                for (int i = 0; i + 2 < arrays.outer.Length; i += 3) look.Dress(arrays, arrays.outer[i], 0);
                drawn.kept.Add(arrays);
            }
            BakedPiece piece = default;
            (piece.subMeshSurface, piece.subMeshInside) = drawn.Add(arrays);
            Vector3 sum = Vector3.zero;
            piece.bounds = solid.bounds[group[0]];
            foreach (int c in group)
            {
                piece.volume += solid.volumes[c];
                sum += solid.centroids[c] * solid.volumes[c];
                piece.bounds.Encapsulate(solid.bounds[c]);
            }
            piece.centre = sum / Mathf.Max(piece.volume, 1e-9f);
            GiveHull(ref piece, arrays.hull);
            return piece;
        }

        // Lumps of bricks are welded with their flat faces merged; anything else face by face.
        MeshSlicer.Part.Arrays ArraysOf(CellSolid solid, List<int> group, float coarse)
        {
            var bricks = group.Count > 1 ? solid.WeldBoxes(group, element.uvFrame) : null;
            if (bricks == null && group.Count > 2) bricks = MostlyBricks(solid, group);
            if (bricks != null) return bricks;
            var welded = Weld(solid, group);
            // Cut faces are roughened: broken concrete is ragged, not sliced. (The hulls stay simple.)
            if (options.roughness > 0f && !element.whole && !element.smoothCuts && coarse > 0f) welded = RoughFaces.Of(welded, options.roughness, options.roughGrain, coarse);
            return welded.ToArrays(element.uvFrame);
        }

        // A lump of bricks with a few cut ones: the bricks merged, the cut ones as they are. Null: it is no such lump.
        MeshSlicer.Part.Arrays MostlyBricks(CellSolid solid, List<int> group)
        {
            var bricks = group.FindAll(solid.IsPlainBox);
            var part = bricks.Count > 1 ? solid.WeldBoxesPart(bricks) : null;
            if (part == null) return null;
            var rest = group.FindAll(c => !solid.IsPlainBox(c));
            if (rest.Count > 0) part.Add(Weld(solid, rest));
            return part.ToArrays(element.uvFrame);
        }

        static MeshSlicer.Part Weld(CellSolid solid, List<int> cells) => cells.Count == 1 ? solid.cells[cells[0]] : Fracture.Weld(cells.ConvertAll(c => solid.cells[c]));

        // What it collides as: a box where it nearly is one.
        void GiveHull(ref BakedPiece piece, Vector3[] corners)
        {
            var box = piece.bounds;
            if (piece.volume >= options.boxFill * Geometry.Volume(box))
            {
                piece.hull = HullKind.Box;
                piece.boxCentre = box.center;
                // A little smaller than the piece, so loose pieces do not start wedged into their neighbours.
                piece.boxSize = Vector3.Max(box.size - Vector3.one * 0.02f, box.size * 0.5f);
                return;
            }
            piece.hull = HullKind.Convex;
            piece.hullStart = hulls.Count;
            HullCorners.AddTo(hulls, corners);
            piece.hullCount = hulls.Count - piece.hullStart;
        }

        // What holds its pieces to each other: the cut faces two of them share.
        List<BakedLink> Links()
        {
            var areas = new Dictionary<(int, int), (float area, Vector3 sum, Vector3 looks)>();
            foreach (var (ca, cb, area, centroid, normal) in solid.faces)
            {
                int a = pieceOf[ca], b = pieceOf[cb];
                if (a == b) continue;
                var key = a < b ? (a, b) : (b, a);
                areas.TryGetValue(key, out var e);
                areas[key] = (e.area + area, e.sum + centroid * area, e.looks + normal * (a < b ? area : -area));
            }
            var links = new List<BakedLink>();
            foreach (var kv in areas)
            {
                var (shared, sum, looks) = kv.Value;
                float area = shared * Mathf.Pow(scale, 2f / 3f);
                // (Two lumps that wrap round each other share faces that look every way: such a joint has no normal.)
                var normal = looks.magnitude > shared * LooksOneWay ? looks.normalized : Vector3.zero;
                links.Add(new BakedLink { a = kv.Key.Item1, b = kv.Key.Item2, area = area,
                    point = sum / Mathf.Max(shared, 1e-9f), normal = normal, strength = area * element.material.tensile });
            }
            return links;
        }

        // The look of an element's own mesh: its outside only. (What a mesh has beyond its first sub-mesh is taken for its inside: see MeshSlicer.FromMesh.)
        static SurfaceMap LookOf(Mesh mesh)
        {
            var solidOf = new int[mesh.subMeshCount];
            for (int sub = 1; sub < solidOf.Length; sub++) solidOf[sub] = 1;
            var map = new SurfaceMap.Builder();
            map.Add(new PlacedMesh(mesh, Matrix4x4.identity), 0, solidOf);
            return map.Build(0f);
        }

        // Pieces, one after another, for one mesh: each has a sub-mesh for its outside and one for its inside.
        sealed class Drawing
        {
            public readonly KeptSurface kept = new();
            readonly List<Vector3> vertices = new(), normals = new();
            readonly List<Vector4> tangents = new();
            readonly List<Vector2> uvs = new();
            readonly List<int[]> subs = new();

            // Which two they are. (-1: it has none.)
            public (int surface, int inside) Add(MeshSlicer.Part.Arrays piece)
            {
                int at = vertices.Count, surface = -1, inside = -1;
                vertices.AddRange(piece.vertices); normals.AddRange(piece.normals); tangents.AddRange(piece.tangents); uvs.AddRange(piece.uvs);
                if (piece.outer.Length > 0) { surface = subs.Count; subs.Add(Offset(piece.outer, at)); }
                if (piece.inner.Length > 0) { inside = subs.Count; subs.Add(Offset(piece.inner, at)); }
                return (surface, inside);
            }

            public Mesh Made(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = vertices.Count > MadeMeshes.MostShort ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetTangents(tangents); mesh.SetUVs(0, uvs);
                kept.Set(mesh);
                mesh.subMeshCount = subs.Count;
                for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s, false);
                mesh.RecalculateBounds();
                return mesh;
            }

            static int[] Offset(int[] indices, int by)
            {
                var o = new int[indices.Length];
                for (int i = 0; i < o.Length; i++) o[i] = indices[i] + by;
                return o;
            }
        }

        // What the pieces carry over from it besides normals and one set of UVs, piece after piece.
        sealed class KeptSurface
        {
            readonly List<Color> colours = new();
            readonly List<Vector4>[] more = { null, new(), new(), new() };

            public void Add(MeshSlicer.Part.Arrays piece)
            {
                if (piece.colours != null) colours.AddRange(piece.colours);
                if (piece.moreUvs == null) return;
                for (int channel = 1; channel < more.Length; channel++)
                    if (piece.moreUvs[channel] != null) more[channel].AddRange(piece.moreUvs[channel]);
            }

            public void Set(Mesh mesh)
            {
                if (colours.Count > 0) VertexColours.Set(mesh, colours);
                for (int channel = 1; channel < more.Length; channel++)
                    if (more[channel].Count > 0) mesh.SetUVs(channel, more[channel]);
            }
        }
    }
}
