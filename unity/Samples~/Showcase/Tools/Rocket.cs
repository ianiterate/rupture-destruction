using System;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A rocket in flight, with its flame and the smoke behind it.</summary>
    public sealed class Rocket : MonoBehaviour
    {
        const float Life = 4f, Before = 0.25f, Nose = 0.6f;      // s, m

        Action<Vector3> met;
        Hum roar;
        ParticleSystem trail;
        GameObject look;
        float speed, age;
        bool gone;

        /// <summary>Lets one fly.</summary>
        /// <param name="under">What it goes under.</param>
        /// <param name="from">Where, and which way.</param>
        /// <param name="speed">How fast, m/s.</param>
        /// <param name="shape">What it looks like.</param>
        /// <param name="met">What happens where it meets something.</param>
        internal static void Fly(Transform under, Pose from, float speed, Shape shape, Action<Vector3> met)
        {
            var made = Made.Of<Rocket>(under, "Rocket");
            made.transform.SetPositionAndRotation(from.position, from.rotation);
            (made.speed, made.met) = (speed, met);
            made.look = shape.Under(made.transform, "Look").gameObject;
            var lamp = Flash.Lamp(made.look.transform, new Color(1f, 0.6f, 0.25f), 7f);
            (lamp.transform.localPosition, lamp.intensity, lamp.enabled) = (Vector3.back * 0.7f, 9f, true);
            made.trail = Puffs.Make(made.transform, "Smoke", new Cloud
            {
                Look = "Smoke", Count = 150, Burst = false, Life = 1.1f, Stays = true, Spread = 14f, Speed = (2f, 5f), Drag = 1.2f, Rises = 0.4f, Size = (0.2f, 0.42f), Grows = (0.2f, 1.9f),
                Colours = new Color[] { new(5f, 2.4f, 0.7f, 0.9f), new(0.6f, 0.5f, 0.44f, 0.3f), new(0.5f, 0.48f, 0.46f, 0.26f), new(0.53f, 0.52f, 0.5f, 0.2f), new(0.55f, 0.54f, 0.52f, 0.15f), new(0.57f, 0.56f, 0.55f, 0.09f), new(0.6f, 0.6f, 0.6f, 0f) },
            });
            made.trail.transform.SetLocalPositionAndRotation(Vector3.back * 0.55f, Quaternion.Euler(0f, 180f, 0f));
            made.trail.Run(true);
            made.roar = Hum.Put(made.transform, "rocket_fly", 0.5f);
            made.roar.Strength = 1f;
        }

        /// <summary>Its shape, along +Z.</summary>
        internal static Shape Shape()
        {
            Material paint = Stores.Look("Orange"), iron = Stores.Look("Iron");
            static Pose At(float ahead) => new(Vector3.forward * ahead, Quaternion.Euler(90f, 0f, 0f));
            var made = new Shape().Turn(paint, Stock.Bar(0.07f, 0.8f), 32, At(-0.4f))
                .Turn(iron, new Vector3[] { new(0f, 0f), new(0f, 0.07f), new(0.12f, 0.045f), new(0.24f, 0f) }, 32, At(0.4f))
                .Turn(iron, new Vector3[] { new(0f, 0f), new(0f, 0.075f), new(0.1f, 0.05f), new(0.1f, 0f) }, 32, At(-0.49f));
            for (int i = 0; i < 2; i++) made.Box(iron, new Pose(Vector3.back * 0.3f, Quaternion.Euler(0f, 0f, 45f + i * 90f)), new Vector3(0.3f, 0.012f, 0.2f));
            return made;
        }

        void Update()
        {
            age += Time.deltaTime;
            if (gone)
            {
                if (age > 1.5f) Destroy(gameObject);
                return;
            }

            Vector3 way = transform.forward, from = transform.position, to = from + way * (speed * Time.deltaTime);
            bool hit = Physics.Raycast(from, way, out var there, speed * Time.deltaTime + Nose, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (!hit && age < Life)
            {
                transform.position = to;
                return;
            }

            met(hit ? there.point - way * Before : to);
            (gone, age, roar.Strength) = (true, 0f, 0f);
            trail.Run(false);
            look.SetActive(false);
        }
    }
}
