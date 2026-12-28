using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Something loose that never breaks: a drum, a weight. When all is put back it goes back to where it stood.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Loose : MonoBehaviour
    {
        Rigidbody body;
        Pose home;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        /// <summary>Puts one there.</summary>
        /// <param name="under">What it belongs to.</param>
        /// <param name="name">What it is called.</param>
        /// <param name="at">Where it stands.</param>
        /// <param name="mass">kg.</param>
        internal static Loose Put(Transform under, string name, Vector3 at, float mass)
        {
            var made = Made.Of<Loose>(under, name, at);
            made.body.mass = mass;
            made.home = new Pose(made.transform.position, made.transform.rotation);
            return made;
        }

        /// <summary>Puts it back.</summary>
        internal void Home()
        {
            (body.isKinematic, body.detectCollisions) = (false, true);
            transform.SetPositionAndRotation(home.position, home.rotation);
            (body.position, body.rotation, body.linearVelocity, body.angularVelocity) = (home.position, home.rotation, Vector3.zero, Vector3.zero);
        }
    }
}
