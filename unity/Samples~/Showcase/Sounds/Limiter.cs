using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Keeps what is heard from breaking up when a great deal of it comes at once: it is turned down for as long as that lasts.</summary>
    [RequireComponent(typeof(AudioListener))]
    public sealed class Limiter : MonoBehaviour
    {
        const float Most = 0.94f, Back = 0.35f;     // of what can be played, s until it is as loud as before

        float turned = 1f, slow;

        /// <summary>Keeps what would be heard, in place of playing it; null if it is to be heard.</summary>
        internal Tape Tape { get; set; }

        // (Asked for the rate itself, a project whose sound is switched off reports an error.)
        void Awake() => slow = 1f / (Back * Mathf.Max(8000, AudioSettings.GetConfiguration().sampleRate));

        // (On the thread that plays.)
        void OnAudioFilterRead(float[] data, int channels)
        {
            for (int i = 0; i < data.Length; i += channels)
            {
                float loudest = 0f;
                for (int k = 0; k < channels; k++) loudest = Mathf.Max(loudest, Mathf.Abs(data[i + k]));
                turned = Mathf.Min(turned + (1f - turned) * slow * 3f, loudest > Most ? Most / loudest : 1f);
                for (int k = 0; k < channels; k++) data[i + k] *= turned;
            }

            if (Tape == null) return;
            Tape.Add(data, channels);
            System.Array.Clear(data, 0, data.Length);
        }
    }
}
