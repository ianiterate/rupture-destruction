using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>What the tools threw. Each thing leaves by itself after a while, and all of it when everything is put back.</summary>
    public sealed class Thrown : MonoBehaviour
    {
        /// <summary>Makes something to throw. It waits, switched off, to be dressed.</summary>
        /// <param name="name">What it is called.</param>
        /// <param name="mass">kg.</param>
        /// <param name="at">Where it is let go, in the world.</param>
        /// <param name="life">How long it stays, s.</param>
        internal Rigidbody Make(string name, float mass, Vector3 at, float life)
        {
            var place = Made.Place(transform, name).gameObject;
            place.SetActive(false);
            place.transform.position = at;
            var made = place.AddComponent<Rigidbody>();
            (made.mass, made.interpolation) = (mass, RigidbodyInterpolation.Interpolate);
            place.AddComponent<Fading>().Life = life;
            return made;
        }

        /// <summary>Throws it.</summary>
        /// <param name="what">It.</param>
        /// <param name="speed">How fast it goes, m/s.</param>
        internal static void Throw(Rigidbody what, Vector3 speed)
        {
            what.gameObject.SetActive(true);
            what.linearVelocity = speed;
        }

        /// <summary>Takes all of it away.</summary>
        internal void Clear()
        {
            foreach (Transform one in transform)
            {
                one.gameObject.SetActive(false);
                Destroy(one.gameObject);
            }
        }
    }
}
