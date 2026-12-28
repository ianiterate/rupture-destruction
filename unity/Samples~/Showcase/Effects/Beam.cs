using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A laser: a bright line with a glow round it, sparks where it ends, and the light of that.</summary>
    public sealed class Beam : MonoBehaviour
    {
        MeshRenderer core, glow;
        ParticleSystem sparks;
        Light lamp;
        float time;

        void Awake()
        {
            core = Line("Core", Paints.Light(new Color(1f, 0.55f, 0.34f), 26f));
            glow = Line("Glow", Puffs.Haze(new Color(2.4f, 0.3f, 0.06f, 0.16f)));
            sparks = Puffs.Make(transform, "Sparks", new Cloud
            {
                Count = 90, Burst = false, Life = 0.7f, Spread = 75f, Speed = (1.5f, 7f), Rises = -9.8f, Size = (0.025f, 0.075f), Stays = true,
                Colours = new Color[] { new(10f, 6f, 3f, 1f), new(6f, 1.6f, 0.3f, 1f), new(1f, 0.1f, 0f, 0f) },
            });
            lamp = Flash.Lamp(transform, new Color(1f, 0.32f, 0.12f), 7f);
            Off();
        }

        // (Thinner where it comes from.)
        MeshRenderer Line(string name, Material look)
            => new Shape().Turn(look, new Vector3[] { new(-0.5f, 0.3f), new(0.5f, 1f) }, 10).Under(transform, name, default, false);

        /// <summary>It shines.</summary>
        /// <param name="from">From here.</param>
        /// <param name="to">To here.</param>
        /// <param name="side">The way the surface there faces.</param>
        /// <param name="wide">How wide it is, m.</param>
        /// <param name="met">Whether it meets anything there.</param>
        internal void On(Vector3 from, Vector3 to, Vector3 side, float wide, bool met)
        {
            float length = Vector3.Distance(from, to);
            if (length < 0.01f) return;
            var turn = Quaternion.FromToRotation(Vector3.up, (to - from) / length);
            foreach (var (line, thick) in new[] { (core, wide * 0.5f), (glow, wide * 2.2f) })
            {
                line.enabled = true;
                line.transform.SetPositionAndRotation((from + to) / 2f, turn);
                line.transform.localScale = new Vector3(thick, length, thick);
            }

            sparks.transform.SetPositionAndRotation(to, Quaternion.LookRotation(side));
            sparks.Run(met);
            lamp.enabled = met;
            lamp.transform.position = to + side * 0.25f;
        }

        /// <summary>It does not.</summary>
        internal void Off()
        {
            core.enabled = glow.enabled = lamp.enabled = false;
            sparks.Run(false);
        }

        void Update()
        {
            time += Time.deltaTime;
            lamp.intensity = 1.6f * (5f + 1.4f * Mathf.Sin(time * 61f) + Mathf.Sin(time * 93f));
        }
    }
}
