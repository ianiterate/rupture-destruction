// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// How many parts all fields together may set free in one physics step. The rest wait their turn, so a field over a whole
    /// street costs no frame. (Counted in parts, never in milliseconds: a slow computer gets the same collapse.)
    /// </summary>
    static class FieldShare
    {
        const int Most = 48;

        static double step = -1.0;
        static int taken;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => step = -1.0;

        /// <summary>Asks for so many. One thing of many parts goes when it is the first of its step, however large it is.</summary>
        /// <returns>Whether they may go in this step.</returns>
        internal static bool Take(int parts)
        {
            double now = Time.fixedTimeAsDouble;
            if (now.CompareTo(step) != 0) (step, taken) = (now, 0);
            if (taken > 0 && taken + parts > Most) return false;
            taken += parts;
            return true;
        }
    }
}
