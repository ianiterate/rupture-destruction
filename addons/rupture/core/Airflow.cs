// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>Something that moves the air: a wind, a whirlwind.</summary>
    interface IAirflow
    {
        /// <summary>What it pushes something light with, m/s2. False: that is out of its reach.</summary>
        /// <param name="at">Where that is, world space.</param>
        /// <param name="velocity">How fast it moves, m/s.</param>
        /// <param name="time">The moment, s: gusts change with it.</param>
        /// <param name="push">The push.</param>
        bool Push(Vector3 at, Vector3 velocity, float time, out Vector3 push);
    }

    /// <summary>All that moves the air in the scene, for what is no rigid body: dust, chips and small debris.</summary>
    static class Airflow
    {
        static readonly List<IAirflow> all = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { all.Clear(); ReplayTime = float.NaN; }

        /// <summary>The moment a playback shows, so that its gusts blow as they did. Not a number: there is no playback.</summary>
        internal static float ReplayTime { get; set; } = float.NaN;

        /// <summary>Whether anything moves the air.</summary>
        internal static bool Any => all.Count > 0;

        internal static void Add(IAirflow flow) => all.Add(flow);

        internal static void Remove(IAirflow flow) => all.Remove(flow);

        /// <summary>What all of them together push something light with, m/s2. False: none reaches it.</summary>
        internal static bool At(Vector3 at, Vector3 velocity, out Vector3 push)
        {
            float time = float.IsNaN(ReplayTime) ? Time.time : ReplayTime;
            push = Vector3.zero;
            bool reached = false;
            foreach (var flow in all)
            {
                if (!flow.Push(at, velocity, time, out var one)) continue;
                push += one;
                reached = true;
            }
            return reached;
        }
    }
}
