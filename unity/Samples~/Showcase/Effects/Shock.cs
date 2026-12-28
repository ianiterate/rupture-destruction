using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>What a shockwave looks like: a shell of dense air that runs outward, and the dust it takes off the floor.</summary>
    public sealed class Shock : MonoBehaviour
    {
        static readonly int left = Shader.PropertyToID("_Share");

        MeshRenderer shell;
        Material look;
        ParticleSystem dust;
        float radius, speed, waits, way = -1f;

        void Awake()
        {
            look = new Material(Stores.Look("Shock"));
            shell = new Shape().Turn(look, Stock.Ball(1f, 48), 96).Under(transform, "Shell", default, false);
            shell.enabled = false;
            var up = Made.Place(transform, "Up");
            up.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            dust = Puffs.Make(up, "Dust", new Cloud
            {
                Look = "Smoke", Count = 90, Life = 2.2f, Speed = (6f, 12f), Drag = 1.9f, Rises = 0.1f, Size = (0.75f, 1.95f), Grows = (0.4f, 1.6f),
                Colours = new Color[] { new(0.6f, 0.57f, 0.52f, 0f), new(0.6f, 0.57f, 0.52f, 0.22f), new(0.6f, 0.57f, 0.52f, 0.1f), new(0.6f, 0.57f, 0.52f, 0f) },
            });
            // (Off along the floor, all round.)
            var ring = dust.shape;
            (ring.shapeType, ring.radius, ring.radiusThickness, ring.randomDirectionAmount) = (ParticleSystemShapeType.Circle, 1f, 0.4f, 0.08f);
        }

        void OnDestroy() => Destroy(look);

        /// <summary>It runs off.</summary>
        /// <param name="at">From where, in the world.</param>
        /// <param name="reach">How far, m.</param>
        /// <param name="fast">m/s; 0: it is everywhere at once.</param>
        /// <param name="after">How long it waits first, s.</param>
        internal void At(Vector3 at, float reach, float fast, float after)
        {
            transform.position = at;
            (radius, speed, waits, way) = (reach, fast > 0f ? fast : 400f, after, 0f);
        }

        void Update()
        {
            if (way < 0f || (waits -= Time.deltaTime) > 0f) return;
            if (way == 0f) dust.Again();
            way += speed * Time.deltaTime;
            shell.enabled = way < radius;
            if (!shell.enabled) { way = -1f; return; }
            shell.transform.localScale = Vector3.one * way;
            look.SetFloat(left, 1f - way / radius);
        }
    }
}
