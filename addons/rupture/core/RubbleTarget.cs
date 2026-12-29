// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// On the collider of merged rubble that can break again: it passes a blow on to the building the rubble is of. (That rubble stays
    /// where it is as long as nothing strikes it, so what asks whether something will stay leaves this out: see <see cref="MayGo"/>.)
    /// </summary>
    [AddComponentMenu("")]
    sealed class RubbleTarget : MonoBehaviour, IRuptureTarget
    {
        /// <summary>The rubble it is the collider of.</summary>
        internal RubbleField.Group Group { get; set; }

        /// <inheritdoc />
        public bool StruckBy(Rigidbody striker, Vector3 point, Vector3 normal, float closingSpeed, float strikerRadius) =>
            Group.struck is Object of && of && Group.struck.StruckBy(striker, point, normal, closingSpeed, strikerRadius);

        /// <summary>Whether what a collider is of can break or fall by itself, so that nothing should be left lying on it as on the ground.</summary>
        internal static bool MayGo(Collider c) => c.GetComponentInParent<IRuptureTarget>() is not (null or RubbleTarget);
    }
}
