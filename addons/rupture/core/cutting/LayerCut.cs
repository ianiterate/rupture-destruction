// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>Parts a wall into layers, from its front to its back. Each comes out as a closed solid, and what was seen of the wall looks as it did.</summary>
    sealed class LayerCut
    {
        readonly CutBody body;
        readonly Bounds box;
        readonly Vector3 front;
        readonly IReadOnlyList<float> thick;

        /// <summary>Initializes a new instance of the <see cref="LayerCut"/> class.</summary>
        /// <param name="mesh">The wall's mesh: closed.</param>
        /// <param name="scale">How large it stands in the scene.</param>
        /// <param name="otherSide">Whether its front is the other side.</param>
        /// <param name="thick">How thick each layer is, m. 0: all that the others leave.</param>
        internal LayerCut(Mesh mesh, Vector3 scale, bool otherSide, IReadOnlyList<float> thick)
        {
            this.thick = thick;
            box = Geometry.Scaled(mesh.bounds, scale);
            front = FrontOf(box, otherSide);
            body = Whole(new PlacedMesh(mesh, Matrix4x4.Scale(scale)));
            Core = CoreOf(thick);
            Across = Vector3.Dot(box.size, Geometry.Abs(front));
            for (int i = 0; i < thick.Count; i++) if (i != Core) Sides += thick[i];
        }

        /// <summary>The layer that carries the others: the one without a thickness, or if all have one, the thickest.</summary>
        internal int Core { get; }

        /// <summary>How thick the wall is, m.</summary>
        internal float Across { get; }

        /// <summary>How thick all but the one that carries them are together, m.</summary>
        internal float Sides { get; }

        /// <summary>The way out of the front: through the thinnest side.</summary>
        internal static Vector3 FrontOf(Bounds box, bool otherSide)
        {
            var way = Vector3.zero;
            way[Geometry.Thinnest(box.size)] = otherSide ? 1f : -1f;
            return way;
        }

        /// <summary>Which of them carries the others.</summary>
        internal static int CoreOf(IReadOnlyList<float> thick)
        {
            int core = -1;
            for (int i = 0; i < thick.Count; i++)
            {
                if (thick[i] <= 0f) return i;
                if (core < 0 || thick[i] > thick[core]) core = i;
            }

            return core;
        }

        /// <summary>The layers there is room for, and which of those asked for each is.</summary>
        internal List<(int layer, MeshSlicer.Part part)> Cut()
        {
            var parts = new List<(int layer, MeshSlicer.Part part)>();
            var left = body.solids[0].part;
            float taken = 0f;
            for (int i = 0; i < thick.Count && !left.Empty; i++)
            {
                taken += i == Core ? Mathf.Max(0f, Across - Sides) : thick[i];
                var one = left;
                var face = new Plane(front, box.center + front * (Across * 0.5f - taken));
                if (i == thick.Count - 1) left = new MeshSlicer.Part();
                else if (MeshSlicer.Slice(left, face, out var above, out var below)) { one = above; left = below; }
                else if (MeshSlicer.Side(left, face) > 0f) left = new MeshSlicer.Part();
                else continue;
                parts.Add((i, one));
            }

            return parts;
        }

        /// <summary>To which of a number of layers one is fixed: its neighbour on the side of the one that carries them all.</summary>
        internal static int BackingOf(int part, int core) => part < core ? part + 1 : part - 1;

        /// <summary>A layer as a mesh, at its real size.</summary>
        /// <param name="part">The layer.</param>
        /// <param name="ownSurface">Whether it wears a look of its own, laid in metres, and not that of the wall.</param>
        internal MeshSlicer.Part.Arrays ArraysOf(MeshSlicer.Part part, bool ownSurface)
        {
            if (ownSurface) return part.ToArrays(Matrix4x4.identity);
            var cell = CutBody.Cell.From(new List<CutBody.Solid> { new() { part = part } }, new List<int> { 0 });
            return body.Shape(new List<CutBody.Cell> { cell }, Matrix4x4.identity, 0f)[0];
        }

        // The wall as one closed solid, and what it looks like.
        static CutBody Whole(PlacedMesh placed)
        {
            var part = new MeshSlicer.Part();
            for (int sub = 0; sub < placed.Subs; sub++) foreach (int corner in placed.Triangles(sub)) part.Outside.Add(placed.Position(corner));
            var body = new CutBody { bounds = Fracture.BoundsOf(part) };
            body.solids.Add(new CutBody.Solid { part = part });
            body.numbers.Add(0);
            var map = new SurfaceMap.Builder();
            map.Add(placed, 0, new int[placed.Subs]);
            body.surface = map.Build(0f);
            return body;
        }
    }
}
