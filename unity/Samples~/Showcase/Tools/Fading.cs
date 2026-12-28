using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>On something that was thrown: after a while it grows small and is gone.</summary>
    public sealed class Fading : MonoBehaviour
    {
        const float Shrinks = 0.5f;     // s

        float age, was;

        /// <summary>How long it stays, s.</summary>
        internal float Life { get; set; } = 10f;

        void FixedUpdate()
        {
            age += Time.fixedDeltaTime;
            if (age < Life - Shrinks) return;
            // (Only what is seen of it shrinks: what it touches is not to feel it.)
            float share = Mathf.Max(0.02f, (Life - age) / Shrinks);
            foreach (Transform one in transform) one.localScale *= was > 0f ? share / was : share;
            was = share;
            if (age >= Life) Destroy(gameObject);
        }
    }
}
