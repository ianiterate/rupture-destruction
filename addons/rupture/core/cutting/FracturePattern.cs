// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture
{
    /// <summary>The fracture patterns a piece can be pre-cut in (see <see cref="Fracture.Run"/>).</summary>
    public enum FracturePattern
    {
        /// <summary>Irregular cells, optionally crowded around a centre.</summary>
        Voronoi,
        /// <summary>Cells stretched along an axis: timber, bars.</summary>
        Splinters,
        /// <summary>Cells flattened across an axis: masonry courses, plates.</summary>
        Slabs,
        /// <summary>Rings and rays around a centre: glass, impact craters.</summary>
        Radial,
        /// <summary>Parallel cuts along an axis.</summary>
        Slice,
        /// <summary>Tetrahedral lattice: small organic chips, and dents with damage culling.</summary>
        Tets,
        /// <summary>Along the mortar joints of a brick layout: masonry comes apart brick by brick.</summary>
        Bricks,
        /// <summary>Voronoi cells sized by the mesh's own thickness: small where it is thin (a column's neck, a statue's arm), large where it is thick.</summary>
        Thickness,
        /// <summary>One piece round each point you place: a cell holds the part nearest its point.</summary>
        Custom,
        /// <summary>Six-sided columns running through along the axis, like a honeycomb or basalt.</summary>
        Hexagon,
        /// <summary>Even cubes on a grid, like voxels.</summary>
        Voxels,
        /// <summary>No cracks: the mesh comes apart into its separate islands only, the parts of it that do not touch.</summary>
        Decompose,
        /// <summary>Cut along planes you place in the scene view, each right through the object.</summary>
        Slices,
    }
}
