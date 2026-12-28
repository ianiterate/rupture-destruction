// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    // The dust and the small debris: not where each speck was, but each throw, thrown again when its time comes.
    public partial class RuptureRecorder
    {
        readonly List<(float time, System.Action again)> events = new();
        int nextEvent;
        bool throwing;

        /// <summary>Whether what is thrown now is thrown by a playback, and so no news.</summary>
        internal static bool Throwing { get; private set; }

        /// <summary>Notes a puff of dust or a bit of debris, with what throws it again.</summary>
        internal static void Threw(System.Action again)
        {
            if (Throwing) return;
            foreach (var r in holding) if (r.IsRecording && r.recordDust) r.events.Add((UnityEngine.Time.time, again));
        }

        // The dust and debris in the scene make way for the recording's (forwards only).
        void StartEffects(bool forwards)
        {
            StopEffects();
            if (!recordDust || !forwards) return;
            throwing = true;
            nextEvent = -1;
            RuptureDebris.SetAside(start);
            RuptureDust.Clear();
        }

        void StopEffects()
        {
            if (!throwing) return;
            throwing = false;
            RuptureDebris.PutBack();
            RuptureDust.EndReplay();
            Airflow.ReplayTime = float.NaN;
        }

        // What was thrown up to where the playback is now.
        void Throw(float step)
        {
            if (!throwing) return;
            float at = start + Time;
            Airflow.ReplayTime = at;
            RuptureDebris.ReplayStep = Mathf.Max(0f, step);
            RuptureDust.ReplaySpeed(Mathf.Max(0f, Speed), ignoreTimeScale);
            // (From where it was begun: what was thrown before that is not thrown again.)
            if (nextEvent < 0) nextEvent = events.FindIndex(e => e.time >= at - step - 1e-4f);
            if (nextEvent < 0) nextEvent = events.Count;
            Throwing = true;
            try { for (; nextEvent < events.Count && events[nextEvent].time <= at; nextEvent++) events[nextEvent].again(); }
            finally { Throwing = false; }
        }

        void DropEffects(float time)
        {
            int old = events.FindIndex(e => e.time >= time);
            events.RemoveRange(0, old < 0 ? events.Count : old);
        }
    }
}
