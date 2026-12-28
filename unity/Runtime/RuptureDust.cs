using UnityEngine;
using UnityEngine.Rendering;

namespace Rupture
{
    /// <summary>
    /// Dust for everything that breaks: put one in the scene and every break Rupture reports puffs dust where
    /// it happens, more the more broke, with a shower of chips, and every blast a larger cloud. With no particle system given it makes
    /// a pale one of its own; give it yours to set the look. It listens to <see cref="RuptureEvents"/>, so it
    /// needs no wiring to the things that break.
    /// </summary>
    [AddComponentMenu("Rupture/Rupture Dust")]
    [HelpURL(Manual.Components + "RuptureDust.md")]
    public partial class RuptureDust : RuptureComponent
    {
        /// <inheritdoc />
        public override string Hint => "One in a scene is enough: it gives off dust for every break and blast. Leave Particles empty for the built-in pale dust.";

        /// <inheritdoc />
        public override string Status => $"{Emitted} particles given off";

        /// <summary>The particle system that is told to emit at each break (its own emission can be off). Empty: a pale dust is made.</summary>
        [Tooltip("The particle system that is told to emit at each break (its own emission can be off). Empty: a pale dust is made.")]
        public ParticleSystem particles;
        /// <summary>The dust's colour when it is made here.</summary>
        [Tooltip("The dust's colour when it is made here.")]
        public Color colour = new(0.82f, 0.79f, 0.74f, 0.55f);
        /// <summary>Particles for each cubic metre that breaks.</summary>
        [Min(0f), Tooltip("Particles for each cubic metre that breaks.")]
        public float perCubicMetre = 60f;
        /// <summary>The most particles one break gives off.</summary>
        [Range(1, 500), Tooltip("The most particles one break gives off.")]
        public int mostPerBreak = 60;
        /// <summary>Particles a blast gives off.</summary>
        [Range(0, 500), Tooltip("Particles a blast gives off.")]
        public int perBlast = 80;
        /// <summary>Breaks smaller than this (m3) give off no dust.</summary>
        [Min(0f), Tooltip("Breaks smaller than this (m3) give off no dust.")]
        public float noneBelow = 0.001f;

        /// <summary>How many particles it has given off.</summary>
        public int Emitted { get; private set; }

        readonly Dice dice = new(0x2545F491);

        void OnEnable()
        {
            all.Add(this);
            RuptureEvents.Fractured += OnFractured;
            RuptureEvents.Exploded += OnExploded;
        }

        void OnDisable()
        {
            all.Remove(this);
            RuptureEvents.Fractured -= OnFractured;
            RuptureEvents.Exploded -= OnExploded;
        }

        void OnFractured(Vector3 at, float energy, RuptureMaterial material, float brokenVolume)
        {
            if (brokenVolume < noneBelow) return;
            float spread = Mathf.Pow(Mathf.Max(brokenVolume, 1e-4f), 1f / 3f);
            Puff(at, Mathf.Clamp(Mathf.CeilToInt(brokenVolume * perCubicMetre), 1, mostPerBreak), spread);
            Chips(at, Mathf.Min(Mathf.CeilToInt(brokenVolume * chipsPerCubicMetre), mostChipsPerBreak), spread);
        }

        void OnExploded(Vector3 at, float energy, float radius) => Puff(at, perBlast, radius * 0.5f);

        void Puff(Vector3 at, int count, float spread)
        {
            if (count <= 0) return;
            Note(() => Puff(at, count, spread));
            if (!particles) particles = MakePuffs();
            var emit = new ParticleSystem.EmitParams { applyShapeToPosition = true };
            for (int i = 0; i < count; i++)
            {
                emit.position = at + dice.InBall() * spread;
                emit.velocity = (dice.InBall() + Vector3.up * 0.4f) * (0.4f + spread);
                emit.startSize = dice.Between(0.6f, 1.6f) * Mathf.Max(0.4f, spread);
                particles.Emit(emit, 1);
            }
            Emitted += count;
        }

        // A particle system of our own, that gives off only what it is told to.
        ParticleSystem Make(string name, int most, Material look)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = most;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = look;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return system;
        }

        // A pale, slow dust: soft round puffs that grow, drift and fade.
        ParticleSystem MakePuffs()
        {
            var system = Make("Rupture dust", 4000, DustLook.Puff);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3.2f);
            main.startColor = colour;
            main.gravityModifier = -0.01f;
            var limit = system.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.dampen = 0.08f;
            limit.limit = 0.3f;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(1f, 1.6f)));
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) });
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            fade.color = gradient;
            system.Play();
            return system;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear();
    }
}
