using System;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Time: how fast it goes, whether it stands still, and the way back. All that happens is recorded, so it can always be run backwards.</summary>
    public sealed class Times : MonoBehaviour
    {
        const float Shortest = 0.1f;        // s: there is nothing to show of less
        const float Back = 2f;      // how many times faster it runs backwards

        float speed = 1f;
        bool back, stands;

        /// <summary>What it records with.</summary>
        internal RuptureRecorder Recorder { get; private set; }

        /// <summary>Everything stands again: what was thrown has to go.</summary>
        internal event Action Restored;

        /// <summary>How fast it goes: 1 as it is.</summary>
        internal float Speed
        {
            get => speed;
            set => Run(value);
        }

        /// <summary>Whether it stands still.</summary>
        internal bool Stands => stands;

        /// <summary>Whether it runs backwards.</summary>
        internal bool RunsBack => back;

        /// <summary>Begins.</summary>
        /// <param name="recorder">What it records with.</param>
        internal void Begin(RuptureRecorder recorder)
        {
            Recorder = recorder;
            recorder.Finished += (_, backwards) => { if (back && backwards) PutBack(); };
        }

        void OnDestroy() => Time.timeScale = 1f;

        void Run(float fast)
        {
            speed = fast;
            Time.timeScale = stands ? 0f : fast;
        }

        /// <summary>Time stands still, or goes on.</summary>
        /// <param name="still">Which.</param>
        internal void Stand(bool still)
        {
            stands = still;
            Run(speed);
        }

        /// <summary>Records from now on, from nothing.</summary>
        internal void Record()
        {
            back = false;
            Recorder.Forget();
            Recorder.Record();
        }

        /// <summary>Runs all of it backwards, until everything stands. Asked for again on the way: it is put back at once.</summary>
        internal void Rewind()
        {
            if (back) { PutBack(); return; }
            Stand(false);
            if (Recorder.IsRecording) Recorder.Stop();
            if (Recorder.Duration < Shortest) { PutBack(); return; }
            back = true;
            Recorder.Rewind(Back);
        }

        /// <summary>Plays what was recorded. At its end everything goes on from how it was.</summary>
        /// <param name="fast">1 as it went; below 0 backwards.</param>
        internal void Play(float fast)
        {
            Stand(false);
            if (fast < 0f) { Rewind(); return; }
            if (!Hold()) return;
            // (From its start, unless it was drawn to somewhere in between.)
            if (Recorder.Speed != 0f || Recorder.Time > Recorder.Duration - 0.05f) Recorder.Seek(0f);
            Recorder.Speed = fast;
        }

        /// <summary>Shows a moment of what was recorded, and stays there.</summary>
        /// <param name="moment">s from its start.</param>
        internal void Seek(float moment)
        {
            if (!Hold()) return;
            Recorder.Speed = 0f;
            Recorder.Seek(Mathf.Min(moment, Recorder.Duration - 0.02f));
        }

        // It is shown now, and no longer recorded.
        bool Hold()
        {
            if (back || Recorder.Duration < Shortest) return false;
            if (Recorder.IsPlaying) return true;
            Recorder.Stop();
            Recorder.Play();
            return true;
        }

        /// <summary>A tool is used: what is shown makes way for what is there, and is recorded again.</summary>
        internal void Wake()
        {
            if (back || Recorder.IsRecording) return;
            if (Recorder.IsPlaying) { Recorder.Seek(Recorder.Duration); Recorder.Speed = 1f; return; }
            Record();
        }

        /// <summary>Puts everything back at once.</summary>
        internal void PutBack()
        {
            Stand(false);
            if (Recorder.IsPlaying) Recorder.Stop();
            Recorder.Forget();
            RuptureManager.RestoreAll();
            Restored?.Invoke();
            Record();
        }
    }
}
