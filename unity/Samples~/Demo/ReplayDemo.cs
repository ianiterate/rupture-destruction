using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// A break recorded and played back with a <see cref="RuptureRecorder"/>: key 1 starts recording and sets
    /// off the bomb, key 2 runs it backwards (the recorder then puts everything back whole), key 3 plays it
    /// forwards again at half speed.
    /// </summary>
    public class ReplayDemo : DemoStage
    {
        /// <summary>The recorder in the scene.</summary>
        [Header("Replay")]
        [Tooltip("The recorder in the scene.")]
        public RuptureRecorder recorder;
        /// <summary>The bomb that does the breaking.</summary>
        [Tooltip("The bomb that does the breaking.")]
        public RuptureBomb bomb;

        /// <inheritdoc />
        protected override string Keys => "1  Record, and set off the bomb\n2  Stop and rewind\n3  Play it forwards at half speed\nClick  Fire a slug at the mouse";

        /// <inheritdoc />
        protected override string Status
        {
            get
            {
                if (!recorder) return string.Empty;
                if (recorder.IsRecording) return $"Recording: {recorder.Duration:0.0} s, {recorder.Bodies} bodies";
                if (recorder.IsPlaying) return $"Playing back: {recorder.Time:0.0} of {recorder.Duration:0.0} s";
                return recorder.Duration > 0f ? $"Recorded {recorder.Duration:0.0} s" : "Nothing recorded yet";
            }
        }

        /// <inheritdoc />
        protected override void Act(int key)
        {
            if (!recorder) return;
            if (key == 1 && !recorder.IsRecording)
            {
                recorder.Record();
                if (bomb) bomb.Explode();
            }
            else if (key == 2) { recorder.Stop(); recorder.Rewind(); }
            else if (key == 3) { recorder.Stop(); recorder.Play(0.5f); }
        }
    }
}
