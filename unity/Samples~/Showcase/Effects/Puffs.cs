using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture.Showcase
{
    /// <summary>Particles of light and smoke: what the effects of the tools are put together from.</summary>
    static class Puffs
    {
        static readonly int strength = Shader.PropertyToID("_Strength"), tint = Shader.PropertyToID("_Tint");
        static readonly Dictionary<(string, float), Material> looks = new();

        /// <summary>Forgets what an earlier run made.</summary>
        internal static void Begin() => looks.Clear();

        /// <summary>Makes some. They wait to be played.</summary>
        /// <param name="under">What they belong to; they go along its +Z.</param>
        /// <param name="name">What they are called.</param>
        /// <param name="how">How they are.</param>
        internal static ParticleSystem Make(Transform under, string name, Cloud how)
        {
            var place = Made.Place(under, name);
            place.gameObject.SetActive(false);
            var made = place.gameObject.AddComponent<ParticleSystem>();
            Come(made, how);
            Go(made, how);
            float bright = Mathf.Max(1f, how.Colours.Max(one => one.maxColorComponent));
            var changes = made.colorOverLifetime;
            (changes.enabled, changes.color) = (true, Over(how.Colours, bright));
            var drawn = made.GetComponent<ParticleSystemRenderer>();
            (drawn.sharedMaterial, drawn.shadowCastingMode, drawn.receiveShadows, drawn.maxParticleSize) = (Look(how.Look, bright), ShadowCastingMode.Off, false, 8f);
            // (Their colours are light as it is, not as it is written in a picture.)
            drawn.applyActiveColorSpace = false;
            place.gameObject.SetActive(true);
            return made;
        }

        static void Come(ParticleSystem made, Cloud how)
        {
            var all = made.main;
            (all.playOnAwake, all.loop, all.duration, all.maxParticles) = (false, !how.Burst, how.Burst ? how.Life : 1f, how.Count + 8);
            (all.startLifetime, all.startSpeed, all.startSize) = (how.Life, Between(how.Speed), Between(how.Size));
            (all.startRotation, all.simulationSpace, all.scalingMode) = (new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f), how.Stays ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local, ParticleSystemScalingMode.Hierarchy);
            var comes = made.emission;
            comes.rateOverTime = how.Burst ? 0f : how.Count / how.Life;
            if (how.Burst) comes.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)how.Count) });
            var shape = made.shape;
            bool every = how.Spread > 90f;
            (shape.shapeType, shape.radius, shape.angle, shape.randomDirectionAmount) = (every ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Cone, how.Radius, Mathf.Min(how.Spread, 89f), every ? 1f : 0f);
        }

        static void Go(ParticleSystem made, Cloud how)
        {
            if (how.Rises != 0f)
            {
                var drawn = made.forceOverLifetime;
                (drawn.enabled, drawn.space, drawn.y) = (true, ParticleSystemSimulationSpace.World, how.Rises);
            }

            if (how.Drag > 0f)
            {
                var slows = made.limitVelocityOverLifetime;
                (slows.enabled, slows.limit, slows.dampen, slows.drag, slows.multiplyDragByParticleSize) = (true, 1000f, 0f, how.Drag, false);
            }

            if (how.Tossed > 0f)
            {
                var tossed = made.noise;
                (tossed.enabled, tossed.strength, tossed.frequency, tossed.scrollSpeed, tossed.quality) = (true, how.Tossed, 0.7f, 0.6f, ParticleSystemNoiseQuality.Medium);
            }

            if (how.Grows == (1f, 1f)) return;
            var grows = made.sizeOverLifetime;
            (grows.enabled, grows.size) = (true, Grown(how.Grows.First, how.Grows.Last));
        }

        static ParticleSystem.MinMaxCurve Between((float Least, float Most) of) => new(of.Least, of.Most);

        /// <summary>From one share to another: fast at first, then slower.</summary>
        internal static ParticleSystem.MinMaxCurve Grown(float from, float to)
        {
            float most = Mathf.Max(from, to);
            return new ParticleSystem.MinMaxCurve(most, new AnimationCurve(new Keyframe(0f, from / most, 0f, 3f * (to - from) / most), new Keyframe(1f, to / most, 0f, 0f)));
        }

        /// <summary>Colours evenly spread over a life.</summary>
        static Gradient Over(Color[] colours, float bright)
        {
            var made = new Gradient();
            float Share(int i) => colours.Length == 1 ? 0f : i / (colours.Length - 1f);
            made.SetKeys(
                colours.Select((one, i) => new GradientColorKey(new Color(one.r / bright, one.g / bright, one.b / bright), Share(i))).ToArray(),
                colours.Select((one, i) => new GradientAlphaKey(one.a, Share(i))).ToArray());
            return made;
        }

        /// <summary>Light or smoke of a strength.</summary>
        /// <param name="name">Fire, Smoke or Haze.</param>
        /// <param name="bright">Times what its colours say.</param>
        internal static Material Look(string name, float bright)
        {
            if (looks.TryGetValue((name, bright), out var made)) return made;
            made = new Material(Stores.Look(name)) { name = name, hideFlags = HideFlags.DontSave };
            made.SetFloat(strength, bright);
            return looks[(name, bright)] = made;
        }

        /// <summary>Light in the air round something, the same all over.</summary>
        /// <param name="light">It, with how strong it is.</param>
        internal static Material Haze(Color light)
        {
            var made = new Material(Stores.Look("Haze")) { name = "Haze", hideFlags = HideFlags.DontSave };
            made.SetVector(tint, light);
            return made;
        }

        /// <summary>One comes that is too small to see, so that the graphics card has their look ready before they are needed. (It lives through the long frames of a chapter that begins.)</summary>
        /// <param name="of">They.</param>
        /// <param name="at">Where it is in sight, in the world.</param>
        internal static void Ready(this ParticleSystem of, Vector3 at) => of.Emit(new ParticleSystem.EmitParams { position = at, velocity = Vector3.zero, startSize = 0.0005f, startLifetime = 3f }, 1);

        /// <summary>They come from now on, or come no more.</summary>
        /// <param name="of">They.</param>
        /// <param name="come">Which.</param>
        internal static void Run(this ParticleSystem of, bool come)
        {
            if (come == of.isEmitting) return;
            if (come) of.Play();
            else of.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        /// <summary>All of them come again, from nothing.</summary>
        /// <param name="of">They.</param>
        internal static void Again(this ParticleSystem of)
        {
            of.Clear();
            of.time = 0f;
            of.Play();
        }
    }
}
