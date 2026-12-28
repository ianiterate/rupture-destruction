// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture
{
    /// <summary>Which axis a pattern's stretch or rings follow.</summary>
    public enum AxisMode
    {
        /// <summary>The axis set on the style.</summary>
        Fixed,
        /// <summary>The piece's thinnest axis (through a wall or a pane).</summary>
        Thinnest,
        /// <summary>The piece's longest axis (along a beam or a column).</summary>
        Longest,
    }
}
