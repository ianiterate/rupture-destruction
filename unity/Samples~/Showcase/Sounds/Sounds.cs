using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Rupture.Showcase
{
    /// <summary>
    /// What is heard in the hall. Breaks and blasts are Rupture's own to play (<see cref="Breaks"/>), each material with its sound; this adds what
    /// tools do, the echo of the hall, and the roar when a great deal comes down at once.
    /// </summary>
    public sealed class Sounds : MonoBehaviour
    {
        const int Most = 16;
        const float Much = 7f, Between = 2.6f, Forgets = 9f;     // m3 broken in a short while, s, m3/s

        readonly AudioSource[] voices = new AudioSource[Most];
        readonly float[] pitches = new float[Most];
        readonly Dictionary<RuptureMaterial, AudioClip[]> usual = new();
        readonly Dictionary<AudioSource, (float own, float set)> theirs = new();
        Vector3 middle;
        float broken, roared = -Between, dented;
        int next;

        /// <summary>What plays for all that breaks and goes off.</summary>
        internal RuptureSound Breaks { get; private set; }

        /// <summary>How fast sounds go: in slow motion slower and lower, as far as one can still tell what they are.</summary>
        internal static float Pace => Mathf.Clamp(Mathf.Sqrt(Time.timeScale), 0.4f, 1f);

        /// <summary>Has something be heard from where it is, in the hall.</summary>
        /// <param name="on">It.</param>
        internal static AudioSource Voice(GameObject on)
        {
            var made = on.AddComponent<AudioSource>();
            (made.playOnAwake, made.spatialBlend, made.rolloffMode, made.minDistance, made.maxDistance, made.dopplerLevel) = (false, 1f, AudioRolloffMode.Logarithmic, 13f, 130f, 0f);
            return made;
        }

        void Awake()
        {
            Breaks = Made.Of<RuptureSound>(transform, "Breaks", default, one =>
            {
                (one.breaking, one.blasting) = (new[] { Stores.Get<AudioClip>("break_concrete") }, new[] { Stores.Get<AudioClip>("explosion") });
                (one.volume, one.voices, one.range, one.silentBelow, one.gap) = (0.9f, 14, 130f, 0.0008f, 0.045f);
            });
            for (int i = 0; i < Most; i++) voices[i] = Voice(Made.Place(transform, "Voice").gameObject);
            var air = Made.Of<AudioSource>(transform, "Air");
            (air.clip, air.loop, air.volume, air.spatialBlend) = (Stores.Get<AudioClip>("hall_loop"), true, 0.063f, 0f);
            air.Play();
            Echo();
            foreach (string one in Matters.Names) usual[Matters.Named(one)] = Matters.Named(one).sounds;
            Sound(one => new[] { Stores.Get<AudioClip>("break_" + one.name.ToLowerInvariant()) });
        }

        void OnDestroy() => Sound(one => usual[one]);

        // Each material sounds like itself when it breaks: in the preset of the package, for as long as this plays.
        static void Sound(Func<RuptureMaterial, AudioClip[]> with) { foreach (string one in Matters.Names) Matters.Named(one).sounds = with(Matters.Named(one)); }

        // A large hall of concrete and steel sheet.
        void Echo()
        {
            var hall = Made.Of<AudioReverbZone>(transform, "Echo");
            (hall.reverbPreset, hall.minDistance, hall.maxDistance) = (AudioReverbPreset.User, 300f, 400f);
            (hall.room, hall.roomHF, hall.decayTime, hall.decayHFRatio, hall.diffusion, hall.density) = (-1300, -900, 2.6f, 0.45f, 100f, 100f);
            (hall.reflections, hall.reflectionsDelay, hall.reverb, hall.reverbDelay) = (-1700, 0.038f, -700, 0.05f);
        }

        void OnEnable() => RuptureEvents.Fractured += Heard;

        void OnDisable() => RuptureEvents.Fractured -= Heard;

        void Heard(Vector3 at, float energy, RuptureMaterial material, float volume)
        {
            middle = broken > 0f ? Vector3.Lerp(middle, at, volume / (broken + volume)) : at;
            broken += volume;
        }

        void Update()
        {
            if (broken > Much && Time.time - roared > Between)
            {
                Play(broken > Much * 3f ? "collapse_large" : "collapse_medium", middle, 1f);
                (roared, broken) = (Time.time, 0f);
            }

            broken = Mathf.Max(0f, broken - Forgets * Time.deltaTime);
        }

        // What is heard goes as slowly as what is seen.
        void LateUpdate()
        {
            float pace = Pace;
            for (int i = 0; i < Most; i++) voices[i].pitch = pitches[i] * pace;
            foreach (var one in Breaks.GetComponentsInChildren<AudioSource>())
            {
                // (Another pitch than was set here: it has been given a new sound.)
                float own = theirs.TryGetValue(one, out var last) && Mathf.Approximately(one.pitch, last.set) ? last.own : one.pitch;
                one.pitch = own * pace;
                theirs[one] = (own, one.pitch);
            }
        }

        /// <summary>Steel was dented. Of many at once, a few are heard.</summary>
        /// <param name="at">Where, in the hall.</param>
        internal void Dent(Vector3 at)
        {
            if (Time.time - dented < 0.05f) return;
            dented = Time.time;
            Play("dent", at, 0.4f, 0.16f);
        }

        /// <summary>Plays a sound once.</summary>
        /// <param name="name">Its file.</param>
        /// <param name="at">Where, in the hall.</param>
        /// <param name="loud">0 to 1.</param>
        /// <param name="vary">How much its pitch varies.</param>
        internal void Play(string name, Vector3 at, float loud, float vary = 0.06f)
        {
            if (loud <= 0f) return;
            next = (next + 1) % Most;
            var voice = voices[next];
            pitches[next] = 1f + (Random.value * 2f - 1f) * vary;
            voice.transform.position = at;
            (voice.clip, voice.volume, voice.pitch) = (Stores.Get<AudioClip>(name), loud, pitches[next] * Pace);
            voice.Play();
        }
    }
}
