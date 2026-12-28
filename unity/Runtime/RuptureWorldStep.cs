using UnityEngine;

namespace Rupture
{
    /// <summary>Steps the physics of a <see cref="RuptureWorld"/> after every other script had its turn. Added by it; never by hand.</summary>
    [AddComponentMenu("")]
    [DefaultExecutionOrder(32000)]
    sealed class RuptureWorldStep : MonoBehaviour
    {
        internal RuptureWorld world;

        void Start() { if (world) world.Begin(); }

        void FixedUpdate() { if (world) world.Step(); }
    }
}
