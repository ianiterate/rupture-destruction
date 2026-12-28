using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>What an explosion looks like: a flash, a ball of fire that turns to smoke, and sparks. Rupture itself does what it does to things.</summary>
    public sealed class Explosion : MonoBehaviour
    {
        ParticleSystem[] all;
        Flash flash;

        void Awake()
        {
            var fire = new Cloud
            {
                Count = 46, Life = 0.75f, Radius = 0.7f, Spread = 180f, Speed = (2f, 9f), Drag = 3.6f, Rises = 1.5f, Size = (1.2f, 3f), Grows = (0.45f, 1.5f),
                Colours = new Color[] { new(7f, 4.6f, 2f, 1f), new(4f, 1.5f, 0.35f, 0.7f), new(0.9f, 0.18f, 0.03f, 0.3f), new(0.1f, 0.02f, 0f, 0f) },
            };
            var smoke = new Cloud
            {
                Look = "Smoke", Count = 34, Life = 3.4f, Radius = 1f, Spread = 85f, Speed = (1.5f, 6.5f), Drag = 1.1f, Rises = 0.7f, Size = (1.6f, 4.2f), Grows = (0.35f, 1.7f),
                Colours = new Color[] { new(0.22f, 0.17f, 0.14f, 0f), new(0.2f, 0.18f, 0.17f, 0.5f), new(0.3f, 0.29f, 0.28f, 0.28f), new(0.4f, 0.39f, 0.38f, 0.1f), new(0.4f, 0.4f, 0.4f, 0f) },
            };
            var sparks = new Cloud
            {
                Count = 70, Life = 1.1f, Spread = 110f, Speed = (6f, 24f), Rises = -9.8f, Size = (0.045f, 0.13f),
                Colours = new Color[] { new(9f, 5.5f, 2f, 1f), new(6f, 2f, 0.4f, 1f), new(2f, 0.3f, 0f, 0f) },
            };
            // (Particles go along +Z: here that is up.)
            var up = Made.Place(transform, "Up");
            up.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            all = new[] { Puffs.Make(up, "Smoke", smoke), Puffs.Make(up, "Fire", fire), Puffs.Make(up, "Sparks", sparks) };
            flash = Made.Of<Flash>(transform.parent, "Flash");
        }

        /// <summary>It goes off.</summary>
        /// <param name="at">Where, in the world.</param>
        /// <param name="radius">How far it reaches, m.</param>
        internal void At(Vector3 at, float radius)
        {
            float size = Mathf.Clamp(radius / 5f, 0.35f, 2.4f);
            transform.position = at;
            transform.localScale = Vector3.one * size;
            foreach (var one in all) one.Again();
            flash.At(at, 140f * size, 14f + 9f * size, 0.45f);
        }

        /// <summary>Its smoke is gone at once.</summary>
        internal void Clear()
        {
            foreach (var one in all) one.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
