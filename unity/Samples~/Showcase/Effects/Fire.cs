using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A flame: fire that rises, smoke over it, and its light, which flickers. Only its look.</summary>
    public sealed class Fire : MonoBehaviour
    {
        ParticleSystem flames, smoke;
        Light lamp;
        float time, share;

        /// <summary>Whether it burns.</summary>
        internal bool Burns { get; set; }

        /// <summary>Puts one there.</summary>
        /// <param name="under">What it belongs to.</param>
        /// <param name="wide">How wide it is, m.</param>
        internal static Fire Put(Transform under, float wide)
        {
            var made = Made.Of<Fire>(under, "Fire");
            var up = Made.Place(made.transform, "Up");
            up.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            made.smoke = Puffs.Make(up, "Smoke", new Cloud
            {
                Look = "Smoke", Count = 36, Burst = false, Life = 2.6f, Radius = wide * 0.42f, Spread = 11f, Speed = (wide * 1.6f, wide * 2.6f), Size = (wide * 0.7f, wide * 1.6f), Grows = (0.5f, 1.8f), Tossed = wide * 0.35f,
                Colours = new Color[] { new(0.1f, 0.09f, 0.08f, 0f), new(0.1f, 0.095f, 0.09f, 0.16f), new(0.2f, 0.2f, 0.2f, 0.09f), new(0.3f, 0.3f, 0.3f, 0f) },
            });
            made.flames = Puffs.Make(up, "Flames", new Cloud
            {
                Count = 110, Burst = false, Life = 0.85f, Radius = wide * 0.42f, Spread = 11f, Speed = (wide * 1.5f, wide * 3.2f), Size = (wide * 0.48f, wide * 1.1f), Grows = (0.9f, 0.25f), Tossed = wide * 0.5f,
                Colours = new Color[] { new(2.2f, 0.9f, 0.25f, 0f), new(2.6f, 0.95f, 0.2f, 0.5f), new(1.4f, 0.3f, 0.04f, 0.32f), new(0.3f, 0.04f, 0f, 0f) },
            });
            made.lamp = Flash.Lamp(made.transform, new Color(1f, 0.56f, 0.22f), 6f + wide * 5f);
            made.lamp.transform.localPosition = Vector3.up * (wide * 0.8f);
            return made;
        }

        void Update()
        {
            time += Time.deltaTime;
            flames.Run(Burns);
            smoke.Run(Burns);
            share = Mathf.MoveTowards(share, Burns ? 1f : 0f, Time.deltaTime * 4f);
            lamp.enabled = share > 0f;
            lamp.intensity = share * 3f * (3.4f + 0.7f * Mathf.Sin(time * 23f) + 0.5f * Mathf.Sin(time * 37.3f) + 0.4f * Mathf.Sin(time * 11.7f));
        }
    }
}
