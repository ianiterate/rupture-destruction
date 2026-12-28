// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Something a <see cref="RuptureField"/> can act on beside pushing it. Baked buildings and breakable objects are targets
    /// already; a game's own thing implements this and calls <see cref="RuptureField.Register"/> in OnEnable and
    /// <see cref="RuptureField.Unregister"/> in OnDisable.
    /// </summary>
    public interface IRuptureFieldTarget
    {
        /// <summary>Where it is, world space: a field that does not reach these bounds leaves it alone.</summary>
        Bounds WorldBounds { get; }

        /// <summary>
        /// A field acts on it. A wave asks in every physics step in which it may be there, any other field ten times a second.
        /// </summary>
        /// <param name="field">The field. Ask it what it does at a place: <see cref="RuptureField.DamageAt"/> and <see cref="RuptureField.StrengthAt"/>.</param>
        void InField(RuptureField field);
    }
}
