// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture.Baked
{
    /// <summary>Which pieces give way first when a building is told to collapse (see <see cref="BakedBuilding.Collapse"/>).</summary>
    public enum CollapseOrder
    {
        /// <summary>The lightest pieces first: it comes apart where it is thinnest.</summary>
        WeakestFirst,
        /// <summary>From the ground up: it sinks into its own footprint.</summary>
        BottomUp,
        /// <summary>From the top down.</summary>
        TopDown,
        /// <summary>In no order: it crumbles everywhere at once.</summary>
        Random,
    }
}
