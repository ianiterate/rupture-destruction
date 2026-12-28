using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // Dust in a recording: each puff is thrown again when its time comes, scattered as it was.
    public partial class RuptureDust
    {
        static readonly List<RuptureDust> all = new();

        // Tells a recorder of a puff, with the chances it was scattered by.
        void Note(System.Action again)
        {
            if (!RuptureRecorder.AnyHolding) return;
            uint chance = dice.State;
            RuptureRecorder.Threw(() =>
            {
                if (!this) return;
                uint now = dice.State;
                dice.State = chance;
                again();
                dice.State = now;
            });
        }

        IEnumerable<ParticleSystem> Systems()
        {
            if (particles) yield return particles;
            if (chips) yield return chips;
        }

        /// <summary>Takes all dust and chips out of the air at once, for a level that begins anew. <see cref="RuptureManager.RestoreAll"/> does it too.</summary>
        public static void Clear()
        {
            foreach (var dust in all) foreach (var ps in dust.Systems()) ps.Clear();
        }

        /// <summary>How fast the recording plays, and with it the dust: in real seconds, whatever the time scale.</summary>
        internal static void ReplaySpeed(float speed, bool realTime)
        {
            foreach (var dust in all)
                foreach (var ps in dust.Systems())
                {
                    if (!dust.before.ContainsKey(ps)) dust.before[ps] = (ps.main.simulationSpeed, ps.main.useUnscaledTime);
                    var main = ps.main;
                    main.simulationSpeed = dust.before[ps].speed * speed;
                    main.useUnscaledTime = realTime || dust.before[ps].realTime;
                }
        }

        /// <summary>The playback is over: its dust settles at the pace of the game.</summary>
        internal static void EndReplay()
        {
            foreach (var dust in all)
            {
                foreach (var (ps, was) in dust.before)
                {
                    if (!ps) continue;
                    var main = ps.main;
                    main.simulationSpeed = was.speed; main.useUnscaledTime = was.realTime;
                }
                dust.before.Clear();
            }
        }

        readonly Dictionary<ParticleSystem, (float speed, bool realTime)> before = new();
    }
}
