using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>A cabinet with a dark screen that draws how the ground goes: the last few seconds of it, newest at the right.</summary>
    public sealed class Seismograph : MonoBehaviour
    {
        const float Wide = 1.9f, High = 0.8f, Seconds = 6f, Full = 0.8f, Thick = 0.016f;       // m, m, s, g, m
        const float Gravity = 9.81f, Sill = 1.15f;

        float[] trace;      // the newest last
        Vector3[] corners;
        Mesh line;

        /// <summary>How hard the ground shakes now, as a share of gravity: the most of the last half second.</summary>
        internal float Felt { get; private set; }

        void Awake()
        {
            Vector3 middle = new(0f, Sill + High / 2f, 0f), face = new(Wide + 0.14f, High + 0.14f, 0.22f), stand = new(1.1f, Sill, 0.5f);
            var cabinet = new Shape().Box(Stores.Look("Steel"), Vector3.up * (Sill / 2f), stand).Box(Paints.Steel(Style.Orange, 0.45f), middle, face).Box(Paints.Plain(Style.Hex("0b0c0e"), 0.25f), middle + Vector3.back * 0.112f, new Vector3(Wide, High, 0.02f));
            var faint = Paints.Light(new Color(0.35f, 0.34f, 0.32f), 0.35f);
            void Rule(Vector3 at, Vector3 size) => cabinet.Box(faint, middle + at + Vector3.back * 0.123f, size);
            for (int i = 1; i < (int)Seconds; i++) Rule(new Vector3(i * Wide / Seconds - Wide / 2f, 0f, 0f), new Vector3(0.004f, High, 0.002f));
            foreach (float up in new[] { -0.5f, 0f, 0.5f }) Rule(new Vector3(0f, up * High / 2f, 0f), new Vector3(Wide, 0.004f, 0.002f));
            cabinet.On(gameObject);
            foreach (var (at, size) in new[] { (Vector3.up * (Sill / 2f), stand), (middle, face) })
            {
                var box = gameObject.AddComponent<BoxCollider>();
                (box.center, box.size) = (at, size);
            }

            Stock.Name(transform, "The ground", new Vector3(0f, Sill * 0.72f, -0.26f), 0.13f, Style.Cream);
            Trace(middle + Vector3.back * 0.128f);
        }

        // The line it draws: two corners for each step it keeps.
        void Trace(Vector3 at)
        {
            int count = Mathf.RoundToInt(Seconds / Time.fixedDeltaTime);
            (trace, corners) = (new float[count], new Vector3[count * 2]);
            var order = new int[(count - 1) * 6];
            for (int i = 0; i + 1 < count; i++)
            {
                int a = i * 2;
                (order[i * 6], order[i * 6 + 1], order[i * 6 + 2], order[i * 6 + 3], order[i * 6 + 4], order[i * 6 + 5]) = (a, a + 2, a + 1, a + 1, a + 2, a + 3);
            }

            line = new Mesh { name = "Trace", bounds = new Bounds(Vector3.zero, new Vector3(Wide, High, 0.1f)) };
            line.MarkDynamic();
            line.SetVertices(corners);
            line.SetTriangles(order, 0, false);
            var place = Made.Place(transform, "Trace", at).gameObject;
            place.AddComponent<MeshFilter>().sharedMesh = line;
            var drawn = place.AddComponent<MeshRenderer>();
            (drawn.sharedMaterial, drawn.shadowCastingMode) = (Paints.Light(Style.Orange, 3.2f), UnityEngine.Rendering.ShadowCastingMode.Off);
        }

        void OnDestroy() => Destroy(line);

        void FixedUpdate()
        {
            var shaking = RuptureField.ShakingAt(transform.position) / Gravity;
            float most = shaking.magnitude;
            Felt = Mathf.Max(most, Felt - Time.fixedDeltaTime * Mathf.Max(0.05f, Felt) * 2f);
            if (most < 0.001f && Felt < 0.005f) Felt = 0f;
            System.Array.Copy(trace, 1, trace, 0, trace.Length - 1);
            trace[^1] = Mathf.Clamp(Vector3.Dot(shaking, transform.right - transform.forward), -Full, Full);
            Draw();
        }

        // A ribbon as thick everywhere, however steep it runs.
        void Draw()
        {
            float right = Wide / 2f - 0.02f, step = (Wide - 0.04f) / (trace.Length - 1);
            Vector2 Point(int i) => new(right - (trace.Length - 1 - i) * step, trace[i] / Full * High * 0.46f);
            for (int i = 0; i < trace.Length; i++)
            {
                Vector2 at = Point(i), along = (Point(Mathf.Min(i + 1, trace.Length - 1)) - Point(Mathf.Max(i - 1, 0))).normalized;
                var off = Vector2.Perpendicular(along) * (Thick / 2f);
                (corners[i * 2], corners[i * 2 + 1]) = (at + off, at - off);
            }

            line.SetVertices(corners);
        }

        /// <summary>Its screen is empty again.</summary>
        internal void Clear()
        {
            System.Array.Clear(trace, 0, trace.Length);
            Felt = 0f;
        }
    }
}
