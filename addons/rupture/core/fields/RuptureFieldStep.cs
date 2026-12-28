// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>Gives what fields have damaged enough its turn to break, once a physics step and after the last of them, also when the field itself is gone by then. Made by the first field; never by hand.</summary>
    [AddComponentMenu("")]
    [DefaultExecutionOrder(TurnOrder.AfterAir)]
    sealed class RuptureFieldStep : MonoBehaviour
    {
        static RuptureFieldStep instance;

        /// <summary>There is one from now on.</summary>
        internal static void Need()
        {
            if (!instance) instance = new GameObject("Rupture Field Step").AddComponent<RuptureFieldStep>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        void FixedUpdate() => FieldBreaks.Step();
    }
}
