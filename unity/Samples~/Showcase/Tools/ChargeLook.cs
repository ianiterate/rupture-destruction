using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A charge: two orange blocks in a frame of straps, and a lamp that blinks faster until it goes off.</summary>
    public sealed class ChargeLook : MonoBehaviour
    {
        static readonly Color red = new(1f, 0.1f, 0.04f);

        Material on, off;
        MeshRenderer lamp;
        Light glow;
        float age;

        void Awake()
        {
            Material paint = Stores.Look("Orange"), iron = Stores.Look("Iron");
            var body = new Shape().Box(paint, new Vector3(-0.1f, 0.07f, 0f), new Vector3(0.18f, 0.14f, 0.34f)).Box(paint, new Vector3(0.1f, 0.07f, 0f), new Vector3(0.18f, 0.14f, 0.34f));
            foreach (float z in new[] { -0.1f, 0.1f }) body.Box(iron, new Vector3(0f, 0.075f, z), new Vector3(0.4f, 0.16f, 0.035f));
            body.Box(iron, new Vector3(0f, 0.165f, 0f), new Vector3(0.13f, 0.05f, 0.18f)).Under(transform, "Body");
            (on, off) = (Paints.Light(red, 7f), Paints.Light(red, 0.2f));
            lamp = new Shape().Turn(off, Stock.Ball(0.02f, 8), 16).Under(transform, "Lamp", new Vector3(0f, 0.195f, -0.05f));
            glow = Flash.Lamp(transform, new Color(1f, 0.12f, 0.05f), 2.5f);
            (glow.transform.localPosition, glow.intensity) = (new Vector3(0f, 0.22f, -0.09f), 1.6f);
        }

        void OnEnable() => age = 0f;

        void Update()
        {
            age += Time.deltaTime;
            bool lit = Mathf.Repeat(age * (3f + age * 3f), 1f) < 0.5f;
            glow.enabled = lit;
            lamp.sharedMaterial = lit ? on : off;
        }
    }
}
