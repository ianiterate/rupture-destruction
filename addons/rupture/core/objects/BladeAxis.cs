// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture
{
    /// <summary>Which way a <see cref="RuptureBlade"/> faces: the axis of its own that its cutting plane is square to.</summary>
    public enum BladeAxis
    {
        /// <summary>The blade lies in its own Y-Z plane.</summary>
        X,
        /// <summary>The blade lies flat, in its own X-Z plane.</summary>
        Y,
        /// <summary>The blade lies in its own X-Y plane.</summary>
        Z,
    }
}
