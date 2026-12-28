using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>A grenade: where it strikes there is a blast, by one call of <see cref="RuptureBlast"/>, and for a moment a light and a ball of fire.</summary>
    public class DemoGrenade : MonoBehaviour
    {
        /// <summary>Energy of the blast, J.</summary>
        [Tooltip("Energy of the blast, J.")]
        public float energy = 8e5f;
        /// <summary>What the fire is drawn with.</summary>
        [Tooltip("What the fire is drawn with.")]
        public Material fire;

        bool gone;

        void OnCollisionEnter(Collision collision)
        {
            if (gone) return;
            gone = true;
            Vector3 at = collision.contactCount > 0 ? collision.GetContact(0).point + collision.GetContact(0).normal * 0.1f : transform.position;
            RuptureBlast.At(at, energy);        // all that the demo needs of Rupture here
            new GameObject("Fire").AddComponent<DemoFire>().Burn(at, fire);
            Destroy(gameObject);
        }
    }
}
