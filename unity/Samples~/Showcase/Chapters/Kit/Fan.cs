using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A fan as high as a man in a ring on a stand, and the wind before it. It blows along its +Z.</summary>
    public sealed class Fan : MonoBehaviour
    {
        const float Radius = 1.35f, Axle = 1.75f, Fastest = 1490f;       // m, m, degrees a second
        const int Blades = 6;

        Transform wheel;
        Streaks streaks;
        Hum blows;
        float speed;

        /// <summary>The wind.</summary>
        internal RuptureWind Wind { get; private set; }

        /// <summary>Whether it runs.</summary>
        internal bool Runs
        {
            get => Wind.enabled;
            set => (Wind.enabled, streaks.Blows, blows.Strength) = (value, value, value ? 1f : 0f);
        }

        void Awake()
        {
            var steel = Paints.Steel(Style.Hex("232529"), 0.5f);
            var along = Quaternion.Euler(90f, 0f, 0f);
            var stand = new Shape().Turn(Paints.Steel(Style.Orange, 0.45f), new Vector3[] { new(0f, Radius), new(0f, Radius + 0.09f), new(0.5f, Radius + 0.09f), new(0.5f, Radius), new(0f, Radius) }, 64, new Pose(new Vector3(0f, Axle, -0.25f), along));
            // (Three bars behind the blades hold the axle, and two feet the ring.)
            for (int i = 0; i < 3; i++) stand.Box(steel, new Pose(new Vector3(0f, Axle, -0.24f), Quaternion.Euler(0f, 0f, i * 60f)), new Vector3(0.06f, 2f * Radius, 0.06f));
            foreach (float x in new[] { -1f, 1f }) stand.Box(steel, new Vector3(x, 0.5f, 0f), new Vector3(0.12f, 1f, 0.5f));
            stand.Box(steel, new Vector3(0f, 0.08f, 0f), new Vector3(2.6f, 0.16f, 1.1f)).On(gameObject);
            Guard(Vector3.up * Axle, new Vector3(2.4f, 2.6f, 0.5f));
            Guard(Vector3.up * 0.25f, new Vector3(2.6f, 0.5f, 1.1f));
            var blades = new Shape().Turn(steel, Stock.Bar(0.2f, 0.36f), 32, new Pose(Vector3.back * 0.18f, along));
            for (int i = 0; i < Blades; i++)
            {
                var arm = Quaternion.Euler(0f, 0f, i * 360f / Blades);
                blades.Box(steel, new Pose(arm * Vector3.up * ((Radius + 0.12f) / 2f), arm * Quaternion.Euler(0f, -31.5f, 0f)), new Vector3(0.4f, Radius - 0.2f, 0.02f));
            }

            wheel = blades.Under(transform, "Wheel", Vector3.up * Axle).transform;
            Wind = Made.Of<RuptureWind>(transform, "Wind", default, one => one.enabled = false);
            streaks = Streaks.Put(transform, Vector3.up * Axle, new Vector2(1.1f, 1.1f));
            blows = Hum.Put(transform, "wind", 0.6f, 1.2f);
        }

        void Guard(Vector3 at, Vector3 size)
        {
            var box = gameObject.AddComponent<BoxCollider>();
            (box.center, box.size) = (at, size);
        }

        void Update()
        {
            speed = Mathf.MoveTowards(speed, Runs ? Fastest : 0f, Time.deltaTime * (Runs ? 800f : 400f));
            wheel.Rotate(0f, 0f, -speed * Time.deltaTime);
        }
    }
}
