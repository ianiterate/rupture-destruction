// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture
{
    /// <summary>The zone a <see cref="RuptureField"/> works in.</summary>
    public enum FieldShape
    {
        /// <summary>A ball round the object. A wave travels outward from its middle.</summary>
        Ball,
        /// <summary>A box round the object, turned as the object is. A wave travels along its forward (Z) axis.</summary>
        Box,
        /// <summary>A column from the object upward (Y). A wave travels outward from its axis.</summary>
        Column,
        /// <summary>All that is in front of the object (Z), as far as the radius and without end sideways. A wave travels forward.</summary>
        Plane,
        /// <summary>A tube along the object's children, in their order. A wave travels from the first to the last.</summary>
        Path,
    }
}
