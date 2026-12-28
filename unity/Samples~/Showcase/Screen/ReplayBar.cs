using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Rupture.Showcase
{
    /// <summary>What was recorded, as a line to draw along: any moment of it can be seen, forwards, slowly and backwards.</summary>
    public sealed class ReplayBar : VisualElement
    {
        const float Slow = 0.25f;

        readonly Label says;
        readonly Track track = new(0.0, 1.0, 0.001);

        /// <summary>Initializes a new instance of the <see cref="ReplayBar"/> class.</summary>
        internal ReplayBar()
        {
            this.Named("pane bar bar--replay");
            var top = this.Put(Lay.Box("bar__top"));
            says = top.Put(Lay.Say("", "bar__says"));
            foreach (var (name, fast) in new[] { ("Backwards", -1f), ("Slowly", Slow), ("Play", 1f) }) top.Put(Lay.Press(name, () => Play?.Invoke(fast), "press press--small"));
            track.focusable = false;
            track.Moved += to => Seek?.Invoke((float)to);
            this.Put(track);
        }

        /// <summary>Plays it at this speed; below 0 backwards.</summary>
        internal event Action<float> Play;

        /// <summary>Shows this moment, s from its start.</summary>
        internal event Action<float> Seek;

        /// <summary>Shows how it stands with the recording.</summary>
        /// <param name="replay">The recorder.</param>
        internal void Tell(RuptureRecorder replay)
        {
            float length = replay.Duration;
            track.Most = Mathf.Max(0.01f, length);
            track.Stand(replay.IsPlaying ? replay.Time : length);
            if (replay.IsPlaying) says.text = $"{replay.Time:0.0} of {length:0.0} s";
            else says.text = replay.IsRecording ? $"Recording  {length:0.0} s" : $"Recorded  {length:0.0} s";
        }
    }
}
