using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>On something heavy that is thrown: its blows are heard, no more than a few a second.</summary>
    public sealed class Thud : MonoBehaviour
    {
        const float Between = 0.18f, Near = 0.03f;      // s, m

        Rigidbody body;
        float told = -Between, fast;

        /// <summary>What plays them.</summary>
        internal Sounds By { get; set; }

        void Awake() => body = GetComponent<Rigidbody>();

        void FixedUpdate() => fast = body.linearVelocity.magnitude;

        // (The engine also tells of what a fast body only flies past: nothing touches there.)
        void OnCollisionEnter(Collision met)
        {
            float hard = Mathf.Clamp01(fast / 24f);
            if (hard < 0.08f || Time.time - told < Between || met.contactCount == 0 || met.GetContact(0).separation > Near) return;
            told = Time.time;
            By.Play("ball_hit", body.position, hard * 0.8f);
        }
    }
}
