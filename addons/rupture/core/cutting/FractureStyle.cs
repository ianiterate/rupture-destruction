// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>The fracture pattern a material's pieces are pre-cut in.</summary>
    [System.Serializable]
    public class FractureStyle
    {
        /// <summary>How its pieces are cut: Voronoi chunks, Splinters (timber), Slabs (brick, stone), Radial (glass), and more.</summary>
        [Tooltip("How its pieces are cut: Voronoi chunks, Splinters (timber), Slabs (brick, stone), Radial (glass), and more.")]
        public FracturePattern pattern = FracturePattern.Voronoi;
        /// <summary>Fixed: use Axis. Thinnest or Longest: the piece's own thinnest or longest side, so a pane rings across its face whatever way it stands.</summary>
        [Tooltip("Fixed: use Axis. Thinnest or Longest: the piece's own thinnest or longest side, so a pane rings across its face whatever way it stands.")]
        public AxisMode axisMode = AxisMode.Fixed;
        /// <summary>The axis a Fixed pattern follows, in the piece's own space.</summary>
        [Tooltip("The axis a Fixed pattern follows, in the piece's own space.")]
        public FractureAxis axis = FractureAxis.Y;
        /// <summary>Splinters and Slabs: how strongly cells are stretched or flattened.</summary>
        [Range(0.05f, 1f), Tooltip("Splinters and Slabs: how strongly cells are stretched or flattened.")]
        public float strength = 0.25f;
        /// <summary>Thickness: how much smaller the pieces get where the mesh is thin. 0 the same everywhere, 1 sized to the thickness.</summary>
        [Range(0f, 1f), Tooltip("Thickness: how much smaller the pieces get where the mesh is thin. 0 the same everywhere, 1 sized to the thickness.")]
        public float thinBias = 1f;
        /// <summary>Radial: rings around the point of impact.</summary>
        [Range(1, 12), Tooltip("Radial: rings around the point of impact.")] public int rings = 4;
        /// <summary>Radial: rays out from the point of impact.</summary>
        [Range(3, 32), Tooltip("Radial: rays out from the point of impact.")] public int rays = 10;

        /// <summary>Radial: how far out the rings reach, as a share of the object's size. Beyond them the shards run to the edge.</summary>
        [Range(0.05f, 1f), Tooltip("Radial: how far out the rings reach, as a share of the object's size. Beyond them the shards run to the edge.")]
        public float webRadius = 1f;
        /// <summary>Radial: how much each ring wanders in and out from one shard to the next. 0 neat circles.</summary>
        [Range(0f, 1f), Tooltip("Radial: how much each ring wanders in and out from one shard to the next. 0 neat circles.")]
        public float randomRings = 0.5f;
        /// <summary>Radial: how tightly the rings crowd round the centre. 0 evenly spaced.</summary>
        [Range(0f, 1f), Tooltip("Radial: how tightly the rings crowd round the centre. 0 evenly spaced.")]
        public float ringFocus = 0.4f;
        /// <summary>Radial: how unevenly the rays are spread round the centre. 0 evenly.</summary>
        [Range(0f, 1f), Tooltip("Radial: how unevenly the rays are spread round the centre. 0 evenly.")]
        public float randomRays = 0.5f;
        /// <summary>Custom: how many more pieces crowd round each point, small ones within <see cref="clusterRadius"/>. 0 one piece for each point.</summary>
        [Range(0, 200), Tooltip("Custom: how many more pieces crowd round each point, small ones within Cluster Radius. 0 one piece for each point.")]
        public int clusterAmount;
        /// <summary>Custom: how far round each point its small pieces reach, m.</summary>
        [Min(0.01f), Tooltip("Custom: how far round each point its small pieces reach, m.")]
        public float clusterRadius = 0.15f;

        /// <summary>Hexagon: the length of one side of a cell, m. The middle of a cell then lies on the object's pivot (see <see cref="offset"/>), whatever its size and Pieces are. 0: sized to give about as many cells as Pieces. At most 1000 cells, of 1 cm or more.</summary>
        [Min(0f), Tooltip("Hexagon: the length of one side of a cell, m. The middle of a cell then lies on the object's pivot (see Offset), whatever its size and Pieces are. 0: sized to give about as many cells as Pieces. At most 1000 cells, of 1 cm or more.")]
        public float cellSize;
        /// <summary>Hexagon: moves the whole honeycomb, m, along the object's own axes. Along the axis the cells run it does nothing.</summary>
        [Tooltip("Hexagon: moves the whole honeycomb, m, along the object's own axes. Along the axis the cells run it does nothing.")]
        public Vector3 offset;
        /// <summary>Hexagon: how far each cell is moved out of its place at random. 0 a true honeycomb, 1 by up to half a cell.</summary>
        [Range(0f, 1f), Tooltip("Hexagon: how far each cell is moved out of its place at random. 0 a true honeycomb, 1 by up to half a cell.")]
        public float jitter = 0.15f;
        /// <summary>Hexagon: a piece at the edge smaller than this share of a whole cell is joined to the cell beside it, so no slivers are left. 0: they stay.</summary>
        [Range(0f, 1f), Tooltip("Hexagon: a piece at the edge smaller than this share of a whole cell is joined to the cell beside it, so no slivers are left. 0: they stay.")]
        public float joinBelow = 0.1f;

        /// <summary>
        /// The settings that cut a piece of these bounds in this style: the pattern and everything that shapes
        /// it. The piece count, the seed and where the cracks gather are the caller's to set.
        /// </summary>
        /// <param name="b">The bounds of the piece to cut, in its own space.</param>
        /// <returns>New settings, centred on the bounds.</returns>
        public FractureSettings ToSettings(Bounds b) => new()
        {
            pattern = pattern,
            axis = AxisFor(b),
            strength = strength,
            thinBias = thinBias,
            rings = rings,
            rays = rays,
            webRadius = webRadius,
            randomRings = randomRings,
            ringFocus = ringFocus,
            randomRays = randomRays,
            clusterAmount = clusterAmount,
            clusterRadius = clusterRadius,
            cellSize = cellSize,
            offset = offset,
            jitter = jitter,
            joinBelow = joinBelow,
            focus = b.center,
        };

        /// <summary>Whether it cuts in cells of a size of their own, so that the number of pieces asked for does nothing.</summary>
        internal bool SizedByCell => pattern == FracturePattern.Hexagon && cellSize > 0f;

        // The same style with cells sized by the number of pieces: a cell of the size it is cut in would stay whole.
        internal FractureStyle SizedByCount()
        {
            var style = (FractureStyle)MemberwiseClone();
            style.cellSize = 0f;
            style.offset = Vector3.zero;
            return style;
        }

        /// <summary>The axis the pattern follows for a piece of these bounds.</summary>
        public FractureAxis AxisFor(Bounds b)
        {
            switch (axisMode)
            {
                case AxisMode.Thinnest: return (FractureAxis)Geometry.Thinnest(b.size);
                case AxisMode.Longest: return (FractureAxis)Geometry.Longest(b.size);
                default: return axis;
            }
        }
    }
}
