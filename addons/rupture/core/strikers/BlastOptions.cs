// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// What a blast may be told beyond where and how strong (see <see cref="RuptureBlast.At(Vector3, float, BlastOptions)"/>
    /// and <see cref="RuptureBomb"/>). Every field's default is the plain blast.
    /// </summary>
    [System.Serializable]
    public class BlastOptions
    {
        /// <summary>How far it reaches, m. 0: worked out from its energy (see <see cref="RuptureBlast.RadiusFor"/>).</summary>
        [Min(0f), Tooltip("How far it reaches, m. 0: worked out from its energy.")]
        public float radius;
        /// <summary>How it weakens with distance.</summary>
        [Tooltip("How it weakens with distance.")]
        public BlastFalloff falloff = BlastFalloff.Quick;
        /// <summary>Things on these layers shield what is behind them: a breakable or a loose body with one of them between it and the centre is left alone. Nothing: the blast goes through walls.</summary>
        [Tooltip("Things on these layers shield what is behind them: a breakable or a loose body with one of them between it and the centre is left alone. Nothing: the blast goes through walls.")]
        public LayerMask shieldedBy = 0;
        /// <summary>Only things on these layers are broken or thrown.</summary>
        [Tooltip("Only things on these layers are broken or thrown.")]
        public LayerMask affects = ~0;
        /// <summary>Only things with this tag are broken or thrown. Empty: any.</summary>
        [Tooltip("Only things with this tag are broken or thrown. Empty: any.")]
        public string tag = "";
        /// <summary>How much of its push on loose bodies is random in direction, 0 to 1.</summary>
        [Range(0f, 1f), Tooltip("How much of its push on loose bodies is random in direction, 0 to 1.")]
        public float chaos;

        internal bool Allows(GameObject go) => Affected.By(go, affects, tag);
    }
}
