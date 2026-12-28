using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>What a whirlwind looks like: two funnels of dust, one in the other, that turn.</summary>
    public sealed class TwisterLook : MonoBehaviour
    {
        const int Rings = 40;

        static readonly int much = Shader.PropertyToID("_Share"), spin = Shader.PropertyToID("_Spin");

        readonly MeshRenderer[] funnels = new MeshRenderer[2];
        float share;

        /// <summary>Whether it blows.</summary>
        internal bool Blows { get; set; }

        void Awake()
        {
            var wall = new Vector3[Rings + 1];
            for (int i = 0; i <= Rings; i++) wall[i] = new Vector3(i / (float)Rings - 0.5f, 1f);
            for (int i = 0; i < 2; i++)
            {
                var look = new Material(Stores.Look("Twister"));
                look.SetFloat(spin, i == 0 ? 1f : 1.7f);
                funnels[i] = new Shape().Turn(look, wall, 64).Under(transform, "Funnel", default, false);
                funnels[i].enabled = false;
            }
        }

        void OnDestroy() { foreach (var one in funnels) if (one) Destroy(one.sharedMaterial); }

        /// <summary>As large as what it is the look of.</summary>
        /// <param name="radius">How far it reaches, m.</param>
        /// <param name="height">How high it stands, m.</param>
        /// <param name="swirl">How fast it turns, m/s.</param>
        internal void Fit(float radius, float height, float swirl)
        {
            for (int i = 0; i < 2; i++)
            {
                float wide = radius * (i == 0 ? 0.85f : 0.5f);
                // (A mirror image turns the other way.)
                funnels[i].transform.localScale = new Vector3(wide * (swirl >= 0f ? -1f : 1f), height, wide);
                funnels[i].transform.localPosition = Vector3.up * (height / 2f);
            }
        }

        void Update()
        {
            share = Mathf.MoveTowards(share, Blows ? 1f : 0f, Time.deltaTime * 2f);
            foreach (var one in funnels)
            {
                one.enabled = share > 0f;
                one.sharedMaterial.SetFloat(much, share);
            }
        }
    }
}
