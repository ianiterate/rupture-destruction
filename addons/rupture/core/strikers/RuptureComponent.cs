// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// The base of Rupture's scene components: tools (blade, cutter, bomb, activator, heater, projectile), what moves the
    /// air, foundation boxes, decoration, meltable objects, recorder, sound and dust. It adds nothing in play: it gives
    /// them one Inspector, which shows what the scene check finds wrong and, in play, what they are doing.
    /// </summary>
    public abstract class RuptureComponent : MonoBehaviour
    {
        /// <summary>What it does and what it needs, in a line: shown in its Inspector while it is set up. Null for none.</summary>
        public virtual string Hint => null;

        /// <summary>What it is doing now, in a line: shown in its Inspector in play. Null for nothing to tell.</summary>
        public virtual string Status => null;
    }
}
