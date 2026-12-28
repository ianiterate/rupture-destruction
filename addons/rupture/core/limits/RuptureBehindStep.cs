// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>Gives the <see cref="RuptureManager"/> its turn in a physics step, after all of Rupture's parts: what came loose in the step is there. Added by it; never by hand.</summary>
    [AddComponentMenu("")]
    [DefaultExecutionOrder(TurnOrder.Behind)]
    sealed class RuptureBehindStep : MonoBehaviour
    {
        internal RuptureManager manager;

        void FixedUpdate() { if (manager && manager.isActiveAndEnabled) manager.StepBehind(); }
    }
}
