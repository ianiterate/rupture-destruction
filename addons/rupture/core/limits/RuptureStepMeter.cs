// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections;
using System.Diagnostics;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Times the physics steps, in release builds and on the web too: from the last script's turn in a step to the moment the
    /// engine is done with it. Added by the <see cref="RuptureManager"/> when it needs it; never by hand.
    /// </summary>
    [AddComponentMenu("")]
    [DefaultExecutionOrder(31999)]
    sealed class RuptureStepMeter : MonoBehaviour
    {
        // (Before the step of a RuptureWorld, which is a script's turn too.)
        static readonly WaitForFixedUpdate Done = new();
        long began;
        double ms;
        int steps;

        /// <summary>What the steps since the last call took together, ms.</summary>
        /// <param name="count">How many there were.</param>
        internal float Take(out int count)
        {
            float took = (float)ms;
            count = steps;
            ms = 0.0;
            steps = 0;
            return took;
        }

        void OnEnable() => StartCoroutine(Measure());

        void FixedUpdate() => began = Stopwatch.GetTimestamp();

        IEnumerator Measure()
        {
            while (this)
            {
                yield return Done;
                if (began == 0L) continue;
                ms += (Stopwatch.GetTimestamp() - began) * 1000.0 / Stopwatch.Frequency;
                steps++;
                began = 0L;
            }
        }
    }
}
