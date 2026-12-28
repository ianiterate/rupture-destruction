using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A sound that goes on for as long as something runs: a saw, a fire, an engine. It swells and dies away.</summary>
    public sealed class Hum : MonoBehaviour
    {
        AudioSource source;
        float loud, fade, share;

        /// <summary>How much of it is heard: 0 nothing, 1 all.</summary>
        internal float Strength { get; set; }

        /// <summary>How high it sounds: 1 as it is.</summary>
        internal float Pitch { get; set; } = 1f;

        /// <summary>Puts one there.</summary>
        /// <param name="under">What it belongs to.</param>
        /// <param name="clip">The sound, by the name of its file without "_loop".</param>
        /// <param name="loud">How loud it is, 0 to 1.</param>
        /// <param name="fade">How long it takes to come and to go, s.</param>
        internal static Hum Put(Transform under, string clip, float loud, float fade = 0.12f)
        {
            var made = Made.Of<Hum>(under, "Hum");
            (made.loud, made.fade) = (loud, fade);
            made.source = Sounds.Voice(made.gameObject);
            (made.source.clip, made.source.loop, made.source.volume) = (Stores.Get<AudioClip>(clip + "_loop"), true, 0f);
            return made;
        }

        void Update()
        {
            share = Mathf.MoveTowards(share, Strength, Clock.Real / fade);
            if (share > 0f != source.isPlaying)
            {
                if (share > 0f)
                {
                    source.time = Random.value * source.clip.length;
                    source.Play();
                }
                else source.Stop();
            }

            (source.volume, source.pitch) = (share * loud, Pitch * Sounds.Pace);
        }
    }
}
