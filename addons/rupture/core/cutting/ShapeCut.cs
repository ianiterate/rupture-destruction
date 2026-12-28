// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture
{
    /// <summary>What a cut with a shape leaves (see <see cref="BreakableObject.Cut(UnityEngine.Mesh, UnityEngine.Matrix4x4, ShapeCut)"/> and <see cref="RuptureCutter"/>).</summary>
    public enum ShapeCut
    {
        /// <summary>Both: what lay inside the shape and what lay outside it become separate parts.</summary>
        Split,
        /// <summary>What lay inside the shape is removed: a hole, a notch, a bite.</summary>
        Carve,
        /// <summary>Only what lay inside the shape stays: the rest is removed.</summary>
        Keep,
    }
}
