// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>Settings for one fracture of one piece.</summary>
    [System.Serializable]
    public class FractureSettings
    {
        /// <summary>The pattern the piece is cut in.</summary>
        [Tooltip("The pattern the piece is cut in.")]
        public FracturePattern pattern = FracturePattern.Voronoi;
        /// <summary>How many fragments to aim for.</summary>
        [Range(2, 1000), Tooltip("How many fragments to aim for.")] public int pieces = 30;
        /// <summary>The same seed cuts the same piece the same way every time.</summary>
        [Tooltip("The same seed cuts the same piece the same way every time.")]
        public int seed = 1;
        /// <summary>Where the fracture centres, in the mesh's local space.</summary>
        [Tooltip("Where the fracture centres, in the mesh's local space.")]
        public Vector3 focus;
        /// <summary>Custom: the points, one piece round each, in the mesh's local space.</summary>
        [System.NonSerialized] public List<Vector3> points;
        /// <summary>Slices: the cutting planes, in the mesh's local space.</summary>
        [System.NonSerialized] public List<Plane> slices;
        /// <summary>Share of the pieces crowded around the centre.</summary>
        [Range(0f, 1f), Tooltip("Share of the pieces crowded around the centre.")]
        public float focusStrength;
        /// <summary>Radius of the crowded zone as a share of the mesh size.</summary>
        [Tooltip("Radius of the crowded zone as a share of the mesh size.")]
        [Range(0.05f, 1f)] public float focusSize = 0.3f;
        /// <summary>Thickness: how much smaller the pieces get where the mesh is thin. 0 the same everywhere, 1 sized to the thickness.</summary>
        [Range(0f, 1f), Tooltip("Thickness: how much smaller the pieces get where the mesh is thin. 0 the same everywhere, 1 sized to the thickness.")]
        public float thinBias = 1f;
        /// <summary>Splinters run along this axis, Slabs are flattened across it, Radial rings go round it.</summary>
        [Tooltip("Splinters run along this axis, Slabs are flattened across it, Radial rings go round it.")]
        public FractureAxis axis = FractureAxis.Y;
        /// <summary>Splinters and Slabs: how strongly the cells are stretched or flattened.</summary>
        [Range(0.05f, 1f), Tooltip("Splinters and Slabs: how strongly the cells are stretched or flattened.")]
        public float strength = 0.25f;
        /// <summary>Radial: rings around the centre.</summary>
        [Range(1, 12), Tooltip("Radial: rings around the centre.")] public int rings = 4;
        /// <summary>Radial: rays out from the centre.</summary>
        [Range(3, 32), Tooltip("Radial: rays out from the centre.")] public int rays = 10;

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

        // (Not serialized, as the points above: a saved cut of another pattern stays up to date.)
        /// <summary>Hexagon: the length of one side of a cell, m. The middle of a cell then lies on the object's pivot (see <see cref="offset"/>), whatever its size and Pieces are. 0: sized to give about as many cells as Pieces. At most 1000 cells, of 1 cm or more.</summary>
        [System.NonSerialized] public float cellSize;
        /// <summary>Hexagon: moves the whole honeycomb, m, along the object's own axes. Along the axis the cells run it does nothing.</summary>
        [System.NonSerialized] public Vector3 offset;
        /// <summary>Hexagon: how far each cell is moved out of its place at random. 0 a true honeycomb, 1 by up to half a cell.</summary>
        [System.NonSerialized] public float jitter = 0.15f;
        /// <summary>Hexagon: a piece at the edge smaller than this share of a whole cell is joined to the cell beside it, so no slivers are left. 0: they stay.</summary>
        [System.NonSerialized] public float joinBelow = 0.1f;
        /// <summary>Fracture each separate island of the mesh (its parts that do not touch) on its own, and part what a piece holds on both sides of a gap, so every piece is one bit.</summary>
        [Tooltip("Fracture each separate island of the mesh (its parts that do not touch) on its own, and part what a piece holds on both sides of a gap, so every piece is one bit.")]
        public bool separateIslands;
        /// <summary>Join the pieces into this many larger chunks of irregular outline (<see cref="Fracture.Clusters"/>). 0: off.</summary>
        [Min(0), Tooltip("Join the pieces into this many larger chunks of irregular outline. 0: off.")]
        public int clusters;
        /// <summary>Filter: leave out the pieces deep inside, those with no part of the outer surface, so the object breaks hollow.</summary>
        [Tooltip("Filter: leave out the pieces deep inside, those with no part of the outer surface, so the object breaks hollow.")]
        public bool dropInside;
        /// <summary>Filter: leave out pieces smaller across than this, m. 0: keep all.</summary>
        [Min(0f), Tooltip("Filter: leave out pieces smaller across than this, m. 0: keep all.")]
        public float dropSmallerThan;
        /// <summary>With separate islands: islands smaller than this share of the whole's size stay whole.</summary>
        [Range(0f, 1f), Tooltip("With separate islands: islands smaller than this share of the whole's size stay whole.")]
        public float islandSize = 0.05f;
        /// <summary>With separate islands: the small islands that stay whole are joined into one piece.</summary>
        [Tooltip("With separate islands: the small islands that stay whole are joined into one piece.")]
        public bool combineIslands;
        /// <summary>Break only inside this box (the mesh's local space): the rest stays in a few large pieces. Null: break it all.</summary>
        [System.NonSerialized] public Bounds? onlyInside;
        /// <summary>Fragments smaller than this (m3) are left out.</summary>
        [Tooltip("Fragments smaller than this (m3) are left out.")]
        public float minVolume = 1e-5f;

        /// <summary>Remove the fragments within this radius of the centre (m): dents, chips, crumbled holes.</summary>
        [Header("Damage")]
        [Tooltip("Remove the fragments within this radius of the centre (m): dents, chips, crumbled holes.")]
        public float cullRadius;
        /// <summary>Ragged edge of the culled zone: share of the radius that varies.</summary>
        [Range(0f, 1f), Tooltip("Ragged edge of the culled zone: share of the radius that varies.")]
        public float cullNoise = 0.35f;

        /// <summary>Bricks: where the joints are. Empty: a plain running bond.</summary>
        [Header("Bricks")]
        [Tooltip("Bricks: where the joints are. Empty: a plain running bond.")]
        public BrickLayout bricks;
        /// <summary>Bricks: from the mesh's local space to the layout's space (x along the courses, y up, z through the wall).</summary>
        [Tooltip("Bricks: from the mesh's local space to the layout's space (x along the courses, y up, z through the wall).")]
        public Matrix4x4 patternFrame = Matrix4x4.identity;
        /// <summary>Bricks: within this distance of the centre (m) every brick comes apart; further off the cuts take every few joints, leaving stepped sections of brickwork.</summary>
        [Tooltip("Bricks: within this distance of the centre (m) every brick comes apart; further off the cuts take every few joints, leaving stepped sections of brickwork.")]
        public float brickFineRadius = 1000f;
        /// <summary>Bricks: outside the fine zone, cut at every this many courses and bricks.</summary>
        [Tooltip("Bricks: outside the fine zone, cut at every this many courses and bricks.")]
        public Vector2Int brickCoarseStep = new(4, 3);
        /// <summary>Bricks: share of the loose bricks that also break through.</summary>
        [Range(0f, 1f), Tooltip("Bricks: share of the loose bricks that also break through.")]
        public float brickSplit = 0f;

        /// <summary>Voronoi, Splinters, Slabs: points scattered round each seed, so small cells crowd among big ones.</summary>
        [Tooltip("Voronoi, Splinters, Slabs: points scattered round each seed, so small cells crowd among big ones.")]
        [Range(0, 6)] public int unevenness = 0;
        /// <summary>How far unevenness points lie from their seed, as a share of the mean seed spacing.</summary>
        [Tooltip("How far unevenness points lie from their seed, as a share of the mean seed spacing.")]
        [Range(0.05f, 1f)] public float unevennessSpread = 0.35f;

        // What is cut with them, for warnings.
        internal string of;

        /// <summary>A copy to change without touching this one.</summary>
        public FractureSettings Clone() => (FractureSettings)MemberwiseClone();
        /// <summary><see cref="axis"/> as a unit vector.</summary>
        public Vector3 AxisVector => axis == FractureAxis.X ? Vector3.right : axis == FractureAxis.Y ? Vector3.up : Vector3.forward;
    }
}
