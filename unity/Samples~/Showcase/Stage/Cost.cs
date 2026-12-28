using System.Collections;
using System.Diagnostics;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>
    /// How long the physics takes, by the clock: from when all that acts in a physics step has acted until the step is over. (Unity's own
    /// measurements are not there in a finished build.)
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public sealed class Cost : MonoBehaviour
    {
        static readonly WaitForFixedUpdate over = new();

        readonly Stopwatch clock = new();

        /// <summary>All it took since this began, ms.</summary>
        internal double Worked => clock.Elapsed.TotalMilliseconds;

        void OnEnable() => StartCoroutine(Stop());

        void FixedUpdate() => clock.Start();

        IEnumerator Stop()
        {
            while (this)
            {
                yield return over;
                clock.Stop();
            }
        }
    }
}
