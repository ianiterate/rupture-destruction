using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// Sways a chain of bones from side to side, each bending a little further than the one it hangs from: a
    /// stand-in for an animation, so the Animated scene needs no clip.
    /// </summary>
    public class DemoSway : MonoBehaviour
    {
        /// <summary>The bones, from the foot up.</summary>
        [Tooltip("The bones, from the foot up.")]
        public Transform[] bones = System.Array.Empty<Transform>();
        /// <summary>How far each bone bends against the one below it, degrees.</summary>
        [Tooltip("How far each bone bends against the one below it, degrees.")]
        public float degrees = 9f;
        /// <summary>The time of one sway there and back, seconds.</summary>
        [Tooltip("The time of one sway there and back, seconds.")]
        public float period = 2.6f;
        /// <summary>Where in its sway it starts, 0 to 1.</summary>
        [Tooltip("Where in its sway it starts, 0 to 1.")]
        public float offset;

        void Update()
        {
            float bend = Mathf.Sin((Time.time / Mathf.Max(0.01f, period) + offset) * Mathf.PI * 2f) * degrees;
            // (The foot stays put.)
            for (int i = 1; i < bones.Length; i++)
                if (bones[i]) bones[i].localRotation = Quaternion.AngleAxis(bend, Vector3.forward);
        }
    }
}
