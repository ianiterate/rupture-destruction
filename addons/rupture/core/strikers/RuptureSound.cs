// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;
using UnityEngine.Audio;

namespace Rupture
{
    /// <summary>
    /// Sound for everything that breaks: put one in the scene, give it clips, and every break, strike and blast
    /// Rupture reports is heard where it happens, louder the more broke. It listens to
    /// <see cref="RuptureEvents"/>, so it needs no wiring to the things that break.
    /// </summary>
    [AddComponentMenu("Rupture/Rupture Sound")]
    [HelpURL(Manual.Components + "RuptureSound.md")]
    public class RuptureSound : RuptureComponent
    {
        /// <inheritdoc />
        public override string Hint => "One in a scene is enough: it plays for every break, strike and blast.";

        /// <inheritdoc />
        public override string Status => $"{Played} sounds played";

        /// <summary>Played when something breaks, one picked at random. What a material has for sounds of its own (<see cref="RuptureMaterial.sounds"/>) comes first.</summary>
        [Tooltip("Played when something breaks, one picked at random. What a material has for sounds of its own comes first.")]
        public AudioClip[] breaking = System.Array.Empty<AudioClip>();
        /// <summary>Played when a striker breaks into something, one picked at random.</summary>
        [Tooltip("Played when a striker breaks into something, one picked at random.")]
        public AudioClip[] striking = System.Array.Empty<AudioClip>();
        /// <summary>Played when a blast goes off, one picked at random.</summary>
        [Tooltip("Played when a blast goes off, one picked at random.")]
        public AudioClip[] blasting = System.Array.Empty<AudioClip>();
        /// <summary>How loud, 0 to 1.</summary>
        [Range(0f, 1f), Tooltip("How loud, 0 to 1.")]
        public float volume = 1f;
        /// <summary>A break of this volume of material (m3) or more plays at full volume; smaller ones are quieter.</summary>
        [Min(0.0001f), Tooltip("A break of this volume of material (m3) or more plays at full volume; smaller ones are quieter.")]
        public float fullAt = 0.5f;
        /// <summary>Breaks smaller than this (m3) make no sound.</summary>
        [Min(0f), Tooltip("Breaks smaller than this (m3) make no sound.")]
        public float silentBelow = 0.0005f;
        /// <summary>How much the pitch varies from one sound to the next, 0 to 0.5.</summary>
        [Range(0f, 0.5f), Tooltip("How much the pitch varies from one sound to the next, 0 to 0.5.")]
        public float pitchSpread = 0.12f;
        /// <summary>The most sounds at once; when all are busy the next is dropped.</summary>
        [Range(1, 32), Tooltip("The most sounds at once; when all are busy the next is dropped.")]
        public int voices = 8;
        /// <summary>The shortest time between two sounds of the same kind, seconds.</summary>
        [Min(0f), Tooltip("The shortest time between two sounds of the same kind, seconds.")]
        public float gap = 0.05f;
        /// <summary>How far away the sounds can be heard, m.</summary>
        [Min(1f), Tooltip("How far away the sounds can be heard, m.")]
        public float range = 80f;
        /// <summary>The group of the game's audio mixer the sounds play through, so its effects volume holds for them too; none plays them straight.</summary>
        [Tooltip("The group of the game's audio mixer the sounds play through, so its effects volume holds for them too. None plays them straight.")]
        public AudioMixerGroup output;

        /// <summary>How many sounds it has played.</summary>
        public int Played { get; private set; }

        enum Kind { Break, Strike, Blast }

        readonly Dice dice = new(0x2545F491);
        // When each kind was last heard.
        readonly float[] lastOf = { float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity };
        Voice[] all = System.Array.Empty<Voice>();

        void OnEnable()
        {
            RuptureEvents.Fractured += OnFractured;
            RuptureEvents.Struck += OnStruck;
            RuptureEvents.Exploded += OnExploded;
        }

        void OnDisable()
        {
            RuptureEvents.Fractured -= OnFractured;
            RuptureEvents.Struck -= OnStruck;
            RuptureEvents.Exploded -= OnExploded;
        }

        void OnFractured(Vector3 at, float energy, RuptureMaterial material, float brokenVolume)
        {
            if (brokenVolume < silentBelow) return;
            Play(Kind.Break, material && material.sounds is { Length: > 0 } own ? own : breaking, at, Mathf.Sqrt(Mathf.Clamp01(brokenVolume / fullAt)));
        }

        void OnStruck(Vector3 at, Vector3 velocity) => Play(Kind.Strike, striking, at, Mathf.Clamp01(velocity.magnitude / 20f));

        void OnExploded(Vector3 at, float energy, float radius) => Play(Kind.Blast, blasting, at, 1f);

        void Play(Kind kind, AudioClip[] clips, Vector3 at, float loudness)
        {
            float now = Time.unscaledTime;
            if (clips == null || clips.Length == 0 || loudness <= 0f || now - lastOf[(int)kind] < gap) return;
            var clip = clips[dice.Below(clips.Length)];
            if (!clip) return;
            var voice = Free(now);
            if (voice == null) return;
            lastOf[(int)kind] = now;
            voice.Play(clip, at, volume * loudness, 1f + dice.Between(-pitchSpread, pitchSpread), this);
            Played++;
        }

        // A voice that is not sounding, or none.
        Voice Free(float now)
        {
            if (all.Length != voices)
            {
                foreach (var voice in all) voice.Remove();
                all = new Voice[voices];
                for (int i = 0; i < voices; i++) all[i] = new Voice(transform);
            }

            foreach (var voice in all) if (voice.IsFree(now)) return voice;
            return null;
        }

        sealed class Voice
        {
            readonly AudioSource source;
            float busyUntil;    // (Its own clock: a source just made reports that it is playing.)

            internal Voice(Transform under)
            {
                var go = new GameObject("Rupture sound") { hideFlags = HideFlags.HideInHierarchy };
                go.transform.SetParent(under, false);
                source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 2f;
            }

            internal bool IsFree(float now) => source && now >= busyUntil;

            internal void Play(AudioClip clip, Vector3 at, float loudness, float pitch, RuptureSound settings)
            {
                source.transform.position = at;
                source.clip = clip;
                source.volume = loudness;
                source.pitch = pitch;
                source.maxDistance = settings.range;
                source.outputAudioMixerGroup = settings.output;
                source.Play();
                busyUntil = Time.unscaledTime + clip.length / Mathf.Max(0.1f, pitch);
            }

            internal void Remove()
            {
                if (source) Destroy(source.gameObject);
            }
        }
    }
}
