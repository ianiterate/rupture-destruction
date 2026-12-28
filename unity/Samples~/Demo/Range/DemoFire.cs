using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>The fire of a blast: a light and a ball of flame that swells and is gone in a third of a second.</summary>
    public class DemoFire : MonoBehaviour
    {
        const float Lasts = 0.35f;      // s
        const float Wide = 3.2f;        // m
        const float Bright = 60f;

        Light glow;
        Transform flame;
        Renderer look;
        MaterialPropertyBlock colour;
        float age;

        /// <summary>Starts it.</summary>
        /// <param name="at">Where, world space.</param>
        /// <param name="material">What the flame is drawn with, or none.</param>
        public void Burn(Vector3 at, Material material)
        {
            transform.position = at;
            glow = gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.72f, 0.4f);
            glow.range = 14f;
            glow.intensity = Bright;
            if (material)
            {
                flame = GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
                Destroy(flame.GetComponent<Collider>());
                flame.SetParent(transform, false);
                look = flame.GetComponent<Renderer>();
                look.sharedMaterial = material;
                look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                colour = new MaterialPropertyBlock();
            }
            Destroy(gameObject, Lasts);
            Update();
        }

        void Update()
        {
            if (!glow) return;
            age += Time.deltaTime;
            float left = Mathf.Clamp01(1f - age / Lasts);
            glow.intensity = Bright * left * left;
            var view = Camera.main;
            if (!flame || !view) return;
            flame.rotation = Quaternion.LookRotation(flame.position - view.transform.position);
            flame.localScale = Vector3.one * (Wide * (1f - 0.75f * left * left));
            colour.SetColor("_Color", new Color(1f, 0.62f + 0.3f * left, 0.35f + 0.4f * left, left));
            look.SetPropertyBlock(colour);
        }
    }
}
