using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>The bright streak of a bullet: drawn from where it was to where it is.</summary>
    public sealed class Tracer : MonoBehaviour
    {
        const float Longest = 5f;       // m

        Rigidbody body;
        MeshRenderer streak;
        Vector3 begun;

        /// <summary>Gives a bullet its streak.</summary>
        /// <param name="of">The bullet, where it is fired from.</param>
        internal static void Give(Rigidbody of)
        {
            var made = Made.Of<Tracer>(of.transform, "Tracer");
            made.streak = new Shape().Turn(Paints.Light(new Color(1f, 0.78f, 0.52f), 14f), new Vector3[] { new(-0.5f, 0.012f), new(0.5f, 0.012f) }, 6).On(made.gameObject, false);
            (made.body, made.begun, made.streak.enabled) = (of, of.position, false);
        }

        void LateUpdate()
        {
            var way = body.linearVelocity;
            var at = body.transform.position;
            float speed = way.magnitude, length = Mathf.Min(Longest, Vector3.Distance(at, begun));
            streak.enabled = speed > 40f && length > 0.3f;
            if (!streak.enabled) return;
            way /= speed;
            transform.SetPositionAndRotation(at - way * (length / 2f), Quaternion.FromToRotation(Vector3.up, way));
            var parent = transform.parent.lossyScale;
            transform.localScale = new Vector3(1f / parent.x, length / parent.y, 1f / parent.z);
        }
    }
}
