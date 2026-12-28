using System;
using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>The sounds of the shooting range, reckoned instead of recorded: noise that dies away, over a low thud.</summary>
    static class DemoNoise
    {
        const int Rate = 44100;

        static AudioClip shot, heavy, thump, blast, ping;
        static readonly AudioClip[] rubble = new AudioClip[3];

        /// <summary>A rifle.</summary>
        internal static AudioClip Shot => Kept(ref shot, "Shot", 0.35f, 1, (t, noise) => noise(9000f) * Dies(t, 0.018f) * 0.8f + noise(1600f) * Dies(t, 0.07f) * 0.6f + Tone(t, 150f, 60f) * Dies(t, 0.05f) * 0.5f);
        /// <summary>A cannon.</summary>
        internal static AudioClip HeavyShot => Kept(ref heavy, "Heavy shot", 0.8f, 2, (t, noise) => noise(5000f) * Dies(t, 0.03f) * 0.7f + noise(700f) * Dies(t, 0.16f) * 0.9f + Tone(t, 95f, 38f) * Dies(t, 0.16f) * 0.8f);
        /// <summary>A grenade launcher.</summary>
        internal static AudioClip Thump => Kept(ref thump, "Thump", 0.4f, 3, (t, noise) => noise(900f) * Dies(t, 0.05f) * 0.6f + Tone(t, 170f, 70f) * Dies(t, 0.09f) * 0.9f);
        /// <summary>A blast.</summary>
        internal static AudioClip Blast => Kept(ref blast, "Blast", 2.2f, 4, (t, noise) => noise(3500f) * Dies(t, 0.06f) * 0.6f + noise(320f) * Dies(t, 0.5f) * 1.3f + Tone(t, 60f, 26f) * Dies(t, 0.4f) * 0.8f);
        /// <summary>A bullet on steel.</summary>
        internal static AudioClip Ping => Kept(ref ping, "Ping", 0.7f, 5, (t, noise) => (Tone(t, 2350f, 2330f) * 0.3f + Tone(t, 3710f, 3690f) * 0.2f + Tone(t, 5480f, 5450f) * 0.12f) * Dies(t, 0.12f) + noise(8000f) * Dies(t, 0.008f) * 0.4f);
        /// <summary>Things that break.</summary>
        internal static AudioClip[] Rubble
        {
            get
            {
                for (int i = 0; i < rubble.Length; i++)
                    if (!rubble[i]) rubble[i] = Crumble(11 + i);
                return rubble;
            }
        }

        // Made once, and again if a scene that was left took it along.
        static AudioClip Kept(ref AudioClip clip, string name, float seconds, int seed, Func<float, Func<float, float>, float> sound)
        {
            if (!clip) clip = Make(name, seconds, seed, sound);
            return clip;
        }

        static AudioClip Crumble(int seed)
        {
            var dice = new System.Random(seed);
            var knocks = new (float at, float loud)[14];
            for (int i = 0; i < knocks.Length; i++) knocks[i] = (0.5f * (float)(dice.NextDouble() * dice.NextDouble()), 0.25f + 0.6f * (float)dice.NextDouble());
            return Make("Rubble", 0.9f, seed, (t, noise) =>
            {
                float loud = 0f;
                foreach (var (at, strong) in knocks)
                    if (t >= at) loud += strong * Dies(t - at, 0.025f);
                return noise(1400f) * Mathf.Min(loud, 1.4f);
            });
        }

        static float Dies(float t, float after) => Mathf.Exp(-t / after);

        // A tone that slides from one height to another over the first tenth of a second.
        static float Tone(float t, float from, float to) => Mathf.Sin(2f * Mathf.PI * (to * t + (from - to) * 0.05f * (1f - Mathf.Exp(-t / 0.05f))));

        // One sample after another; the noise it is given is white, with what is above a pitch taken off (one filter for each it asks for).
        static AudioClip Make(string name, float seconds, int seed, Func<float, Func<float, float>, float> sound)
        {
            var dice = new System.Random(seed);
            var last = new System.Collections.Generic.Dictionary<float, float>();
            float Noise(float below)
            {
                last.TryGetValue(below, out float was);
                float share = 1f - Mathf.Exp(-2f * Mathf.PI * below / Rate);
                float now = Mathf.Lerp(was, (float)dice.NextDouble() * 2f - 1f, share);
                last[below] = now;
                return now / Mathf.Sqrt(share);
            }

            var samples = new float[(int)(seconds * Rate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)Rate, ends = Mathf.Clamp01((seconds - t) / 0.03f);
                samples[i] = (float)Math.Tanh(sound(t, Noise)) * 0.8f * ends;
            }
            var clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
